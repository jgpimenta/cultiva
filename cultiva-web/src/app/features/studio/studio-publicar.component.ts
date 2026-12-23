import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { StudioProducao, baixarTexto, gerarSrt, montarDescricao } from '../../core/models/studio.model';
import { CV_UI } from '../../shared/ui/cv-ui';

/** Textos prontos para colar no YouTube Studio, legenda e link do vídeo publicado. */
@Component({
  selector: 'app-studio-publicar',
  standalone: true,
  imports: [FormsModule, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (t of textos(); track t.nome) {
      <div class="texto">
        <div>
          <strong>{{ t.nome }}</strong>
          <p [class.falta]="!t.valor">{{ t.valor || 'Ainda não preenchido' }}</p>
        </div>
        <button mat-stroked-button type="button" [disabled]="!t.valor" (click)="copiar(t.nome, t.valor)">
          <mat-icon>{{ copiado() === t.nome ? 'check' : 'content_copy' }}</mat-icon> {{ copiado() === t.nome ? 'Copiado' : 'Copiar' }}
        </button>
      </div>
    }
    @if (erro()) {
      <app-alert tone="danger" message="O navegador não deixou copiar." />
    }
    <button mat-stroked-button type="button" [disabled]="!producao().transcricao?.segmentos?.length" (click)="baixarSrt()">
      <mat-icon>subtitles</mat-icon> Baixar legenda (.srt)
    </button>
    <div class="link">
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Link do vídeo publicado</mat-label>
        <input matInput type="url" maxlength="300" placeholder="https://youtu.be/..." [ngModel]="producao().urlYoutube ?? ''" (ngModelChange)="url.set($event)" />
      </mat-form-field>
      <button mat-flat-button color="primary" type="button" [disabled]="url() === null || url() === (producao().urlYoutube ?? '')" (click)="salvouUrl.emit(url()!.trim() || null)">
        Salvar link
      </button>
    </div>
  `,
  styles: [`
    :host { display: flex; flex-direction: column; align-items: stretch; gap: var(--cv-space-3); }
    :host > button { align-self: flex-start; }
    .texto { display: flex; align-items: flex-start; gap: var(--cv-space-3); padding-bottom: var(--cv-space-3); border-bottom: 1px solid var(--cv-border); }
    .texto div { flex: 1; min-width: 0; }
    p { margin: 2px 0 0; max-height: 84px; overflow-y: auto; font-size: 13px; white-space: pre-wrap; overflow-wrap: anywhere; color: var(--cv-text-muted); }
    .falta { font-style: italic; }
    .link { display: flex; flex-wrap: wrap; align-items: center; gap: var(--cv-space-2); }
    .link mat-form-field { flex: 1 1 260px; }
  `],
})
export class StudioPublicarComponent {
  readonly producao = input.required<StudioProducao>();
  readonly salvouUrl = output<string | null>();

  readonly url = signal<string | null>(null);
  readonly copiado = signal<string | null>(null);
  readonly erro = signal(false);

  readonly textos = computed(() => {
    const m = this.producao().metadados;
    return [
      { nome: 'Título', valor: m.titulo ?? '' },
      { nome: 'Descrição completa', valor: m.descricao?.trim() ? montarDescricao(m, this.producao().rodapeDescricao) : '' },
      { nome: 'Tags', valor: m.tags ?? '' },
      { nome: 'Comentário fixado', valor: m.comentarioFixado ?? '' },
    ];
  });

  async copiar(nome: string, valor: string): Promise<void> {
    this.erro.set(false);
    try {
      await navigator.clipboard.writeText(valor);
      this.copiado.set(nome);
      setTimeout(() => this.copiado.set(null), 2500);
    } catch {
      this.erro.set(true);
    }
  }

  baixarSrt(): void {
    const p = this.producao();
    baixarTexto(`${p.titulo}.srt`, gerarSrt(p.transcricao?.segmentos ?? []));
  }
}
