// EZlabel - motor de conversão
// Lê PDFs de etiqueta do Mercado Livre (folha com etiquetas + DACE/DANFE + lista de separação)
// e gera um PDF 10x15 cm, uma etiqueta por página.

import { PDFDocument, StandardFonts, rgb } from 'pdf-lib';
import QRCode from 'qrcode';
import { code128C } from './code128.mjs';

const MM = 72 / 25.4;

export const DEFAULTS = {
  larguraMM: 100,
  alturaMM: 150,
  margemMM: 1.5,
  dace: 'faixa',        // 'faixa' | 'pagina' | 'nao'
  produto: true,        // mostra produto e quantidade na etiqueta
  numerar: true,        // "1/12" no canto
  ordenar: 'original',  // 'original' | 'sku' | 'nome'
};

let pdfjsPromise = null;
async function getPdfjs() {
  if (!pdfjsPromise) pdfjsPromise = import('pdfjs-dist/legacy/build/pdf.mjs');
  return pdfjsPromise;
}

// ---------------------------------------------------------------- leitura

function normaliza(s) {
  return (s || '')
    .normalize('NFD').replace(/[\u0300-\u036f]/g, '')
    .toUpperCase().replace(/[^A-Z0-9 ]/g, ' ').replace(/\s+/g, ' ').trim();
}

function caixasDaPagina(pdfjs, ol, H) {
  const boxes = [];
  for (let i = 0; i < ol.fnArray.length; i++) {
    if (ol.fnArray[i] !== pdfjs.OPS.constructPath) continue;
    const mm = ol.argsArray[i][2];
    if (!mm) continue;
    const [x0, y0, x1, y1] = Array.from(mm);
    const w = x1 - x0, h = y1 - y0;
    // células de etiqueta/DACE do ML têm ~9 cm de largura
    if (w > 200 && w < 320 && h > 12) boxes.push({ x0, y0, x1, y1 });
  }
  // remove duplicadas e caixas internas
  const externas = boxes.filter((b, i) => !boxes.some((o, j) => {
    if (i === j) return false;
    const contem = o.x0 <= b.x0 + 2 && o.y0 <= b.y0 + 2 && o.x1 >= b.x1 - 2 && o.y1 >= b.y1 - 2;
    if (!contem) return false;
    const igual = Math.abs(o.x0 - b.x0) < 3 && Math.abs(o.y0 - b.y0) < 3 && Math.abs(o.x1 - b.x1) < 3 && Math.abs(o.y1 - b.y1) < 3;
    return igual ? j < i : true;
  }));
  return externas;
}

function linhasDeTexto(itens) {
  // agrupa itens por linha (mesmo y), ordena de cima pra baixo
  const linhas = [];
  for (const it of itens) {
    if (!it.str) continue;
    let l = linhas.find(l => Math.abs(l.y - it.y) < 2.5);
    if (!l) { l = { y: it.y, itens: [] }; linhas.push(l); }
    l.itens.push(it);
  }
  linhas.sort((a, b) => b.y - a.y);
  return linhas.map(l => {
    l.itens.sort((a, b) => a.x - b.x);
    return { y: l.y, x: l.itens[0].x, texto: l.itens.map(i => i.str).join('').replace(/\s+/g, ' ').trim() };
  }).filter(l => l.texto);
}

async function lerPdf(bytes, nomeArquivo) {
  const pdfjs = await getPdfjs();
  const doc = await pdfjs.getDocument({ data: new Uint8Array(bytes), isEvalSupported: false }).promise;
  const paginas = [];
  for (let p = 1; p <= doc.numPages; p++) {
    const page = await doc.getPage(p);
    const [vx0, vy0, vx1, vy1] = page.view;
    const W = vx1 - vx0, H = vy1 - vy0;
    const ol = await page.getOperatorList();
    const tc = await page.getTextContent();
    const itens = tc.items.map(it => ({
      str: it.str, x: it.transform[4], y: it.transform[5], w: it.width, h: Math.abs(it.transform[3]),
    }));
    paginas.push({ indice: p - 1, W, H, caixas: caixasDaPagina(pdfjs, ol, H), itens });
  }
  await doc.destroy();
  return { nomeArquivo, paginas };
}

