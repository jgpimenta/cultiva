// core/guards/administrador.guard.ts
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AutenticacaoService } from '../services/autenticacao.service';

/** Telas só do superadministrador (ex.: cadastro de usuários). */
export const administradorGuard: CanActivateFn = () => {
  const autenticacaoService = inject(AutenticacaoService);
  const router = inject(Router);

  if (autenticacaoService.ehAdministrador()) {
    return true;
  }

  return router.createUrlTree(['/projetos']);
};
