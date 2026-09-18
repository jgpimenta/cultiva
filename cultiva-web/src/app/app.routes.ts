// app.routes.ts
import { Routes } from '@angular/router';
import { autenticacaoGuard } from './core/guards/autenticacao.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/login/login.component').then(m => m.LoginComponent) },
  {
    path: 'dashboard',
    canActivate: [autenticacaoGuard],
    loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent)
  },
  {
    path: 'redes-sociais',
    canActivate: [autenticacaoGuard],
    loadChildren: () => import('./features/redes-sociais/redes-sociais.routes').then(m => m.REDES_SOCIAIS_ROUTES)
  },
  {
    path: 'projetos',
    canActivate: [autenticacaoGuard],
    loadChildren: () => import('./features/projeto/projeto.routes').then(m => m.PROJETO_ROUTES)
  },
  { path: '', redirectTo: 'login', pathMatch: 'full' }
];