// Writes the demo PDFs without any dependency. Run: node tools/make-sample-pdfs.mjs
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const out = join(dirname(fileURLToPath(import.meta.url)), "..", "wwwroot", "files");
mkdirSync(out, { recursive: true });

const LOREM = [
  "BlazorPdf renders this document with pdf.js inside a Blazor component.",
  "The text layer lets you select, copy and search every word on the page.",
  "Zoom, rotate, print and download work on the whole document.",
  "Thumbnails render lazily while you scroll the sidebar.",
  "Find highlights each match and moves between them with Enter.",
  "A viewer should feel quick, even with long documents.",
  "Resize the container and a fit-to-width zoom follows it.",
  "Dark chrome leaves the page itself white, as paper would be.",
];

const esc = (text) => text.replace(/[\()]/g, "\$&");

function pageContent(number, total, width, height) {
  const ops = [];
  ops.push("0.14 0.34 0.84 rg", `0 ${height - 90} ${width} 90 re f`);
  ops.push("1 1 1 rg", "BT /F2 28 Tf 48 " + (height - 58) + ` Td (${esc(`Chapter ${number}: BlazorPdf sample`)}) Tj ET`);
  ops.push("0.1 0.12 0.18 rg");
  let y = height - 140;
  for (let paragraph = 0; paragraph < 4; paragraph++) {
    ops.push(`BT /F2 14 Tf 48 ${y} Td (${esc(`Section ${number}.${paragraph + 1}`)}) Tj ET`);
    y -= 22;
    for (let line = 0; line < 4; line++) {
      const text = LOREM[(number + paragraph + line) % LOREM.length];
      ops.push(`BT /F1 11 Tf 48 ${y} Td (${esc(text)}) Tj ET`);
      y -= 16;
    }
    y -= 14;
  }
  ops.push("0.8 0.82 0.88 RG 1 w", `48 ${y - 44} ${width - 96} 44 re S`);
  ops.push("0.1 0.12 0.18 rg", `BT /F1 12 Tf 60 ${y - 28} Td (${esc("Keyword for the find test: pdfjs")}) Tj ET`);
  ops.push("0.4 0.44 0.52 rg", `BT /F1 10 Tf ${width / 2 - 30} 30 Td (${esc(`Page ${number} of ${total}`)}) Tj ET`);
  return ops.join("\n");
}

function build({ pages, title, author }) {
  const objects = [];
  const add = (body) => objects.push(body) && objects.length;
  const catalog = add("");
  const pagesRoot = add("");
  const f1 = add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
  const f2 = add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");
  const info = add(`<< /Title (${esc(title)}) /Author (${esc(author)}) /Subject (Sample for BlazorPdf) /Creator (make-sample-pdfs.mjs) /Producer (BlazorPdf demo) /CreationDate (D:20260101000000Z) >>`);
  const kids = [];
  pages.forEach((size, index) => {
    const content = pageContent(index + 1, pages.length, size.width, size.height);
    const stream = add(`<< /Length ${content.length} >>\nstream\n${content}\nendstream`);
    kids.push(add(`<< /Type /Page /Parent ${pagesRoot} 0 R /MediaBox [0 0 ${size.width} ${size.height}] /Contents ${stream} 0 R /Resources << /Font << /F1 ${f1} 0 R /F2 ${f2} 0 R >> >> >>`));
  });
  objects[catalog - 1] = `<< /Type /Catalog /Pages ${pagesRoot} 0 R >>`;
  objects[pagesRoot - 1] = `<< /Type /Pages /Kids [${kids.map((k) => `${k} 0 R`).join(" ")}] /Count ${kids.length} >>`;

  let body = "%PDF-1.7\n";
  const offsets = [];
  objects.forEach((object, i) => {
    offsets.push(body.length);
    body += `${i + 1} 0 obj\n${object}\nendobj\n`;
  });
  const xref = body.length;
  body += `xref\n0 ${objects.length + 1}\n0000000000 65535 f \n`;
  for (const offset of offsets) body += `${String(offset).padStart(10, "0")} 00000 n \n`;
  body += `trailer\n<< /Size ${objects.length + 1} /Root ${catalog} 0 R /Info ${info} 0 R >>\nstartxref\n${xref}\n%%EOF\n`;
  return Buffer.from(body, "latin1");
}

const portrait = { width: 595, height: 842 };
const landscape = { width: 842, height: 595 };
const twelve = Array.from({ length: 12 }, (_, i) => (i === 6 ? landscape : portrait));

writeFileSync(join(out, "sample.pdf"), build({ pages: twelve, title: "BlazorPdf sample", author: "BlazorPdf demo" }));
writeFileSync(join(out, "short.pdf"), build({ pages: [portrait, portrait], title: "Short sample", author: "BlazorPdf demo" }));
writeFileSync(join(out, "broken.pdf"), "This file is not a PDF.\n");
