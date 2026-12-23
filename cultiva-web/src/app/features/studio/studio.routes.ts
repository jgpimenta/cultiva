import { Routes } from '@angular/router';
import { PROVIDERS_DATA_BR } from '../viagens/viagem-utils';

export const STUDIO_ROUTES: Routes = [
  {
    path: '',
    providers: PROVIDERS_DATA_BR, // datas digitadas como dd/mm/aaaa
    children: [
      {
        path: '',
        loadComponent: () => import('./studio-quadro.component').then((m) => m.StudioQuadroComponent),
      },
      {
        path: 'configuracao',
        loadComponent: () => import('./studio-configuracao.component').then((m) => m.StudioConfiguracaoComponent),
      },
      {
        path: 'workflow',
        loadComponent: () => import('./studio-workflow.component').then((m) => m.StudioWorkflowComponent),
      },
      {
        path: 'videos/:id',
        loadComponent: () => import('./studio-producao.component').then((m) => m.StudioProducaoComponent),
      },
    ],
  },
];
