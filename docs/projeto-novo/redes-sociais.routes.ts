import { Routes } from '@angular/router';
import { PostagemRedeSocialListComponent } from '../../features/redes-sociais/postagem-rede-social-list.component';
import { PostagemRedeSocialFormComponent } from '../../features/redes-sociais/postagem-rede-social-form.component';

export const REDES_SOCIAIS_ROUTES: Routes = [
  { path: '', component: PostagemRedeSocialListComponent },
  { path: 'nova', component: PostagemRedeSocialFormComponent },
  { path: ':id/editar', component: PostagemRedeSocialFormComponent }
];