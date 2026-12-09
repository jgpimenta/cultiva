import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ViagemService } from '../../core/services/viagem.service';
import { Viagem, deDataIso, mensagemDeErro } from '../../core/models/viagem.model';
import { CV_UI, CvOpcao, CvTone } from '../../shared/ui/cv-ui';

type FiltroViagem = 'todas' | 'proximas' | 'andamento' | 'realizadas' | 'sem-data';
type SituacaoViagem = Exclude<FiltroViagem, 'todas'>;

@Component({
  selector: 'app-viagem-list',
  standalone: true,
  imports: [DatePipe, MatButtonModule, MatIconModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './viagem-list.component.html',
  styleUrl: './viagem-list.component.scss',
})
export class ViagemListComponent implements OnInit {
  private readonly viagemService = inject(ViagemService);
  private readonly router = inject(Router);

  readonly viagens = signal<Viagem[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly filtro = signal<FiltroViagem>('todas');

  readonly opcoesFiltro: CvOpcao[] = [
    { valor: 'todas', texto: 'Todas' },
    { valor: 'proximas', texto: 'Próximas' },
    { valor: 'andamento', texto: 'Em andamento' },
    { valor: 'realizadas', texto: 'Realizadas' },
    { valor: 'sem-data', texto: 'Sem data' },
  ];

  readonly total = computed(() => this.viagens().length);
  readonly proximas = computed(() => this.contar('proximas'));
  readonly emAndamento = computed(() => this.contar('andamento'));
  readonly totalItens = computed(() => this.viagens().reduce((s, v) => s + v.totalItens, 0));

  readonly viagensFiltradas = computed(() => {
    const f = this.filtro();
    return f === 'todas' ? this.viagens() : this.viagens().filter((v) => this.situacao(v) === f);
  });

  private readonly rotulos: Record<SituacaoViagem, string> = {
    proximas: 'Próxima',
    andamento: 'Em andamento',
    realizadas: 'Realizada',
    'sem-data': 'Sem data',
  };

  private readonly tons: Record<SituacaoViagem, CvTone> = {
    proximas: 'info',
    andamento: 'success',
    realizadas: 'neutral',
    'sem-data': 'warning',
  };

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);

    this.viagemService.listar().subscribe({
      next: (lista) => {
        // Mais próximas primeiro; sem data no fim
        const ordenadas = [...lista].sort((a, b) => {
          const da = a.dataInicio ?? '9999';
          const db = b.dataInicio ?? '9999';
          return da.localeCompare(db) || a.nome.localeCompare(b.nome);
        });
        this.viagens.set(ordenadas);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as viagens.'));
        this.carregando.set(false);
      },
    });
  }

  aoMudarFiltro(valor: string): void {
    this.filtro.set(valor as FiltroViagem);
  }

  novaViagem(): void {
    this.router.navigate(['/viagens/nova']);
  }

  abrir(id: string): void {
    this.router.navigate(['/viagens', id]);
  }

  editar(id: string): void {
    this.router.navigate(['/viagens/editar', id]);
  }

  comparar(): void {
    this.router.navigate(['/viagens/comparativo']);
  }

  excluir(viagem: Viagem): void {
    if (!confirm(`Excluir a viagem "${viagem.nome}" com todas as cidades e itens?`)) return;

    this.viagemService.excluir(viagem.id).subscribe({
      next: () => this.carregar(),
      error: (err) => this.erro.set(mensagemDeErro(err, 'Não foi possível excluir a viagem.')),
    });
  }

  label(v: Viagem): string {
    return this.rotulos[this.situacao(v)];
  }

  tone(v: Viagem): CvTone {
    return this.tons[this.situacao(v)];
  }

  /** Quantidade de dias entre início e fim (inclusive). */
  dias(v: Viagem): number | null {
    const ini = deDataIso(v.dataInicio);
    const fim = deDataIso(v.dataFim);
    if (!ini || !fim) return null;
    return Math.round((fim.getTime() - ini.getTime()) / 86_400_000) + 1;
  }

  private situacao(v: Viagem): SituacaoViagem {
    const ini = deDataIso(v.dataInicio);
    if (!ini) return 'sem-data';
    const fim = deDataIso(v.dataFim) ?? ini;
    const hoje = new Date();
    hoje.setHours(0, 0, 0, 0);
    if (fim < hoje) return 'realizadas';
    if (ini > hoje) return 'proximas';
    return 'andamento';
  }

  private contar(s: SituacaoViagem): number {
    return this.viagens().filter((v) => this.situacao(v) === s).length;
  }
}