// junta caixas cortadas pela quebra de página e devolve as células em ordem de leitura
function montarCelulas(lido) {
  const celulas = [];
  const usadas = new Set();
  const chave = (p, b) => `${p}:${Math.round(b.x0)}:${Math.round(b.y0)}`;

  for (const pg of lido.paginas) {
    // ordem: linhas de cima pra baixo, depois esquerda pra direita
    const caixas = [...pg.caixas].sort((a, b) => (Math.abs(b.y1 - a.y1) > 6 ? b.y1 - a.y1 : a.x0 - b.x0));
    for (const b of caixas) {
      if (usadas.has(chave(pg.indice, b))) continue;
      usadas.add(chave(pg.indice, b));
      const pedacos = [{ pagina: pg.indice, ...b }];
      // cortada no pé da página? procura a continuação no topo da próxima
      let atual = b, pi = pg.indice;
      while (atual.y0 < 15 && pi + 1 < lido.paginas.length) {
        const prox = lido.paginas[pi + 1];
        const cont = prox.caixas
          .filter(c => Math.abs(c.x0 - atual.x0) < 4 && Math.abs(c.x1 - atual.x1) < 4 && !usadas.has(chave(pi + 1, c)))
          .sort((a, c) => c.y1 - a.y1)[0];
        if (!cont) break;
        usadas.add(chave(pi + 1, cont));
        pedacos.push({ pagina: pi + 1, ...cont });
        atual = cont; pi++;
      }
      // texto dentro da célula
      const linhas = [];
      for (const pd of pedacos) {
        const pgx = lido.paginas[pd.pagina];
        const dentro = pgx.itens.filter(it => it.x >= pd.x0 - 1 && it.x <= pd.x1 + 1 && it.y >= pd.y0 - 1 && it.y <= pd.y1 + 1);
        linhas.push(...linhasDeTexto(dentro));
      }
      const texto = linhas.map(l => l.texto).join('\n');
      celulas.push({ arquivo: lido.nomeArquivo, pedacos, linhas, texto, tipo: classificar(texto) });
    }
  }
  return celulas;
}

function classificar(texto) {
  const t = normaliza(texto);
  if (t.includes('DACE') || t.includes('DECLARACAO AUXILIAR') || t.includes('CHAVE DE ACESSO DC E')) return 'dace';
  if (t.includes('DANFE') || t.includes('DOCUMENTO AUXILIAR DA NOTA FISCAL')) return 'danfe';
  if (/ENVIO \d/.test(t)) return 'etiqueta';
  return 'outro';
}

function pegar(texto, re) { const m = texto.match(re); return m ? m[1].trim() : ''; }

function dadosEtiqueta(cel) {
  const t = cel.texto;
  const linhas = cel.linhas.map(l => l.texto);
  const cepI = linhas.findIndex(l => /^CEP:/i.test(l));
  // nome do destinatário: linha antes do "(APELIDO)" / "Endereço:"
  const endI = linhas.findIndex(l => /^Endere[çc]o:/i.test(l));
  let nome = '';
  for (let i = endI - 1; i >= 0 && i >= endI - 3; i--) {
    if (/^\(.*\)$/.test(linhas[i])) continue;
    nome = linhas[i]; break;
  }
  return {
    envio: pegar(t, /Envio:\s*([\d ]+)/i).replace(/\s/g, ''),
    nome,
    cep: cepI >= 0 ? linhas[cepI].replace(/\D/g, '') : '',
    nf: pegar(t, /\bNF:\s*(\d+)/i),
  };
}

