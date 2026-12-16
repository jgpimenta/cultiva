import { Routes } from '@angular/router';

export const EMPRESAS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./empresa-list.component').then((m) => m.EmpresaListComponent),
  },
  {
    path: 'nova',
    loadComponent: () => import('./empresa-form.component').then((m) => m.EmpresaFormComponent),
  },
  {
    path: 'editar/:id',
    loadComponent: () => import('./empresa-form.component').then((m) => m.EmpresaFormComponent),
  },
];
