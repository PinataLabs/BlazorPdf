# Third-party notices

PinataLabs.BlazorPdf bundles the following software in its static web assets.

## PDF.js

- Project: https://github.com/mozilla/pdf.js (npm package `pdfjs-dist` 6.5.438)
- Copyright Mozilla Foundation and contributors
- License: Apache License 2.0. The full text ships in `wwwroot/LICENSE.pdfjs`.

The bundle `blazorpdf.js`, `pdf.worker.min.mjs` and `pdf_viewer.css` are built from this package.

## PDF.js data and WebAssembly components

- `cmaps/` and `standard_fonts/` come from the `pdfjs-dist` package. Their license files are in the `pdfjs-dist` package and match the licenses of the original font and CMap sources.
- `wasm/` holds the JBIG2, OpenJPEG, qcms and QuickJS decoders that PDF.js uses. The license file of each one sits next to it (`wasm/LICENSE_*`).
- `iccs/` holds an ICC profile released under CC0 1.0 (`iccs/LICENSE`).
