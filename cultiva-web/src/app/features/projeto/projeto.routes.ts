import { Routes } from '@angular/router';
import { ProjetoListComponent } from '../../features/projeto/projeto-list.component';
import { ProjetoFormComponent } from '../../features/projeto/projeto-form.component';

export const PROJETO_ROUTES: Routes = [
  { path: '', component: ProjetoListComponent },
  { path: 'novo', component: ProjetoFormComponent },
  { path: 'editar/:id', component: ProjetoFormComponent }
];