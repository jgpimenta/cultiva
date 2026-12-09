import { Routes } from '@angular/router';
import { autenticacaoGuard } from './core/guards/autenticacao.guard';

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
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      { path: '', redirectTo: 'projetos', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: 'login' },
];