function dadosDanfe(cel) {
  const linhas = cel.linhas.map(l => l.texto);
  const t = linhas.join('\n');
  let chave = '';
  for (const l of linhas) {
    const m = l.match(/(?:^|\D)(\d{44})(?:\D|$)/);
    if (m) { chave = m[1]; break; }
  }
  const numero = pegar(t, /N[úu]mero\s*([\d.,]+)/i).replace(/\D/g, '');
  // a série às vezes gruda na chave quando as colunas ficam na mesma linha
  let serie = pegar(t, /S[ée]rie\s*(\d+)/i);
  if (chave && serie.endsWith(chave)) serie = serie.slice(0, -chave.length);
  if (serie.length > 3) serie = serie.slice(0, 3);
  const prot = t.match(/(\d{15})\s+(\d{2}\/\d{2}\/\d{4}\s+[\d:]+)/);
  const linhaRem = linhas.find(l => /^CNPJ:|^CPF:/i.test(l)) || '';
  const iDest = linhas.findIndex(l => /^DESTINAT[ÁA]RIO:/i.test(l));
  let ufDest = '';
  for (let i = iDest; i >= 0 && i < linhas.length && i <= iDest + 3; i++) {
    const m = linhas[i].match(/UF:\s*([A-Z]{2})/);
    if (m) { ufDest = m[1]; break; }
  }
  return {
    tipo: pegar(t, /(\d\s*-\s*(?:Sa[íi]da|Entrada))/i).replace(/Saida/i, 'Saída'),
    numero,
    serie,
    emissao: pegar(t, /Emiss[ãa]o\s*(\d{2}\/\d{2}\/\d{4})/i),
    protocolo: prot ? `${prot[1]} ${prot[2]}` : '',
    remNome: pegar(t, /Remetente:\s*([^\n]+)/i),
    remDoc: pegar(linhaRem, /(?:CNPJ|CPF):\s*([\d.\-\/]+)/i),
    remIE: pegar(linhaRem, /INSCRI[ÇC][ÃA]O ESTADUAL:\s*(\S+)/i),
    remUF: pegar(linhaRem, /UF:\s*([A-Z]{2})/),
    destNome: iDest >= 0 ? linhas[iDest].replace(/^DESTINAT[ÁA]RIO:\s*/i, '').replace(/\s*UF:.*$/, '') : '',
    destDoc: pegar(t, /DESTINAT[ÁA]RIO:[\s\S]*?(?:CNPJ|CPF)(?:\/CPF)?:\s*([\d.\-\/]+)/i),
    destUF: ufDest,
    chave,
  };
}

function dadosDace(cel) {
  const t = cel.texto.replace(/\n/g, ' ');
  const g = re => pegar(t, re);
  return {
    numero: g(/N[º°o]\s*(\d+)/i),
    serie: g(/S[ÉE]RIE\s*(\d+)/i),
    emissao: g(/DATA DE EMISS[ÃA]O:\s*([\d\-\/]+\s+[\d:]+)/i),
    remDoc: g(/CNPJ\/CPF REMETENTE:\s*([\d.\-\/]+)/i),
    remNome: g(/NOME REMETENTE:\s*(.+?)\s+CIDADE-UF REMETENTE/i),
    remCidade: g(/CIDADE-UF REMETENTE:\s*(.+?)\s+ENDERE/i),
    destDoc: g(/CNPJ\/CPF DESTINAT[ÁA]RIO:\s*([\d.\-\/]+)/i),
    destNome: g(/NOME DESTINAT[ÁA]RIO:\s*(.+?)\s+CIDADE-UF DESTINAT/i),
    destCidade: g(/CIDADE-UF DESTINAT[ÁA]RIO:\s*(.+?)\s+ENDERE/i),
    destCep: g(/ENDERE[ÇC]O DESTINAT[ÁA]RIO:.*?CEP:\s*(\d{5}-?\d{3})/i).replace(/\D/g, ''),
    chave: (t.match(/Chave de Acesso DC-e\s*([\d ]{44,60})/i) || [, ''])[1].replace(/\D/g, '').slice(0, 44),
  };
}

