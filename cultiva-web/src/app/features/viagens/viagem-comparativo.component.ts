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
import { CV_UI } from '../../shared/ui/cv-ui';
import { formatarMoeda } from './viagem-utils';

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

  /** Maior total, para desenhar as barras proporcionais. */
  readonly maiorTotal = computed(() =>
    Math.max(0, ...(this.comparativo()?.projetos.map((p) => p.total ?? 0) ?? [])),
  );

  /** Projeto mais barato (só faz sentido com todos os totais calculados). */
  readonly maisBarato = computed(() => {
    const projetos = this.comparativo()?.projetos ?? [];
    const comTotal = projetos.filter((p) => p.total !== null && p.total !== undefined);
    if (comTotal.length < 2) return null;
    return comTotal.reduce((a, b) => (b.total! < a.total! ? b : a)).projetoId;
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
