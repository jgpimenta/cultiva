import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/** Tons semânticos usados em chips, KPIs, barras e alertas. */
export type CvTone = 'success' | 'warning' | 'danger' | 'info' | 'neutral' | 'purple';

export interface CvOpcao {
  valor: string;
  texto: string;
}

// =============================================================================
// Cabeçalho de página: título, subtítulo e ações à direita
// =============================================================================

@Component({
  selector: 'app-page-header',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="cv-page-header">
      <div>
        <h1>{{ title() }}</h1>
        @if (subtitle()) {
          <p>{{ subtitle() }}</p>
        }
      </div>
      <div class="acoes">
        <ng-content />
      </div>
    </header>
  `,
  styles: [`
    .cv-page-header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: var(--cv-space-4);
      margin-bottom: var(--cv-space-5);
    }
    h1 {
      margin: 0;
      font-size: 24px;
      font-weight: 700;
      letter-spacing: -0.01em;
      color: var(--cv-text);
    }
    p {
      margin: 4px 0 0;
      color: var(--cv-text-muted);
    }
    .acoes {
      display: flex;
      flex-wrap: wrap;
      gap: var(--cv-space-2);
      flex-shrink: 0;
    }
    .acoes:empty {
      display: none;
    }
    /* Celular: título menor, subtítulo em 1 linha e botões ocupando a largura */
    @media (max-width: 640px) {
      .cv-page-header {
        gap: var(--cv-space-3);
        margin-bottom: var(--cv-space-4);
      }
      .cv-page-header > div:first-child {
        min-width: 0;
        width: 100%;
      }
      h1 {
        font-size: 20px;
      }
      p {
        overflow: hidden;
        white-space: nowrap;
        text-overflow: ellipsis;
        font-size: 13px;
      }
      .acoes {
        width: 100%;
        flex-shrink: 1;
      }
      .acoes ::ng-deep > .mat-mdc-button-base:not(.mat-mdc-icon-button),
      .acoes ::ng-deep > label,
      .acoes ::ng-deep > select {
        flex: 1 1 auto;
      }
    }
  `],
})
export class PageHeaderComponent {
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
}

// =============================================================================
// Card de KPI: rótulo, valor grande, subtexto e ícone tingido
// =============================================================================

@Component({
  selector: 'app-kpi-card',
  standalone: true,
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="cv-card kpi">
      <div class="topo">
        <span class="rotulo">{{ label() }}</span>
        <span class="icone" [class]="'icone tom-' + iconTone()">
          <mat-icon>{{ icon() }}</mat-icon>
        </span>
      </div>
      <strong class="valor">{{ value() }}</strong>
      @if (sub()) {
        <span class="sub" [class]="'sub tom-texto-' + subTone()">{{ sub() }}</span>
      }
    </div>
  `,
  styles: [`
    .kpi {
      display: flex;
      flex-direction: column;
      gap: var(--cv-space-2);
      padding: var(--cv-space-4) var(--cv-space-5);
      min-width: 0;
    }
    .topo {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--cv-space-2);
    }
    .rotulo {
      font-size: 13px;
      font-weight: 500;
      color: var(--cv-text-muted);
    }
    .icone {
      width: 36px;
      height: 36px;
      border-radius: var(--cv-radius-md);
      display: inline-flex;
      align-items: center;
      justify-content: center;
    }
    .icone mat-icon {
      font-size: 20px;
      width: 20px;
      height: 20px;
    }
    .valor {
      font-size: 28px;
      font-weight: 700;
      letter-spacing: -0.02em;
      color: var(--cv-text);
    }
    .sub {
      font-size: 12px;
      color: var(--cv-text-muted);
    }
    .tom-success { background: var(--cv-success-soft); color: var(--cv-success-text); }
    .tom-warning { background: var(--cv-warning-soft); color: var(--cv-warning-text); }
    .tom-danger { background: var(--cv-danger-soft); color: var(--cv-danger-text); }
    .tom-info { background: var(--cv-info-soft); color: var(--cv-info-text); }
    .tom-neutral { background: var(--cv-neutral-soft); color: var(--cv-neutral-text); }
    .tom-purple { background: var(--cv-purple-soft); color: var(--cv-purple-text); }
    .tom-texto-success { color: var(--cv-success-text); }
    .tom-texto-danger { color: var(--cv-danger); }
    .tom-texto-neutral { color: var(--cv-text-muted); }

    /* Celular: cartão compacto, só o essencial (rótulo, número e 1 linha de apoio) */
    @media (max-width: 640px) {
      .kpi {
        gap: 2px;
        padding: var(--cv-space-3);
        border-radius: var(--cv-radius-md);
      }
      .rotulo {
        font-size: 12px;
        line-height: 1.3;
      }
      .icone {
        width: 26px;
        height: 26px;
        flex-shrink: 0;
        border-radius: var(--cv-radius-sm);
      }
      .icone mat-icon {
        font-size: 16px;
        width: 16px;
        height: 16px;
      }
      .valor {
        font-size: 20px;
        line-height: 1.25;
        overflow: hidden;
        white-space: nowrap;
        text-overflow: ellipsis;
      }
      .sub {
        font-size: 11px;
        overflow: hidden;
        white-space: nowrap;
        text-overflow: ellipsis;
      }
    }
  `],
})
export class KpiCardComponent {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly icon = input<string>('insights');
  readonly iconTone = input<CvTone>('info');
  readonly sub = input<string>();
  readonly subTone = input<CvTone>('neutral');
}

