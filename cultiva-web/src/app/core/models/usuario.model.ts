// core/models/usuario.model.ts
export interface UsuarioLogado {
  id: string;
  nome: string;
  email: string;
  tipoUsuario: string;
  token: string;
}