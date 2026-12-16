import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatMenuModule } from '@angular/material/menu';
import { MatPaginatorIntl, MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { ViagemService } from '../../core/services/viagem.service';
import {
  Catalogo,
  Cotacao,
  ItemImportado,
  Moeda,
  ResumoCategoria,
  ResumoViagem,
  Viagem,
  ViagemCidade,
  ViagemCidadeAtividade,
  ViagemCidadeAtividadeRequest,
  ViagemCidadeRequest,
  ViagemDeslocamento,
  ViagemDeslocamentoRequest,
  RoteiroPosicao,
  ViagemItem,
  ViagemItemRequest,
  deDataHoraLocal,
  deDataIso,
  mensagemDeErro,
  paraDataHoraLocal,
  paraDataIso,
} from '../../core/models/viagem.model';
import { CV_UI, CvOpcao } from '../../shared/ui/cv-ui';
import { MapsLinkPipe } from '../../shared/pipes/maps-link.pipe';
import { formatarMoeda, paginadorEmPortugues, lerDuracao, formatarDuracao, diasDaViagem } from './viagem-utils';

type FiltroItens = 'todos' | 'pendentes' | 'comprados' | 'desconsiderados';
type TipoDetalhe = 'nenhum' | 'transporte' | 'hospedagem';

/** Linha do roteiro: cidades e deslocamentos na mesma sequência. */
type ParadaRoteiro =
  | { tipo: 'cidade'; id: string; ordem: number; cidade: ViagemCidade }
  | { tipo: 'deslocamento'; id: string; ordem: number; deslocamento: ViagemDeslocamento };

/** 'yyyy-MM-ddTHH:mm' (horário local) em minutos absolutos, sem aplicar fuso nem horário de verão. */
function minutosDe(valor: string | null | undefined): number | null {
  if (!valor) return null;
  const ms = Date.parse(valor.substring(0, 16) + ':00Z');
  return Number.isNaN(ms) ? null : ms / 60_000;
}

@Component({
  selector: 'app-viagem-detalhe',
  standalone: true,
  imports: [
    DatePipe,
    DecimalPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatIconModule,
    MatTabsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatCheckboxModule,
    MatTooltipModule,
    MatPaginatorModule,
    MatMenuModule,
    MapsLinkPipe,
    ...CV_UI,
  ],
  providers: [{ provide: MatPaginatorIntl, useFactory: paginadorEmPortugues }],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './viagem-detalhe.component.html',
  styleUrls: ['./viagem-detalhe.component.scss', './viagem-detalhe-ia.scss', './viagem-detalhe-roteiro.scss', './viagem-detalhe-celular.scss'],
})
export class ViagemDetalheComponent implements OnInit {
  private readonly viagemService = inject(ViagemService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  viagemId = '';

  // Dados
  readonly viagem = signal<Viagem | null>(null);
  readonly cidades = signal<ViagemCidade[]>([]);
  readonly deslocamentos = signal<ViagemDeslocamento[]>([]);

  /** Cidades e deslocamentos juntos, pela ordem escolhida. */
  readonly roteiro = computed<ParadaRoteiro[]>(() => {
    const lista: ParadaRoteiro[] = [
      ...this.cidades().map((c) => ({ tipo: 'cidade' as const, id: c.id, ordem: c.ordem, cidade: c })),
      ...this.deslocamentos().map((d) => ({ tipo: 'deslocamento' as const, id: d.id, ordem: d.ordem, deslocamento: d })),
    ];
    const quando = (p: ParadaRoteiro) =>
      p.tipo === 'cidade' ? p.cidade.dataInicio : (p.deslocamento.dataHoraSaida ?? '');
    return lista.sort((a, b) => a.ordem - b.ordem || quando(a).localeCompare(quando(b)));
  });
  readonly itens = signal<ViagemItem[]>([]);
  readonly resumo = signal<ResumoViagem | null>(null);
  readonly moedas = signal<Moeda[]>([]);
  readonly categorias = signal<Catalogo[]>([]);

  /** Cor da etiqueta de categoria (0 a 9): cada categoria tem a sua, pela ordem do ID. */
  corCategoria(categoriaId: number): number {
    return ((categoriaId % 10) + 10) % 10;
  }

  /** Categoria escolhida no formulário de item. */
  private readonly categoriaItemId = signal<number | null>(null);

  /** Transporte urbano (metrô, ônibus da cidade, cartão de viagens): sem origem, destino, horários e duração. */
  readonly transporteUrbano = computed(() => {
    const nome = this.categorias().find((c) => c.id === this.categoriaItemId())?.nome ?? '';
    return /urbano/i.test(nome);
  });
  readonly tiposTransporte = signal<Catalogo[]>([]);
  readonly cotacoes = signal<Cotacao[]>([]);
  readonly historico = signal<Cotacao[]>([]);

  // Estado da tela
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly aviso = signal<string | null>(null);
  readonly moedasExtras = signal<string[]>([]);
  readonly filtroItens = signal<FiltroItens>('todos');
  readonly pagina = signal(0);
  readonly tamanhoPagina = signal(10);
  readonly processandoItem = signal<string | null>(null);
  /** Categoria cujo valor planejado está sendo salvo. */
  readonly salvandoPlanejado = signal<number | null>(null);

  /** undefined = formulário fechado; null = nova cidade/item; objeto = edição. */
  readonly cidadeEditando = signal<ViagemCidade | null | undefined>(undefined);
  readonly itemEditando = signal<ViagemItem | null | undefined>(undefined);
  readonly erroCidade = signal<string | null>(null);
  readonly deslocamentoEditando = signal<ViagemDeslocamento | null | undefined>(undefined);
  readonly erroDeslocamento = signal<string | null>(null);
  /** Formulário de "o que fazer" aberto: cidade e atividade (null = nova). */
  readonly atividadeEditando = signal<{ cidadeId: string; atividade: ViagemCidadeAtividade | null } | null>(null);
  readonly erroAtividade = signal<string | null>(null);
  /** Evita cliques seguidos enquanto a nova ordem é gravada. */
  readonly reordenando = signal(false);
  readonly erroItem = signal<string | null>(null);
  readonly erroCotacao = signal<string | null>(null);
  readonly moedaHistorico = signal<number | null>(null);

  // Importação com IA ------------------------------------------------------------
  readonly importacaoAberta = signal(false);
  readonly importando = signal(false);
  readonly erroImportacao = signal<string | null>(null);
  readonly arquivoImportacao = signal<File | null>(null);
  readonly linkImportacao = signal('');
  /** Fila de rascunhos devolvidos pela IA; o atual fica no formulário de item. */
  readonly importados = signal<ItemImportado[]>([]);
  readonly importadoIndice = signal(0);
  readonly fonteImportacao = signal('');
  readonly avisosImportacao = signal<string[]>([]);
  readonly importadoAtual = computed(() => this.importados()[this.importadoIndice()] ?? null);
  readonly erroCidadeSugerida = signal<string | null>(null);
  readonly salvandoCidadeSugerida = signal(false);

  // Como chegar (IA, só item comprado) ------------------------------------------
  readonly comoChegarAberto = signal<string | null>(null);
  readonly gerandoComoChegar = signal<string | null>(null);

  readonly opcoesFiltro: CvOpcao[] = [
    { valor: 'todos', texto: 'Todos' },
    { valor: 'pendentes', texto: 'A comprar' },
    { valor: 'comprados', texto: 'Comprados' },
    { valor: 'desconsiderados', texto: 'Fora do total' },
  ];

  readonly moedasEstrangeiras = computed(() => this.moedas().filter((m) => m.codigo !== 'BRL'));
  readonly moedaBrlId = computed(() => this.moedas().find((m) => m.codigo === 'BRL')?.id ?? null);

  readonly itensFiltrados = computed(() => {
    const f = this.filtroItens();
    return this.itens().filter((i) => {
      switch (f) {
        case 'comprados': return i.comprado;
        case 'pendentes': return !i.comprado && !i.desconsiderado;
        case 'desconsiderados': return i.desconsiderado;
        default: return true;
      }
    });
  });

  readonly itensPagina = computed(() => {
    const inicio = this.pagina() * this.tamanhoPagina();
    return this.itensFiltrados().slice(inicio, inicio + this.tamanhoPagina());
  });

  readonly qtdComprados = computed(() => this.itens().filter((i) => i.comprado).length);

  /** "1 USD = R$ 5,50 · 1 EUR = R$ 6,00", ou null se a viagem usa as cotações atuais. */
  readonly textoCotacoesFixas = computed(() => {
    const fixas = this.viagem()?.cotacoesFixas ?? [];
    if (fixas.length === 0) return null;
    return fixas
      .map((f) => `1 ${f.codigo} = R$ ${f.taxa.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 6 })}`)
      .join(' · ');
  });

  temTaxaFixa(codigo: string): boolean {
    return (this.viagem()?.cotacoesFixas ?? []).some((f) => f.codigo === codigo);
  }

  // Orçamento (valor planejado por categoria) -------------------------------------

  /** Planejado − total; null quando a categoria não tem planejado. */
  diferenca(planejado: number | null | undefined, total: number): number | null {
    return planejado ? Math.round((planejado - total) * 100) / 100 : null;
  }

  /** Quanto do planejado já foi usado (total ÷ planejado), em %. */
  percentualUsado(planejado: number | null | undefined, total: number): number | null {
    return planejado ? Math.round((total / planejado) * 100) : null;
  }

  textoPlanejado(valor: number | null | undefined): string {
    return valor ? valor.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) : '';
  }

  salvarPlanejado(categoria: ResumoCategoria, campo: HTMLInputElement): void {
    let texto = campo.value.trim().replace(/[R$\s]/g, '');
    if (texto.includes(',')) texto = texto.replace(/\./g, '').replace(',', '.');
    const valor = texto ? Number(texto) : null;

    if (valor !== null && (!Number.isFinite(valor) || valor < 0)) {
      this.erro.set(`Valor planejado inválido para ${categoria.nome}. Use um número, ex.: 1.500,00.`);
      campo.value = this.textoPlanejado(categoria.planejado);
      return;
    }

    const novo = valor ? Math.round(valor * 100) / 100 : null;
    if (novo === (categoria.planejado ?? null)) {
      campo.value = this.textoPlanejado(novo);
      return;
    }

    this.salvandoPlanejado.set(categoria.id);
    this.viagemService.definirPlanejado(this.viagemId, categoria.id, novo).subscribe({
      next: () => {
        this.erro.set(null);
        this.resumo.update((r) => {
          if (!r) return r;
          const categorias = r.categorias.map((c) => (c.id === categoria.id ? { ...c, planejado: novo } : c));
          const soma = categorias.reduce((total, c) => total + (c.planejado ?? 0), 0);
          return { ...r, categorias, planejadoTotal: soma > 0 ? soma : null };
        });
        campo.value = this.textoPlanejado(novo);
        this.salvandoPlanejado.set(null);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível salvar o valor planejado.'));
        campo.value = this.textoPlanejado(categoria.planejado);
        this.salvandoPlanejado.set(null);
      },
    });
  }

  /** Total em BRL (comprado + a comprar) de uma categoria, pelo nome (sem diferenciar maiúsculas). */
  valorCategoria(nome: string): number {
    const alvo = nome.trim().toLowerCase();
    return this.resumo()?.categorias.find((c) => c.nome.trim().toLowerCase() === alvo)?.valores.total.brl ?? 0;
  }

  /** Total da categoria "Compras" (lembranças, roupas etc.). */
  readonly valorCompras = computed(() => this.valorCategoria('compras'));

  /** Gasto total sem a categoria "Compras". */
  readonly gastoSemCompras = computed(() => (this.resumo()?.totais.total.brl ?? 0) - this.valorCompras());

  readonly percentualComprado = computed(() => {
    const t = this.resumo()?.totais;
    return t && t.total.brl > 0 ? Math.round((t.realizado.brl / t.total.brl) * 100) : 0;
  });

  /** Dias da viagem, contando o primeiro e o último (null sem datas). */
  readonly diasViagem = computed(() => diasDaViagem(this.viagem()?.dataInicio, this.viagem()?.dataFim));

  // Formulários -----------------------------------------------------------------

  readonly formCidade = this.fb.group({
    pais: ['', [Validators.required, Validators.maxLength(100)]],
    cidade: ['', [Validators.required, Validators.maxLength(150)]],
    dataInicio: [null as Date | null, Validators.required],
    dataFim: [null as Date | null, Validators.required],
    ordem: [1 as number | null],
    observacoes: ['', Validators.maxLength(1000)],
    endereco: ['', Validators.maxLength(400)],
  });

  readonly formDeslocamento = this.fb.group({
    tipoTransporteId: [null as number | null, Validators.required],
    localSaida: ['', [Validators.required, Validators.maxLength(300)]],
    localChegada: ['', [Validators.required, Validators.maxLength(300)]],
    /** 'yyyy-MM-ddTHH:mm' (input datetime-local), horário local. */
    dataHoraSaida: [''],
    dataHoraChegada: [''],
    observacoes: ['', Validators.maxLength(1000)],
  });

  readonly formAtividade = this.fb.group({
    nome: ['', [Validators.required, Validators.maxLength(200)]],
    /** 'yyyy-MM-dd' ou '' (sem dia definido). */
    data: [''],
    /** 'HH:mm' ou ''. */
    horario: [''],
    endereco: ['', Validators.maxLength(400)],
  });

  /** Cidade que a IA encontrou e ainda não está no roteiro: o usuário confirma os dias. */
  readonly formCidadeSugerida = this.fb.group({
    pais: ['', [Validators.required, Validators.maxLength(100)]],
    cidade: ['', [Validators.required, Validators.maxLength(150)]],
    dataInicio: [null as Date | null, Validators.required],
    dataFim: [null as Date | null, Validators.required],
    ordem: [1 as number | null],
    endereco: ['', Validators.maxLength(400)],
  });

  readonly formItem = this.fb.group({
    viagemCategoriaId: [null as number | null, Validators.required],
    descricao: ['', [Validators.required, Validators.maxLength(300)]],
    valorOriginal: [null as number | null, [Validators.required, Validators.min(0)]],
    moedaId: [null as number | null, Validators.required],
    // '' = viagem toda (o mat-select não mostra opção com valor null)
    viagemCidadeId: ['' as string | null],
    link: ['', Validators.maxLength(2048)],
    observacoes: ['', Validators.maxLength(1000)],
    desconsiderado: [false],
    tipoDetalhe: ['nenhum' as TipoDetalhe],
    transporte: this.fb.group({
      tipoTransporteId: [null as number | null],
      origem: [''],
      destino: [''],
      dataHoraSaida: [''],
      dataHoraChegada: [''],
      /** Texto em horas ("1h37"); vira minutos ao salvar. */
      tempoViagem: [''],
    }),
    hospedagem: this.fb.group({
      nomeLocal: [''],
      endereco: [''],
      linkReserva: [''],
      checkIn: [''],
      checkOut: [''],
    }),
  });

  readonly formCotacao = this.fb.group({
    moedaId: [null as number | null, Validators.required],
    taxa: [null as number | null, [Validators.required, Validators.min(0.000001)]],
  });

  ngOnInit(): void {
    this.viagemId = this.route.snapshot.paramMap.get('id') ?? '';

    // Ao trocar a categoria, sugere o tipo de detalhe (transporte/hospedagem)
    this.formItem.controls.viagemCategoriaId.valueChanges.subscribe((id) => {
      this.categoriaItemId.set(id ?? null);
      const nome = (this.categorias().find((c) => c.id === id)?.nome ?? '').toLowerCase();
      const tipo: TipoDetalhe = /hosped|hotel|acomoda/.test(nome)
        ? 'hospedagem'
        : /transp|passag|voo|aére|trem|ônibus/.test(nome)
          ? 'transporte'
          : 'nenhum';
      this.formItem.controls.tipoDetalhe.setValue(tipo);
    });

    this.carregarTudo();
  }

  carregarTudo(): void {
    this.carregando.set(true);
    this.erro.set(null);

    forkJoin({
      viagem: this.viagemService.obterPorId(this.viagemId),
      moedas: this.viagemService.listarMoedas(),
      categorias: this.viagemService.listarCategorias(),
      tipos: this.viagemService.listarTiposTransporte(),
      cidades: this.viagemService.listarCidades(this.viagemId),
      deslocamentos: this.viagemService.listarDeslocamentos(this.viagemId),
      cotacoes: this.viagemService.cotacoesAtuais(),
    }).subscribe({
      next: (r) => {
        this.viagem.set(r.viagem);
        this.moedas.set(r.moedas);
        this.categorias.set(r.categorias);
        this.tiposTransporte.set(r.tipos);
        this.cidades.set(this.ordenarCidades(r.cidades));
        this.deslocamentos.set(r.deslocamentos);
        this.cotacoes.set(r.cotacoes);
        this.carregarValores();
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar a viagem.'));
        this.carregando.set(false);
      },
    });
  }

  /** Itens e resumo dependem das moedas extras escolhidas e das cotações. */
  carregarValores(): void {
    const moedas = this.moedasExtras();
    forkJoin({
      itens: this.viagemService.listarItens(this.viagemId, moedas),
      resumo: this.viagemService.resumo(this.viagemId, moedas),
    }).subscribe({
      next: (r) => {
        this.itens.set(r.itens);
        this.resumo.set(r.resumo);
        this.ajustarPagina();
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar os itens da viagem.'));
        this.carregando.set(false);
      },
    });
  }

  aoMudarMoedasExtras(codigos: string[]): void {
    this.moedasExtras.set(codigos);
    this.carregarValores();
  }

  voltar(): void {
    this.router.navigate(['/viagens']);
  }

  editarViagem(): void {
    this.router.navigate(['/viagens/editar', this.viagemId]);
  }

  excluirViagem(): void {
    const v = this.viagem();
    if (!v || !confirm(`Excluir a viagem "${v.nome}" com todas as cidades e itens?`)) return;
    this.viagemService.excluir(v.id).subscribe({
      next: () => this.voltar(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir a viagem.')),
    });
  }

  // Cidades ---------------------------------------------------------------------

  novaCidade(): void {
    const ultima = this.cidades().at(-1);
    this.formCidade.reset({
      pais: ultima?.pais ?? '',
      cidade: '',
      dataInicio: deDataIso(ultima?.dataFim ?? this.viagem()?.dataInicio),
      dataFim: null,
      ordem: this.proximaOrdemRoteiro(),
      observacoes: '',
      endereco: '',
    });
    this.erroCidade.set(null);
    this.deslocamentoEditando.set(undefined);
    this.cidadeEditando.set(null);
  }

  editarCidade(c: ViagemCidade): void {
    this.formCidade.reset({
      pais: c.pais,
      cidade: c.cidade,
      dataInicio: deDataIso(c.dataInicio),
      dataFim: deDataIso(c.dataFim),
      ordem: c.ordem,
      observacoes: c.observacoes ?? '',
      endereco: c.endereco ?? '',
    });
    this.erroCidade.set(null);
    this.deslocamentoEditando.set(undefined);
    this.cidadeEditando.set(c);
  }

  fecharCidade(): void {
    this.cidadeEditando.set(undefined);
  }

  salvarCidade(): void {
    if (this.formCidade.invalid) {
      this.formCidade.markAllAsTouched();
      const c = this.formCidade.controls;
      this.erroCidade.set(
        c.dataInicio.hasError('matDatepickerParse') || c.dataFim.hasError('matDatepickerParse')
          ? 'Data inválida. Use o formato dd/mm/aaaa.'
          : 'Preencha país, cidade e as datas de chegada e saída.',
      );
      return;
    }
    const v = this.formCidade.getRawValue();
    if (v.dataInicio && v.dataFim && v.dataFim < v.dataInicio) {
      this.erroCidade.set('A data de saída não pode ser anterior à de chegada.');
      return;
    }

    const dto: ViagemCidadeRequest = {
      pais: (v.pais ?? '').trim(),
      cidade: (v.cidade ?? '').trim(),
      dataInicio: paraDataIso(v.dataInicio)!,
      dataFim: paraDataIso(v.dataFim)!,
      ordem: v.ordem ?? 0,
      observacoes: v.observacoes?.trim() || null,
      endereco: v.endereco?.trim() || null,
    };

    const editando = this.cidadeEditando();
    const acao = editando
      ? this.viagemService.atualizarCidade(editando.id, dto)
      : this.viagemService.criarCidade(this.viagemId, dto);

    acao.subscribe({
      next: () => {
        this.cidadeEditando.set(undefined);
        this.recarregarCidades();
      },
      error: (err) => this.erroCidade.set(mensagemDeErro(err, 'Não foi possível salvar a cidade.')),
    });
  }

  excluirCidade(c: ViagemCidade): void {
    if (!confirm(`Excluir ${c.cidade} do roteiro?`)) return;
    this.viagemService.excluirCidade(c.id).subscribe({
      next: () => {
        this.recarregarCidades();
        this.carregarValores();
      },
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir a cidade.')),
    });
  }

  noites(c: ViagemCidade): number {
    const ini = deDataIso(c.dataInicio)!;
    const fim = deDataIso(c.dataFim)!;
    return Math.max(0, Math.round((fim.getTime() - ini.getTime()) / 86_400_000));
  }

  private recarregarCidades(): void {
    this.viagemService.listarCidades(this.viagemId).subscribe({
      next: (lista) => this.cidades.set(this.ordenarCidades(lista)),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as cidades.')),
    });
  }

  private ordenarCidades(lista: ViagemCidade[]): ViagemCidade[] {
    return [...lista].sort((a, b) => a.ordem - b.ordem || a.dataInicio.localeCompare(b.dataInicio));
  }

  private proximaOrdemRoteiro(): number {
    return Math.max(0, ...this.roteiro().map((p) => p.ordem)) + 1;
  }

  // Ordem do roteiro ---------------------------------------------------------------

  /** Sobe (-1) ou desce (+1) uma linha do roteiro e grava a nova ordem de tudo. */
  moverNoRoteiro(indice: number, direcao: -1 | 1): void {
    const lista = [...this.roteiro()];
    const destino = indice + direcao;
    if (destino < 0 || destino >= lista.length || this.reordenando()) return;
    [lista[indice], lista[destino]] = [lista[destino], lista[indice]];

    // Atualiza a tela na hora; se a API recusar, recarrega do servidor
    const ordemDe = new Map(lista.map((p, i) => [p.tipo + p.id, i + 1]));
    this.cidades.update((cs) => cs.map((c) => ({ ...c, ordem: ordemDe.get('cidade' + c.id) ?? c.ordem })));
    this.deslocamentos.update((ds) =>
      ds.map((d) => ({ ...d, ordem: ordemDe.get('deslocamento' + d.id) ?? d.ordem })),
    );

    const posicoes: RoteiroPosicao[] = lista.map((p) => ({ tipo: p.tipo, id: p.id }));
    this.reordenando.set(true);
    this.viagemService.ordenarRoteiro(this.viagemId, posicoes).subscribe({
      next: () => {
        this.reordenando.set(false);
        this.cidades.update((cs) => this.ordenarCidades(cs));
      },
      error: (err) => {
        this.reordenando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível mudar a ordem do roteiro.'));
        this.recarregarRoteiro();
      },
    });
  }

  private recarregarRoteiro(): void {
    this.recarregarCidades();
    this.viagemService.listarDeslocamentos(this.viagemId).subscribe({
      next: (lista) => this.deslocamentos.set(lista),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível carregar os deslocamentos.')),
    });
  }

  // Deslocamentos -------------------------------------------------------------------

  novoDeslocamento(): void {
    // Sugere a saída a partir da última cidade do roteiro
    const ultimaCidade = [...this.roteiro()].reverse().find((p) => p.tipo === 'cidade');
    const c = ultimaCidade?.tipo === 'cidade' ? ultimaCidade.cidade : null;
    this.formDeslocamento.reset({
      tipoTransporteId: this.tiposTransporte()[0]?.id ?? null,
      localSaida: c ? (c.endereco ?? `${c.cidade}, ${c.pais}`) : '',
      localChegada: '',
      dataHoraSaida: c ? `${c.dataFim.substring(0, 10)}T09:00` : '',
      dataHoraChegada: '',
      observacoes: '',
    });
    this.erroDeslocamento.set(null);
    this.cidadeEditando.set(undefined);
    this.deslocamentoEditando.set(null);
  }

  editarDeslocamento(d: ViagemDeslocamento): void {
    this.formDeslocamento.reset({
      tipoTransporteId: d.tipoTransporteId,
      localSaida: d.localSaida,
      localChegada: d.localChegada,
      dataHoraSaida: d.dataHoraSaida?.substring(0, 16) ?? '',
      dataHoraChegada: d.dataHoraChegada?.substring(0, 16) ?? '',
      observacoes: d.observacoes ?? '',
    });
    this.erroDeslocamento.set(null);
    this.cidadeEditando.set(undefined);
    this.deslocamentoEditando.set(d);
  }

  fecharDeslocamento(): void {
    this.deslocamentoEditando.set(undefined);
  }

  /** Duração calculada pelos horários do formulário (atualiza enquanto digita). */
  duracaoNoFormulario(): string {
    const v = this.formDeslocamento.getRawValue();
    return this.textoDuracao(this.minutosEntre(v.dataHoraSaida, v.dataHoraChegada));
  }

  textoDuracao(minutos: number | null | undefined): string {
    if (minutos === null || minutos === undefined) return '';
    if (minutos < 0) return 'chegada antes da saída (fuso diferente?)';
    return minutos === 0 ? '0min' : formatarDuracao(minutos);
  }

  private minutosEntre(saida: string | null | undefined, chegada: string | null | undefined): number | null {
    const s = minutosDe(saida);
    const c = minutosDe(chegada);
    return s === null || c === null ? null : Math.round(c - s);
  }

  salvarDeslocamento(): void {
    if (this.formDeslocamento.invalid) {
      this.formDeslocamento.markAllAsTouched();
      this.erroDeslocamento.set('Informe o tipo, o local de saída e o de chegada.');
      return;
    }
    const v = this.formDeslocamento.getRawValue();
    const dto: ViagemDeslocamentoRequest = {
      tipoTransporteId: v.tipoTransporteId!,
      localSaida: (v.localSaida ?? '').trim(),
      localChegada: (v.localChegada ?? '').trim(),
      dataHoraSaida: v.dataHoraSaida ? `${v.dataHoraSaida.substring(0, 16)}:00` : null,
      dataHoraChegada: v.dataHoraChegada ? `${v.dataHoraChegada.substring(0, 16)}:00` : null,
      observacoes: v.observacoes?.trim() || null,
    };

    const editando = this.deslocamentoEditando();
    const acao = editando
      ? this.viagemService.atualizarDeslocamento(editando.id, dto)
      : this.viagemService.criarDeslocamento(this.viagemId, dto);

    acao.subscribe({
      next: (salvo) => {
        this.deslocamentoEditando.set(undefined);
        this.deslocamentos.update((ds) =>
          editando ? ds.map((d) => (d.id === salvo.id ? salvo : d)) : [...ds, salvo],
        );
      },
      error: (err) => this.erroDeslocamento.set(mensagemDeErro(err, 'Não foi possível salvar o deslocamento.')),
    });
  }

  excluirDeslocamento(d: ViagemDeslocamento): void {
    if (!confirm(`Excluir o deslocamento ${d.localSaida} → ${d.localChegada}?`)) return;
    this.viagemService.excluirDeslocamento(d.id).subscribe({
      next: () => this.deslocamentos.update((ds) => ds.filter((x) => x.id !== d.id)),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir o deslocamento.')),
    });
  }

  iconeTransporte(nome: string | null | undefined): string {
    const n = (nome ?? '').toLowerCase();
    if (/avi[aã]o|voo|aére/.test(n)) return 'flight';
    if (/trem|metr/.test(n)) return 'train';
    if (/[oô]nibus/.test(n)) return 'directions_bus';
    if (/carro/.test(n)) return 'directions_car';
    if (/barco|balsa|ferry/.test(n)) return 'directions_boat';
    if (/t[aá]xi|transfer|uber/.test(n)) return 'local_taxi';
    if (/p[eé]|caminh/.test(n)) return 'directions_walk';
    return 'commute';
  }

  // O que fazer na cidade -----------------------------------------------------------

  /** Dias em que estou na cidade, para escolher o dia da atividade. */
  diasDaCidade(c: ViagemCidade): { valor: string; texto: string }[] {
    const dias: { valor: string; texto: string }[] = [];
    const ini = deDataIso(c.dataInicio);
    const fim = deDataIso(c.dataFim);
    if (!ini || !fim) return dias;
    const semana = ['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'];
    for (let d = new Date(ini); d <= fim && dias.length < 120; d.setDate(d.getDate() + 1)) {
      const p = (n: number) => String(n).padStart(2, '0');
      dias.push({
        valor: `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`,
        texto: `${p(d.getDate())}/${p(d.getMonth() + 1)} (${semana[d.getDay()]})`,
      });
    }
    return dias;
  }

  novaAtividade(c: ViagemCidade): void {
    this.formAtividade.reset({ nome: '', data: '', horario: '', endereco: '' });
    this.erroAtividade.set(null);
    this.atividadeEditando.set({ cidadeId: c.id, atividade: null });
  }

  editarAtividade(c: ViagemCidade, a: ViagemCidadeAtividade): void {
    this.formAtividade.reset({
      nome: a.nome,
      data: a.data?.substring(0, 10) ?? '',
      horario: a.horario?.substring(0, 5) ?? '',
      endereco: a.endereco ?? '',
    });
    this.erroAtividade.set(null);
    this.atividadeEditando.set({ cidadeId: c.id, atividade: a });
  }

  fecharAtividade(): void {
    this.atividadeEditando.set(null);
  }

  salvarAtividade(): void {
    const aberta = this.atividadeEditando();
    if (!aberta) return;
    if (this.formAtividade.invalid) {
      this.formAtividade.markAllAsTouched();
      this.erroAtividade.set('Informe o nome.');
      return;
    }
    const v = this.formAtividade.getRawValue();
    const dto: ViagemCidadeAtividadeRequest = {
      nome: (v.nome ?? '').trim(),
      data: v.data || null,
      horario: v.horario ? `${v.horario.substring(0, 5)}:00` : null,
      endereco: v.endereco?.trim() || null,
    };
    const acao = aberta.atividade
      ? this.viagemService.atualizarAtividade(aberta.atividade.id, dto)
      : this.viagemService.criarAtividade(aberta.cidadeId, dto);

    acao.subscribe({
      next: (salva) => {
        this.atividadeEditando.set(null);
        this.atualizarAtividadesDaCidade(aberta.cidadeId, (lista) =>
          aberta.atividade ? lista.map((a) => (a.id === salva.id ? salva : a)) : [...lista, salva],
        );
      },
      error: (err) => this.erroAtividade.set(mensagemDeErro(err, 'Não foi possível salvar.')),
    });
  }

  excluirAtividade(c: ViagemCidade, a: ViagemCidadeAtividade): void {
    if (!confirm(`Excluir "${a.nome}" de ${c.cidade}?`)) return;
    this.viagemService.excluirAtividade(a.id).subscribe({
      next: () => this.atualizarAtividadesDaCidade(c.id, (lista) => lista.filter((x) => x.id !== a.id)),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir.')),
    });
  }

  moverAtividade(c: ViagemCidade, indice: number, direcao: -1 | 1): void {
    const lista = [...(c.atividades ?? [])];
    const destino = indice + direcao;
    if (destino < 0 || destino >= lista.length || this.reordenando()) return;
    [lista[indice], lista[destino]] = [lista[destino], lista[indice]];
    this.atualizarAtividadesDaCidade(c.id, () => lista.map((a, i) => ({ ...a, ordem: i + 1 })));

    this.reordenando.set(true);
    this.viagemService.ordenarAtividades(c.id, lista.map((a) => a.id)).subscribe({
      next: (ordenadas) => {
        this.reordenando.set(false);
        this.atualizarAtividadesDaCidade(c.id, () => ordenadas);
      },
      error: (err) => {
        this.reordenando.set(false);
        this.erro.set(mensagemDeErro(err, 'Não foi possível mudar a ordem.'));
        this.recarregarCidades();
      },
    });
  }

  private atualizarAtividadesDaCidade(
    cidadeId: string,
    mudar: (lista: ViagemCidadeAtividade[]) => ViagemCidadeAtividade[],
  ): void {
    this.cidades.update((cs) =>
      cs.map((c) => (c.id === cidadeId ? { ...c, atividades: mudar(c.atividades ?? []) } : c)),
    );
  }

  // Itens -----------------------------------------------------------------------

  aoMudarFiltroItens(valor: string): void {
    this.filtroItens.set(valor as FiltroItens);
    this.pagina.set(0);
  }

  aoMudarPagina(e: PageEvent): void {
    this.pagina.set(e.pageIndex);
    this.tamanhoPagina.set(e.pageSize);
  }

  novoItem(): void {
    this.formItem.reset({
      viagemCategoriaId: null,
      descricao: '',
      valorOriginal: null,
      moedaId: this.moedaBrlId(),
      viagemCidadeId: '',
      link: '',
      observacoes: '',
      desconsiderado: false,
      tipoDetalhe: 'nenhum',
    });
    this.formItem.controls.moedaId.enable();
    this.formItem.controls.valorOriginal.enable();
    this.erroItem.set(null);
    this.itemEditando.set(null);
  }

  editarItem(i: ViagemItem): void {
    this.formItem.reset({
      viagemCategoriaId: i.categoriaId,
      descricao: i.descricao,
      valorOriginal: i.valorOriginal,
      moedaId: i.moedaId,
      viagemCidadeId: i.viagemCidadeId ?? '',
      link: i.link ?? '',
      observacoes: i.observacoes ?? '',
      desconsiderado: i.desconsiderado,
    });
    // Depois da categoria (que sugere o tipo), aplica o que o item realmente tem
    this.formItem.patchValue({
      tipoDetalhe: i.transporte ? 'transporte' : i.hospedagem ? 'hospedagem' : 'nenhum',
      transporte: {
        tipoTransporteId: i.transporte?.tipoTransporteId ?? null,
        origem: i.transporte?.origem ?? '',
        destino: i.transporte?.destino ?? '',
        dataHoraSaida: paraDataHoraLocal(i.transporte?.dataHoraSaida),
        dataHoraChegada: paraDataHoraLocal(i.transporte?.dataHoraChegada),
        tempoViagem: formatarDuracao(i.transporte?.tempoViagemMinutos),
      },
      hospedagem: {
        nomeLocal: i.hospedagem?.nomeLocal ?? '',
        endereco: i.hospedagem?.endereco ?? '',
        linkReserva: i.hospedagem?.linkReserva ?? '',
        checkIn: paraDataHoraLocal(i.hospedagem?.checkIn),
        checkOut: paraDataHoraLocal(i.hospedagem?.checkOut),
      },
    });
    // Item comprado tem o valor congelado: a API não deixa mudar valor nem moeda
    if (i.comprado) {
      this.formItem.controls.moedaId.disable();
      this.formItem.controls.valorOriginal.disable();
    } else {
      this.formItem.controls.moedaId.enable();
      this.formItem.controls.valorOriginal.enable();
    }
    this.erroItem.set(null);
    this.itemEditando.set(i);
  }

  fecharItem(): void {
    this.itemEditando.set(undefined);
    this.encerrarImportacao();
  }

  salvarItem(): void {
    if (this.formItem.invalid) {
      this.formItem.markAllAsTouched();
      this.erroItem.set('Preencha categoria, descrição, valor e moeda.');
      return;
    }

    const v = this.formItem.getRawValue();
    const dto: ViagemItemRequest = {
      viagemCategoriaId: v.viagemCategoriaId!,
      descricao: (v.descricao ?? '').trim(),
      valorOriginal: Number(v.valorOriginal),
      moedaId: v.moedaId!,
      viagemCidadeId: v.viagemCidadeId || null,
      link: v.link?.trim() || null,
      observacoes: v.observacoes?.trim() || null,
      desconsiderado: !!v.desconsiderado,
      transporte: null,
      hospedagem: null,
    };

    if (v.tipoDetalhe === 'transporte') {
      const t = v.transporte;
      const urbano = this.transporteUrbano();
      if (!t.tipoTransporteId) {
        this.erroItem.set('Para transporte, informe o tipo de transporte.');
        return;
      }
      if (!urbano && (!t.origem?.trim() || !t.destino?.trim())) {
        this.erroItem.set('Para transporte, informe o tipo, a origem e o destino.');
        return;
      }
      const minutos = urbano ? null : lerDuracao(t.tempoViagem);
      if (minutos !== null && (Number.isNaN(minutos) || minutos <= 0)) {
        this.erroItem.set('Duração inválida. Use horas, por exemplo 1h37, 2h ou 45min.');
        return;
      }
      dto.transporte = {
        tipoTransporteId: t.tipoTransporteId,
        // Transporte urbano não guarda trajeto nem horários
        origem: urbano ? '' : (t.origem ?? '').trim(),
        destino: urbano ? '' : (t.destino ?? '').trim(),
        dataHoraSaida: urbano ? null : deDataHoraLocal(t.dataHoraSaida),
        dataHoraChegada: urbano ? null : deDataHoraLocal(t.dataHoraChegada),
        tempoViagemMinutos: minutos,
      };
    } else if (v.tipoDetalhe === 'hospedagem') {
      const h = v.hospedagem;
      if (!h.nomeLocal?.trim() || !h.checkIn || !h.checkOut) {
        this.erroItem.set('Para hospedagem, informe o local, o check-in e o check-out.');
        return;
      }
      dto.hospedagem = {
        nomeLocal: h.nomeLocal.trim(),
        endereco: h.endereco?.trim() || null,
        linkReserva: h.linkReserva?.trim() || null,
        checkIn: deDataHoraLocal(h.checkIn)!,
        checkOut: deDataHoraLocal(h.checkOut)!,
      };
    }

    const editando = this.itemEditando();
    const acao = editando
      ? this.viagemService.atualizarItem(editando.id, dto)
      : this.viagemService.criarItem(this.viagemId, dto);

    acao.subscribe({
      next: () => {
        this.carregarValores();
        if (this.importadoAtual()) {
          this.proximoImportado();
        } else {
          this.itemEditando.set(undefined);
        }
      },
      error: (err) => this.erroItem.set(mensagemDeErro(err, 'Não foi possível salvar o item.')),
    });
  }

  excluirItem(i: ViagemItem): void {
    if (!confirm(`Excluir o item "${i.descricao}"?`)) return;
    this.viagemService.excluirItem(i.id).subscribe({
      next: () => this.carregarValores(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir o item.')),
    });
  }

  /** Tira o item dos totais (opção descartada) ou coloca de volta. */
  alternarConsiderar(i: ViagemItem): void {
    this.processandoItem.set(i.id);
    this.aviso.set(null);
    this.viagemService.considerarItem(i.id, i.desconsiderado).subscribe({
      next: () => {
        this.processandoItem.set(null);
        this.carregarValores();
      },
      error: (err) => {
        this.processandoItem.set(null);
        this.aviso.set(mensagemDeErro(err, 'Não foi possível alterar se o item conta no total.'));
      },
    });
  }

  alternarCompra(i: ViagemItem): void {
    this.processandoItem.set(i.id);
    this.aviso.set(null);
    const acao = i.comprado ? this.viagemService.desmarcarItem(i.id) : this.viagemService.comprarItem(i.id);
    acao.subscribe({
      next: () => {
        this.processandoItem.set(null);
        this.carregarValores();
        // Comprou agora: gera o "como chegar" (só se já houver endereço para usar)
        if (!i.comprado && !i.comoChegar && this.temEnderecoParaComoChegar(i)) {
          this.gerarComoChegar({ ...i, comprado: true }, false);
        }
      },
      error: (err) => {
        this.processandoItem.set(null);
        this.aviso.set(mensagemDeErro(err, 'Não foi possível alterar a compra do item.'));
        this.carregarValores();
      },
    });
  }

  // Importação com IA -------------------------------------------------------------

  abrirImportacao(): void {
    this.itemEditando.set(undefined);
    this.encerrarImportacao();
    this.arquivoImportacao.set(null);
    this.linkImportacao.set('');
    this.erroImportacao.set(null);
    this.importacaoAberta.set(true);
  }

  fecharImportacao(): void {
    this.importacaoAberta.set(false);
  }

  aoEscolherArquivo(evento: Event): void {
    const entrada = evento.target as HTMLInputElement;
    this.arquivoImportacao.set(entrada.files?.[0] ?? null);
  }

  aoSoltarArquivo(evento: DragEvent): void {
    evento.preventDefault();
    const arquivo = evento.dataTransfer?.files?.[0];
    if (arquivo) this.arquivoImportacao.set(arquivo);
  }

  importar(): void {
    const arquivo = this.arquivoImportacao();
    const link = this.linkImportacao().trim() || null;
    if (!arquivo && !link) {
      this.erroImportacao.set('Escolha um arquivo (PDF ou imagem) ou cole um link.');
      return;
    }
    if (arquivo && arquivo.size > 15 * 1024 * 1024) {
      this.erroImportacao.set('O arquivo passa de 15 MB.');
      return;
    }

    this.importando.set(true);
    this.erroImportacao.set(null);
    this.viagemService.importarItem(this.viagemId, arquivo, link).subscribe({
      next: (r) => {
        this.importando.set(false);
        if (r.itens.length === 0) {
          this.erroImportacao.set(r.avisos.join(' ') || 'Nenhum item de viagem foi encontrado.');
          return;
        }
        this.fonteImportacao.set(r.fonte);
        this.avisosImportacao.set(r.avisos);
        this.importados.set(r.itens);
        this.importadoIndice.set(0);
        this.importacaoAberta.set(false);
        this.carregarImportado();
      },
      error: (err) => {
        this.importando.set(false);
        this.erroImportacao.set(mensagemDeErro(err, 'Não foi possível ler o conteúdo com IA.'));
      },
    });
  }

  /** Pula o rascunho atual sem salvar. */
  pularImportado(): void {
    this.proximoImportado();
  }

  private proximoImportado(): void {
    const proximo = this.importadoIndice() + 1;
    if (proximo >= this.importados().length) {
      this.itemEditando.set(undefined);
      this.encerrarImportacao();
      return;
    }
    this.importadoIndice.set(proximo);
    this.avisosImportacao.set([]);
    this.carregarImportado();
  }

  private encerrarImportacao(): void {
    this.importados.set([]);
    this.importadoIndice.set(0);
    this.avisosImportacao.set([]);
    this.erroCidadeSugerida.set(null);
  }

  /** Coloca o rascunho atual no formulário de item (o usuário confere e salva). */
  private carregarImportado(): void {
    const imp = this.importadoAtual();
    if (!imp) return;

    this.novoItem();
    this.formItem.patchValue({
      viagemCategoriaId: imp.viagemCategoriaId ?? null,
      descricao: imp.descricao,
      valorOriginal: imp.valorOriginal ?? null,
      moedaId: imp.moedaId ?? this.moedaBrlId(),
      viagemCidadeId: imp.viagemCidadeId ?? '',
      link: imp.link ?? '',
      observacoes: imp.observacoes ?? '',
    });
    // Depois da categoria (que sugere o tipo), aplica o que a IA encontrou
    this.formItem.patchValue({
      tipoDetalhe: imp.tipoDetalhe,
      transporte: {
        tipoTransporteId: imp.transporte?.tipoTransporteId ?? null,
        origem: imp.transporte?.origem ?? '',
        destino: imp.transporte?.destino ?? '',
        dataHoraSaida: imp.transporte?.dataHoraSaida ?? '',
        dataHoraChegada: imp.transporte?.dataHoraChegada ?? '',
        tempoViagem: formatarDuracao(imp.transporte?.tempoViagemMinutos),
      },
      hospedagem: {
        nomeLocal: imp.hospedagem?.nomeLocal ?? '',
        endereco: imp.hospedagem?.endereco ?? '',
        linkReserva: imp.hospedagem?.linkReserva ?? '',
        checkIn: imp.hospedagem?.checkIn ?? '',
        checkOut: imp.hospedagem?.checkOut ?? '',
      },
    });

    const c = imp.cidadeSugerida;
    this.erroCidadeSugerida.set(null);
    if (c) {
      this.formCidadeSugerida.reset({
        pais: c.pais,
        cidade: c.cidade,
        dataInicio: deDataIso(c.dataInicio),
        dataFim: deDataIso(c.dataFim),
        ordem: c.ordem,
        endereco: c.endereco ?? '',
      });
    }
  }

  /** Adiciona ao roteiro a cidade que a IA encontrou e liga o item a ela. */
  adicionarCidadeSugerida(): void {
    if (this.formCidadeSugerida.invalid) {
      this.formCidadeSugerida.markAllAsTouched();
      this.erroCidadeSugerida.set('Informe país, cidade e os dias de chegada e saída.');
      return;
    }
    const v = this.formCidadeSugerida.getRawValue();
    if (v.dataInicio && v.dataFim && v.dataFim < v.dataInicio) {
      this.erroCidadeSugerida.set('A data de saída não pode ser anterior à de chegada.');
      return;
    }

    const dto: ViagemCidadeRequest = {
      pais: (v.pais ?? '').trim(),
      cidade: (v.cidade ?? '').trim(),
      dataInicio: paraDataIso(v.dataInicio)!,
      dataFim: paraDataIso(v.dataFim)!,
      ordem: v.ordem ?? 0,
      observacoes: null,
      endereco: v.endereco?.trim() || null,
    };

    this.salvandoCidadeSugerida.set(true);
    this.viagemService.criarCidade(this.viagemId, dto).subscribe({
      next: (cidade) => {
        this.salvandoCidadeSugerida.set(false);
        this.cidades.update((lista) => this.ordenarCidades([...lista, cidade]));
        this.formItem.controls.viagemCidadeId.setValue(cidade.id);
        // Os próximos rascunhos da mesma cidade passam a usar a cidade criada
        const nome = cidade.cidade.toLocaleLowerCase('pt-BR');
        this.importados.update((lista) =>
          lista.map((x, idx) =>
            idx === this.importadoIndice() || x.cidadeSugerida?.cidade.toLocaleLowerCase('pt-BR') === nome
              ? { ...x, cidadeSugerida: null, viagemCidadeId: cidade.id }
              : x,
          ),
        );
      },
      error: (err) => {
        this.salvandoCidadeSugerida.set(false);
        this.erroCidadeSugerida.set(mensagemDeErro(err, 'Não foi possível adicionar a cidade.'));
      },
    });
  }

  /** Grava o endereço da hospedagem importada na cidade do roteiro (que ainda não tinha endereço). */
  salvarEnderecoNaCidade(): void {
    const imp = this.importadoAtual();
    const cidade = this.cidades().find((c) => c.id === this.formItem.value.viagemCidadeId);
    if (!imp?.enderecoParaCidade || !cidade) return;

    const { id, ...dados } = cidade;
    this.viagemService.atualizarCidade(id, { ...dados, endereco: imp.enderecoParaCidade }).subscribe({
      next: (atualizada) => {
        this.cidades.update((lista) => lista.map((c) => (c.id === atualizada.id ? atualizada : c)));
        this.importados.update((lista) =>
          lista.map((x, idx) => (idx === this.importadoIndice() ? { ...x, enderecoParaCidade: null } : x)),
        );
      },
      error: (err) => this.erroItem.set(mensagemDeErro(err, 'Não foi possível salvar o endereço na cidade.')),
    });
  }

  nomeCidade(id: string | null | undefined): string {
    return this.cidades().find((c) => c.id === id)?.cidade ?? '';
  }

  // Como chegar -------------------------------------------------------------------

  /** Item comprado de transporte entre cidades (com origem e destino). */
  podeComoChegar(i: ViagemItem): boolean {
    return i.comprado && !!i.transporte?.origem && !!i.transporte?.destino;
  }

  /** Há endereço cadastrado na cidade de destino (ou de origem) do item? */
  private temEnderecoParaComoChegar(i: ViagemItem): boolean {
    const t = i.transporte;
    if (!t?.origem || !t?.destino) return false;
    const texto = `${t.origem} ${t.destino}`.toLocaleLowerCase('pt-BR');
    return this.cidades().some(
      (c) => !!c.endereco && (c.id === i.viagemCidadeId || texto.includes(c.cidade.toLocaleLowerCase('pt-BR'))),
    );
  }

  alternarComoChegar(i: ViagemItem): void {
    if (this.comoChegarAberto() === i.id) {
      this.comoChegarAberto.set(null);
    } else if (i.comoChegar) {
      this.comoChegarAberto.set(i.id);
    } else {
      this.gerarComoChegar(i, false);
    }
  }

  gerarComoChegar(i: ViagemItem, regerar: boolean): void {
    this.gerandoComoChegar.set(i.id);
    this.aviso.set(null);
    this.viagemService.comoChegar(i.id, regerar).subscribe({
      next: (atualizado) => {
        this.gerandoComoChegar.set(null);
        this.itens.update((lista) =>
          lista.map((x) =>
            x.id === atualizado.id
              ? { ...x, comoChegar: atualizado.comoChegar, comoChegarGeradoEm: atualizado.comoChegarGeradoEm }
              : x,
          ),
        );
        this.comoChegarAberto.set(i.id);
      },
      error: (err) => {
        this.gerandoComoChegar.set(null);
        this.aviso.set(mensagemDeErro(err, 'Não foi possível gerar o como chegar.'));
      },
    });
  }

  // Cotações --------------------------------------------------------------------

  registrarCotacao(diretiva: FormGroupDirective): void {
    if (this.formCotacao.invalid) {
      this.formCotacao.markAllAsTouched();
      this.erroCotacao.set('Escolha a moeda e informe uma taxa maior que zero.');
      return;
    }
    const v = this.formCotacao.getRawValue();
    this.erroCotacao.set(null);
    this.viagemService.registrarCotacao({ moedaId: v.moedaId!, taxa: Number(v.taxa) }).subscribe({
      next: () => {
        // resetForm também limpa o estado "enviado" (senão o campo vazio fica vermelho)
        diretiva.resetForm({ moedaId: v.moedaId, taxa: null });
        this.viagemService.cotacoesAtuais().subscribe((c) => this.cotacoes.set(c));
        if (this.moedaHistorico() === v.moedaId) this.verHistorico(v.moedaId!);
        this.carregarValores();
      },
      error: (err) => this.erroCotacao.set(mensagemDeErro(err, 'Não foi possível registrar a cotação.')),
    });
  }

  verHistorico(moedaId: number): void {
    this.moedaHistorico.set(moedaId);
    this.viagemService.historicoCotacoes(moedaId).subscribe({
      next: (h) => this.historico.set(h),
      error: (err) => this.erroCotacao.set(mensagemDeErro(err, 'Não foi possível carregar o histórico.')),
    });
  }

  nomeMoeda(id: number | null): string {
    const m = this.moedas().find((x) => x.id === id);
    return m ? `${m.codigo} · ${m.nome}` : '';
  }

  // Formatação ------------------------------------------------------------------

  readonly dinheiro = formatarMoeda;

  readonly duracao = formatarDuracao;

  private ajustarPagina(): void {
    const total = this.itensFiltrados().length;
    if (this.pagina() * this.tamanhoPagina() >= total && this.pagina() > 0) {
      this.pagina.set(Math.max(0, Math.ceil(total / this.tamanhoPagina()) - 1));
    }
  }
}
