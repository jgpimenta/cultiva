// core/services/http-token.interceptor.ts
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AutenticacaoService } from './autenticacao.service';

export const tokenInterceptor: HttpInterceptorFn = (req, next) => {
  const autenticacaoService = inject(AutenticacaoService);
  const router = inject(Router);
  const token = autenticacaoService.obterToken();

  const requisicao = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(requisicao).pipe(
    catchError((erro: HttpErrorResponse) => {
      // 401 numa chamada autenticada = sessão encerrada no servidor (saiu em outro lugar,
      // foi desativado ou o perfil mudou). Limpa tudo e volta para o login.
      const ehLogin = req.url.includes('/autenticacao/cadastro/') || req.url.includes('/autenticacao/login/');
      if (erro.status === 401 && token && !ehLogin) {
        autenticacaoService.limparSessao();
        router.navigate(['/login'], { queryParams: { motivo: 'sessao' } });
      }
      return throwError(() => erro);
    })
  );
};
