// Usage: node build-amendment-1.js <outDir>
// Writes 12-QUESTIONNAIRE-AMENDMENT-1.md and OWNER-QUESTIONNAIRE-AMENDMENT-1.docx.
// It never touches the original questionnaire files.
"use strict";
const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, Table, TableRow, TableCell, WidthType,
  ShadingType, HeadingLevel, AlignmentType, BorderStyle, Footer, PageNumber,
} = require("docx");

const outDir = process.argv[2];
if (!outDir) throw new Error("usage: node build-amendment-1.js <outDir>");
const MD_NAME = "12-QUESTIONNAIRE-AMENDMENT-1.md";
const DOCX_NAME = "OWNER-QUESTIONNAIRE-AMENDMENT-1.docx";
for (const n of [MD_NAME, DOCX_NAME]) {
  if (/^08-|^OWNER-QUESTIONNAIRE\.docx$/.test(n)) throw new Error("refusing to overwrite the original questionnaire");
}

const Q = require("./questions-amendment-1.js").slice();
const order = { P0: 0, P1: 1, P2: 2 };
const num = (id) => parseInt(id.slice(1), 10);
Q.sort((a, b) => order[a.p] - order[b.p] || (a.kind === b.kind ? 0 : a.kind === "revises" ? -1 : 1) || num(a.id) - num(b.id));

const ORIGINAL_P0 = 16;
const newP0 = Q.filter((q) => q.p === "P0" && q.kind === "new").length;
const revisedP0 = Q.filter((q) => q.p === "P0" && q.kind === "revises").length;

const TITLE = "Project GU — Questionnaire Amendment 1";
const SUB = "Master Cultivation Design Specification · Amendment 1 · 2026-12-14 · for owner and ChatGPT review";
const INTRO = [
  "This amendment follows the independent review of the master specification. It does not replace the original questionnaire (OWNER-QUESTIONNAIRE.docx and 08-OWNER-QUESTIONNAIRE.md), which is preserved unchanged together with any answers you have written in it.",
  "A question marked “revises” is a revised version of the original question with the same number. Your original answer still stands unless you mark it superseded here. A question marked “new” exists only in this amendment.",
  `Priority 0 count: the original questionnaire has ${ORIGINAL_P0} Priority 0 questions (Q1–Q8 and Q10–Q17); an earlier summary said 17 in error. This amendment revises ${revisedP0} of them and intentionally adds ${newP0} new Priority 0 questions (Q36 and Q37), so the Priority 0 set is now ${ORIGINAL_P0 + newP0}. Original P0 questions not revised here (Q1, Q5, Q6, Q7, Q11, Q12, Q13, Q14, Q17) are unchanged.`,
  "Each question states its canon basis. [C] is confident canon. [C·R n] is canon cited by the review to Chapter n, accepted as the working basis but not checked against the text by Claude. [C?] is unverified, and its research item is named. [I] is interpretation. [A] is gameplay adaptation.",
  "References point to files in docs/design/master-cultivation/ (for example, 09 §9.4 is 09-BALANCE-MODEL.md, section 9.4). No answer is a decision until you confirm it.",
];
const PLABEL = {
  P0: "Priority 0 — needed before Chunk 6 and the December slice",
  P1: "Priority 1 — needed before Chunk 8, I-2 and I-3",
  P2: "Priority 2 — later chunks",
};
const kindLabel = (q) => (q.kind === "new" ? "new" : "revises " + q.id);
const heading = (q) => `${q.id} (${q.kind === "new" ? "new" : "revised"}) — ${q.title}`;
const anchor = (s) => s.toLowerCase().replace(/[^a-z0-9 -]/g, "").replace(/ /g, "-");

// ---------- Markdown ----------
const md = [];
md.push(`# ${TITLE}`, "", `_${SUB}_`, "");
md.push(`An editable Word version is [${DOCX_NAME}](${DOCX_NAME}). Both are generated from \`tools/questions-amendment-1.js\` by \`tools/build-amendment-1.js\`. Write answers in the Word file; regenerating it would overwrite them.`, "");
INTRO.forEach((t) => md.push(t, ""));
md.push("## Summary", "", "| ID | Kind | Priority | Area | Question |", "|---|---|---|---|---|");
Q.forEach((q) => md.push(`| [${q.id}](#${anchor(heading(q))}) | ${kindLabel(q)} | ${q.p} | ${q.area} | ${q.title} |`));
let lastP = null;
Q.forEach((q) => {
  if (q.p !== lastP) { md.push("", `## ${PLABEL[q.p]}`); lastP = q.p; }
  md.push("", `### ${heading(q)}`, "", `**${q.q}**`, "", `*Canon basis:* ${q.canon}`, "", q.ctx, "", "| Option | Consequence |", "|---|---|");
  q.opts.forEach(([o, c]) => md.push(`| ${o} | ${c} |`));
  md.push("", `**Recommendation:** ${q.rec}`, "", `Reference: ${q.ref}`, "", "**Your answer:**", "");
  if (q.kind === "revises") md.push("**Supersedes your original answer?**", "");
  md.push("**Notes:**");
});
fs.writeFileSync(path.join(outDir, MD_NAME), md.join("\n") + "\n", "utf8");

