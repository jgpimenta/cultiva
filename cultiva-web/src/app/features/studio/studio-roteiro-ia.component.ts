import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { StudioService } from '../../core/services/studio.service';
import { BlocoRoteiroIa, StudioRoteiro, StudioRoteiroProposta, StudioRoteiroRevisao } from '../../core/models/studio.model';
import { mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI } from '../../shared/ui/cv-ui';

export type CampoRoteiroIa = 'roteiroHook' | 'roteiroDesenvolvimento' | 'roteiroCta' | 'roteiroFinalizacao' | 'roteiroNotas';

export interface UsoTextoIa {
  campo: CampoRoteiroIa;
  texto: string;
  /** substituir o bloco ou acrescentar no fim */
  acrescentar: boolean;
}

/** Painel "Gerar com IA" / "Revisar" do roteiro. Nada é salvo: o usuário escolhe o que usar. */
@Component({
  selector: 'app-studio-roteiro-ia',
  standalone: true,
  imports: [FormsModule, MatButtonModule, MatIconModule, MatCheckboxModule, MatFormFieldModule, MatInputModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-roteiro-ia.component.html',
  styleUrl: './studio-roteiro-ia.component.scss',
})
export class StudioRoteiroIaComponent {
  private readonly studio = inject(StudioService);

  readonly videoId = input.required<string>();
  /** Texto atual dos blocos (pode não estar salvo). */
  readonly roteiro = input.required<StudioRoteiro>();
  readonly instrucoesIniciais = input<string | null>(null);

  readonly usar = output<UsoTextoIa>();
  readonly instrucoesUsadas = output<string | null>();

  readonly aberto = signal(false);
  readonly gerando = signal(false);
  readonly revisando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly proposta = signal<StudioRoteiroProposta | null>(null);
  readonly revisao = signal<StudioRoteiroRevisao | null>(null);
  readonly usados = signal<Set<string>>(new Set());
  readonly cenasMarcadas = signal<Set<number>>(new Set());

  instrucoes = '';
  readonly opcoesBlocos: { valor: BlocoRoteiroIa; texto: string }[] = [
    { valor: 'hook', texto: 'Hook' },
    { valor: 'desenvolvimento', texto: 'Desenvolvimento' },
    { valor: 'cta', texto: 'CTA' },
    { valor: 'finalizacao', texto: 'Finalização' },
    { valor: 'cenas', texto: 'Lista de cenas' },
  ];
  blocos: Record<BlocoRoteiroIa, boolean> = { hook: true, desenvolvimento: true, cta: true, finalizacao: true, cenas: true };

  abrir(): void {
    if (!this.aberto() && !this.instrucoes) this.instrucoes = this.instrucoesIniciais() ?? '';
    this.aberto.update((x) => !x);
  }

  gerar(): void {
    const blocos = (Object.keys(this.blocos) as BlocoRoteiroIa[]).filter((b) => this.blocos[b]);
    if (blocos.length === 0) {
      this.erro.set('Escolha ao menos um bloco.');
      return;
    }
    this.gerando.set(true);
    this.erro.set(null);
    this.revisao.set(null);
    this.studio.gerarRoteiro(this.videoId(), { ...this.roteiro(), instrucoes: this.instrucoes.trim() || null, blocos }).subscribe({
      next: (p) => {
        this.proposta.set(p);
        this.usados.set(new Set());
        this.cenasMarcadas.set(new Set(p.cenas.map((_, k) => k)));
        this.gerando.set(false);
        this.instrucoesUsadas.emit(this.instrucoes.trim() || null);
      },
      error: (err) => {
        this.gerando.set(false);
        this.erro.set(mensagemDeErro(err, 'A IA não conseguiu gerar o roteiro.'));
      },
    });
  }

  revisar(): void {
    const r = this.roteiro();
    if (![r.roteiroHook, r.roteiroDesenvolvimento, r.roteiroCta, r.roteiroFinalizacao].some((x) => x?.trim())) {
      this.erro.set('Escreva o roteiro antes de pedir a revisão.');
      return;
    }
    this.revisando.set(true);
    this.erro.set(null);
    this.proposta.set(null);
    this.studio.revisarRoteiro(this.videoId(), { ...r, instrucoes: this.instrucoes.trim() || null, blocos: [] }).subscribe({
      next: (rv) => {
        this.revisao.set(rv);
        this.usados.set(new Set());
        this.revisando.set(false);
      },
      error: (err) => {
        this.revisando.set(false);
        this.erro.set(mensagemDeErro(err, 'A IA não conseguiu revisar o roteiro.'));
      },
    });
  }

  aplicar(chave: string, campo: CampoRoteiroIa, texto: string, acrescentar = false): void {
    this.usar.emit({ campo, texto, acrescentar });
    this.usados.update((s) => new Set(s).add(chave));
  }

  alternarCena(k: number): void {
    this.cenasMarcadas.update((s) => {
      const n = new Set(s);
      if (n.has(k)) n.delete(k);
      else n.add(k);
      return n;
    });
  }

  enviarCenasParaNotas(): void {
    const p = this.proposta();
    if (!p) return;
    const linhas = p.cenas.filter((_, k) => this.cenasMarcadas().has(k)).map((c) => `[ ] ${c.bloco}: ${c.cena}`);
    if (linhas.length === 0) return;
    this.aplicar('cenas', 'roteiroNotas', `Cenas para gravar:\n${linhas.join('\n')}`, true);
  }

  fechar(): void {
    this.proposta.set(null);
    this.revisao.set(null);
    this.aberto.set(false);
  }
}