// lista de separação (página "Identificação / Produtos")
function lerListaSeparacao(lido) {
  const porEnvio = {};
  for (const pg of lido.paginas) {
    const linhas = linhasDeTexto(pg.itens);
    if (!linhas.some(l => /Identifi+ca[çc][ãa]o/i.test(l.texto))) continue;
    // separa as colunas pelo x do cabeçalho "Produtos"
    const cab = linhas.find(l => /Produtos/.test(l.texto));
    const itensProd = pg.itens.filter(i => i.str.trim());
    const xProd = (itensProd.find(i => i.str.trim() === 'Produtos') || { x: pg.W * 0.4 }).x - 10;
    const esquerda = linhasDeTexto(pg.itens.filter(i => i.x < xProd));
    const direita = linhasDeTexto(pg.itens.filter(i => i.x >= xProd));
    const envios = esquerda.filter(l => /^Envio:/i.test(l.texto)).map(l => ({ y: l.y, envio: l.texto.replace(/\D/g, '') }));
    envios.forEach((e, i) => {
      const topo = e.y + 14;
      const fundo = i + 1 < envios.length ? envios[i + 1].y + 14 : -Infinity;
      const bloco = direita.filter(l => l.y <= topo && l.y > fundo && (!cab || l.y < cab.y - 2));
      const produtos = [];
      let atual = null;
      for (const l of bloco) {
        if (/^SKU:/i.test(l.texto)) { if (atual) atual.sku = l.texto.replace(/^SKU:\s*/i, ''); continue; }
        if (/^Quantidade:/i.test(l.texto)) { if (atual) atual.qtd = parseInt(l.texto.replace(/\D/g, ''), 10) || 1; continue; }
        if (/^Varia[çc][ãa]o|^Cor:|^Tamanho:/i.test(l.texto)) { if (atual) atual.variacao = l.texto; continue; }
        atual = { nome: l.texto, sku: '', qtd: 1 };
        produtos.push(atual);
      }
      porEnvio[e.envio] = produtos;
    });
  }
  return porEnvio;
}

// ---------------------------------------------------------------- análise

export async function analisar(arquivos) {
  // arquivos: [{ nome, bytes }]
  const etiquetas = [];
  const daces = [];
  const avisos = [];
  const fontes = [];
  const listas = {};

  for (const arq of arquivos) {
    let lido;
    try { lido = await lerPdf(arq.bytes, arq.nome); }
    catch (e) { avisos.push(`Não consegui abrir "${arq.nome}": ${e.message}`); continue; }
    const fonteIdx = fontes.length;
    fontes.push({ nome: arq.nome, bytes: arq.bytes });
    Object.assign(listas, lerListaSeparacao(lido));

    const celulas = montarCelulas(lido);
    if (!celulas.some(c => c.tipo === 'etiqueta')) {
      // PDF que já vem uma etiqueta por página: usa a página inteira
      for (const pg of lido.paginas) {
        const linhas = linhasDeTexto(pg.itens);
        const texto = linhas.map(l => l.texto).join('\n');
        if (classificar(texto) !== 'etiqueta') continue;
        const cel = { pedacos: [{ pagina: pg.indice, x0: 0, y0: 0, x1: pg.W, y1: pg.H }], linhas, texto, tipo: 'etiqueta' };
        etiquetas.push({ fonte: fonteIdx, cel, ...dadosEtiqueta(cel), ordem: etiquetas.length });
      }
      if (!etiquetas.length) avisos.push(`Não achei etiquetas do Mercado Livre em "${arq.nome}".`);
    }
    let ultimaEtiqueta = null;
    for (const cel of celulas) {
      if (cel.tipo === 'etiqueta') {
        ultimaEtiqueta = { fonte: fonteIdx, cel, ...dadosEtiqueta(cel), ordem: etiquetas.length };
        etiquetas.push(ultimaEtiqueta);
      } else if (cel.tipo === 'dace' || cel.tipo === 'danfe') {
        daces.push({ fonte: fonteIdx, cel, tipo: cel.tipo, dados: cel.tipo === 'dace' ? dadosDace(cel) : dadosDanfe(cel), anterior: ultimaEtiqueta });
      }
    }
  }

  // casa cada DACE com a etiqueta certa: CEP + nome; senão, a etiqueta logo antes dela
  for (const d of daces) {
    let alvo = null;
    if (d.tipo === 'danfe' && d.dados?.numero) {
      // a etiqueta do ML traz "NF: 3237" impresso
      alvo = etiquetas.find(e => !e.dace && e.nf && String(+e.nf) === String(+d.dados.numero));
    } else if (d.dados) {
      const nomeD = normaliza(d.dados.destNome);
      alvo = etiquetas.find(e => !e.dace && e.cep && e.cep === d.dados.destCep && normaliza(e.nome).split(' ')[0] === nomeD.split(' ')[0])
          || etiquetas.find(e => !e.dace && e.cep && e.cep === d.dados.destCep);
    }
    if (!alvo && d.anterior && !d.anterior.dace) alvo = d.anterior;
    if (alvo) alvo.dace = d;
    else avisos.push(`Sobrou uma ${d.tipo.toUpperCase()} sem etiqueta${d.dados?.destNome ? ` (${d.dados.destNome})` : ''}.`);
  }

  for (const e of etiquetas) e.produtos = listas[e.envio] || [];

  return { etiquetas, fontes, avisos };
}

