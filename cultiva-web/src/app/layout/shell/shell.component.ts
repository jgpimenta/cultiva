import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs';
import { MatIconModule } from '@angular/material/icon';
import { AutenticacaoService } from '../../core/services/autenticacao.service';
import { ConversorMoedasComponent } from '../../features/conversor/conversor-moedas.component';

interface ItemMenu {
  nome: string;
  icone: string;
  rota: string;
  /** false = ainda não existe a tela; aparece no menu como "em breve" e não navega. */
  disponivel: boolean;
  /** Só aparece para o superadministrador. */
  somenteAdministrador?: boolean;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, MatIconModule, ConversorMoedasComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="shell" [class.recolhido]="recolhido()" [class.menu-aberto]="menuAberto()">
      <div class="fundo" (click)="fecharMenu()"></div>

      <aside class="sidebar">
        <div class="marca">
          <img src="brand/cultiva_logo_branca.png" alt="Cultiva" />
        </div>

        <nav class="menu">
          <span class="grupo">Módulos</span>

          @for (item of menuVisivel; track item.rota) {
            @if (item.disponivel) {
              <a class="item" [routerLink]="item.rota" [class.ativo]="estaAtivo(item, urlAtual())" [title]="item.nome" (click)="fecharMenu()">
                <mat-icon>{{ item.icone }}</mat-icon>
                <span class="texto">{{ item.nome }}</span>
              </a>
            } @else {
              <span class="item desabilitado" [title]="item.nome + ' (em breve)'">
                <mat-icon>{{ item.icone }}</mat-icon>
                <span class="texto">{{ item.nome }}</span>
                <em class="breve">em breve</em>
              </span>
            }
          }
        </nav>

        <div class="rodape">
          <button type="button" class="item" title="Sair" (click)="sair()">
            <mat-icon>logout</mat-icon>
            <span class="texto">Sair</span>
          </button>
        </div>
      </aside>

      <div class="conteudo">
        <header class="topo">
          <button type="button" class="icone" title="Menu" aria-label="Abrir ou recolher o menu" (click)="alternarMenu()">
            <mat-icon>menu</mat-icon>
          </button>

          <a class="marca-topo" routerLink="/projetos" aria-label="Cultiva">
            <img src="brand/cultiva_logo_verde.png" alt="Cultiva" />
          </a>

          <label class="busca">
            <mat-icon>search</mat-icon>
            <input type="search" placeholder="Buscar..." />
          </label>

          <span class="espaco"></span>

          <div class="conversor">
            <button
              type="button"
              class="icone"
              [class.aberto]="conversorAberto()"
              title="Cotação rápida"
              aria-label="Abrir o conversor de moedas"
              (click)="conversorAberto.set(!conversorAberto())"
            >
              <mat-icon>currency_exchange</mat-icon>
            </button>
            @if (conversorAberto()) {
              <div class="conversor-fundo" (click)="conversorAberto.set(false)"></div>
              <div class="conversor-painel" role="dialog" aria-label="Cotação rápida">
                <div class="conversor-topo">
                  <strong>Cotação rápida</strong>
                  <a routerLink="/conversor" (click)="conversorAberto.set(false)">Abrir tela</a>
                </div>
                <app-conversor-moedas [compacto]="true" />
              </div>
            }
          </div>

          <button type="button" class="icone notificacoes" title="Notificações">
            <mat-icon>notifications</mat-icon>
          </button>
          <span class="avatar" [title]="usuario?.nome + ' · ' + usuario?.email">{{ iniciais }}</span>
        </header>

