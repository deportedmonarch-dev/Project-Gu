// Usage: node build.js <outDir>
// Writes the encoding-corrected copies 08-OWNER-QUESTIONNAIRE-CORRECTED.md and
// OWNER-QUESTIONNAIRE-CORRECTED.docx. The original 08-OWNER-QUESTIONNAIRE.md and
// OWNER-QUESTIONNAIRE.docx are preserved and never written by this script, because
// the Word file may hold the owner's answers.
const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, Table, TableRow, TableCell, WidthType,
  ShadingType, HeadingLevel, AlignmentType, BorderStyle, LevelFormat, Footer, PageNumber,
} = require("docx");

const outDir = process.argv[2];
if (!outDir) throw new Error("usage: node build.js <outDir>");
const MD_NAME = "08-OWNER-QUESTIONNAIRE-CORRECTED.md";
const DOCX_NAME = "OWNER-QUESTIONNAIRE-CORRECTED.docx";
for (const n of [MD_NAME, DOCX_NAME]) {
  if (n === "08-OWNER-QUESTIONNAIRE.md" || n === "OWNER-QUESTIONNAIRE.docx") throw new Error("refusing to overwrite the original questionnaire");
}
const NOTE = "Encoding-corrected copy of the original questionnaire (2026-12-14). The questions, options and recommendations are identical to the original; only the punctuation and the Markdown links are repaired. The original files are preserved unchanged. Revised and new questions are in Questionnaire Amendment 1.";
const Q = require("./questions.js");
const order = { P0: 0, P1: 1, P2: 2 };
const num = (id) => parseInt(id.slice(1), 10);
Q.sort((a, b) => order[a.p] - order[b.p] || num(a.id) - num(b.id));

const TITLE = "Project GU — Owner Deliberation Questionnaire";
const SUB = "Master Cultivation Design Specification · prepared 2026-12-14 · for owner and ChatGPT review";
const INTRO = [
  "Each question offers options with their consequences and a recommendation. Write your choice and any notes in the answer table under each question. You may choose an option, combine options or write your own answer.",
  "Priority 0 questions block Chunk 6 or the December 31 immortal slice. Priority 1 questions block the next chunks. Priority 2 questions can wait.",
  "References point to files in docs/design/master-cultivation/ (for example, 04 §4.3 is 04-CHUNKS-AND-CHUNK-6.md, section 4.3). No answer here is treated as a decision until you confirm it; ratified answers are then added to docs/DECISIONS.md.",
];
const PLABEL = { P0: "Priority 0 — needed before Chunk 6 and the December slice", P1: "Priority 1 — needed before Chunk 8 and I-2", P2: "Priority 2 — later chunks" };

// ---------- Markdown ----------
const md = [];
md.push(`# ${TITLE}`, "", `_${SUB}_`, "", `> ${NOTE}`, "");
md.push(`An editable Word version of this questionnaire is [${DOCX_NAME}](${DOCX_NAME}). Both are generated from one source, so their content is identical. Amendment 1: [12-QUESTIONNAIRE-AMENDMENT-1.md](12-QUESTIONNAIRE-AMENDMENT-1.md).`, "");
INTRO.forEach((t) => md.push(t, ""));
md.push("## Summary", "", "| ID | Priority | Area | Question |", "|---|---|---|---|");
Q.forEach((q) => md.push(`| [${q.id}](#${q.id.toLowerCase()}--${q.title.toLowerCase().replace(/[^a-z0-9 -]/g, "").replace(/ /g, "-")}) | ${q.p} | ${q.area} | ${q.title} |`));
let lastP = null;
Q.forEach((q) => {
  if (q.p !== lastP) { md.push("", `## ${PLABEL[q.p]}`); lastP = q.p; }
  md.push("", `### ${q.id} — ${q.title}`, "", `**${q.q}**`, "", q.ctx, "", "| Option | Consequence |", "|---|---|");
  q.opts.forEach(([o, c]) => md.push(`| ${o} | ${c} |`));
  md.push("", `**Recommendation:** ${q.rec}`, "", `Reference: ${q.ref}`, "", "**Your answer:**", "", "**Notes:**");
});
fs.writeFileSync(path.join(outDir, MD_NAME), md.join("\n") + "\n", "utf8");

// ---------- Word ----------
const FONT = "Arial";
const W = 9360; // 6.5in content width on US Letter with 1in margins
const border = { style: BorderStyle.SINGLE, size: 4, color: "A6A6A6" };
const borders = { top: border, bottom: border, left: border, right: border };
const pad = { top: 80, bottom: 80, left: 120, right: 120 };

