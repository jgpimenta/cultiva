// core/models/empresa.model.ts

/** Espelha o enum TipoEmpresa do backend. */
export enum TipoEmpresa {
  Cultural = 1,
  Esportiva = 2,
  Audiovisual = 3,
  Outra = 99,
}

export const NOMES_TIPO_EMPRESA: Record<TipoEmpresa, string> = {
  [TipoEmpresa.Cultural]: 'Cultural',
  [TipoEmpresa.Esportiva]: 'Esportiva',
  [TipoEmpresa.Audiovisual]: 'Audiovisual',
  [TipoEmpresa.Outra]: 'Outra',
};

/** Item de listagem (EmpresaResumoDTO). */
export interface EmpresaResumo {
  id: string;
  razaoSocial: string;
  nomeFantasia: string;
  cnpj?: string;
  tipoEmpresa: TipoEmpresa;
  ativo: boolean;
}

/** Empresa completa (EmpresaResponseDTO). */
export interface Empresa extends EmpresaResumo {
  telefoneComercial?: string;
  whatsapp?: string;
  inscricaoEstadual?: string;
  dtConstituicao?: string | null;
  observacao?: string;
  email?: string;
  site?: string;
  instagram?: string;
  facebook?: string;
  linkedin?: string;
  tikTok?: string;
  dtCriacao: string;
  dtAtualizacao?: string;
  totalUsuarios: number;
  totalProjetos: number;
}

/** Dados enviados para criar/atualizar. */
export interface EmpresaRequest {
  razaoSocial: string;
  nomeFantasia: string;
  cnpj: string;
  tipoEmpresa: TipoEmpresa;
  telefoneComercial?: string;
  whatsapp?: string;
  inscricaoEstadual?: string;
  dtConstituicao?: string | null;
  observacao?: string;
  email?: string | null;
  site?: string;
  instagram?: string;
  facebook?: string;
  linkedin?: string;
  tikTok?: string;
}

/** Formata 14 caracteres como 00.000.000/0000-00. */
export function formatarCnpj(cnpj?: string | null): string {
  const v = (cnpj ?? '').replace(/[^0-9A-Za-z]/g, '').toUpperCase();
  if (v.length !== 14) {
    return cnpj ?? '';
  }
  return `${v.slice(0, 2)}.${v.slice(2, 5)}.${v.slice(5, 8)}/${v.slice(8, 12)}-${v.slice(12)}`;
}

/** Valida CNPJ (numérico ou alfanumérico, regra da Receita a partir de 2026). */
export function cnpjValido(cnpj?: string | null): boolean {
  const v = (cnpj ?? '').replace(/[^0-9A-Za-z]/g, '').toUpperCase();
  if (!/^[0-9A-Z]{12}[0-9]{2}$/.test(v) || /^(.)\1{13}$/.test(v)) {
    return false;
  }
  const valor = (c: string) => c.charCodeAt(0) - 48;
  const digito = (base: string, pesos: number[]) => {
    const soma = base.split('').reduce((acc, c, i) => acc + valor(c) * pesos[i], 0);
    const resto = soma % 11;
    return resto < 2 ? 0 : 11 - resto;
  };
  const d1 = digito(v.slice(0, 12), [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
  const d2 = digito(v.slice(0, 12) + d1, [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
  return v.endsWith(`${d1}${d2}`);
}
