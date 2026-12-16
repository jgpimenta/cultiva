import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { YoutubeVideo } from '../../core/models/youtube.model';
import { YtHistoricoComponent } from './youtube-componentes';
import { SoNoComputadorComponent } from '../../shared/ui/cv-ui';
import {
  ChaveOrdem,
  dataUtc,
  fmtCompacto,
  fmtDecimal,
  fmtNumero,
  fmtPercentual,
  fmtTempo,
  fmtTop,
  ordenar,
} from './youtube-utils';

interface Coluna {
  chave: ChaveOrdem;
  rotulo: string;
  titulo: string;
  /** Só na tela de Shorts. */
  somenteShorts?: boolean;
  /** Só na tela de vídeos longos. */
  somenteLongos?: boolean;
  /** Coluna de texto (alinhada à esquerda, sem ordenação numérica). */
  texto?: boolean;
}

/**
 * Tabela de vídeos com todos os indicadores numa única linha por vídeo.
 * Clique na linha para ver o histórico de coletas do vídeo.
 */
@Component({
  selector: 'app-yt-tabela',
  standalone: true,
  imports: [DatePipe, MatIconModule, YtHistoricoComponent, SoNoComputadorComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './youtube-tabela.component.html',
  styleUrl: './youtube-tabela.component.scss',
})
export class YtTabelaComponent {
  readonly videos = input.required<YoutubeVideo[]>();
  readonly projetoId = input.required<string>();
  readonly shorts = input(false);

  readonly ordem = signal<{ chave: ChaveOrdem; crescente: boolean }>({ chave: 'dtPostagem', crescente: false });
  readonly aberto = signal<string | null>(null);

  private readonly todasColunas: Coluna[] = [
    { chave: 'videoId', rotulo: 'ID', titulo: 'ID do vídeo (abre o link completo)', texto: true },
    { chave: 'titulo', rotulo: 'Título', titulo: 'Título', texto: true },
    { chave: 'dtPostagem', rotulo: 'Postagem', titulo: 'Data de postagem' },
    { chave: 'duracaoSegundos', rotulo: 'Tempo', titulo: 'Duração do vídeo' },
    { chave: 'visualizacoes', rotulo: 'Views', titulo: 'Visualizações' },
    { chave: 'horasExibicao', rotulo: 'Horas', titulo: 'Horas de exibição' },
    { chave: 'inscritosGanhos', rotulo: 'Inscr.', titulo: 'Inscritos ganhos' },
    { chave: 'impressoes', rotulo: 'Impr.', titulo: 'Impressões' },
    { chave: 'taxaCliques', rotulo: 'CTR', titulo: 'Taxa de cliques das impressões', somenteLongos: true },
    { chave: 'origensTrafego', rotulo: 'Como acharam (top 3)', titulo: 'Como os espectadores acharam esse vídeo (3 primeiras origens)', texto: true },
    { chave: 'duracaoMediaSegundos', rotulo: 'Dur. média', titulo: 'Duração média da visualização' },
    { chave: 'retencaoTotal', rotulo: 'Ret. total', titulo: 'Retenção total: % do público que chegou ao fim' },
    { chave: 'retencao30s', rotulo: 'Ret. 30s', titulo: 'Retenção nos primeiros 30 segundos', somenteLongos: true },
    { chave: 'porcentagemMediaVisualizada', rotulo: '% vista', titulo: 'Porcentagem de visualização média' },
    { chave: 'percentualContinuaram', rotulo: 'Continuaram × ignoraram', titulo: 'Engajamento dos espectadores: continuaram assistindo × ignoraram (deslizaram)', somenteShorts: true },
    { chave: 'dispositivos', rotulo: 'Dispositivos (top 3)', titulo: 'Dispositivos (3 primeiros)', texto: true },
  ];

  readonly colunas = computed(() =>
    this.todasColunas.filter((c) => (this.shorts() ? !c.somenteLongos : !c.somenteShorts)),
  );

  readonly linhas = computed(() => {
    const { chave, crescente } = this.ordem();
    return ordenar(this.videos(), chave, crescente);
  });

  readonly fmtNumero = fmtNumero;
  readonly fmtCompacto = fmtCompacto;
  readonly fmtDecimal = fmtDecimal;
  readonly fmtPercentual = fmtPercentual;
  readonly fmtTempo = fmtTempo;
  readonly fmtTop = fmtTop;
  readonly dataUtc = dataUtc;

  ordenarPor(coluna: Coluna): void {
    if (coluna.chave === 'origensTrafego' || coluna.chave === 'dispositivos') return;
    const atual = this.ordem();
    this.ordem.set(
      atual.chave === coluna.chave
        ? { chave: coluna.chave, crescente: !atual.crescente }
        : { chave: coluna.chave, crescente: !!coluna.texto },
    );
  }

  /** Celular: colunas que dá para usar no seletor de ordem (as de texto livre ficam de fora). */
  readonly colunasOrdenaveis = computed(() =>
    this.colunas().filter((c) => c.chave !== 'origensTrafego' && c.chave !== 'dispositivos' && c.chave !== 'videoId'),
  );

  ordenarCelular(chave: string): void {
    const coluna = this.colunas().find((c) => c.chave === chave);
    if (coluna) {
      this.ordem.set({ chave: coluna.chave, crescente: !!coluna.texto });
    }
  }

  inverterOrdem(): void {
    this.ordem.update((o) => ({ ...o, crescente: !o.crescente }));
  }

  alternar(video: YoutubeVideo): void {
    this.aberto.set(this.aberto() === video.id ? null : video.id);
  }
}
