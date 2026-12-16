import { Routes } from '@angular/router';
import { YoutubePaginaComponent } from './youtube-pagina.component';
import { YoutubeLongosComponent } from './youtube-longos.component';
import { YoutubeShortsComponent } from './youtube-shorts.component';

export const YOUTUBE_ROUTES: Routes = [
  { path: '', component: YoutubePaginaComponent },
  {
    path: ':projetoId',
    component: YoutubePaginaComponent,
    children: [
      { path: '', redirectTo: 'longos', pathMatch: 'full' },
      { path: 'longos', component: YoutubeLongosComponent },
      { path: 'shorts', component: YoutubeShortsComponent },
    ],
  },
];