const p = (text, opts = {}) => new Paragraph({ spacing: { after: 120 }, ...opts, children: [new TextRun({ text, font: FONT, size: 22, ...(opts.run || {}) })] });
const cell = (children, width, shade) => new TableCell({
  borders, width: { size: width, type: WidthType.DXA }, margins: pad,
  shading: shade ? { fill: shade, type: ShadingType.CLEAR, color: "auto" } : undefined,
  children: Array.isArray(children) ? children : [children],
});
const cp = (text, bold) => new Paragraph({ children: [new TextRun({ text, bold: !!bold, font: FONT, size: 20 })] });

function table(cols, header, rows) {
  const tr = [];
  if (header) tr.push(new TableRow({ tableHeader: true, children: header.map((h, i) => cell(cp(h, true), cols[i], "E8EEF4")) }));
  rows.forEach((r) => tr.push(new TableRow({ children: r.map((c, i) => cell(typeof c === "string" ? cp(c) : c, cols[i])) })));
  // cell() accepts a Paragraph or an array of Paragraphs; never a TableCell.
  return new Table({ width: { size: W, type: WidthType.DXA }, columnWidths: cols, rows: tr });
}

const body = [];
body.push(new Paragraph({ heading: HeadingLevel.TITLE, children: [new TextRun({ text: TITLE })] }));
body.push(p(SUB, { run: { italics: true, color: "555555" } }));
body.push(p(NOTE, { run: { italics: true, color: "8A4B00" } }));
INTRO.forEach((t) => body.push(p(t)));
body.push(new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun("Summary")] }));
body.push(table([900, 1000, 1500, 5960], ["ID", "Priority", "Area", "Question"], Q.map((q) => [q.id, q.p, q.area, q.title])));

lastP = null;
Q.forEach((q) => {
  if (q.p !== lastP) {
    body.push(new Paragraph({ heading: HeadingLevel.HEADING_1, pageBreakBefore: true, children: [new TextRun(PLABEL[q.p])] }));
    lastP = q.p;
  }
  body.push(new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(`${q.id} — ${q.title}`)] }));
  body.push(p(q.q, { keepNext: true, run: { bold: true } }));
  body.push(p(q.ctx, { keepNext: true }));
  body.push(table([4680, 4680], ["Option", "Consequence"], q.opts));
  body.push(new Paragraph({ keepNext: true, spacing: { before: 120, after: 60 }, children: [
    new TextRun({ text: "Recommendation: ", bold: true, font: FONT, size: 22 }),
    new TextRun({ text: q.rec, font: FONT, size: 22 }) ] }));
  body.push(p(`Reference: ${q.ref}`, { keepNext: true, run: { size: 18, color: "666666" } }));
  body.push(table([1800, 7560], null, [
    [cp("Your answer", true), cp("")],
    [cp("Notes", true), [cp(""), cp(""), cp("")]],
  ]));
  body.push(new Paragraph({ spacing: { after: 200 }, children: [] }));
});

const doc = new Document({
  creator: "Project GU",
  title: TITLE,
  styles: {
    default: { document: { run: { font: FONT, size: 22 } } },
    paragraphStyles: [
      { id: "Title", name: "Title", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { font: FONT, size: 40, bold: true, color: "1F3A5F" }, paragraph: { spacing: { before: 0, after: 120 }, keepNext: true } },
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { font: FONT, size: 30, bold: true, color: "1F3A5F" }, paragraph: { spacing: { before: 240, after: 120 }, keepNext: true, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { font: FONT, size: 24, bold: true, color: "2E5D8A" }, paragraph: { spacing: { before: 280, after: 80 }, keepNext: true, outlineLevel: 1 } },
    ],
  },
  sections: [{
    properties: { page: { size: { width: 12240, height: 15840 }, margin: { top: 1440, bottom: 1440, left: 1440, right: 1440 } } },
    footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [
      new TextRun({ text: "Project GU owner questionnaire · page ", font: FONT, size: 16, color: "777777" }),
      new TextRun({ children: [PageNumber.CURRENT], font: FONT, size: 16, color: "777777" }) ] })] }) },
    children: body,
  }],
});
Packer.toBuffer(doc).then((buf) => {
  fs.writeFileSync(path.join(outDir, DOCX_NAME), buf);
  console.log("ok", Q.length, "questions");
});