// =============================================================================
// Chip de status (pílula colorida)
// =============================================================================

@Component({
  selector: 'app-status-chip',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="chip" [class]="'chip tom-' + tone()">{{ label() }}</span>`,
  styles: [`
    .chip {
      display: inline-flex;
      align-items: center;
      padding: 2px 10px;
      border-radius: var(--cv-radius-pill);
      font-size: 12px;
      font-weight: 600;
      white-space: nowrap;
    }
    .tom-success { background: var(--cv-success-soft); color: var(--cv-success-text); }
    .tom-warning { background: var(--cv-warning-soft); color: var(--cv-warning-text); }
    .tom-danger { background: var(--cv-danger-soft); color: var(--cv-danger-text); }
    .tom-info { background: var(--cv-info-soft); color: var(--cv-info-text); }
    .tom-neutral { background: var(--cv-neutral-soft); color: var(--cv-neutral-text); }
    .tom-purple { background: var(--cv-purple-soft); color: var(--cv-purple-text); }
  `],
})
export class StatusChipComponent {
  readonly label = input.required<string>();
  readonly tone = input<CvTone>('neutral');
}

// =============================================================================
// Barra de progresso (0 a 100)
// =============================================================================

@Component({
  selector: 'app-progress-bar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="barra" role="progressbar" [attr.aria-valuenow]="valorLimitado()" aria-valuemin="0" aria-valuemax="100">
      <div class="preenchimento" [class]="'preenchimento tom-' + tone()" [style.width.%]="valorLimitado()"></div>
    </div>
  `,
  styles: [`
    .barra {
      height: 8px;
      border-radius: var(--cv-radius-pill);
      background: var(--cv-surface-muted);
      overflow: hidden;
    }
    .preenchimento {
      height: 100%;
      border-radius: var(--cv-radius-pill);
      transition: width 0.3s ease;
    }
    .tom-success { background: var(--cv-success); }
    .tom-warning { background: var(--cv-warning); }
    .tom-danger { background: var(--cv-danger); }
    .tom-info { background: var(--cv-info); }
    .tom-neutral { background: var(--cv-neutral); }
    .tom-purple { background: var(--cv-purple); }
  `],
})
export class ProgressBarComponent {
  readonly value = input.required<number>();
  readonly tone = input<CvTone>('success');
  readonly valorLimitado = computed(() => Math.min(100, Math.max(0, this.value())));
}

// =============================================================================
// Alerta (erro, aviso, informação ou sucesso)
// =============================================================================

