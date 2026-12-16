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

/**
 * Lê uma duração digitada em horas e devolve minutos.
 * Aceita "1h37", "1h 37min", "2h", "45min", "1:37", "2" (horas) e "1,5" (1h30).
 * Vazio = null; texto que não dá para entender = NaN.
 */
export function lerDuracao(texto: string | null | undefined): number | null {
  const t = (texto ?? '').trim().toLowerCase().replace(/\s+/g, '');
  if (!t) return null;

  let m = t.match(/^(\d+)h(?:(\d{1,2})(?:m|min)?)?$/);
  if (m) return Number(m[1]) * 60 + Number(m[2] ?? 0);

  m = t.match(/^(\d+)(?:m|min)$/);
  if (m) return Number(m[1]);

  m = t.match(/^(\d+):(\d{1,2})$/);
  if (m) return Number(m[1]) * 60 + Number(m[2]);

  m = t.match(/^\d+(?:[.,]\d+)?$/);
  if (m) return Math.round(Number(t.replace(',', '.')) * 60);

  return NaN;
}

/** Minutos em texto de horas: 97 → "1h37", 120 → "2h", 45 → "45min". */
export function formatarDuracao(minutos?: number | null): string {
  if (!minutos) return '';
  const h = Math.floor(minutos / 60);
  const m = minutos % 60;
  return h ? `${h}h${m ? String(m).padStart(2, '0') : ''}` : `${m}min`;
}

/** Dias da viagem, contando o primeiro e o último ('yyyy-MM-dd'); null sem datas válidas. */
export function diasDaViagem(inicio?: string | null, fim?: string | null): number | null {
  if (!inicio || !fim) return null;
  const ini = Date.parse(inicio.substring(0, 10));
  const f = Date.parse(fim.substring(0, 10));
  if (Number.isNaN(ini) || Number.isNaN(f) || f < ini) return null;
  return Math.round((f - ini) / 86_400_000) + 1;
}
