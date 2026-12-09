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
import { MatPaginatorIntl, MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { ViagemService } from '../../core/services/viagem.service';
import {
  Catalogo,
  Cotacao,
  Moeda,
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
import { formatarMoeda, paginadorEmPortugues } from './viagem-utils';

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

  readonly percentualComprado = computed(() => {
    const t = this.resumo()?.totais;
    return t && t.total.brl > 0 ? Math.round((t.realizado.brl / t.total.brl) * 100) : 0;
  });

  // Formulários -----------------------------------------------------------------

  readonly formCidade = this.fb.group({
    pais: ['', [Validators.required, Validators.maxLength(100)]],
    cidade: ['', [Validators.required, Validators.maxLength(150)]],
    dataInicio: [null as Date | null, Validators.required],
    dataFim: [null as Date | null, Validators.required],
    ordem: [1 as number | null],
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
      tempoViagemMinutos: [null as number | null],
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
        tempoViagemMinutos: i.transporte?.tempoViagemMinutos ?? null,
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
      if (!t.tipoTransporteId || !t.origem?.trim() || !t.destino?.trim()) {
        this.erroItem.set('Para transporte, informe o tipo, a origem e o destino.');
        return;
      }
      dto.transporte = {
        tipoTransporteId: t.tipoTransporteId,
        origem: t.origem.trim(),
        destino: t.destino.trim(),
        dataHoraSaida: deDataHoraLocal(t.dataHoraSaida),
        dataHoraChegada: deDataHoraLocal(t.dataHoraChegada),
        tempoViagemMinutos: t.tempoViagemMinutos ?? null,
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

  duracao(minutos?: number | null): string {
    if (!minutos) return '';
    const h = Math.floor(minutos / 60);
    const m = minutos % 60;
    return h ? `${h}h${m ? String(m).padStart(2, '0') : ''}` : `${m}min`;
  }

  private ajustarPagina(): void {
    const total = this.itensFiltrados().length;
    if (this.pagina() * this.tamanhoPagina() >= total && this.pagina() > 0) {
      this.pagina.set(Math.max(0, Math.ceil(total / this.tamanhoPagina()) - 1));
    }
  }
}
