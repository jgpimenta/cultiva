import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ProjetoService } from '../../core/services/projeto.service';
import { YoutubeService } from '../../core/services/youtube.service';
import { Projeto } from '../../core/models/projeto.model';
import { CV_UI } from '../../shared/ui/cv-ui';
import { YoutubeEstado } from './youtube-estado';
import { INTERVALO_MINIMO_MS, dataUtc, fmtNumero, minutosDesde } from './youtube-utils';

type Tom = 'danger' | 'warning' | 'info' | 'success';

/**
 * Página do YouTube: escolhe o projeto, mostra o canal conectado (inscritos atuais),
 * o botão de buscar dados e as abas de vídeos longos e Shorts.
 */
@Component({
  selector: 'app-youtube-pagina',
  standalone: true,
  imports: [DatePipe, RouterOutlet, RouterLink, RouterLinkActive, MatButtonModule, MatIconModule, ...CV_UI],
  providers: [YoutubeEstado],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './youtube-pagina.component.html',
  styleUrl: './youtube-pagina.component.scss',
})
export class YoutubePaginaComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly projetoService = inject(ProjetoService);
  private readonly api = inject(YoutubeService);
  readonly estado = inject(YoutubeEstado);

  readonly projetos = signal<Projeto[]>([]);
  readonly mensagem = signal<{ texto: string; tom: Tom } | null>(null);
  readonly buscando = signal(false);
  readonly conectando = signal(false);

  readonly projetoId = this.estado.projetoId;
  readonly conta = this.estado.conta;

  readonly ultimaBusca = computed(() => dataUtc(this.conta()?.dtUltimaSincronizacao));
  readonly dtInscritos = computed(() => dataUtc(this.conta()?.dtInscritos));
  readonly fmtNumero = fmtNumero;

  ngOnInit(): void {
    this.projetoService.listar().subscribe({
      next: (lista) => this.projetos.set([...lista].sort((a, b) => a.titulo.localeCompare(b.titulo, 'pt-BR'))),
      error: () => this.projetos.set([]),
    });

    this.route.paramMap.subscribe((params) => {
      const id = params.get('projetoId');
      if (id) {
        this.estado.carregar(id);
      } else {
        this.estado.projetoId.set(null);
      }
    });

    // Volta do Google (conectado=1 ou erro=...)
    const query = this.route.snapshot.queryParamMap;
    if (query.get('conectado')) {
      this.mensagem.set({ texto: 'Conta do YouTube conectada. Clique em "Buscar dados atualizados" para carregar os vídeos.', tom: 'success' });
    } else if (query.get('erro')) {
      this.mensagem.set({ texto: query.get('erro')!, tom: 'danger' });
    }
    if (query.keys.length > 0) {
      this.router.navigate([], { relativeTo: this.route, queryParams: {}, replaceUrl: true });
    }
  }

  escolherProjeto(id: string): void {
    this.mensagem.set(null);
    this.router.navigate(id ? ['/youtube', id, 'longos'] : ['/youtube']);
  }

  conectar(): void {
    const id = this.projetoId();
    if (!id) return;
    this.conectando.set(true);
    this.api.urlConexao(id).subscribe({
      next: ({ url }) => (window.location.href = url),
      error: (e: HttpErrorResponse) => {
        this.conectando.set(false);
        this.mensagem.set({ texto: e.error?.message ?? 'Não foi possível iniciar a conexão com o Google.', tom: 'danger' });
      },
    });
  }

  desconectar(): void {
    const id = this.projetoId();
    if (!id) return;
    if (!confirm('Desconectar a conta do YouTube deste projeto? Os vídeos e o histórico já guardados continuam no sistema.')) return;

    this.api.desconectar(id).subscribe({
      next: () => {
        this.mensagem.set({ texto: 'Conta do YouTube desconectada.', tom: 'info' });
        this.estado.recarregar();
      },
      error: (e: HttpErrorResponse) =>
        this.mensagem.set({ texto: e.error?.message ?? 'Não foi possível desconectar.', tom: 'danger' }),
    });
  }

  buscarDados(): void {
    const id = this.projetoId();
    if (!id || this.buscando()) return;

    // Mesma regra da API: menos de 1 hora desde a última busca não carrega de novo
    const minutos = minutosDesde(this.conta()?.dtUltimaSincronizacao);
    if (minutos !== null && minutos * 60000 < INTERVALO_MINIMO_MS) {
      const faltam = Math.max(1, Math.ceil(INTERVALO_MINIMO_MS / 60000 - minutos));
      this.mensagem.set({
        texto: `Os dados foram buscados há ${Math.max(1, minutos)} minuto(s). Faz menos de uma hora, então ainda não faz sentido carregar novos dados. Tente de novo em ${faltam} minuto(s).`,
        tom: 'warning',
      });
      return;
    }

    this.buscando.set(true);
    this.mensagem.set({ texto: 'Buscando os dados no YouTube... isso pode levar alguns minutos em canais com muitos vídeos.', tom: 'info' });

    this.api.atualizar(id).subscribe({
      next: (r) => {
        this.buscando.set(false);
        const avisos = r.avisos.length > 0 ? ` Alguns dados não vieram do YouTube (veja os avisos).` : '';
        const foraDaLista = r.videosNaoPublicosIgnorados > 0
          ? ` ${r.videosNaoPublicosIgnorados} vídeo(s) não público(s) ficaram de fora${r.videosOcultados > 0 ? ` (${r.videosOcultados} saíram da lista)` : ''}.`
          : '';
        this.mensagem.set({
          texto: `Dados atualizados: ${r.videosNovos} vídeo(s) novo(s) e ${r.videosAtualizados} atualizado(s).${foraDaLista}${avisos}`,
          tom: r.avisos.length > 0 ? 'warning' : 'success',
        });
        this.estado.recarregar();
      },
      error: (e: HttpErrorResponse) => {
        this.buscando.set(false);
        this.mensagem.set({
          texto: e.error?.message ?? 'Não foi possível buscar os dados do YouTube.',
          tom: e.status === 409 ? 'warning' : 'danger',
        });
        if (e.status === 409) this.estado.recarregar();
      },
    });
  }
}