// ---------------------------------------------------------------- geração

function ascii(s) {
  // fontes padrão do PDF usam WinAnsi: troca o que não existe nela
  return (s || '').replace(/[“”]/g, '"').replace(/[‘’]/g, "'").replace(/[–—]/g, '-')
    .replace(/[^\x20-\x7E\u00A0-\u00FF]/g, '');
}

function cabe(font, texto, tam, largura) {
  texto = ascii(texto);
  if (font.widthOfTextAtSize(texto, tam) <= largura) return texto;
  while (texto.length > 1 && font.widthOfTextAtSize(texto + '…', tam) > largura) texto = texto.slice(0, -1);
  return texto.trimEnd() + '…';
}

function desenharQR(page, texto, x, y, lado) {
  const qr = QRCode.create(texto, { errorCorrectionLevel: 'M' });
  const n = qr.modules.size;
  const m = lado / n;
  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) {
      if (!qr.modules.get(r, c)) continue;
      // junta módulos pretos vizinhos na mesma linha pra gerar menos retângulos
      let fim = c;
      while (fim + 1 < n && qr.modules.get(r, fim + 1)) fim++;
      page.drawRectangle({ x: x + c * m, y: y + lado - (r + 1) * m, width: (fim - c + 1) * m + 0.05, height: m + 0.05, color: rgb(0, 0, 0) });
      c = fim;
    }
  }
}

function urlDace(chave) {
  return `https://www.fazenda.pr.gov.br/dce/qrcode?chDCe=${chave}&tpAmb=1`;
}

async function embutirPedacos(out, srcDocs, fonte, cel) {
  const src = srcDocs[fonte];
  const res = [];
  // folga de 1 pt pra não cortar a linha da borda no meio (menos onde a célula foi costurada)
  const F = 1;
  cel.pedacos.forEach((pd, i) => { pd._cima = i === 0 ? F : 0; pd._baixo = i === cel.pedacos.length - 1 ? F : 0; });
  for (const pd of cel.pedacos) {
    const pg = src.getPage(pd.pagina);
    const box = { left: pd.x0 - F, bottom: pd.y0 - pd._baixo, right: pd.x1 + F, top: pd.y1 + pd._cima };
    const emb = await out.embedPage(pg, box);
    res.push({ emb, w: box.right - box.left, h: box.top - box.bottom });
  }
  return res;
}

function desenharPedacos(page, pedacos, x, yTopo, larguraMax, alturaMax) {
  const w = Math.max(...pedacos.map(p => p.w));
  const h = pedacos.reduce((s, p) => s + p.h, 0);
  const esc = Math.min(larguraMax / w, alturaMax / h);
  const ox = x + (larguraMax - w * esc) / 2;
  let y = yTopo;
  for (const p of pedacos) {
    y -= p.h * esc;
    page.drawPage(p.emb, { x: ox, y, width: p.w * esc, height: p.h * esc });
  }
  return { altura: h * esc, escala: esc };
}

