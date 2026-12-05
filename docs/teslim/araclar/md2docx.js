// Basit Markdown → DOCX dönüştürücü (bu projenin rapor biçimi için).
// Kullanım: npm i docx && node md2docx.js girdi.md cikti.docx "Alt bilgi metni"
const fs = require('fs');
const d = require('docx');
const { Document, Packer, Paragraph, TextRun, Table, TableRow, TableCell, WidthType, ShadingType,
  AlignmentType, HeadingLevel, LevelFormat, BorderStyle, Footer, PageNumber, TableLayoutType } = d;

const [, , girdi, cikti, altBilgi] = process.argv;
const satirlar = fs.readFileSync(girdi, 'utf8').replace(/\r/g, '').split('\n');

const FONT = 'Calibri', MONO = 'Consolas';
const SAYFA_GENISLIK = 11906 - 2 * 1134; // A4, 2 cm kenar

function satirIci(metin, temel = {}) {
  // **kalın**, `kod`, *eğik* parçalarına böl
  const parcalar = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`|\*[^*\s][^*]*\*)/g;
  let son = 0, m;
  while ((m = re.exec(metin))) {
    if (m.index > son) parcalar.push(new TextRun({ text: metin.slice(son, m.index), font: FONT, ...temel }));
    const p = m[0];
    if (p.startsWith('**')) parcalar.push(new TextRun({ text: p.slice(2, -2), bold: true, font: FONT, ...temel }));
    else if (p.startsWith('`')) parcalar.push(new TextRun({ text: p.slice(1, -1), font: MONO, size: (temel.size || 22) - 2, color: '1F3B57', ...temel, font: MONO }));
    else parcalar.push(new TextRun({ text: p.slice(1, -1), italics: true, font: FONT, ...temel }));
    son = m.index + p.length;
  }
  if (son < metin.length) parcalar.push(new TextRun({ text: metin.slice(son), font: FONT, ...temel }));
  return parcalar;
}

function tablo(rows) {
  const hucreler = rows.map(r => r.replace(/^\||\|$/g, '').split('|').map(h => h.trim()));
  const sutun = Math.max(...hucreler.map(r => r.length));
  const uzun = Array(sutun).fill(4);
  hucreler.forEach(r => r.forEach((h, i) => { uzun[i] = Math.max(uzun[i], Math.min(h.length, 60)); }));
  const toplam = uzun.reduce((a, b) => a + b, 0);
  let gen = uzun.map(u => Math.max(900, Math.round(SAYFA_GENISLIK * u / toplam)));
  const fark = SAYFA_GENISLIK - gen.reduce((a, b) => a + b, 0);
  gen[gen.indexOf(Math.max(...gen))] += fark;
  const kenar = { style: BorderStyle.SINGLE, size: 4, color: 'B7C4CC' };
  return new Table({
    width: { size: SAYFA_GENISLIK, type: WidthType.DXA },
    columnWidths: gen,
    layout: TableLayoutType.FIXED,
    rows: hucreler.map((r, ri) => new TableRow({
      tableHeader: ri === 0,
      children: Array.from({ length: sutun }, (_, i) => new TableCell({
        width: { size: gen[i], type: WidthType.DXA },
        shading: ri === 0 ? { type: ShadingType.CLEAR, fill: '1F4E5F', color: 'auto' } : (ri % 2 === 0 ? { type: ShadingType.CLEAR, fill: 'F2F6F7', color: 'auto' } : undefined),
        borders: { top: kenar, bottom: kenar, left: kenar, right: kenar },
        margins: { top: 60, bottom: 60, left: 100, right: 100 },
        children: [new Paragraph({ spacing: { before: 0, after: 0 }, children: satirIci(r[i] || '', ri === 0 ? { bold: true, color: 'FFFFFF', size: 19 } : { size: 19 }) })]
      }))
    }))
  });
}

const govde = [];
let i = 0, paragrafTampon = [], sayiOrnek = 0, oncekiSayi = false;
function paragrafiBosalt() {
  if (paragrafTampon.length) {
    govde.push(new Paragraph({ spacing: { after: 120, line: 276 }, children: satirIci(paragrafTampon.join(' ')) }));
    paragrafTampon = [];
  }
}

