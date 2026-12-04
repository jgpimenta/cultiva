# Colocar o site no seu servidor

Este site é TanStack Start: precisa de um servidor que rode **Node.js 22**,
não de um servidor só de arquivos estáticos.

## 1. Pegar o código

- **Git sync** (GitHub / GitLab / Bitbucket): ativa em *Project settings → Git*
  e mantém o repositório atualizado enquanto o site é editado.
- **Snapshot único:** baixar o `.zip` no fundo do painel de arquivos do editor
  de código ou em *Project settings → Git*.

O export não leva registros de banco nem arquivos de storage — este site não
usa nenhum dos dois, então vai completo. As fotos estão em `public/fotos/`.

## 2. Buildar e rodar

```sh
npm install
NITRO_PRESET=node-server npm run build
node .output/server/index.mjs
```

O servidor sobe em `http://localhost:3000`. Para manter no ar, use um
gerenciador de processo (systemd, pm2) ou um container.

## 3. Apontar o domínio

Configure um proxy reverso (Nginx, Caddy, Traefik) para mandar as requisições
de `jaimepimenta.com.br` para a porta 3000 e ativar HTTPS ali. Com Caddy fica:

```
jaimepimenta.com.br {
    reverse_proxy localhost:3000
}
```

## 4. Testar antes de trocar o tráfego

Abra o endereço do servidor com o domínio ainda apontando para o site atual.
Confira `/`, `/fotos`, `/blog`, `/blog/ibirapuera-meio-dia` e `/videos`, e veja
se as fotos carregam. Só depois aponte o DNS.

## Se preferir não administrar servidor

O botão **Publish** no editor coloca o site no ar num endereço público, e o
domínio próprio é ligado em *Project settings → Domains*.
