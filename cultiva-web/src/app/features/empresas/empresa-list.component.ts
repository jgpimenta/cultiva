// features/empresas/empresa-list.component.ts
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { EmpresaService } from '../../core/services/empresa.service';
import { EmpresaResumo, NOMES_TIPO_EMPRESA, formatarCnpj } from '../../core/models/empresa.model';
import { AlertComponent, PageHeaderComponent, StatusChipComponent } from '../../shared/ui/cv-ui';

@Component({
  selector: 'app-empresa-list',
  standalone: true,
  imports: [
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatTooltipModule,
    MatProgressSpinnerModule,
    AlertComponent,
    PageHeaderComponent,
    StatusChipComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './empresa-list.component.html',
  styleUrl: './empresa-list.component.scss',
})
export class EmpresaListComponent {
  private readonly service = inject(EmpresaService);

  readonly nomesTipo = NOMES_TIPO_EMPRESA;
  readonly formatarCnpj = formatarCnpj;

  readonly empresas = signal<EmpresaResumo[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly sucesso = signal<string | null>(null);
  readonly busca = signal('');
  readonly mostrarInativas = signal(false);

  readonly filtradas = computed(() => {
    const termo = this.busca().trim().toLowerCase();
    const termoCnpj = termo.replace(/[^0-9a-z]/g, '');
    return this.empresas()
      .filter((e) => this.mostrarInativas() || e.ativo)
      .filter(
        (e) =>
          !termo ||
          e.razaoSocial.toLowerCase().includes(termo) ||
          e.nomeFantasia.toLowerCase().includes(termo) ||
          (!!termoCnpj && (e.cnpj ?? '').toLowerCase().includes(termoCnpj))
      );
  });

  readonly totalAtivas = computed(() => this.empresas().filter((e) => e.ativo).length);

  constructor() {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.service.listar(false).subscribe({
      next: (lista) => {
        this.empresas.set(lista);
        this.carregando.set(false);
      },
      error: (e) => {
        this.erro.set(this.mensagem(e, 'Não foi possível carregar as empresas.'));
        this.carregando.set(false);
      },
    });
  }

  alternarAtivo(empresa: EmpresaResumo): void {
    const ativar = !empresa.ativo;
    if (!ativar && !confirm(`Desativar ${empresa.nomeFantasia}? Ela deixa de aparecer na escolha de empresa dos projetos.`)) {
      return;
    }

    this.limparMensagens();
    const acao = ativar ? this.service.ativar(empresa.id) : this.service.desativar(empresa.id);
    acao.subscribe({
      next: () => {
        this.empresas.update((lista) => lista.map((e) => (e.id === empresa.id ? { ...e, ativo: ativar } : e)));
        this.sucesso.set(`${empresa.nomeFantasia} ${ativar ? 'foi reativada' : 'foi desativada'}.`);
      },
      error: (e) => this.erro.set(this.mensagem(e, 'Não foi possível alterar a situação da empresa.')),
    });
  }

  excluir(empresa: EmpresaResumo): void {
    if (!confirm(`Excluir ${empresa.nomeFantasia} permanentemente? Esta ação não pode ser desfeita.`)) {
      return;
    }

    this.limparMensagens();
    this.service.excluir(empresa.id).subscribe({
      next: () => {
        this.empresas.update((lista) => lista.filter((e) => e.id !== empresa.id));
        this.sucesso.set(`${empresa.nomeFantasia} foi excluída.`);
      },
      error: (e) =>
        this.erro.set(
          this.mensagem(e, 'Não foi possível excluir a empresa. Se ela tem projetos ou usuários vinculados, desative-a.')
        ),
    });
  }

  iniciais(nome: string): string {
    return nome
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((p) => p[0].toUpperCase())
      .join('');
  }

  private limparMensagens(): void {
    this.erro.set(null);
    this.sucesso.set(null);
  }

  private mensagem(erro: HttpErrorResponse, padrao: string): string {
    return erro.error?.message ?? erro.error?.mensagem ?? padrao;
  }
}