while (i < satirlar.length) {
  const s = satirlar[i];
  if (s.startsWith('```')) {
    paragrafiBosalt();
    i++;
    const kod = [];
    while (i < satirlar.length && !satirlar[i].startsWith('```')) kod.push(satirlar[i++]);
    i++;
    kod.forEach((k, j) => govde.push(new Paragraph({
      shading: { type: ShadingType.CLEAR, fill: 'F3F4F6', color: 'auto' },
      spacing: { before: j === 0 ? 80 : 0, after: j === kod.length - 1 ? 160 : 0, line: 240 },
      indent: { left: 120, right: 120 },
      children: [new TextRun({ text: k.length ? k : ' ', font: MONO, size: 16 })]
    })));
    continue;
  }
  if (s.startsWith('|')) {
    paragrafiBosalt();
    const rows = [];
    while (i < satirlar.length && satirlar[i].startsWith('|')) {
      if (!/^\|[\s:|-]+\|?$/.test(satirlar[i])) rows.push(satirlar[i]);
      i++;
    }
    govde.push(tablo(rows));
    govde.push(new Paragraph({ spacing: { after: 120 }, children: [] }));
    continue;
  }
  let m;
  if (!/^\d+\. /.test(s) && s.trim() !== '' && !/^\s{2,}\S/.test(s)) oncekiSayi = false;
  if ((m = s.match(/^(#{1,3}) (.*)/))) {
    paragrafiBosalt();
    const duzey = m[1].length;
    govde.push(new Paragraph({
      heading: duzey === 1 ? HeadingLevel.TITLE : duzey === 2 ? HeadingLevel.HEADING_1 : HeadingLevel.HEADING_2,
      
      children: satirIci(m[2])
    }));
  } else if (/^---+$/.test(s.trim())) {
    paragrafiBosalt();
  } else if ((m = s.match(/^- \[ \] (.*)/))) {
    paragrafiBosalt();
    govde.push(new Paragraph({ numbering: { reference: 'kutu', level: 0 }, spacing: { after: 60 }, children: satirIci(m[1]) }));
  } else if ((m = s.match(/^(\s*)- (.*)/))) {
    paragrafiBosalt();
    govde.push(new Paragraph({ numbering: { reference: 'madde', level: m[1].length >= 2 ? 1 : 0 }, spacing: { after: 60 }, children: satirIci(m[2]) }));
  } else if ((m = s.match(/^\d+\. (.*)/))) {
    paragrafiBosalt();
    if (!oncekiSayi) sayiOrnek++; oncekiSayi = true; govde.push(new Paragraph({ numbering: { reference: 'sayi', level: 0, instance: sayiOrnek }, spacing: { after: 60 }, children: satirIci(m[1]) }));
  } else if ((m = s.match(/^> ?(.*)/))) {
    paragrafiBosalt();
    govde.push(new Paragraph({
      indent: { left: 360 }, spacing: { after: 100 },
      border: { left: { style: BorderStyle.SINGLE, size: 12, color: '7FA7B5', space: 8 } },
      children: satirIci(m[1], { italics: true, color: '3C5560' })
    }));
  } else if (s.trim() === '') {
    paragrafiBosalt();
  } else if (/^\s{2,}\S/.test(s) && govde.length && paragrafTampon.length === 0) {
    // Madde devam satırı
    govde.push(new Paragraph({ indent: { left: 720 }, spacing: { after: 60 }, children: satirIci(s.trim()) }));
  } else {
    if (paragrafTampon.length === 1 && /^\*\*[^*]+\*\*$/.test(paragrafTampon[0])) paragrafiBosalt();
    paragrafTampon.push(s.trim());
  }
  i++;
}
paragrafiBosalt();

const doc = new Document({
  creator: 'BelediyeBaşvuru ekibi',
  title: satirlar[0].replace(/^#\s*/, ''),
  styles: {
    default: { document: { run: { font: FONT, size: 22 } } },
    paragraphStyles: [
      { id: 'Title', name: 'Title', basedOn: 'Normal', next: 'Normal', run: { font: FONT, size: 44, bold: true, color: '1F4E5F' }, paragraph: { spacing: { before: 0, after: 200 }, keepNext: true } },
      { id: 'Heading1', name: 'Heading 1', basedOn: 'Normal', next: 'Normal', quickFormat: true, run: { font: FONT, size: 32, bold: true, color: '1F4E5F' }, paragraph: { spacing: { before: 360, after: 160 }, keepNext: true, outlineLevel: 0 } },
      { id: 'Heading2', name: 'Heading 2', basedOn: 'Normal', next: 'Normal', quickFormat: true, run: { font: FONT, size: 26, bold: true, color: '2E6B7E' }, paragraph: { spacing: { before: 240, after: 100 }, keepNext: true, outlineLevel: 1 } },
    ]
  },
  numbering: {
    config: [
      { reference: 'madde', levels: [
        { level: 0, format: LevelFormat.BULLET, text: '•', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 270 } } } },
        { level: 1, format: LevelFormat.BULLET, text: '–', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 1080, hanging: 270 } } } }] },
      { reference: 'kutu', levels: [{ level: 0, format: LevelFormat.BULLET, text: '☐', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 300 } } } }] },
      { reference: 'sayi', levels: [{ level: 0, format: LevelFormat.DECIMAL, text: '%1.', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 300 } } } }] },
    ]
  },
  sections: [{
    properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1134, bottom: 1134, left: 1134, right: 1134 } } },
    footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [
      new TextRun({ text: (altBilgi || '') + '  ·  Sayfa ', font: FONT, size: 16, color: '7A8A90' }),
      new TextRun({ children: [PageNumber.CURRENT], font: FONT, size: 16, color: '7A8A90' })] })] }) },
    children: govde
  }]
});

Packer.toBuffer(doc).then(b => { fs.writeFileSync(cikti, b); console.log('yazıldı', cikti, b.length); });
