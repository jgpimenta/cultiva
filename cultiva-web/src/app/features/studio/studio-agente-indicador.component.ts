import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { StudioAgenteService } from '../../core/services/studio-agente.service';

/** Pílula "Agente conectado / desligado" (testa http://localhost:5180 a cada 10 s). */
@Component({
  selector: 'app-studio-agente-indicador',
  standalone: true,
  imports: [RouterLink, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a class="agente" [class]="'agente ' + estado().classe" routerLink="/studio/configuracao" [title]="estado().dica">
      <span class="ponto"></span>
      <span>{{ estado().texto }}</span>
    </a>
  `,
  styles: [`
    .agente {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 4px 12px;
      border-radius: var(--cv-radius-pill);
      border: 1px solid var(--cv-border);
      background: var(--cv-surface);
      font-size: 12px;
      font-weight: 600;
      color: var(--cv-text-muted);
      text-decoration: none;
      white-space: nowrap;
      align-self: center;
    }
    .ponto {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: var(--cv-neutral);
    }
    .ok .ponto { background: var(--cv-success); }
    .ocupado .ponto { background: var(--cv-warning); animation: pulsar 1.2s infinite; }
    .alerta .ponto { background: var(--cv-warning); }
    .off .ponto { background: var(--cv-danger); }
    @keyframes pulsar { 50% { opacity: 0.35; } }
  `],
})
export class StudioAgenteIndicadorComponent implements OnInit, OnDestroy {
  private readonly agente = inject(StudioAgenteService);

  readonly estado = computed(() => {
    const s = this.agente.saude();
    if (s === null) return { classe: '', texto: 'Agente...', dica: 'Procurando o agente neste PC' };
    if (s === false)
      return { classe: 'off', texto: 'Agente desligado', dica: 'O agente do Studio não respondeu neste PC. Clique para ver como instalar.' };
    if (!s.conectado) return { classe: 'alerta', texto: 'Agente sem conexão', dica: s.status };
    if (s.ocupado) return { classe: 'ocupado', texto: 'Agente trabalhando', dica: s.status };
    return { classe: 'ok', texto: 'Agente conectado', dica: `Versão ${s.versao}` };
  });

  ngOnInit(): void {
    this.agente.acompanhar();
  }

  ngOnDestroy(): void {
    this.agente.parar();
  }
}
