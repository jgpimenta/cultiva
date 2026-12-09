import { Injectable } from '@angular/core';
import { DateAdapter, NativeDateAdapter } from '@angular/material/core';
import { MatPaginatorIntl } from '@angular/material/paginator';

/**
 * O NativeDateAdapter lê datas digitadas no formato americano (MM/dd).
 * Este aceita dd/MM/aaaa (ou dd/MM/aa) e só cai no padrão para outros formatos.
 */
@Injectable()
export class DataBrAdapter extends NativeDateAdapter {
  override parse(valor: unknown, formato?: object): Date | null {
    if (typeof valor === 'string') {
      const m = valor.trim().match(/^(\d{1,2})[\/.-](\d{1,2})[\/.-](\d{2}|\d{4})$/);
      if (m) {
        const dia = Number(m[1]);
        const mes = Number(m[2]) - 1;
        const ano = m[3].length === 2 ? 2000 + Number(m[3]) : Number(m[3]);
        const data = new Date(ano, mes, dia);
        return data.getMonth() === mes && data.getDate() === dia ? data : this.invalid();
      }
    }
    return super.parse(valor, formato);
  }
}

/** Providers de data para as telas de viagens (rota pai). */
export const PROVIDERS_DATA_BR = [{ provide: DateAdapter, useClass: DataBrAdapter }];

/** Formata um valor numa moeda (código ISO). null/undefined vira "—". */
export function formatarMoeda(valor: number | null | undefined, codigo = 'BRL'): string {
  if (valor === null || valor === undefined) return '—';
  try {
    return new Intl.NumberFormat('pt-BR', { style: 'currency', currency: codigo }).format(valor);
  } catch {
    return `${codigo} ${valor.toFixed(2)}`;
  }
}

/** Textos do paginador do Angular Material em português. */
export function paginadorEmPortugues(): MatPaginatorIntl {
  const intl = new MatPaginatorIntl();
  intl.itemsPerPageLabel = 'Itens por página:';
  intl.firstPageLabel = 'Primeira página';
  intl.lastPageLabel = 'Última página';
  intl.nextPageLabel = 'Próxima página';
  intl.previousPageLabel = 'Página anterior';
  intl.getRangeLabel = (pagina, tamanho, total) => {
    if (total === 0) return '0 de 0';
    const inicio = pagina * tamanho;
    return `${inicio + 1} – ${Math.min(inicio + tamanho, total)} de ${total}`;
  };
  return intl;
}
