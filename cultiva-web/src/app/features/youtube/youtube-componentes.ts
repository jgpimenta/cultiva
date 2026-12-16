import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { YoutubeService } from '../../core/services/youtube.service';
import { YoutubeVideo } from '../../core/models/youtube.model';
import { Destaque, dataUtc, fmtCompacto, fmtDecimal, fmtNumero, fmtPercentual, fmtTempo } from './youtube-utils';

// =============================================================================
// Cartões de destaque: melhor e pior vídeo de cada indicador
// =============================================================================

@Component({
  selector: 'app-yt-destaques',
  standalone: true,
  imports: [DatePipe, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (linha of [melhores(), piores()]; track $index) {
      <div class="linha" [style.--colunas]="linha.length">
        @for (d of linha; track d.rotulo) {
          <article class="cv-card destaque" [class.pior]="d.tom === 'pior'">
            <div class="topo">
              <span class="rotulo">{{ d.rotulo }}</span>
              <span class="icone"><mat-icon>{{ d.tom === 'melhor' ? 'trending_up' : 'trending_down' }}</mat-icon></span>
            </div>
            <strong class="valor">{{ d.valor }}</strong>
            @if (d.video; as v) {
              <a class="titulo" [href]="v.link" target="_blank" rel="noopener" [title]="v.titulo">{{ v.titulo }}</a>
              <span class="sub">
                @if (mostrarData()) {
                  Postado em {{ dataUtc(v.dtPostagem) | date: 'dd/MM/yyyy' }}
                }
                @if (d.detalhe) {
                  @if (mostrarData()) { · }
                  {{ d.detalhe }}
                }
              </span>
            } @else {
              <span class="sub">Sem dados ainda</span>
            }
          </article>
        }
      </div>
    }
  `,
  styles: [`
    :host { display: flex; flex-direction: column; gap: var(--cv-space-3); margin-bottom: var(--cv-space-5); }
    .linha {
      display: grid;
      grid-template-columns: repeat(var(--colunas), minmax(0, 1fr));
      gap: var(--cv-space-3);
    }
    @media (max-width: 1100px) { .linha { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    /* Celular: cada linha (melhores / piores) vira uma faixa que rola para o lado */
    @media (max-width: 640px) {
      :host { gap: var(--cv-space-2); margin-bottom: var(--cv-space-4); }
      .linha {
        display: flex;
        overflow-x: auto;
        scroll-snap-type: x mandatory;
        scroll-padding: 0 var(--cv-space-3);
        scrollbar-width: none;
        margin: 0 calc(-1 * var(--cv-space-3));
        padding: 0 var(--cv-space-3) 2px;
        gap: var(--cv-space-2);
      }
      .linha::-webkit-scrollbar { display: none; }
      .destaque { flex: 0 0 72%; scroll-snap-align: start; }
      .valor { font-size: 18px; }
    }
    .destaque {
      display: flex;
      flex-direction: column;
      gap: 4px;
      padding: var(--cv-space-3) var(--cv-space-4);
      min-width: 0;
      border-top: 3px solid var(--cv-success);
    }
    .destaque.pior { border-top-color: var(--cv-danger); }
    .topo { display: flex; align-items: center; justify-content: space-between; gap: var(--cv-space-2); }
    .rotulo { font-size: 12px; font-weight: 600; color: var(--cv-text-muted); }
    .icone {
      width: 26px; height: 26px; border-radius: var(--cv-radius-sm);
      display: inline-flex; align-items: center; justify-content: center;
      background: var(--cv-success-soft); color: var(--cv-success-text);
    }
    .pior .icone { background: var(--cv-danger-soft); color: var(--cv-danger-text); }
    .icone mat-icon { font-size: 16px; width: 16px; height: 16px; }
    .valor { font-size: 22px; font-weight: 700; letter-spacing: -0.02em; color: var(--cv-text); }
    .titulo {
      font-size: 13px; font-weight: 500; color: var(--cv-text);
      text-decoration: none; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
    }
    .titulo:hover { color: var(--cv-primary); text-decoration: underline; }
    .sub { font-size: 11px; color: var(--cv-text-muted); }
  `],
})
export class YtDestaquesComponent {
  readonly melhores = input.required<Destaque[]>();
  readonly piores = input.required<Destaque[]>();
  readonly mostrarData = input(false);
  readonly dataUtc = dataUtc;
}

// =============================================================================
// Histórico de coletas de um vídeo (abre abaixo da linha da tabela)
// =============================================================================

@Component({
  selector: 'app-yt-historico',
  standalone: true,
  imports: [DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (carregando()) {
      <p class="info">Carregando histórico...</p>
    } @else if (erro()) {
      <p class="info erro">{{ erro() }}</p>
    } @else if (coletas().length === 0) {
      <p class="info">Nenhuma coleta registrada para este vídeo.</p>
    } @else {
      <p class="info">Histórico de {{ coletas().length }} coleta(s) — o número de cada coleta é o acumulado até aquele momento.</p>
      <table>
        <thead>
          <tr>
            <th>Coletado em</th>
            <th>Views</th>
            <th>Horas exib.</th>
            <th>Inscr. ganhos</th>
            <th>Impressões</th>
            @if (!ehShort()) {
              <th>CTR</th>
            }
            <th>Dur. média</th>
            <th>% vista</th>
            <th>Ret. total</th>
            @if (!ehShort()) {
              <th>Ret. 30s</th>
            }
            @if (ehShort()) {
              <th>Continuaram</th>
              <th>Ignoraram</th>
            }
          </tr>
        </thead>
        <tbody>
          @for (c of coletas(); track c.dtColeta) {
            <tr>
              <td>{{ dataUtc(c.dtColeta) | date: 'dd/MM/yyyy HH:mm' }}</td>
              <td>{{ fmtNumero(c.visualizacoes) }}</td>
              <td>{{ fmtDecimal(c.horasExibicao) }}</td>
              <td>{{ fmtNumero(c.inscritosGanhos) }}</td>
              <td>{{ fmtCompacto(c.impressoes) }}</td>
              @if (!ehShort()) {
                <td>{{ fmtPercentual(c.taxaCliques) }}</td>
              }
              <td>{{ fmtTempo(c.duracaoMediaSegundos) }}</td>
              <td>{{ fmtPercentual(c.porcentagemMediaVisualizada) }}</td>
              <td>{{ fmtPercentual(c.retencaoTotal) }}</td>
              @if (!ehShort()) {
                <td>{{ fmtPercentual(c.retencao30s) }}</td>
              }
              @if (ehShort()) {
                <td>{{ fmtPercentual(c.percentualContinuaram) }}</td>
                <td>{{ fmtPercentual(c.percentualIgnoraram) }}</td>
              }
            </tr>
          }
        </tbody>
      </table>
    }
  `,
  styles: [`
    :host { display: block; padding: var(--cv-space-3) var(--cv-space-4); background: var(--cv-surface-muted); }
    .info { margin: 0 0 var(--cv-space-2); font-size: 12px; color: var(--cv-text-muted); }
    .erro { color: var(--cv-danger-text); }
    table { border-collapse: collapse; font-size: 12px; background: var(--cv-surface); border-radius: var(--cv-radius-sm); }
    th, td { padding: 4px 10px; text-align: right; white-space: nowrap; border-bottom: 1px solid var(--cv-border); }
    th:first-child, td:first-child { text-align: left; }
    th { font-weight: 600; color: var(--cv-text-muted); }
  `],
})
export class YtHistoricoComponent implements OnInit {
  private readonly api = inject(YoutubeService);

  readonly projetoId = input.required<string>();
  readonly videoId = input.required<string>();
  readonly ehShort = input(false);

  readonly coletas = signal<YoutubeVideo[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);

  readonly fmtNumero = fmtNumero;
  readonly fmtDecimal = fmtDecimal;
  readonly fmtCompacto = fmtCompacto;
  readonly fmtPercentual = fmtPercentual;
  readonly fmtTempo = fmtTempo;
  readonly dataUtc = dataUtc;

  ngOnInit(): void {
    this.api.historico(this.projetoId(), this.videoId()).subscribe({
      next: (lista) => {
        this.coletas.set(lista);
        this.carregando.set(false);
      },
      error: () => {
        this.erro.set('Não foi possível carregar o histórico.');
        this.carregando.set(false);
      },
    });
  }
}
