/** Tempo máximo esperando as imagens antes de abrir a impressão mesmo assim. */
const ESPERA_IMAGENS_MS = 5000;

/**
 * Esconde tudo que não é a área de impressão, inclusive o que extensões do navegador põem na
 * página (às vezes fora do <body>): qualquer sobra antes do conteúdo gera página em branco.
 * Devolve a função que desfaz.
 */
function esconderResto(area: HTMLElement): () => void {
  const resto = [...Array.from(document.documentElement.children), ...Array.from(document.body.children)].filter(
    (e): e is HTMLElement => e instanceof HTMLElement && e !== document.head && e !== document.body && e !== area,
  );
  const originais = resto.map((e) => ({
    e,
    valor: e.style.getPropertyValue('display'),
    prioridade: e.style.getPropertyPriority('display'),
  }));
  resto.forEach((e) => e.style.setProperty('display', 'none', 'important'));

  return () =>
    originais.forEach(({ e, valor, prioridade }) =>
      valor ? e.style.setProperty('display', valor, prioridade) : e.style.removeProperty('display'),
    );
}

/**
 * Exporta um trecho da tela para PDF pela impressão do navegador ("Salvar como PDF").
 * Copia o elemento, do jeito que está na tela, para um contêiner que só existe na impressão
 * (ver .cv-impressao em styles.scss). O texto fica selecionável e os links funcionam.
 *
 * @param elemento trecho a exportar
 * @param host elemento do componente dono do trecho (leva junto os estilos e variáveis do :host)
 * @param nomeArquivo nome sugerido para o arquivo, sem extensão
 * @param margem margem da folha (A4 vertical)
 */
export async function exportarPdf(
  elemento: HTMLElement,
  host: HTMLElement,
  nomeArquivo: string,
  margem = '12mm',
): Promise<void> {
  const area = document.createElement('div');
  area.className = 'cv-impressao';
  const copiaHost = host.cloneNode(false) as HTMLElement;
  copiaHost.appendChild(elemento.cloneNode(true));
  area.appendChild(copiaHost);
  // Sem página nomeada (page: x): ela força uma quebra, e uma página em branco, antes do conteúdo
  const pagina = document.createElement('style');
  pagina.textContent = `@page { size: A4 portrait; margin: ${margem}; }`;
  area.appendChild(pagina);
  document.body.appendChild(area);

  const imagens = Array.from(area.querySelectorAll('img')).map((img) => img.decode().catch(() => undefined));
  await Promise.race([Promise.all(imagens), new Promise((ok) => setTimeout(ok, ESPERA_IMAGENS_MS))]);

  // O navegador usa o título da página como nome do arquivo
  const tituloOriginal = document.title;
  document.title = nomeArquivo.replace(/[\\/:*?"<>|]+/g, ' ').replace(/\s+/g, ' ').trim();
  document.body.classList.add('cv-imprimindo');

  const mostrarResto = esconderResto(area);

  window.addEventListener(
    'afterprint',
    () => {
      document.title = tituloOriginal;
      document.body.classList.remove('cv-imprimindo');
      mostrarResto();
      area.remove();
    },
    { once: true },
  );
  window.print();
}
