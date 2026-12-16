import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { YoutubeEstado } from './youtube-estado';
import { YtDestaquesComponent } from './youtube-componentes';
import { YtTabelaComponent } from './youtube-tabela.component';
import { Indicador, fmtCompacto, fmtNumero, fmtPercentual, montarDestaques } from './youtube-utils';

/** Tela dos vídeos longos: destaques (melhor e pior) e tabela com os indicadores. */
@Component({
  selector: 'app-youtube-longos',
  standalone: true,
  imports: [YtDestaquesComponent, YtTabelaComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (estado.projetoId(); as projetoId) {
      <app-yt-destaques [melhores]="destaques().melhores" [piores]="destaques().piores" [mostrarData]="true" />
      <app-yt-tabela [videos]="estado.longos()" [projetoId]="projetoId" />
    }
  `,
})
export class YoutubeLongosComponent {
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
      rotuloMelhor: 'Maior CTR', rotuloPior: 'Menor CTR', icone: 'ads_click',
      valor: (v) => v.taxaCliques, formatar: fmtPercentual,
    },
    {
      rotuloMelhor: 'Maior % visualizada', rotuloPior: 'Menor % visualizada', icone: 'percent',
      valor: (v) => v.porcentagemMediaVisualizada, formatar: fmtPercentual,
    },
    {
      rotuloMelhor: 'Maior retenção em 30s', rotuloPior: 'Menor retenção em 30s', icone: 'timer',
      valor: (v) => v.retencao30s, formatar: fmtPercentual,
    },
  ];

  readonly destaques = computed(() => montarDestaques(this.estado.longos(), this.indicadores));
}
