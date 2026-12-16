import { ChangeDetectionStrategy, Component } from '@angular/core';
import { CV_UI } from '../../shared/ui/cv-ui';
import { ConversorMoedasComponent } from './conversor-moedas.component';

/** Tela "Conversor de moedas" do menu. */
@Component({
  selector: 'app-conversor-pagina',
  standalone: true,
  imports: [ConversorMoedasComponent, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header
      title="Conversor de moedas"
      subtitle="Digite um valor em qualquer moeda e veja quanto dá nas outras, pela última cotação registrada."
    />
    <section class="cv-card cartao">
      <app-conversor-moedas />
    </section>
  `,
  styles: [`
    :host { display: block; }
    .cartao {
      max-width: 640px;
      padding: var(--cv-space-5);
    }
    @media (max-width: 640px) {
      .cartao { padding: var(--cv-space-3); }
    }
  `],
})
export class ConversorPaginaComponent {}
