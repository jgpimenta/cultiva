import { ChangeDetectionStrategy, Component, HostListener, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { TextFieldModule } from '@angular/cdk/text-field';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { StudioService } from '../../core/services/studio.service';
import {
  FASES,
  STATUS_ETAPA,
  StudioEtapa,
  StudioEtapaAtualizar,
  StudioEtapaStatus,
  StudioEtapaTipo,
  StudioFase,
  StudioMetadados,
  StudioMetadadosProposta,
  StudioProducao,
  StudioProducaoAtualizar,
  StudioProducaoDados,
  StudioTranscricao,
  StudioTranscricaoStatus,
  transcrevendo,
} from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';
import { ateGravacao, usarCelular } from './studio-celular';
import { StudioAgenteIndicadorComponent } from './studio-agente-indicador.component';
import { StudioDadosFormComponent } from './studio-dados-form.component';
import { StudioMetadadosComponent } from './studio-metadados.component';
import { StudioPublicarComponent } from './studio-publicar.component';
import { StudioTranscricaoComponent } from './studio-transcricao.component';

/** O campo principal de cada etapa: rótulo e exemplo do que guardar nele. */
const CONTEUDO: Partial<Record<StudioEtapaTipo, [string, string]>> = {
  [StudioEtapaTipo.Ideia]: ['A ideia', 'O que você quer contar, para quem e por que alguém clicaria'],
  [StudioEtapaTipo.Roteiro]: ['Roteiro', 'Gancho, tópicos, chamadas e finalização'],
  [StudioEtapaTipo.ThumbFotos]: ['Fotos escolhidas', 'Pasta e nomes das fotos, ou links'],
  [StudioEtapaTipo.ThumbConceito]: ['Conceitos escolhidos', 'Cole aqui os conceitos de imagem que o Claude criou'],
  [StudioEtapaTipo.ThumbTexto]: ['Texto das thumbs', 'Textos escolhidos e link do projeto no Canva'],
  [StudioEtapaTipo.ThumbExportar]: ['Onde estão as thumbs', 'Pasta ou links das versões finais'],
  [StudioEtapaTipo.Metadados]: ['Anotações deste vídeo', 'O que a IA deve levar em conta só neste vídeo'],
  [StudioEtapaTipo.Shorts]: ['Shorts escolhidos', 'Trechos, títulos e links dos shorts'],
  [StudioEtapaTipo.Resultados]: ['Resultados e aprendizados', 'CTR, retenção e o que fazer diferente'],
};

const ESPERA_SALVAR = 800;

/** Um vídeo: lista de etapas à esquerda e a etapa aberta à direita. Tudo é salvo sozinho. */
@Component({
  selector: 'app-studio-producao',
  standalone: true,
  imports: [
    FormsModule, RouterLink, TextFieldModule, MatButtonModule, MatCheckboxModule, MatFormFieldModule, MatIconModule, MatInputModule, MatMenuModule,
    StudioAgenteIndicadorComponent, StudioDadosFormComponent, StudioMetadadosComponent, StudioPublicarComponent, StudioTranscricaoComponent, ...CV_UI,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-producao.component.html',
  styleUrl: './studio-producao.component.scss',
})
export class StudioProducaoComponent implements OnInit, OnDestroy {
  private readonly studio = inject(StudioService);
  private readonly router = inject(Router);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;

  readonly Status = StudioEtapaStatus;
  readonly Tipo = StudioEtapaTipo;
  readonly statusEtapa = STATUS_ETAPA;
  readonly todasFases = FASES;

  readonly producao = signal<StudioProducao | null>(null);
  readonly erro = signal<string | null>(null);
  readonly editando = signal(false);
  readonly salvando = signal(false);
  readonly salvo = signal(false);

  private readonly etapaId = signal<string | null>(null);
  readonly celular = usarCelular();
  /** No celular, só as etapas até a gravação. */
  private readonly etapas = computed(() => {
    const todas = this.producao()?.etapas ?? [];
    return this.celular() ? ateGravacao(todas) : todas;
  });
  readonly etapa = computed(() => {
    const etapas = this.etapas();
    return etapas.find((e) => e.id === this.etapaId()) ?? etapas.find((e) => this.aberta(e)) ?? etapas.at(-1) ?? null;
  });
  readonly etapaLista = computed(() => (this.etapa() ? [this.etapa()!] : []));
  readonly fases = computed(() =>
    FASES.map((f) => ({ ...f, etapas: this.etapas().filter((e) => e.fase === f.valor) })).filter((f) => f.etapas.length),
  );
  private readonly valem = computed(() => this.etapas().filter((e) => e.status !== StudioEtapaStatus.Pulada));
  readonly total = computed(() => this.valem().length);
  readonly prontas = computed(() => this.valem().filter((e) => e.status === StudioEtapaStatus.Concluida).length);
  readonly percentual = computed(() => (this.total() ? (100 * this.prontas()) / this.total() : 0));
  readonly subtitulo = computed(() => {
    const p = this.producao();
    const br = (d?: string | null) => d?.split('-').reverse().join('/');
    const gravacao = br(p?.dataGravacao);
    const publicacao = br(p?.dataPublicacao);
    return [p?.local, gravacao && `gravação ${gravacao}`, !this.celular() && publicacao && `publicação ${publicacao}`, p?.arquivada && 'arquivado'].filter(Boolean).join(' · ');
  });

  // IA
  readonly proposta = signal<StudioMetadadosProposta | null>(null);
  readonly gerando = signal(false);

  // Etapa só deste vídeo
  readonly novaEtapa = signal(false);
  nomeEtapa = '';
  faseEtapa = StudioFase.Producao;

  // Salvamento automático
  private readonly etapasSujas = new Set<string>();
  private metadadosSujos = false;
  private promptSujo = false;
  private timer: ReturnType<typeof setTimeout> | null = null;
  private envio: Promise<void> | null = null;

  ngOnInit(): void {
    this.studio.obter(this.id).subscribe({
      next: (p) => {
        this.producao.set(p);
        // Fixa a etapa aberta: concluir pela lista não troca o painel
        this.etapaId.set((this.etapas().find((e) => this.aberta(e)) ?? this.etapas().at(this.celular() ? -1 : 0))?.id ?? null);
      },
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível carregar o vídeo.')),
    });
  }

  ngOnDestroy(): void {
    void this.salvarPendencias().catch(() => undefined);
  }

  @HostListener('window:beforeunload', ['$event'])
  aoFechar(evento: BeforeUnloadEvent): void {
    if (this.temPendencia()) evento.preventDefault();
  }

  // ── Etapas ──────────────────────────────────────────────────────────────

  abrir(id: string): void {
    if (id === this.etapaId()) return;
    this.etapaId.set(id);
    // No celular a etapa fica abaixo da lista; no computador, volta ao começo dela
    setTimeout(() => {
      if (window.innerWidth <= 900) document.querySelector('.painel')?.scrollIntoView({ behavior: 'smooth' });
      else window.scrollTo({ top: 0 });
    });
  }

  editar(id: string, mudanca: Partial<StudioEtapaAtualizar>): void {
    this.trocarEtapa(id, (e) => ({
      ...e,
      ...mudanca,
      // Começou a preencher: sai de "a fazer" (o servidor faz o mesmo)
      status: mudanca.status ?? (e.status === StudioEtapaStatus.Pendente ? StudioEtapaStatus.EmAndamento : e.status),
    }));
    this.etapasSujas.add(id);
    this.agendar();
  }

  mudarStatus(e: StudioEtapa, status: StudioEtapaStatus): void {
    this.editar(e.id, { status });
    void this.salvarPendencias().catch(() => undefined);
  }

  alternar(e: StudioEtapa): void {
    this.mudarStatus(e, e.status === StudioEtapaStatus.Concluida ? StudioEtapaStatus.EmAndamento : StudioEtapaStatus.Concluida);
  }

  concluirEAvancar(e: StudioEtapa, status: StudioEtapaStatus): void {
    this.mudarStatus(e, status);
    const abertas = this.etapas().filter((x) => this.aberta(x));
    const proxima = abertas.find((x) => x.ordem > e.ordem) ?? abertas[0];
    if (proxima) this.abrir(proxima.id);
  }

  private aberta(e: StudioEtapa): boolean {
    return e.status !== StudioEtapaStatus.Concluida && e.status !== StudioEtapaStatus.Pulada;
  }

  marcarItem(e: StudioEtapa, indice: number, feito: boolean): void {
    this.editar(e.id, { checklist: e.checklist.map((i, k) => (k === indice ? { ...i, feito } : i)) });
  }

  adicionarItem(e: StudioEtapa, texto: string): void {
    if (texto.trim()) this.editar(e.id, { checklist: [...e.checklist, { texto: texto.trim(), feito: false }] });
  }

  removerItem(e: StudioEtapa, indice: number): void {
    this.editar(e.id, { checklist: e.checklist.filter((_, k) => k !== indice) });
  }

  async criarEtapa(): Promise<void> {
    if (!this.nomeEtapa.trim()) return;
    await this.tentar('Não foi possível criar a etapa.', async () => {
      await this.salvarPendencias();
      const nova = await firstValueFrom(this.studio.criarEtapa(this.id, { nome: this.nomeEtapa.trim(), fase: this.faseEtapa }));
      this.producao.update((p) => p && {
        ...p,
        etapas: [...p.etapas.map((e) => (e.ordem >= nova.ordem ? { ...e, ordem: e.ordem + 1 } : e)), nova].sort((a, b) => a.ordem - b.ordem),
      });
      this.nomeEtapa = '';
      this.novaEtapa.set(false);
      this.abrir(nova.id);
    });
  }

  async excluirEtapa(e: StudioEtapa): Promise<void> {
    if (!confirm(`Excluir a etapa "${e.nome}" deste vídeo?`)) return;
    await this.tentar('Não foi possível excluir a etapa.', async () => {
      await this.salvarPendencias();
      await firstValueFrom(this.studio.excluirEtapa(e.id));
      const etapas = this.producao()!.etapas;
      const vizinha = etapas[etapas.findIndex((x) => x.id === e.id) - 1] ?? etapas.find((x) => x.id !== e.id);
      this.producao.update((p) => p && { ...p, etapas: p.etapas.filter((x) => x.id !== e.id) });
      if (vizinha) this.abrir(vizinha.id);
    });
  }

  rotuloConteudo(e: StudioEtapa): string {
    return CONTEUDO[e.tipo]?.[0] ?? 'Anotações';
  }

  dicaConteudo(e: StudioEtapa): string {
    return CONTEUDO[e.tipo]?.[1] ?? 'Links, pastas e o que for útil depois';
  }

  // ── Transcrição, título e descrição ─────────────────────────────────────

  receberTranscricao(t: StudioTranscricao): void {
    this.producao.update((p) => p && { ...p, transcricao: t });
    // O servidor muda a situação da etapa; aqui só acompanha
    const etapa = this.producao()?.etapas.find((e) => e.tipo === StudioEtapaTipo.Transcricao);
    if (!etapa) return;
    if (t.status === StudioTranscricaoStatus.Pronta && !transcrevendo(t)) this.trocarEtapa(etapa.id, (e) => ({ ...e, status: StudioEtapaStatus.Concluida }));
    else if (etapa.status === StudioEtapaStatus.Pendente) this.trocarEtapa(etapa.id, (e) => ({ ...e, status: StudioEtapaStatus.EmAndamento }));
  }

  editarMetadados(metadados: StudioMetadados): void {
    this.producao.update((p) => p && {
      ...p,
      metadados,
      etapas: p.etapas.map((e) =>
        e.tipo === StudioEtapaTipo.Metadados && e.status === StudioEtapaStatus.Pendente ? { ...e, status: StudioEtapaStatus.EmAndamento } : e,
      ),
    });
    this.metadadosSujos = true;
    this.agendar();
  }

  editarPrompt(promptMetadados: string): void {
    this.producao.update((p) => p && { ...p, promptMetadados });
    this.promptSujo = true;
    this.agendar();
  }

  async gerarMetadados(e: StudioEtapa): Promise<void> {
    this.gerando.set(true);
    await this.tentar('A IA não respondeu. Tente de novo.', async () => {
      await this.salvarPendencias();
      this.proposta.set(await firstValueFrom(this.studio.gerarMetadados(this.id, { instrucoes: e.conteudo, prompt: null })));
      // Depois de a proposta aparecer na tela
      setTimeout(() => document.getElementById('textos-youtube')?.scrollIntoView({ behavior: 'smooth' }));
    });
    this.gerando.set(false);
  }

  // ── Dados do vídeo ──────────────────────────────────────────────────────

  async salvarDados(d: StudioProducaoDados): Promise<void> {
    const { titulo, local, prioridade, dataGravacao, dataPublicacao } = d;
    if (await this.atualizar({ titulo, local, prioridade, dataGravacao, dataPublicacao })) this.editando.set(false);
  }

  salvarUrl(p: StudioProducao, urlYoutube: string | null): void {
    void this.atualizar({ urlYoutube });
  }

  arquivar(p: StudioProducao): void {
    void this.atualizar({ arquivada: !p.arquivada });
  }

  excluir(p: StudioProducao): void {
    if (!confirm(`Excluir o vídeo "${p.titulo}" com todas as etapas? Seus arquivos no PC não são tocados.`)) return;
    this.studio.excluir(p.id).subscribe({
      next: () => {
        this.etapasSujas.clear();
        this.metadadosSujos = false;
        this.promptSujo = false;
        this.router.navigate(['/studio']);
      },
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir o vídeo.')),
    });
  }

  private async atualizar(mudanca: Partial<StudioProducaoAtualizar>): Promise<boolean> {
    const p = this.producao()!;
    const { titulo, local, prioridade, dataGravacao, dataPublicacao, urlYoutube, arquivada } = { ...p, ...mudanca };
    return this.tentar('Não foi possível salvar.', async () => {
      const r = await firstValueFrom(this.studio.atualizar(p.id, { titulo, local, prioridade, dataGravacao, dataPublicacao, urlYoutube, arquivada }));
      this.producao.update((x) => x && { ...x, titulo: r.titulo, local: r.local, prioridade: r.prioridade, dataGravacao: r.dataGravacao, dataPublicacao: r.dataPublicacao, urlYoutube: r.urlYoutube, arquivada: r.arquivada });
      this.salvo.set(true);
    });
  }

  // ── Salvamento automático ───────────────────────────────────────────────

  private temPendencia(): boolean {
    return this.etapasSujas.size > 0 || this.metadadosSujos || this.promptSujo || this.envio !== null;
  }

  private agendar(): void {
    this.salvo.set(false);
    if (this.timer) clearTimeout(this.timer);
    this.timer = setTimeout(() => void this.salvarPendencias().catch(() => undefined), ESPERA_SALVAR);
  }

  /** Grava o que mudou, um envio por vez para a versão mais nova sempre chegar por último. */
  readonly salvarPendencias = async (): Promise<void> => {
    if (this.timer) clearTimeout(this.timer);
    this.timer = null;
    while (this.envio) await this.envio.catch(() => undefined);
    if (!this.etapasSujas.size && !this.metadadosSujos && !this.promptSujo) return;
    this.envio = this.enviar();
    try {
      await this.envio;
    } finally {
      this.envio = null;
      this.salvando.set(false);
    }
  };

  private async enviar(): Promise<void> {
    this.salvando.set(true);
    const p = this.producao()!;
    const ids = [...this.etapasSujas];
    const metadados = this.metadadosSujos;
    const prompt = this.promptSujo;
    this.etapasSujas.clear();
    this.metadadosSujos = false;
    this.promptSujo = false;
    try {
      for (const id of ids) {
        const e = p.etapas.find((x) => x.id === id);
        if (!e) continue;
        await firstValueFrom(this.studio.salvarEtapa(id, { status: e.status, instrucoes: e.instrucoes, conteudo: e.conteudo, checklist: e.checklist }));
      }
      if (metadados) await firstValueFrom(this.studio.salvarMetadados(p.id, p.metadados));
      if (prompt) await firstValueFrom(this.studio.salvarPromptMetadados(p.promptMetadados));
      this.erro.set(null);
      this.salvo.set(true);
    } catch (err) {
      // Volta para a fila: a próxima edição (ou ação) tenta de novo
      ids.forEach((id) => this.etapasSujas.add(id));
      this.metadadosSujos ||= metadados;
      this.promptSujo ||= prompt;
      this.erro.set(mensagemDeErro(err, 'Não foi possível salvar. Confira a conexão: o texto continua na tela.'));
      throw err;
    }
  }

  private trocarEtapa(id: string, muda: (e: StudioEtapa) => StudioEtapa): void {
    this.producao.update((p) => p && { ...p, etapas: p.etapas.map((e) => (e.id === id ? muda(e) : e)) });
  }

  private async tentar(padrao: string, acao: () => Promise<void>): Promise<boolean> {
    this.erro.set(null);
    try {
      await acao();
      return true;
    } catch (err) {
      this.erro.set(mensagemDeErro(err, padrao));
      return false;
    }
  }
}
