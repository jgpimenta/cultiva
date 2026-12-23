import { ChangeDetectionStrategy, Component, input, model, output } from '@angular/core';
import { TextFieldModule } from '@angular/cdk/text-field';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { StudioMetadados, StudioMetadadosProposta, montarDescricao } from '../../core/models/studio.model';
import { CV_UI } from '../../shared/ui/cv-ui';

interface Campo {
  chave: keyof StudioMetadados;
  rotulo: string;
  dica: string;
  linhas: number;
  limite: number;
}

/** Título, descrição, capítulos, tags e hashtags: proposta da IA e versão final editável. */
@Component({
  selector: 'app-studio-metadados',
  standalone: true,
  imports: [FormsModule, TextFieldModule, MatButtonModule, MatFormFieldModule, MatInputModule, ...CV_UI],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './studio-metadados.component.html',
  styles: [`
    :host { display: flex; flex-direction: column; gap: var(--cv-space-4); }
    .sub { font-size: 12px; color: var(--cv-text-muted); }
    .passou { color: var(--cv-danger); }
    .proposta {
      display: flex; flex-direction: column; gap: var(--cv-space-2); padding: var(--cv-space-4);
      border: 1px solid var(--cv-purple); border-radius: var(--cv-radius-md);
    }
    header, .parte { display: flex; flex-wrap: wrap; align-items: center; gap: var(--cv-space-2); }
    h4 { flex: 1; margin: 0; font-size: 15px; }
    p { margin: 0; }
    .titulo {
      display: flex; justify-content: space-between; gap: var(--cv-space-3); padding: 8px 12px; text-align: left; cursor: pointer;
      border: 1px solid var(--cv-border); border-radius: var(--cv-radius-md); background: var(--cv-surface); color: inherit; font: inherit;
    }
    .titulo:hover { border-color: var(--cv-primary); }
    .titulo.ativo { border-color: var(--cv-primary); background: var(--cv-primary-soft); font-weight: 600; }
    .parte { justify-content: space-between; }
    pre { width: 100%; margin: 0; font: inherit; font-size: 13px; white-space: pre-wrap; overflow-wrap: anywhere; color: var(--cv-text-muted); }
  `],
})
export class StudioMetadadosComponent {
  readonly dados = input.required<StudioMetadados>();
  readonly rodape = input.required<string | null>();
  readonly temTranscricao = input.required<boolean>();
  readonly proposta = model.required<StudioMetadadosProposta | null>();
  readonly mudou = output<StudioMetadados>();

  readonly campos: Campo[] = [
    { chave: 'titulo', rotulo: 'Título', dica: 'O celular mostra cerca de 60 caracteres', linhas: 1, limite: 100 },
    { chave: 'descricao', rotulo: 'Descrição', dica: 'O total inclui capítulos, texto fixo e hashtags', linhas: 5, limite: 5000 },
    { chave: 'capitulos', rotulo: 'Capítulos', dica: 'Um por linha, começando em 00:00', linhas: 4, limite: 5000 },
    { chave: 'hashtags', rotulo: 'Hashtags', dica: 'As 3 primeiras aparecem no vídeo', linhas: 1, limite: 500 },
    { chave: 'tags', rotulo: 'Tags', dica: 'Separadas por vírgula', linhas: 2, limite: 500 },
    { chave: 'comentarioFixado', rotulo: 'Comentário fixado', dica: 'Uma pergunta costuma render respostas', linhas: 2, limite: 10000 },
  ];

  tamanho(c: Campo): number {
    return c.chave === 'descricao' ? montarDescricao(this.dados(), this.rodape()).length : (this.dados()[c.chave]?.length ?? 0);
  }

  valorProposto(p: StudioMetadadosProposta, chave: keyof StudioMetadados): string {
    return chave === 'titulo' ? '' : p[chave];
  }

  editar(chave: keyof StudioMetadados, valor: string): void {
    // Título em uma linha só
    this.mudou.emit({ ...this.dados(), [chave]: chave === 'titulo' ? valor.replace(/\s*\n\s*/g, ' ') : valor });
  }

  usarTudo(p: StudioMetadadosProposta): void {
    const atual = this.dados();
    const preenchidos = this.campos.some((c) => c.chave !== 'titulo' && atual[c.chave]?.trim());
    if (preenchidos && !confirm('Trocar os textos atuais pelos da proposta?')) return;
    const escolhido = atual.titulo && p.titulos.includes(atual.titulo) ? atual.titulo : p.titulos[0];
    this.mudou.emit({
      titulo: escolhido ?? atual.titulo,
      descricao: p.descricao || atual.descricao,
      capitulos: p.capitulos || atual.capitulos,
      tags: p.tags || atual.tags,
      hashtags: p.hashtags || atual.hashtags,
      comentarioFixado: p.comentarioFixado || atual.comentarioFixado,
    });
    this.proposta.set(null);
  }
}
