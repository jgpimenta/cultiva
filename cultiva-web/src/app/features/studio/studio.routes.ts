import { Routes } from '@angular/router';
import { PROVIDERS_DATA_BR } from '../viagens/viagem-utils';

export const STUDIO_ROUTES: Routes = [
  {
    // Datas digitadas como dd/MM/aaaa
    path: '',
    providers: PROVIDERS_DATA_BR,
    children: [
      {
        path: '',
        loadComponent: () => import('./studio-ideias.component').then((m) => m.StudioIdeiasComponent),
      },
      {
        path: 'configuracao',
        loadComponent: () => import('./studio-configuracao.component').then((m) => m.StudioConfiguracaoComponent),
      },
      {
        path: 'ideias/nova',
        loadComponent: () => import('./studio-ideia-form.component').then((m) => m.StudioIdeiaFormComponent),
      },
      {
        path: 'ideias/editar/:id',
        loadComponent: () => import('./studio-ideia-form.component').then((m) => m.StudioIdeiaFormComponent),
      },
      {
        path: 'ideias/:id',
        loadComponent: () => import('./studio-ideia-detalhe.component').then((m) => m.StudioIdeiaDetalheComponent),
      },
      {
        path: 'videos/:id',
        loadComponent: () => import('./studio-video.component').then((m) => m.StudioVideoComponent),
      },
    ],
  },
];