// ---------- Word ----------
const FONT = "Arial";
const W = 9360;
const border = { style: BorderStyle.SINGLE, size: 4, color: "A6A6A6" };
const borders = { top: border, bottom: border, left: border, right: border };
const pad = { top: 80, bottom: 80, left: 120, right: 120 };
const p = (text, opts = {}) => new Paragraph({ spacing: { after: 120 }, ...opts, children: [new TextRun({ text, font: FONT, size: 22, ...(opts.run || {}) })] });
const cp = (text, bold) => new Paragraph({ children: [new TextRun({ text, bold: !!bold, font: FONT, size: 20 })] });
// cell() takes a Paragraph or an array of Paragraphs, never a TableCell.
const cell = (children, width, shade) => new TableCell({
  borders, width: { size: width, type: WidthType.DXA }, margins: pad,
  shading: shade ? { fill: shade, type: ShadingType.CLEAR, color: "auto" } : undefined,
  children: Array.isArray(children) ? children : [children],
});
function table(cols, header, rows) {
  const tr = [];
  if (header) tr.push(new TableRow({ tableHeader: true, children: header.map((h, i) => cell(cp(h, true), cols[i], "E8EEF4")) }));
  rows.forEach((r) => tr.push(new TableRow({ children: r.map((c, i) => cell(typeof c === "string" ? cp(c) : c, cols[i])) })));
  return new Table({ width: { size: W, type: WidthType.DXA }, columnWidths: cols, rows: tr });
}

const body = [];
body.push(new Paragraph({ heading: HeadingLevel.TITLE, children: [new TextRun({ text: TITLE })] }));
body.push(p(SUB, { run: { italics: true, color: "555555" } }));
INTRO.forEach((t) => body.push(p(t)));
body.push(new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun("Summary")] }));
body.push(table([800, 1400, 900, 1300, 4960], ["ID", "Kind", "Priority", "Area", "Question"],
  Q.map((q) => [q.id, kindLabel(q), q.p, q.area, q.title])));

lastP = null;
Q.forEach((q) => {
  if (q.p !== lastP) {
    body.push(new Paragraph({ heading: HeadingLevel.HEADING_1, pageBreakBefore: true, children: [new TextRun(PLABEL[q.p])] }));
    lastP = q.p;
  }
  body.push(new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(heading(q))] }));
  body.push(p(q.q, { keepNext: true, run: { bold: true } }));
  body.push(new Paragraph({ keepNext: true, spacing: { after: 120 }, children: [
    new TextRun({ text: "Canon basis: ", italics: true, bold: true, font: FONT, size: 20, color: "444444" }),
    new TextRun({ text: q.canon, italics: true, font: FONT, size: 20, color: "444444" }) ] }));
  body.push(p(q.ctx, { keepNext: true }));
  body.push(table([4680, 4680], ["Option", "Consequence"], q.opts));
  body.push(new Paragraph({ keepNext: true, spacing: { before: 120, after: 60 }, children: [
    new TextRun({ text: "Recommendation: ", bold: true, font: FONT, size: 22 }),
    new TextRun({ text: q.rec, font: FONT, size: 22 }) ] }));
  body.push(p(`Reference: ${q.ref}`, { keepNext: true, run: { size: 18, color: "666666" } }));
  const rows = [[cp("Your answer", true), cp("")]];
  if (q.kind === "revises") rows.push([cp("Supersedes your original answer?", true), cp("")]);
  rows.push([cp("Notes", true), [cp(""), cp(""), cp("")]]);
  body.push(table([2400, 6960], null, rows));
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
      new TextRun({ text: "Project GU owner questionnaire, Amendment 1 · page ", font: FONT, size: 16, color: "777777" }),
      new TextRun({ children: [PageNumber.CURRENT], font: FONT, size: 16, color: "777777" }) ] })] }) },
    children: body,
  }],
});
Packer.toBuffer(doc).then((buf) => {
  fs.writeFileSync(path.join(outDir, DOCX_NAME), buf);
  console.log("ok", Q.length, "questions;", "P0 total", ORIGINAL_P0 + newP0);
});