function faixaDace(page, fonts, d, x, y, largura, altura) {
  const { reg, bold } = fonts;
  page.drawRectangle({ x, y, width: largura, height: altura, borderColor: rgb(0, 0, 0), borderWidth: 0.6 });
  const lado = altura - 6;
  if (d.chave.length === 44) desenharQR(page, urlDace(d.chave), x + 3, y + 3, lado);
  const tx = x + lado + 8;
  const tw = largura - (tx - x) - 3;
  let ty = y + altura - 8.5;
  const linha = (txt, font, tam, gap = 1.6) => {
    page.drawText(cabe(font, txt, tam, tw), { x: tx, y: ty, size: tam, font, color: rgb(0, 0, 0) });
    ty -= tam + gap;
  };
  linha('DACE RESUMIDA - DECL. AUXILIAR DE CONTEÚDO ELETRÔNICA', bold, 5.6);
  linha(`Nº ${d.numero}   Série ${d.serie}   Emissão ${d.emissao}`, bold, 6.2);
  linha(`Rem.: ${d.remNome}  ${d.remDoc}`, reg, 5.8, 0.8);
  linha(`        ${d.remCidade}`, reg, 5.8);
  linha(`Dest.: ${d.destNome}  ${d.destDoc}`, reg, 5.8, 0.8);
  linha(`        ${d.destCidade}  CEP ${d.destCep.replace(/(\d{5})(\d{3})/, '$1-$2')}`, reg, 5.8);
  page.drawText('Chave de Acesso DC-e', { x: tx, y: ty, size: 4.8, font: reg });
  ty -= 6.6;
  page.drawText(cabe(bold, d.chave.replace(/(\d{4})(?=\d)/g, '$1 '), 6, tw), { x: tx, y: ty, size: 6, font: bold });
}

// módulo de 0,254 mm: dá 2 pontos exatos em 203 dpi e 3 em 300 dpi, barras sempre retinhas
const MODULO = 0.254 * MM;

function desenharCode128(page, digitos, xCentro, y, altura) {
  const larguras = code128C(digitos);
  const total = larguras.reduce((s, w) => s + w, 0) * MODULO;
  let x = xCentro - total / 2;
  larguras.forEach((w, i) => {
    if (i % 2 === 0) page.drawRectangle({ x, y, width: w * MODULO, height: altura, color: rgb(0, 0, 0) });
    x += w * MODULO;
  });
  return total;
}

function faixaDanfe(page, fonts, d, x, y, largura, altura) {
  const { reg, bold } = fonts;
  page.drawRectangle({ x, y, width: largura, height: altura, borderColor: rgb(0, 0, 0), borderWidth: 0.6 });
  const tx = x + 4, tw = largura - 8;
  let ty = y + altura - 8.5;
  const linha = (txt, font, tam, gap = 1.6) => {
    page.drawText(cabe(font, txt, tam, tw), { x: tx, y: ty, size: tam, font, color: rgb(0, 0, 0) });
    ty -= tam + gap;
  };
  linha(`DANFE SIMPLIFICADO - ETIQUETA    ${d.tipo || '1 - Saída'}`, bold, 6.2);
  linha(`Nº ${Number(d.numero).toLocaleString('pt-BR')}   Série ${d.serie}   Emissão ${d.emissao}   Protocolo ${d.protocolo}`, bold, 5.8);
  linha(`Rem.: ${d.remNome}`, reg, 5.6, 0.8);
  linha(`        CNPJ ${d.remDoc}${d.remIE ? '   IE ' + d.remIE : ''}${d.remUF ? '   UF ' + d.remUF : ''}`, reg, 5.6);
  linha(`Dest.: ${d.destNome}${d.destDoc ? '   ' + d.destDoc : ''}${d.destUF ? '   UF ' + d.destUF : ''}`, reg, 5.6);
  const altBarras = ty - (y + 12);
  desenharCode128(page, d.chave, x + largura / 2, y + 10.5, altBarras);
  const chaveTxt = d.chave.replace(/(\d{4})(?=\d)/g, '$1 ');
  const cw = bold.widthOfTextAtSize(chaveTxt, 6);
  page.drawText(chaveTxt, { x: x + (largura - cw) / 2, y: y + 3.5, size: 6, font: bold });
}

