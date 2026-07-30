// core/services/http-token.interceptor.ts
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AutenticacaoService } from './autenticacao.service';

export const tokenInterceptor: HttpInterceptorFn = (req, next) => {
  const autenticacaoService = inject(AutenticacaoService);
  const token = autenticacaoService.obterToken();

  if (token) {
    const reqClonada = req.clone({
      setHeaders: { Authorization: `Bearer ${token}` }
    });
    return next(reqClonada);
  }

  return next(req);
};