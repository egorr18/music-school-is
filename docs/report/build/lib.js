// Допоміжні функції для генерації пояснювальної записки за методичкою:
// Times New Roman 12 пт, інтервал 1,5, абзацний відступ 1,25 см, вирівнювання за шириною.
const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');
const {
  Paragraph, TextRun, HeadingLevel, AlignmentType, Table, TableRow, TableCell, WidthType, BorderStyle,
  ImageRun, ShadingType, VerticalAlign, TableLayoutType,
} = require('docx');

const FONT = 'Times New Roman';
const MONO = 'Courier New';
const PAGE_W_DXA = 11906 - 1134 - 567;      // A4 мінус поля 20 і 10 мм
const LINE = 360;                            // 1,5 інтервалу
const INDENT = 709;                          // 1,25 см

let fig = {}, tab = {}, lst = {};
const counters = () => ({ fig, tab, lst });

// Простий розбір **жирного** і `коду` у тексті абзацу
function runs(text, base = {}) {
  const out = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`)/g;
  let last = 0, m;
  while ((m = re.exec(text))) {
    if (m.index > last) out.push(new TextRun({ text: text.slice(last, m.index), font: FONT, size: 24, ...base }));
    const t = m[0];
    if (t.startsWith('**')) out.push(new TextRun({ text: t.slice(2, -2), bold: true, font: FONT, size: 24, ...base }));
    else out.push(new TextRun({ text: t.slice(1, -1), font: MONO, size: 22, ...base }));
    last = m.index + t.length;
  }
  if (last < text.length) out.push(new TextRun({ text: text.slice(last), font: FONT, size: 24, ...base }));
  return out;
}

const P = (text, opts = {}) => new Paragraph({
  children: runs(text),
  alignment: opts.align ?? AlignmentType.JUSTIFIED,
  indent: { firstLine: opts.noIndent ? 0 : INDENT },
  spacing: { line: LINE, before: 0, after: 0 },
  keepNext: opts.keepNext,
});

const H1 = (text) => new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun({ text })], pageBreakBefore: true });
const H2 = (text) => new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun({ text })] });
const H3 = (text) => new Paragraph({ heading: HeadingLevel.HEADING_3, children: [new TextRun({ text })] });

// Маркований список із тире (numbering "dash")
const UL = (items) => items.map(t => new Paragraph({
  children: runs(t), numbering: { reference: 'dash', level: 0 },
  alignment: AlignmentType.JUSTIFIED, spacing: { line: LINE, before: 0, after: 0 },
}));
// Нумерований список 1) 2) …
let olId = 0;
const OL = (items, align = AlignmentType.JUSTIFIED) => { const ref = 'ol' + (++olId); OL.refs.push(ref); return items.map(t => new Paragraph({
  children: runs(t), numbering: { reference: ref, level: 0 },
  alignment: align, spacing: { line: LINE, before: 0, after: 0 },
})); };
OL.refs = [];

// Підпис таблиці: «Таблиця N.M» праворуч, під ним назва по центру
function tableCaption(chapter, title) {
  tab[chapter] = (tab[chapter] || 0) + 1;
  const n = `${chapter}.${tab[chapter]}`;
  return { n, paras: [
    new Paragraph({ children: [new TextRun({ text: `Таблиця ${n}`, font: FONT, size: 24 })], alignment: AlignmentType.RIGHT,
      spacing: { line: LINE, before: 120, after: 0 }, keepNext: true }),
    new Paragraph({ children: [new TextRun({ text: title, font: FONT, size: 24 })], alignment: AlignmentType.CENTER,
      spacing: { line: LINE, before: 0, after: 60 }, keepNext: true }),
  ] };
}

const border = { style: BorderStyle.SINGLE, size: 4, color: '000000' };
const borders = { top: border, bottom: border, left: border, right: border };

function cell(text, width, { bold = false, shade, span, align = AlignmentType.LEFT, size = 20 } = {}) {
  const lines = String(text).split('\n');
  return new TableCell({
    width: { size: width, type: WidthType.DXA }, borders, columnSpan: span,
    margins: { top: 40, bottom: 40, left: 80, right: 80 }, verticalAlign: VerticalAlign.TOP,
    shading: shade ? { fill: shade, type: ShadingType.CLEAR, color: 'auto' } : undefined,
    children: lines.map(l => new Paragraph({ children: runs(l, { size, bold }).map(r => r), alignment: align, spacing: { line: 240, before: 0, after: 0 } })),
  });
}

// Таблиця даних: header — масив назв, widths — частки, rows — масив масивів; footer — рядок на всю ширину
function dataTable(header, fractions, rows, { footer, size = 20 } = {}) {
  const total = PAGE_W_DXA;
  const widths = fractions.map(f => Math.floor(total * f));
  widths[widths.length - 1] += total - widths.reduce((a, b) => a + b, 0);
  const trs = [new TableRow({ tableHeader: true, cantSplit: true,
    children: header.map((h, i) => cell(h, widths[i], { bold: true, shade: 'E7E6E6', align: AlignmentType.CENTER, size })) })];
  for (const r of rows) trs.push(new TableRow({ cantSplit: true, children: r.map((c, i) => cell(c, widths[i], { size })) }));
  if (footer) trs.push(new TableRow({ cantSplit: true, children: [cell(footer, total, { span: header.length, size })] }));
  return new Table({ width: { size: total, type: WidthType.DXA }, columnWidths: widths, rows: trs, layout: TableLayoutType.FIXED });
}

function imgSize(file) {
  const out = execSync(`sips -g pixelWidth -g pixelHeight "${file}"`).toString();
  const w = +out.match(/pixelWidth: (\d+)/)[1], h = +out.match(/pixelHeight: (\d+)/)[1];
  return { w, h };
}

// Рисунок: зображення по центру, під ним «Рисунок N.M – Назва» по центру
function figure(chapter, file, title, { maxW = 600, maxH = 760 } = {}) {
  fig[chapter] = (fig[chapter] || 0) + 1;
  const n = `${chapter}.${fig[chapter]}`;
  const { w, h } = imgSize(file);
  let width = maxW, height = Math.round(h * maxW / w);
  if (height > maxH) { height = maxH; width = Math.round(w * maxH / h); }
  const type = path.extname(file).slice(1).replace('jpeg', 'jpg');
  return { n, paras: [
    new Paragraph({ children: [new ImageRun({ type, data: fs.readFileSync(file), transformation: { width, height } })],
      alignment: AlignmentType.CENTER, spacing: { before: 120, after: 60, line: 240 }, keepNext: true }),
    new Paragraph({ children: [new TextRun({ text: `Рисунок ${n} – ${title}`, font: FONT, size: 24 })],
      alignment: AlignmentType.CENTER, spacing: { line: LINE, before: 0, after: 120 } }),
  ] };
}

// Кілька зображень в один ряд (мобільні скріншоти) з одним підписом
function figureRow(chapter, files, title, each = 190) {
  fig[chapter] = (fig[chapter] || 0) + 1;
  const n = `${chapter}.${fig[chapter]}`;
  const none = { style: BorderStyle.NONE, size: 0, color: 'FFFFFF' };
  const nb = { top: none, bottom: none, left: none, right: none };
  const w = Math.floor(PAGE_W_DXA / files.length);
  const row = new TableRow({ children: files.map(f => {
    const s = imgSize(f);
    return new TableCell({ width: { size: w, type: WidthType.DXA }, borders: nb, children: [new Paragraph({ alignment: AlignmentType.CENTER,
      children: [new ImageRun({ type: 'jpg', data: fs.readFileSync(f), transformation: { width: each, height: Math.round(s.h * each / s.w) } })] })] });
  }) });
  return { n, paras: [
    new Table({ width: { size: PAGE_W_DXA, type: WidthType.DXA }, columnWidths: files.map(() => w), rows: [row], borders: { top: none, bottom: none, left: none, right: none, insideHorizontal: none, insideVertical: none } }),
    new Paragraph({ children: [new TextRun({ text: `Рисунок ${n} – ${title}`, font: FONT, size: 24 })],
      alignment: AlignmentType.CENTER, spacing: { line: LINE, before: 60, after: 120 } }),
  ] };
}

// Лістинг коду: підпис над кодом, моноширинний шрифт 9 пт, одинарний інтервал, світла заливка
function listing(chapter, title, code) {
  lst[chapter] = (lst[chapter] || 0) + 1;
  const n = `${chapter}.${lst[chapter]}`;
  const lines = code.replace(/\t/g, '    ').replace(/\s+$/, '').split('\n');
  return { n, paras: [
    new Paragraph({ children: [new TextRun({ text: `Лістинг ${n} – ${title}`, font: FONT, size: 24 })],
      alignment: AlignmentType.LEFT, spacing: { line: LINE, before: 120, after: 60 }, keepNext: true }),
    ...lines.map((l, i) => new Paragraph({
      children: [new TextRun({ text: l.length ? l : ' ', font: MONO, size: 17 })],
      spacing: { line: 240, before: 0, after: i === lines.length - 1 ? 120 : 0 },
      shading: { fill: 'F2F2F2', type: ShadingType.CLEAR, color: 'auto' },
      keepLines: true,
      keepNext: lines.length <= 45 && i < lines.length - 1,   // короткий лістинг не розриваємо між сторінками
    })),
  ] };
}

const empty = () => new Paragraph({ children: [], spacing: { line: LINE, before: 0, after: 0 } });

module.exports = { P, H1, H2, H3, UL, OL, tableCaption, dataTable, figure, figureRow, listing, empty, runs, counters, FONT, MONO, LINE, INDENT, PAGE_W_DXA };