export async function gerar(analise, opcoes = {}) {
  const o = { ...DEFAULTS, ...opcoes };
  const W = o.larguraMM * MM, H = o.alturaMM * MM, M = o.margemMM * MM;
  const out = await PDFDocument.create();
  out.setTitle('Etiquetas - EZlabel');
  out.setCreator('EZlabel');
  const fonts = { reg: await out.embedFont(StandardFonts.Helvetica), bold: await out.embedFont(StandardFonts.HelveticaBold) };
  const srcDocs = [];
  for (const f of analise.fontes) srcDocs.push(await PDFDocument.load(f.bytes, { ignoreEncryption: true }));

  let lista = [...analise.etiquetas];
  if (o.ordenar === 'sku') lista.sort((a, b) => (a.produtos[0]?.sku || '').localeCompare(b.produtos[0]?.sku || '') || a.ordem - b.ordem);
  if (o.ordenar === 'nome') lista.sort((a, b) => normaliza(a.nome).localeCompare(normaliza(b.nome)));

  const total = lista.length;
  for (let i = 0; i < total; i++) {
    const e = lista[i];
    const page = out.addPage([W, H]);
    const pedacos = await embutirPedacos(out, srcDocs, e.fonte, e.cel);

    const temFaixaDace = o.dace === 'faixa' && e.dace?.dados?.chave;
    const prods = o.produto ? e.produtos : [];
    const altProd = prods.length ? Math.min(prods.length, 3) * 8 + 3 : 0;
    const altDace = temFaixaDace ? (e.dace.tipo === 'danfe' ? 28 : 26) * MM : 0;
    const altNum = o.numerar && !altProd ? 7 : 0;
    const gap = (altDace ? 1.2 * MM : 0) + (altProd ? 1 * MM : 0);
    const areaEtiq = H - 2 * M - altDace - altProd - altNum - gap;

    // etiqueta
    const topo = H - M - altNum;
    const { altura } = desenharPedacos(page, pedacos, M, topo, W - 2 * M, areaEtiq);

    // número da etiqueta
    if (o.numerar) {
      const txt = `${i + 1}/${total}`;
      const tam = 7;
      const tw = fonts.bold.widthOfTextAtSize(txt, tam);
      if (altProd) {
        // vai na linha do produto, à direita
      } else page.drawText(txt, { x: W - M - tw, y: H - M - tam + 1, size: tam, font: fonts.bold });
    }

    // produtos
    let y = topo - altura - (altProd ? 1 * MM : 0);
    if (altProd) {
      const numTxt = o.numerar ? `${i + 1}/${total}` : '';
      const numW = numTxt ? fonts.bold.widthOfTextAtSize(numTxt, 7) + 4 : 0;
      page.drawRectangle({ x: M, y: y - altProd, width: W - 2 * M, height: altProd, color: rgb(0, 0, 0) });
      let py = y - 8.2;
      prods.slice(0, 3).forEach((p, k) => {
        const extra = k === 2 && prods.length > 3 ? ` (+${prods.length - 3})` : '';
        const txt = `${p.qtd}x ${p.nome}${p.variacao ? ' ' + p.variacao : ''}${extra}`;
        page.drawText(cabe(fonts.bold, txt, 7, W - 2 * M - 6 - numW), { x: M + 3, y: py, size: 7, font: fonts.bold, color: rgb(1, 1, 1) });
        py -= 8;
      });
      if (numTxt) page.drawText(numTxt, { x: W - M - numW + 1, y: y - 8.2, size: 7, font: fonts.bold, color: rgb(1, 1, 1) });
      y -= altProd;
    }

    if (temFaixaDace) {
      if (e.dace.tipo === 'danfe') faixaDanfe(page, fonts, e.dace.dados, M, M, W - 2 * M, altDace);
      else faixaDace(page, fonts, e.dace.dados, M, M, W - 2 * M, altDace);
    }

    // DACE/DANFE completa em página própria
    if ((o.dace === 'pagina' || (o.dace === 'faixa' && e.dace && !temFaixaDace)) && e.dace) {
      const pd = out.addPage([W, H]);
      const pedD = await embutirPedacos(out, srcDocs, e.dace.fonte, e.dace.cel);
      desenharPedacos(pd, pedD, M, H - M, W - 2 * M, H - 2 * M);
    }
  }
  return await out.save();
}

export function resumo(analise) {
  return analise.etiquetas.map(e => ({
    envio: e.envio,
    nome: e.nome,
    cep: e.cep,
    produtos: e.produtos,
    documento: e.dace ? `${e.dace.tipo === 'dace' ? 'DACE' : 'DANFE'} nº ${e.dace.dados?.numero || '?'}` : '',
  }));
}
