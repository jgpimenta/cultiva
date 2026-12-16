import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { YoutubeEstado } from './youtube-estado';
import { YtDestaquesComponent } from './youtube-componentes';
import { YtTabelaComponent } from './youtube-tabela.component';
import { Indicador, fmtCompacto, fmtNumero, fmtPercentual, fmtTempo, montarDestaques } from './youtube-utils';

/** Tela dos Shorts: destaques (melhor e pior) e tabela com os indicadores. */
@Component({
  selector: 'app-youtube-shorts',
  standalone: true,
  imports: [YtDestaquesComponent, YtTabelaComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (estado.projetoId(); as projetoId) {
      <app-yt-destaques [melhores]="destaques().melhores" [piores]="destaques().piores" />
      <app-yt-tabela [videos]="estado.shorts()" [projetoId]="projetoId" [shorts]="true" />
    }
  `,
})
export class YoutubeShortsComponent {
  readonly estado = inject(YoutubeEstado);

  private readonly indicadores: Indicador[] = [
    {
      rotuloMelhor: 'Mais views', rotuloPior: 'Menos views', icone: 'visibility',
      valor: (v) => v.visualizacoes, formatar: fmtNumero,
    },
    {
      rotuloMelhor: 'Mais impressões', rotuloPior: 'Menos impressões', icone: 'image',
      valor: (v) => v.impressoes, formatar: fmtCompacto,
    },
    {
      rotuloMelhor: 'Maior visualização média', rotuloPior: 'Menor visualização média', icone: 'timer',
      valor: (v) => v.duracaoMediaSegundos, formatar: fmtTempo,
      detalhe: (v) => `${fmtPercentual(v.porcentagemMediaVisualizada)} do vídeo`,
    },
    {
      rotuloMelhor: 'Mais continuaram assistindo', rotuloPior: 'Menos continuaram (mais ignoraram)', icone: 'swipe',
      valor: (v) => v.percentualContinuaram, formatar: fmtPercentual,
      detalhe: (v) => `${fmtPercentual(v.percentualContinuaram)} continuaram · ${fmtPercentual(v.percentualIgnoraram)} ignoraram`,
    },
  ];

  readonly destaques = computed(() => montarDestaques(this.estado.shorts(), this.indicadores));
}
