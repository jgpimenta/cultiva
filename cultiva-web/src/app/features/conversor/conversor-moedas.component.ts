import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { forkJoin } from 'rxjs';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ViagemService } from '../../core/services/viagem.service';
import { Cotacao, Moeda, mensagemDeErro } from '../../core/models/viagem.model';
import { formatarMoeda } from '../viagens/viagem-utils';

const BRL_ID = 1;

interface LinhaConversao {
  moeda: Moeda;
  /** null = moeda sem cotação registrada. */
  valor: number | null;
  /** Quantos BRL vale 1 unidade (1 para o real). */
  taxa: number | null;
  dataHora: string | null;
}

/**
 * Conversão rápida: digita um valor em qualquer moeda e vê quanto dá em todas as
 * outras, usando a última cotação de cada uma (a mesma de "cotações atuais").
 * Usado como tela própria (/conversor) e no painel do botão do topo (compacto).
 */
@Component({
  selector: 'app-conversor-moedas',
  standalone: true,
  imports: [DatePipe, MatFormFieldModule, MatInputModule, MatSelectModule, MatIconModule, MatButtonModule, MatTooltipModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (erro(); as mensagem) {
      <p class="erro">{{ mensagem }}</p>
    } @else if (carregando()) {
      <p class="vazio">Carregando cotações...</p>
    } @else {
      <div class="entrada">
        <mat-form-field appearance="outline" class="valor" subscriptSizing="dynamic">
          <mat-label>Valor</mat-label>
          <input
            matInput
            inputmode="decimal"
            autocomplete="off"
            [value]="textoValor()"
            (input)="textoValor.set($any($event.target).value)"
            placeholder="0,00"
          />
        </mat-form-field>

        <mat-form-field appearance="outline" class="moeda" subscriptSizing="dynamic">
          <mat-label>Moeda</mat-label>
          <mat-select [value]="moedaOrigemId()" (selectionChange)="moedaOrigemId.set($event.value)">
            @for (m of moedas(); track m.id) {
              <mat-option [value]="m.id" [disabled]="!temCotacao(m.id)">
                {{ m.codigo }} · {{ m.nome }}
              </mat-option>
            }
          </mat-select>
        </mat-form-field>

        <button mat-icon-button type="button" matTooltip="Atualizar cotações" (click)="carregar()">
          <mat-icon>refresh</mat-icon>
        </button>
      </div>

      @if (valorInvalido()) {
        <p class="aviso">Digite um número, por exemplo 1.250,50.</p>
      }

      <ul class="lista">
        @for (linha of linhas(); track linha.moeda.id) {
          <li [class.origem]="linha.moeda.id === moedaOrigemId()">
            <span class="codigo">{{ linha.moeda.codigo }}</span>
            <span class="nome">{{ linha.moeda.nome }}</span>
            @if (linha.valor === null) {
              <span class="resultado sem">sem cotação</span>
            } @else {
              <span class="resultado">{{ dinheiro(linha.valor, linha.moeda.codigo) }}</span>
            }
            @if (!compacto()) {
              <span class="taxa">
                @if (linha.moeda.id === brlId) {
                  moeda base
                } @else if (linha.taxa !== null) {
                  1 {{ linha.moeda.codigo }} = {{ dinheiro(linha.taxa, 'BRL') }}
                  @if (linha.dataHora) {
                    <em>· {{ linha.dataHora | date: 'dd/MM/yyyy HH:mm' }}</em>
                  }
                }
              </span>
            }
          </li>
        }
      </ul>
    }
  `,
  styles: [`
    :host { display: block; }
    .entrada {
      display: flex;
      align-items: center;
      gap: var(--cv-space-3);
      margin-bottom: var(--cv-space-3);
    }
    .valor { flex: 1 1 160px; min-width: 0; }
    .moeda { flex: 1 1 180px; min-width: 0; }
    .lista {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
    }
    .lista li {
      display: grid;
      grid-template-columns: 52px 1fr auto;
      grid-template-areas: 'codigo nome resultado' '. taxa taxa';
      align-items: baseline;
      column-gap: var(--cv-space-3);
      padding: 10px var(--cv-space-2);
      border-bottom: 1px solid var(--cv-border);
    }
    .lista li:last-child { border-bottom: 0; }
    .lista li.origem {
      background: var(--cv-primary-soft);
      border-radius: var(--cv-radius-md);
    }
    .codigo { grid-area: codigo; font-weight: 600; }
    .nome { grid-area: nome; color: var(--cv-text-muted); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .resultado { grid-area: resultado; font-weight: 600; font-variant-numeric: tabular-nums; text-align: right; }
    .resultado.sem { font-weight: 400; color: var(--cv-text-subtle); font-style: italic; }
    .taxa { grid-area: taxa; font-size: 12px; color: var(--cv-text-subtle); }
    .taxa em { font-style: normal; }
    .vazio, .erro, .aviso { margin: 0 0 var(--cv-space-3); color: var(--cv-text-muted); }
    .erro { color: var(--cv-danger, #b42318); }
    .aviso { font-size: 13px; color: var(--cv-warning, #b54708); }
  `],
})
export class ConversorMoedasComponent implements OnInit {
  private readonly viagemService = inject(ViagemService);

  /** true = versão enxuta do painel do topo (sem a linha da taxa). */
  readonly compacto = input(false);

  readonly brlId = BRL_ID;
  readonly dinheiro = formatarMoeda;

  readonly moedas = signal<Moeda[]>([]);
  readonly cotacoes = signal<Cotacao[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);

  readonly textoValor = signal('100');
  readonly moedaOrigemId = signal<number>(BRL_ID);

  /** Taxa (BRL por unidade) de cada moeda; o real é sempre 1. */
  private readonly taxas = computed(() => {
    const mapa = new Map<number, Cotacao>();
    for (const c of this.cotacoes()) mapa.set(c.moedaId, c);
    return mapa;
  });

  /** Aceita "1.250,50", "1250,5" ou "1250.50". */
  readonly valor = computed<number | null>(() => {
    let texto = this.textoValor().trim().replace(/\s/g, '');
    if (!texto) return 0;
    if (texto.includes(',')) texto = texto.replace(/\./g, '').replace(',', '.');
    const numero = Number(texto);
    return Number.isFinite(numero) ? numero : null;
  });

  readonly valorInvalido = computed(() => this.valor() === null);

  readonly linhas = computed<LinhaConversao[]>(() => {
    const valor = this.valor() ?? 0;
    const taxaOrigem = this.taxaDe(this.moedaOrigemId());
    const emBrl = taxaOrigem === null ? null : valor * taxaOrigem;

    return this.moedas().map((moeda) => {
      const taxa = this.taxaDe(moeda.id);
      const cotacao = this.taxas().get(moeda.id);
      return {
        moeda,
        taxa,
        dataHora: moeda.id === BRL_ID ? null : (cotacao?.dataHoraRegistro ?? null),
        valor: emBrl === null || taxa === null || taxa === 0 ? null : emBrl / taxa,
      };
    });
  });

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);
    forkJoin({ moedas: this.viagemService.listarMoedas(), cotacoes: this.viagemService.cotacoesAtuais() }).subscribe({
      next: ({ moedas, cotacoes }) => {
        this.moedas.set(moedas);
        this.cotacoes.set(cotacoes);
        this.carregando.set(false);
      },
      error: (err) => {
        this.erro.set(mensagemDeErro(err, 'Não foi possível carregar as cotações.'));
        this.carregando.set(false);
      },
    });
  }

  temCotacao(moedaId: number): boolean {
    return this.taxaDe(moedaId) !== null;
  }

  private taxaDe(moedaId: number): number | null {
    if (moedaId === BRL_ID) return 1;
    return this.taxas().get(moedaId)?.taxa ?? null;
  }
}
