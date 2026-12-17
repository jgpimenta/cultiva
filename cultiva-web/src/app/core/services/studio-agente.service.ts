import { Injectable, OnDestroy, inject, signal } from '@angular/core';
import { HttpBackend, HttpClient } from '@angular/common/http';
import { Observable, catchError, map, of, timeout } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface AgenteSaude {
  ok: boolean;
  versao: string;
  conectado: boolean;
  ocupado: boolean;
  status: string;
}

export interface PastaLocal {
  nome: string;
  caminho: string;
}

/**
 * Agente local do Studio (http://localhost:5180, no mesmo PC do navegador):
 * player dos proxies, capas, "abrir pasta" e navegação de pastas.
 */
@Injectable({ providedIn: 'root' })
export class StudioAgenteService implements OnDestroy {
  /** Sem interceptores: o token de login do Cultiva nunca vai para o agente local. */
  private readonly http = new HttpClient(inject(HttpBackend));
  readonly baseUrl = environment.agenteUrl;

  /** null = ainda não testado; false = desligado ou outro PC. */
  readonly saude = signal<AgenteSaude | null | false>(null);

  private timer: ReturnType<typeof setInterval> | null = null;
  private usuarios = 0;

  /** Começa a testar o agente a cada 10 s (chame parar() no ngOnDestroy). */
  acompanhar(): void {
    this.usuarios++;
    if (this.timer) return;
    this.verificar();
    this.timer = setInterval(() => this.verificar(), 10_000);
  }

  parar(): void {
    this.usuarios = Math.max(0, this.usuarios - 1);
    if (this.usuarios === 0 && this.timer) {
      clearInterval(this.timer);
      this.timer = null;
    }
  }

  verificar(): void {
    this.http
      .get<AgenteSaude>(`${this.baseUrl}/saude`)
      .pipe(
        timeout(3000),
        catchError(() => of(false as const)),
      )
      .subscribe((s) => this.saude.set(s));
  }

  urlProxy(clipeId: string): string {
    return `${this.baseUrl}/proxy/${clipeId}`;
  }

  urlCapa(clipeId: string): string {
    return `${this.baseUrl}/capa/${clipeId}`;
  }

  abrirPasta(caminho: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/abrir-pasta`, { caminho });
  }

  listarPastas(raiz: string | null): Observable<{ pastas: PastaLocal[]; videos: number }> {
    const q = raiz ? `?raiz=${encodeURIComponent(raiz)}` : '';
    return this.http.get<{ pastas: PastaLocal[]; videos: number }>(`${this.baseUrl}/pastas${q}`).pipe(
      timeout(5000),
      map((r) => ({ pastas: r.pastas ?? [], videos: r.videos ?? 0 })),
    );
  }

  ngOnDestroy(): void {
    if (this.timer) clearInterval(this.timer);
  }
}