        <main class="area">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
  styles: [`
    :host {
      display: block;
      min-height: 100vh;
    }
    .shell {
      display: flex;
      min-height: 100vh;
    }

    /* Sidebar */
    .sidebar {
      position: sticky;
      top: 0;
      height: 100vh;
      width: var(--cv-sidebar-width);
      flex-shrink: 0;
      box-sizing: border-box;
      display: flex;
      flex-direction: column;
      padding: var(--cv-space-4) var(--cv-space-3);
      background: var(--cv-sidebar-bg);
      color: var(--cv-sidebar-text);
      transition: width 0.2s ease;
    }
    .marca {
      padding: var(--cv-space-2) var(--cv-space-2) var(--cv-space-5);
    }
    .marca img {
      display: block;
      width: 120px;
      margin: 0 auto;
    }
    .grupo {
      padding: var(--cv-space-2) var(--cv-space-3);
      font-size: 11px;
      font-weight: 600;
      letter-spacing: 0.08em;
      text-transform: uppercase;
      color: #6b7280;
    }
    .menu {
      display: flex;
      flex-direction: column;
      gap: 2px;
      flex: 1;
    }
    .item {
      display: flex;
      align-items: center;
      gap: var(--cv-space-3);
      width: 100%;
      box-sizing: border-box;
      padding: 9px 12px;
      border: 0;
      border-radius: var(--cv-radius-md);
      background: none;
      color: var(--cv-sidebar-text);
      font: inherit;
      text-align: left;
      text-decoration: none;
      white-space: nowrap;
      cursor: pointer;
    }
    .item:hover {
      background: var(--cv-sidebar-hover);
      color: var(--cv-sidebar-text-strong);
    }
    .item.ativo {
      background: var(--cv-sidebar-active-bg);
      color: var(--cv-sidebar-active);
    }
    .item.desabilitado {
      opacity: 0.55;
      cursor: not-allowed;
    }
    .item.desabilitado:hover {
      background: none;
      color: var(--cv-sidebar-text);
    }
    .item mat-icon {
      width: 20px;
      height: 20px;
      font-size: 20px;
    }
    .breve {
      margin-left: auto;
      font-size: 10px;
      font-style: normal;
      letter-spacing: 0.05em;
      text-transform: uppercase;
      color: #6b7280;
    }
    .rodape {
      padding-top: var(--cv-space-3);
      border-top: 1px solid #1f2430;
    }

    /* Área principal */
    .conteudo {
      flex: 1;
      min-width: 0;
      display: flex;
      flex-direction: column;
    }
    .topo {
      position: sticky;
      top: 0;
      z-index: 5;
      display: flex;
      align-items: center;
      gap: var(--cv-space-3);
      height: var(--cv-header-height);
      box-sizing: border-box;
      padding: 0 var(--cv-space-5);
      background: var(--cv-surface);
      border-bottom: 1px solid var(--cv-border);
    }
    .busca {
      display: flex;
      align-items: center;
      gap: var(--cv-space-2);
      width: 320px;
      max-width: 100%;
      padding: 8px 12px;
      box-sizing: border-box;
      border: 1px solid var(--cv-border);
      border-radius: var(--cv-radius-md);
      background: var(--cv-bg);
      color: var(--cv-text-muted);
    }
    .busca input {
      width: 100%;
      border: 0;
      outline: 0;
      background: transparent;
      color: var(--cv-text);
      font: inherit;
    }
    .espaco {
      flex: 1;
    }
    .icone {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 36px;
      height: 36px;
      border: 1px solid var(--cv-border);
      border-radius: var(--cv-radius-md);
      background: var(--cv-surface);
      color: var(--cv-text-muted);
      cursor: pointer;
    }
    .icone:hover {
      background: var(--cv-surface-muted);
      color: var(--cv-text);
    }
    .icone.aberto {
      background: var(--cv-primary-soft);
      color: var(--cv-primary-hover);
    }

    /* Conversor de moedas (painel do topo) */
    .conversor {
      position: relative;
    }
    .conversor-fundo {
      position: fixed;
      inset: 0;
      z-index: 9;
    }
    .conversor-painel {
      position: absolute;
      top: calc(100% + 8px);
      right: 0;
      z-index: 10;
      width: 380px;
      max-width: calc(100vw - 24px);
      max-height: calc(100dvh - var(--cv-header-height) - 24px);
      overflow-y: auto;
      box-sizing: border-box;
      padding: var(--cv-space-4);
      background: var(--cv-surface);
      border: 1px solid var(--cv-border);
      border-radius: var(--cv-radius-lg, 12px);
      box-shadow: 0 12px 32px rgba(0, 0, 0, 0.15);
    }
    .conversor-topo {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: var(--cv-space-3);
    }
    .conversor-topo a {
      font-size: 13px;
      color: var(--cv-primary-hover);
      text-decoration: none;
    }
    .conversor-topo a:hover {
      text-decoration: underline;
    }
    @media (max-width: 600px) {
      .conversor {
        position: static;
      }
      .conversor-painel {
        position: fixed;
        top: calc(var(--cv-header-height) + 8px);
        left: 12px;
        right: 12px;
        width: auto;
        max-width: none;
      }
    }

    .avatar {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 36px;
      height: 36px;
      border-radius: 50%;
      background: var(--cv-primary-soft);
      color: var(--cv-primary-hover);
      font-size: 13px;
      font-weight: 600;
    }
    .area {
      box-sizing: border-box;
      padding: var(--cv-space-5);
    }

    /* Sidebar recolhida: só ícones */
    .shell.recolhido .sidebar {
      width: var(--cv-sidebar-collapsed);
    }
    .shell.recolhido .texto,
    .shell.recolhido .breve,
    .shell.recolhido .grupo,
    .shell.recolhido .marca img {
      display: none;
    }

    /* Fundo escuro atrás da gaveta (só no celular/tablet) */
    .fundo {
      display: none;
    }

    /* Celular e tablet: o menu vira uma gaveta que abre por cima do conteúdo */
    @media (max-width: 900px) {
      .sidebar,
      .shell.recolhido .sidebar {
        position: fixed;
        left: 0;
        z-index: 20;
        width: var(--cv-sidebar-width);
        max-width: 85vw;
        height: 100dvh;
        overflow-y: auto;
        transform: translateX(-100%);
        transition: transform 0.2s ease;
      }
      .shell.menu-aberto .sidebar {
        transform: translateX(0);
        box-shadow: 0 0 24px rgba(0, 0, 0, 0.3);
      }
      .shell.recolhido .texto,
      .shell.recolhido .grupo,
      .shell.recolhido .breve {
        display: inline;
      }
      .shell.recolhido .marca img {
        display: block;
      }
      .shell.menu-aberto .fundo {
        display: block;
        position: fixed;
        inset: 0;
        z-index: 15;
        background: rgba(0, 0, 0, 0.4);
      }
      .busca {
        flex: 1;
        width: auto;
        min-width: 0;
      }
      .espaco {
        display: none;
      }
    }

    /* Logo no topo: só no celular, quando a busca some */
    .marca-topo {
      display: none;
    }
    .marca-topo img {
      display: block;
      height: 26px;
      width: auto;
    }

    @media (max-width: 600px) {
      .topo {
        gap: var(--cv-space-2);
        height: 56px;
        padding: 0 var(--cv-space-3);
      }
      /* A busca e as notificações ainda não funcionam: no celular dão lugar à logo */
      .busca,
      .notificacoes {
        display: none;
      }
      .marca-topo {
        display: inline-flex;
        margin-right: auto;
      }
      .espaco {
        display: none;
      }
      .area {
        padding: var(--cv-space-3);
      }
      .conversor-painel {
        top: 64px;
      }
    }
  `],
})
export class ShellComponent {
  private readonly auth = inject(AutenticacaoService);
  private readonly router = inject(Router);

