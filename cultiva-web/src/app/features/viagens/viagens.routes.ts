import { Routes } from '@angular/router';
import { PROVIDERS_DATA_BR } from './viagem-utils';

export const VIAGENS_ROUTES: Routes = [
  {
    // Datas digitadas como dd/MM/aaaa em todas as telas de viagens
    path: '',
    providers: PROVIDERS_DATA_BR,
    children: [
      {
        path: '',
        loadComponent: () => import('./viagem-list.component').then((m) => m.ViagemListComponent),
      },
      {
        path: 'nova',
        loadComponent: () => import('./viagem-form.component').then((m) => m.ViagemFormComponent),
      },
      {
        path: 'editar/:id',
        loadComponent: () => import('./viagem-form.component').then((m) => m.ViagemFormComponent),
      },
      {
        // Antes de ':id', para não ser confundida com o detalhe
        path: 'comparativo',
        loadComponent: () => import('./viagem-comparativo.component').then((m) => m.ViagemComparativoComponent),
      },
      {
        path: ':id',
        loadComponent: () => import('./viagem-detalhe.component').then((m) => m.ViagemDetalheComponent),
      },
    ],
  },
];
