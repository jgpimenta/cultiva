import { Routes } from '@angular/router';
import { autenticacaoGuard } from './core/guards/autenticacao.guard';
import { administradorGuard } from './core/guards/administrador.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/login/login.component').then((m) => m.LoginComponent),
  },
  {
    // Telas autenticadas ficam dentro do shell (sidebar + topbar)
    path: '',
    canActivate: [autenticacaoGuard],
    loadComponent: () => import('./layout/shell/shell.component').then((m) => m.ShellComponent),
    children: [
      {
        path: 'projetos',
        loadChildren: () => import('./features/projeto/projeto.routes').then((m) => m.PROJETO_ROUTES),
      },
      {
        path: 'redes-sociais',
        loadChildren: () =>
          import('./features/redes-sociais/redes-sociais.routes').then((m) => m.REDES_SOCIAIS_ROUTES),
      },
      {
        path: 'youtube',
        loadChildren: () => import('./features/youtube/youtube.routes').then((m) => m.YOUTUBE_ROUTES),
      },
      {
        path: 'youtube-canais',
        loadComponent: () =>
          import('./features/youtube-canais/youtube-canais.component').then((m) => m.YoutubeCanaisComponent),
      },
      {
        path: 'studio',
        loadChildren: () => import('./features/studio/studio.routes').then((m) => m.STUDIO_ROUTES),
      },
      {
        path: 'viagens',
        loadChildren: () => import('./features/viagens/viagens.routes').then((m) => m.VIAGENS_ROUTES),
      },
      {
        path: 'conversor',
        loadComponent: () =>
          import('./features/conversor/conversor-pagina.component').then((m) => m.ConversorPaginaComponent),
      },
      {
        // Cadastro de quem pode entrar no Cultiva: só o superadministrador
        path: 'usuarios',
        canActivate: [administradorGuard],
        loadComponent: () =>
          import('./features/usuarios/usuarios.component').then((m) => m.UsuariosComponent),
      },
      {
        // Cadastro de empresas: só o superadministrador
        path: 'empresas',
        canActivate: [administradorGuard],
        loadChildren: () => import('./features/empresas/empresas.routes').then((m) => m.EMPRESAS_ROUTES),
      },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      { path: '', redirectTo: 'projetos', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: 'login' },
];