  /** Desktop: menu mostra só os ícones. */
  readonly recolhido = signal(false);
  /** Celular/tablet: gaveta do menu aberta. */
  readonly menuAberto = signal(false);
  /** Painel do conversor de moedas no topo. */
  readonly conversorAberto = signal(false);

  private readonly telaPequena = window.matchMedia('(max-width: 900px)');

  /** Ordem do menu: Projetos, Redes Sociais, Gestão de Viagens, Comparativo e Conversor de moedas. */
  readonly menu: ItemMenu[] = [
    { nome: 'Projetos', icone: 'folder', rota: '/projetos', disponivel: true },
    { nome: 'Redes Sociais', icone: 'share', rota: '/redes-sociais', disponivel: true },
    { nome: 'YouTube', icone: 'smart_display', rota: '/youtube', disponivel: true },
    { nome: 'Canais YouTube', icone: 'leaderboard', rota: '/youtube-canais', disponivel: true },
    { nome: 'Studio', icone: 'movie_creation', rota: '/studio', disponivel: true },
    { nome: 'Gestão de Viagens', icone: 'flight', rota: '/viagens', disponivel: true },
    { nome: 'Comparativo', icone: 'compare_arrows', rota: '/viagens/comparativo', disponivel: true },
    { nome: 'Cotação rápida', icone: 'currency_exchange', rota: '/conversor', disponivel: true },
    { nome: 'Empresas', icone: 'business', rota: '/empresas', disponivel: true, somenteAdministrador: true },
    { nome: 'Usuários', icone: 'manage_accounts', rota: '/usuarios', disponivel: true, somenteAdministrador: true },
  ];

  /** URL atual, para destacar o item do menu. */
  readonly urlAtual = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );

  /**
   * Item ativo: a URL é a rota dele ou está abaixo dela, e nenhum outro item mais
   * específico combina (ex.: /viagens/comparativo destaca só "Comparativo").
   */
  estaAtivo(item: ItemMenu, url: string): boolean {
    const caminho = url.split(/[?#]/)[0];
    const combina = (rota: string) => caminho === rota || caminho.startsWith(rota + '/');
    return (
      combina(item.rota) &&
      !this.menu.some((outro) => outro.rota.length > item.rota.length && outro.rota.startsWith(item.rota) && combina(outro.rota))
    );
  }

  alternarMenu(): void {
    if (this.telaPequena.matches) {
      this.menuAberto.update((valor) => !valor);
    } else {
      this.recolhido.update((valor) => !valor);
    }
  }

  fecharMenu(): void {
    this.menuAberto.set(false);
  }

  readonly usuario = this.auth.usuarioLogado();

  /** Itens do menu que este usuário enxerga (Empresas e Usuários só para o superadministrador). */
  readonly menuVisivel = this.menu.filter((item) => !item.somenteAdministrador || this.usuario?.administrador);

  /** Iniciais do nome para o avatar do topo (ex.: "Jaime Pimenta" → "JP"). */
  readonly iniciais = (this.usuario?.nome || this.usuario?.email || '?')
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((parte) => parte[0].toUpperCase())
    .join('');

  saindo = false;

  /** Logoff completo: encerra no servidor e no navegador, depois volta ao login. */
  sair(): void {
    if (this.saindo) {
      return;
    }
    this.saindo = true;
    this.auth.logout().subscribe({
      complete: () => this.router.navigate(['/login']),
    });
  }
}
