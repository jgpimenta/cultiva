import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { YoutubeVideo } from '../../core/models/youtube.model';
import { dataUtc, fmtCompacto, fmtDecimal, fmtNumero, fmtPercentual, fmtTempo } from './youtube-utils';

/** Um vídeo e as coletas dele que saem no PDF, da mais nova para a mais antiga. */
export interface GrupoColetas {
  video: YoutubeVideo;
  coletas: YoutubeVideo[];
}

export function agruparPorVideo(coletas: YoutubeVideo[]): Map<string, YoutubeVideo[]> {
  const grupos = new Map<string, YoutubeVideo[]>();
  for (const c of coletas) {
    const grupo = grupos.get(c.id);
    if (grupo) grupo.push(c);
    else grupos.set(c.id, [c]);
  }
  return grupos;
}

/**
 * Tabela de métricas no formato do PDF (A4 vertical). Para caber todas as colunas, os dados fixos
 * do vídeo (título, ID, postagem e duração) ficam numa faixa e cada coleta é uma linha abaixo.
 * As cores são fixas para o papel, sem depender do tema da tela.
 */
@Component({
  selector: 'app-yt-relatorio',
  standalone: true,
  imports: [DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section>
      <header>
        <h1>{{ canal() }} — {{ shorts() ? 'Shorts' : 'Vídeos longos' }}</h1>
        <p>
          {{ grupos().length }} vídeo(s) · até 3 últimas coletas de cada um, da mais nova para a mais antiga
          (valores acumulados até a coleta) · gerado em {{ geradoEm | date: 'dd/MM/yyyy HH:mm' }}
        </p>
      </header>
      <table>
        <thead>
          <tr>
            <th class="texto">Coleta</th>
            <th>Views</th>
            <th>Horas</th>
            <th>Inscr.</th>
            <th>Impr.</th>
            @if (!shorts()) {
              <th>CTR</th>
            }
            <th class="texto">Como acharam (top 3)</th>
            <th>Dur. média</th>
            <th>Ret. total</th>
            @if (!shorts()) {
              <th>Ret. 30s</th>
            }
            <th>% vista</th>
            @if (shorts()) {
              <th>Contin. × ignor.</th>
            }
            <th class="texto">Dispositivos (top 3)</th>
          </tr>
        </thead>
        @for (g of grupos(); track g.video.id) {
          <tbody>
            <tr class="video">
              <td [attr.colspan]="totalColunas()">
                <a class="titulo" [href]="g.video.link">{{ g.video.titulo }}</a>
                <span>
                  ID {{ g.video.videoId }} · Postagem {{ dataUtc(g.video.dtPostagem) | date: 'dd/MM/yyyy' }} · Tempo
                  {{ fmtTempo(g.video.duracaoSegundos) }}
                </span>
              </td>
            </tr>
            @for (c of g.coletas; track $index) {
              <tr [class.atual]="$first">
                <td class="texto">{{ dataUtc(c.dtColeta) | date: 'dd/MM/yy HH:mm' }}</td>
                <td>{{ fmtNumero(c.visualizacoes) }}</td>
                <td>{{ fmtDecimal(c.horasExibicao) }}</td>
                <td>{{ fmtNumero(c.inscritosGanhos) }}</td>
                <td>{{ fmtCompacto(c.impressoes) }}</td>
                @if (!shorts()) {
                  <td>{{ fmtPercentual(c.taxaCliques) }}</td>
                }
                <td class="texto top">
                  @for (p of c.origensTrafego; track $index) {
                    <div>{{ p.nome }} {{ fmtPercentual(p.percentual) }}</div>
                  } @empty { — }
                </td>
                <td>{{ fmtTempo(c.duracaoMediaSegundos) }}</td>
                <td>{{ fmtPercentual(c.retencaoTotal) }}</td>
                @if (!shorts()) {
                  <td>{{ fmtPercentual(c.retencao30s) }}</td>
                }
                <td>{{ fmtPercentual(c.porcentagemMediaVisualizada) }}</td>
                @if (shorts()) {
                  <td>{{ fmtPercentual(c.percentualContinuaram) }} × {{ fmtPercentual(c.percentualIgnoraram) }}</td>
                }
                <td class="texto top">
                  @for (p of c.dispositivos; track $index) {
                    <div>{{ p.nome }} {{ fmtPercentual(p.percentual) }}</div>
                  } @empty { — }
                </td>
              </tr>
            } @empty {
              <tr><td class="texto" [attr.colspan]="totalColunas()">Nenhuma coleta registrada.</td></tr>
            }
          </tbody>
        }
      </table>
    </section>
  `,
  styles: [`
    :host { display: block; color: #1f2933; }
    h1 { margin: 0; font-size: 12pt; font-weight: 700; }
    p { margin: 2pt 0 6pt; font-size: 7pt; color: #52606d; }
    table { width: 100%; border-collapse: collapse; font-size: 6.5pt; line-height: 1.25; font-variant-numeric: tabular-nums; }
    /* O cabeçalho se repete em cada página e um vídeo nunca é dividido entre duas */
    thead { display: table-header-group; }
    tbody { break-inside: avoid; }
    th, td { padding: 2pt 3pt; text-align: right; vertical-align: top; white-space: nowrap; border-bottom: 0.5pt solid #d9dee3; }
    th { white-space: normal; vertical-align: bottom; font-weight: 700; color: #52606d; border-bottom: 1pt solid #9aa5b1; }
    .texto { text-align: left; }
    .top { white-space: normal; font-size: 6pt; }
    .video td { padding-top: 4pt; text-align: left; white-space: normal; background: #eef1f4; }
    .titulo { display: block; font-size: 7.5pt; font-weight: 700; color: #1f2933; text-decoration: none; }
    .video span { color: #52606d; }
    .atual td { font-weight: 600; }
  `],
})
export class YtRelatorioComponent {
  readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly grupos = input.required<GrupoColetas[]>();
  readonly canal = input.required<string>();
  readonly shorts = input(false);

  readonly totalColunas = computed(() => (this.shorts() ? 11 : 12));
  readonly geradoEm = new Date();

  readonly fmtNumero = fmtNumero;
  readonly fmtDecimal = fmtDecimal;
  readonly fmtCompacto = fmtCompacto;
  readonly fmtPercentual = fmtPercentual;
  readonly fmtTempo = fmtTempo;
  readonly dataUtc = dataUtc;
}
