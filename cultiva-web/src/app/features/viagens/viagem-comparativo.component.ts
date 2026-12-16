import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { ViagemService } from '../../core/services/viagem.service';
import { Comparativo, Moeda, Viagem, mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI, CvOpcao } from '../../shared/ui/cv-ui';
import { diasDaViagem, formatarMoeda } from './viagem-utils';

@Component({
  selector: 'app-viagem-comparativo',
  standalone: true,
  imports: [DatePipe, MatButtonModule, MatIconModule, MatFormFieldModule, MatSelectModule, MatCheckboxModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './viagem-comparativo.component.html',
  styleUrl: './viagem-comparativo.component.scss',
})
export class ViagemComparativoComponent implements OnInit {
  private readonly viagemService = inject(ViagemService);
  private readonly router = inject(Router);

  readonly viagens = signal<Viagem[]>([]);
  readonly moedas = signal<Moeda[]>([]);
  readonly selecionadas = signal<string[]>([]);
  readonly moeda = signal('BRL');
  readonly comparativo = signal<Comparativo | null>(null);
  readonly carregando = signal(true);
  readonly comparando = signal(false);
  readonly erro = signal<string | null>(null);

  readonly dinheiro = formatarMoeda;

  /** Tabela por categoria: valores por dia de viagem (padrão) ou totais. */
  readonly modoTabela = signal<'dia' | 'total'>('dia');
  readonly opcoesModo: CvOpcao[] = [
    { valor: 'dia', texto: 'Por dia' },
    { valor: 'total', texto: 'Total' },
  ];

  /** Dias de cada viagem (chave = id), pelas datas de início e fim. */
  readonly dias = computed(() => {
    const mapa: Record<string, number | null> = {};
    for (const v of this.viagens()) mapa[v.id] = diasDaViagem(v.dataInicio, v.dataFim);
    return mapa;
  });

  /** Valor mostrado na tabela: total ou total ÷ dias (null quando a viagem não tem datas). */
  valorTabela(valor: number | null | undefined, projetoId: string): number | null {
    if (valor === null || valor === undefined) return null;
    if (this.modoTabela() === 'total') return valor;
    const dias = this.dias()[projetoId];
    return dias ? Math.round((valor / dias) * 100) / 100 : null;
  }

  /** Linha da tabela já no modo escolhido (total ou por dia). */
  linhaTabela(totais: Record<string, number | null>): Record<string, number | null> {
    const linha: Record<string, number | null> = {};
    for (const [id, valor] of Object.entries(totais)) linha[id] = this.valorTabela(valor, id);
    return linha;
  }

  aoMudarModo(valor: string): void {
    this.modoTabela.set(valor as 'dia' | 'total');
  }

  /** A categoria Compras (lembranças, roupas) fica fora do comparativo: não é custo da viagem em si. */
  private ehCompras(nome: string): boolean {
    return nome.trim().toLowerCase() === 'compras';
  }

  /** Categorias da tabela, sem Compras. */
  readonly categoriasComparadas = computed(() =>
    (this.comparativo()?.categorias ?? []).filter((c) => !this.ehCompras(c.nome)),
  );

  /** Total de cada viagem sem a categoria Compras (chave = projetoId). */
  readonly totaisSemCompras = computed(() => {
    const c = this.comparativo();
    const mapa: Record<string, number | null> = {};
    if (!c) return mapa;
    const compras = c.categorias.find((cat) => this.ehCompras(cat.nome));
    for (const p of c.projetos) {
      mapa[p.projetoId] =
        p.total === null || p.total === undefined ? null : p.total - (compras?.totais[p.projetoId] ?? 0);
    }
    return mapa;
  });

  /** Categoria em que cada viagem mais gastou e a que menos gastou (só categorias com valor, sem Compras). */
  readonly extremos = computed(() => {
    const mapa: Record<string, { maior: { nome: string; valor: number } | null; menor: { nome: string; valor: number } | null }> = {};
    for (const p of this.comparativo()?.projetos ?? []) {
      const comValor = this.categoriasComparadas()
        .map((cat) => ({ nome: cat.nome, valor: cat.totais[p.projetoId] ?? 0 }))
        .filter((x) => x.valor > 0);
      mapa[p.projetoId] = {
        maior: comValor.length ? comValor.reduce((a, b) => (b.valor > a.valor ? b : a)) : null,
        menor: comValor.length ? comValor.reduce((a, b) => (b.valor < a.valor ? b : a)) : null,
      };
    }
    return mapa;
  });

  /** Maior total, para desenhar as barras proporcionais. */
  readonly maiorTotal = computed(() => Math.max(0, ...Object.values(this.totaisSemCompras()).map((v) => v ?? 0)));

  /** Projeto mais barato (só faz sentido com todos os totais calculados). */
  readonly maisBarato = computed(() => {
    const totais = Object.entries(this.totaisSemCompras()).filter((e): e is [string, number] => e[1] !== null);
    if (totais.length < 2) return null;
    return totais.reduce((a, b) => (b[1] < a[1] ? b : a))[0];
  });

  ngOnInit(): void {
    forkJoin({ viagens: this.viagemService.listar(), moedas: this.viagemService.listarMoedas() }).subscribe({
      next: ({ viagens, moedas }) => {
        this.viagens.set([...viagens].sort((a, b) => a.nome.localeCompare(b.nome)));
        this.moedas.set(moedas);
        this.carregando.set(false);
        // Com poucas viagens, já compara todas
        if (viagens.length >= 2 && viagens.length <= 4) {
          this.selecionadas.set(viagens.map((v) => v.id));
          this.comparar();
        }
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as viagens.'));
        this.carregando.set(false);
      },
    });
  }

  estaSelecionada(id: string): boolean {
    return this.selecionadas().includes(id);
  }

  alternar(id: string): void {
    this.selecionadas.update((lista) => (lista.includes(id) ? lista.filter((x) => x !== id) : [...lista, id]));
    this.comparar();
  }

  aoMudarMoeda(codigo: string): void {
    this.moeda.set(codigo);
    this.comparar();
  }

  comparar(): void {
    const ids = this.selecionadas();
    this.erro.set(null);
    if (ids.length < 2) {
      this.comparativo.set(null);
      return;
    }

    this.comparando.set(true);
    this.viagemService.comparativo(ids, this.moeda()).subscribe({
      next: (c) => {
        this.comparativo.set(c);
        this.comparando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível comparar as viagens.'));
        this.comparando.set(false);
      },
    });
  }

  largura(total: number | null | undefined): number {
    const max = this.maiorTotal();
    return max > 0 && total ? (total / max) * 100 : 0;
  }

  /**
   * Menor valor de uma linha de categoria, para destacar a opção mais barata.
   * Zero significa que a viagem não tem itens na categoria: não entra na disputa.
   */
  menorDaLinha(totais: Record<string, number | null>): number | null {
    const valores = Object.values(totais).filter((v): v is number => !!v);
    return valores.length > 1 ? Math.min(...valores) : null;
  }

  /** Valor da célula; sem itens na categoria vira "—". */
  valorCategoria(valor: number | null | undefined, moeda: string): string {
    return valor ? formatarMoeda(valor, moeda) : '—';
  }

  abrir(id: string): void {
    this.router.navigate(['/viagens', id]);
  }

  voltar(): void {
    this.router.navigate(['/viagens']);
  }
}
