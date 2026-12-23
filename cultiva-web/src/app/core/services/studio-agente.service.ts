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

export interface ArquivoLocal extends PastaLocal {
  tamanho: number;
  modificadoEm: string;
}

/**
 * Agente local do Studio (http://localhost:5180, no mesmo PC do navegador):
 * situação do agente e escolha do áudio que será transcrito.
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

  /** Pastas e arquivos de áudio ou vídeo; sem raiz, as unidades do PC. */
  listarPastas(raiz: string | null): Observable<{ pastas: PastaLocal[]; arquivos: ArquivoLocal[] }> {
    const q = raiz ? `?raiz=${encodeURIComponent(raiz)}` : '';
    return this.http.get<{ pastas: PastaLocal[]; arquivos: ArquivoLocal[] }>(`${this.baseUrl}/pastas${q}`).pipe(
      timeout(5000),
      map((r) => ({ pastas: r.pastas ?? [], arquivos: r.arquivos ?? [] })),
    );
  }

  ngOnDestroy(): void {
    if (this.timer) clearInterval(this.timer);
  }
}
