import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { AutenticacaoService } from '../../core/services/autenticacao.service';

interface ItemMenu {
  nome: string;
  icone: string;
  rota: string;
  /** false = ainda não existe a tela; aparece no menu como "em breve" e não navega. */
  disponivel: boolean;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="shell" [class.recolhido]="recolhido()">
      <aside class="sidebar">
        <div class="marca">
          <img src="brand/cultiva_logo_branca.png" alt="Cultiva" />
        </div>

        <nav class="menu">
          <span class="grupo">Módulos</span>

          @for (item of menu; track item.rota) {
            @if (item.disponivel) {
              <a class="item" [routerLink]="item.rota" routerLinkActive="ativo" [title]="item.nome">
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
          <button type="button" class="icone" title="Recolher menu" (click)="alternarMenu()">
            <mat-icon>menu</mat-icon>
          </button>

          <label class="busca">
            <mat-icon>search</mat-icon>
            <input type="search" placeholder="Buscar..." />
          </label>

          <span class="espaco"></span>

          <button type="button" class="icone" title="Notificações">
            <mat-icon>notifications</mat-icon>
          </button>
          <span class="avatar" title="Usuário">CV</span>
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
  `],
})
export class ShellComponent {
  private readonly auth = inject(AutenticacaoService);
  private readonly router = inject(Router);

  readonly recolhido = signal(false);

  /** Ordem do menu: Projetos, Redes Sociais, Gestão de Viagens e Comparativo. */
  readonly menu: ItemMenu[] = [
    { nome: 'Projetos', icone: 'folder', rota: '/projetos', disponivel: true },
    { nome: 'Redes Sociais', icone: 'share', rota: '/redes-sociais', disponivel: true },
    { nome: 'Gestão de Viagens', icone: 'flight', rota: '/viagens', disponivel: false },
    { nome: 'Comparativo', icone: 'compare_arrows', rota: '/viagens/comparativo', disponivel: false },
  ];

  alternarMenu(): void {
    this.recolhido.update((valor) => !valor);
  }

  sair(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
