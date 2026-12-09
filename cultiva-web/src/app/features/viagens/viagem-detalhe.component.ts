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
  Moeda,
  ResumoCategoria,
  ResumoViagem,
  Viagem,
  ViagemCidade,
  ViagemCidadeRequest,
  ViagemItem,
  ViagemItemRequest,
  deDataHoraLocal,
  deDataIso,
  mensagemDeErro,
  paraDataHoraLocal,
  paraDataIso,
} from '../../core/models/viagem.model';
import { CV_UI, CvOpcao } from '../../shared/ui/cv-ui';
import { formatarMoeda, paginadorEmPortugues, lerDuracao, formatarDuracao } from './viagem-utils';

type FiltroItens = 'todos' | 'pendentes' | 'comprados';
type TipoDetalhe = 'nenhum' | 'transporte' | 'hospedagem';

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
    ...CV_UI,
  ],
  providers: [{ provide: MatPaginatorIntl, useFactory: paginadorEmPortugues }],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './viagem-detalhe.component.html',
  styleUrl: './viagem-detalhe.component.scss',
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
  readonly erroItem = signal<string | null>(null);
  readonly erroCotacao = signal<string | null>(null);
  readonly moedaHistorico = signal<number | null>(null);

  readonly opcoesFiltro: CvOpcao[] = [
    { valor: 'todos', texto: 'Todos' },
    { valor: 'pendentes', texto: 'A comprar' },
    { valor: 'comprados', texto: 'Comprados' },
  ];

  readonly moedasEstrangeiras = computed(() => this.moedas().filter((m) => m.codigo !== 'BRL'));
  readonly moedaBrlId = computed(() => this.moedas().find((m) => m.codigo === 'BRL')?.id ?? null);

  readonly itensFiltrados = computed(() => {
    const f = this.filtroItens();
    return this.itens().filter((i) => (f === 'todos' ? true : f === 'comprados' ? i.comprado : !i.comprado));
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
  readonly diasViagem = computed(() => {
    const v = this.viagem();
    if (!v?.dataInicio || !v?.dataFim) return null;
    const ini = Date.parse(v.dataInicio.substring(0, 10));
    const fim = Date.parse(v.dataFim.substring(0, 10));
    if (Number.isNaN(ini) || Number.isNaN(fim) || fim < ini) return null;
    return Math.round((fim - ini) / 86_400_000) + 1;
  });

  // Formulários -----------------------------------------------------------------

  readonly formCidade = this.fb.group({
    pais: ['', [Validators.required, Validators.maxLength(100)]],
    cidade: ['', [Validators.required, Validators.maxLength(150)]],
    dataInicio: [null as Date | null, Validators.required],
    dataFim: [null as Date | null, Validators.required],
    ordem: [1 as number | null],
    observacoes: ['', Validators.maxLength(1000)],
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
      cotacoes: this.viagemService.cotacoesAtuais(),
    }).subscribe({
      next: (r) => {
        this.viagem.set(r.viagem);
        this.moedas.set(r.moedas);
        this.categorias.set(r.categorias);
        this.tiposTransporte.set(r.tipos);
        this.cidades.set(this.ordenarCidades(r.cidades));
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
      ordem: (ultima?.ordem ?? 0) + 1,
      observacoes: '',
    });
    this.erroCidade.set(null);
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
    });
    this.erroCidade.set(null);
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
        this.itemEditando.set(undefined);
        this.carregarValores();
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

  alternarCompra(i: ViagemItem): void {
    this.processandoItem.set(i.id);
    this.aviso.set(null);
    const acao = i.comprado ? this.viagemService.desmarcarItem(i.id) : this.viagemService.comprarItem(i.id);
    acao.subscribe({
      next: () => {
        this.processandoItem.set(null);
        this.carregarValores();
      },
      error: (err) => {
        this.processandoItem.set(null);
        this.aviso.set(mensagemDeErro(err, 'Não foi possível alterar a compra do item.'));
        this.carregarValores();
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