@Component({
  selector: 'app-alert',
  standalone: true,
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="alerta" role="alert" [class]="'alerta tom-' + tone()">
      <mat-icon>{{ icone() }}</mat-icon>
      <span>{{ message() }}</span>
    </div>
  `,
  styles: [`
    .alerta {
      display: flex;
      align-items: center;
      gap: var(--cv-space-2);
      padding: var(--cv-space-3) var(--cv-space-4);
      border-radius: var(--cv-radius-md);
      font-size: 14px;
    }
    .alerta mat-icon {
      font-size: 20px;
      width: 20px;
      height: 20px;
    }
    .tom-danger { background: var(--cv-danger-soft); color: var(--cv-danger-text); }
    .tom-warning { background: var(--cv-warning-soft); color: var(--cv-warning-text); }
    .tom-info { background: var(--cv-info-soft); color: var(--cv-info-text); }
    .tom-success { background: var(--cv-success-soft); color: var(--cv-success-text); }
  `],
})
export class AlertComponent {
  readonly message = input.required<string>();
  readonly tone = input<'danger' | 'warning' | 'info' | 'success'>('danger');

  readonly icone = computed(() => {
    switch (this.tone()) {
      case 'warning': return 'warning';
      case 'info': return 'info';
      case 'success': return 'check_circle';
      default: return 'error';
    }
  });
}

// =============================================================================
// Filtro em segmento (pílulas que mudam a seleção)
// =============================================================================

@Component({
  selector: 'app-segmented',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="segmentado" role="tablist">
      @for (opcao of opcoes(); track opcao.valor) {
        <button
          type="button"
          role="tab"
          class="opcao"
          [class.ativa]="opcao.valor === selecionado()"
          [attr.aria-selected]="opcao.valor === selecionado()"
          (click)="mudou.emit(opcao.valor)">
          {{ opcao.texto }}
        </button>
      }
    </div>
  `,
  styles: [`
    .segmentado {
      display: inline-flex;
      flex-wrap: wrap;
      gap: 2px;
      padding: 3px;
      background: var(--cv-surface-muted);
      border: 1px solid var(--cv-border);
      border-radius: var(--cv-radius-md);
    }
    .opcao {
      border: 0;
      background: transparent;
      padding: 6px 14px;
      border-radius: var(--cv-radius-sm);
      font: inherit;
      font-weight: 500;
      color: var(--cv-text-muted);
      cursor: pointer;
    }
    .opcao:hover { color: var(--cv-text); }
    .opcao.ativa {
      background: var(--cv-surface);
      color: var(--cv-text);
      font-weight: 600;
      box-shadow: var(--cv-shadow-sm);
    }
    /* Celular: uma linha só, rolando para o lado */
    @media (max-width: 640px) {
      :host {
        display: block;
        max-width: 100%;
      }
      .segmentado {
        display: flex;
        flex-wrap: nowrap;
        overflow-x: auto;
        scrollbar-width: none;
        -webkit-overflow-scrolling: touch;
      }
      .segmentado::-webkit-scrollbar {
        display: none;
      }
      .opcao {
        flex-shrink: 0;
        padding: 6px 12px;
        white-space: nowrap;
      }
    }
  `],
})
export class SegmentedComponent {
  readonly opcoes = input.required<CvOpcao[]>();
  readonly selecionado = input<string>('');
  readonly mudou = output<string>();
}

// =============================================================================
// Aviso "use o computador": aparece só no celular, no lugar de uma função pesada
// =============================================================================

@Component({
  selector: 'app-so-no-computador',
  standalone: true,
  imports: [MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p class="aviso">
      <mat-icon>computer</mat-icon>
      <span>{{ message() }}</span>
    </p>
  `,
  styles: [`
    :host { display: none; }
    @media (max-width: 640px) { :host { display: block; } }
    .aviso {
      display: flex;
      align-items: center;
      gap: var(--cv-space-2);
      margin: 0;
      padding: var(--cv-space-2) var(--cv-space-3);
      border: 1px dashed var(--cv-border);
      border-radius: var(--cv-radius-md);
      font-size: 12px;
      color: var(--cv-text-muted);
    }
    .aviso mat-icon {
      flex-shrink: 0;
      font-size: 18px;
      width: 18px;
      height: 18px;
    }
  `],
})
export class SoNoComputadorComponent {
  readonly message = input<string>('Esta função está disponível no computador.');
}

/** Importe este array no componente para usar todos os componentes base. */
export const CV_UI = [
  PageHeaderComponent,
  KpiCardComponent,
  StatusChipComponent,
  ProgressBarComponent,
  AlertComponent,
  SegmentedComponent,
  SoNoComputadorComponent,
];
