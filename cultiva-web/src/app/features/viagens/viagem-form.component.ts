import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { forkJoin, of } from 'rxjs';
import { ActivatedRoute, Router } from '@angular/router';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { ViagemService } from '../../core/services/viagem.service';
import { Cotacao, CotacaoFixa, Moeda, Viagem, ViagemRequest, deDataIso, mensagemDeErro, paraDataIso } from '../../core/models/viagem.model';

const BRL_ID = 1;

/** Linha do quadro de cotação fixa: uma por moeda estrangeira. */
interface LinhaCotacaoFixa {
  moeda: Moeda;
  /** Cotação atual, só como referência. */
  atual: number | null;
  texto: string;
}

/** Aceita "5,80", "5.80" ou "1.234,56". */
function lerNumero(texto: string): number | null {
  let t = texto.trim().replace(/\s/g, '');
  if (!t) return null;
  if (t.includes(',')) t = t.replace(/\./g, '').replace(',', '.');
  const n = Number(t);
  return Number.isFinite(n) ? n : NaN;
}

/** O fim não pode ser antes do início. */
function periodoValido(grupo: AbstractControl): ValidationErrors | null {
  const ini = grupo.get('dataInicio')?.value as Date | null;
  const fim = grupo.get('dataFim')?.value as Date | null;
  return ini && fim && fim < ini ? { periodo: true } : null;
}

@Component({
  selector: 'app-viagem-form',
  standalone: true,
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatDatepickerModule,
    MatButtonModule,
    MatIconModule,
    MatSlideToggleModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './viagem-form.component.html',
  styles: [`
    :host { display: block; }
    .estreito { max-width: 760px; }
    .explicacao { margin: var(--cv-space-3) 0; color: var(--cv-text-muted); font-size: 13px; }
    .taxas {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
      gap: var(--cv-space-3);
      margin-top: var(--cv-space-3);
    }
  `],
})
export class ViagemFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly viagemService = inject(ViagemService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly form = this.fb.group(
    {
      nome: ['', [Validators.required, Validators.maxLength(150)]],
      dataInicio: [null as Date | null],
      dataFim: [null as Date | null],
    },
    { validators: periodoValido },
  );

  viagemId: string | null = null;
  readonly salvando = signal(false);

  /** Viagem já realizada: usa taxas fixas em vez das cotações atuais. */
  readonly usarCotacaoFixa = signal(false);
  readonly linhasCotacao = signal<LinhaCotacaoFixa[]>([]);
  readonly mensagemErro = signal<string | null>(null);

  ngOnInit(): void {
    this.viagemId = this.route.snapshot.paramMap.get('id');

    forkJoin({
      moedas: this.viagemService.listarMoedas(),
      cotacoes: this.viagemService.cotacoesAtuais(),
      viagem: this.viagemId ? this.viagemService.obterPorId(this.viagemId) : of(null as Viagem | null),
    }).subscribe({
      next: ({ moedas, cotacoes, viagem }) => {
        this.montarLinhasCotacao(moedas, cotacoes, viagem?.cotacoesFixas ?? []);
        if (viagem) {
          this.form.patchValue({
            nome: viagem.nome,
            dataInicio: deDataIso(viagem.dataInicio),
            dataFim: deDataIso(viagem.dataFim),
          });
          this.usarCotacaoFixa.set(viagem.cotacoesFixas.length > 0);
        }
      },
      error: (err) => this.mensagemErro.set(mensagemDeErro(err, 'Não foi possível carregar a viagem.')),
    });
  }

  private montarLinhasCotacao(moedas: Moeda[], atuais: Cotacao[], fixas: CotacaoFixa[]): void {
    const formatar = (n: number) => n.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 6 });
    this.linhasCotacao.set(
      moedas
        .filter((m) => m.id !== BRL_ID)
        .map((moeda) => {
          const fixa = fixas.find((f) => f.moedaId === moeda.id);
          return {
            moeda,
            atual: atuais.find((c) => c.moedaId === moeda.id)?.taxa ?? null,
            texto: fixa ? formatar(fixa.taxa) : '',
          };
        }),
    );
  }

  alterarTaxa(moedaId: number, texto: string): void {
    this.linhasCotacao.update((linhas) => linhas.map((l) => (l.moeda.id === moedaId ? { ...l, texto } : l)));
  }

  /** Preenche as moedas vazias com a cotação atual (ponto de partida para ajustar). */
  usarAtuaisNasVazias(): void {
    const formatar = (n: number) => n.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 6 });
    this.linhasCotacao.update((linhas) =>
      linhas.map((l) => (!l.texto.trim() && l.atual !== null ? { ...l, texto: formatar(l.atual) } : l)),
    );
  }

  /** Taxas preenchidas; null se alguma estiver inválida. */
  private cotacoesFixasDoFormulario(): CotacaoFixa[] | null {
    if (!this.usarCotacaoFixa()) return [];
    const resultado: CotacaoFixa[] = [];
    for (const linha of this.linhasCotacao()) {
      const taxa = lerNumero(linha.texto);
      if (taxa === null) continue; // em branco: usa a cotação atual
      if (Number.isNaN(taxa) || taxa <= 0) {
        this.mensagemErro.set(`Taxa inválida para ${linha.moeda.codigo}. Use um número maior que zero, ex.: 5,80.`);
        return null;
      }
      resultado.push({ moedaId: linha.moeda.id, taxa });
    }
    if (resultado.length === 0) {
      this.mensagemErro.set('Informe a taxa de pelo menos uma moeda ou desligue a cotação fixa.');
      return null;
    }
    return resultado;
  }

  salvar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      const c = this.form.controls;
      this.mensagemErro.set(
        c.nome.invalid
          ? 'Informe o nome da viagem.'
          : c.dataInicio.invalid || c.dataFim.invalid
            ? 'Data inválida. Use o formato dd/mm/aaaa.'
            : 'A data de fim não pode ser anterior à data de início.',
      );
      return;
    }

    const cotacoesFixas = this.cotacoesFixasDoFormulario();
    if (cotacoesFixas === null) return;

    const v = this.form.getRawValue();
    const dto: ViagemRequest = {
      nome: (v.nome ?? '').trim(),
      dataInicio: paraDataIso(v.dataInicio),
      dataFim: paraDataIso(v.dataFim),
      cotacoesFixas,
    };

    this.salvando.set(true);
    this.mensagemErro.set(null);

    const acao = this.viagemId ? this.viagemService.atualizar(this.viagemId, dto) : this.viagemService.criar(dto);
    acao.subscribe({
      next: (salva) => this.router.navigate(['/viagens', salva.id]),
      error: (err) => {
        this.salvando.set(false);
        this.mensagemErro.set(mensagemDeErro(err, 'Não foi possível salvar a viagem.'));
      },
    });
  }

  cancelar(): void {
    this.router.navigate(this.viagemId ? ['/viagens', this.viagemId] : ['/viagens']);
  }
}
