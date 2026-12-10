---
id: introduction
title: BlazorPdf
sidebar_label: Introduction
slug: /
---

BlazorPdf is a PDF viewer component for Blazor. It wraps [Mozilla pdf.js](https://mozilla.github.io/pdf.js/) and ships as the NuGet package `PinataLabs.BlazorPdf`. The root namespace is `BlazorPdf`.

```razor
<PdfViewer Url="files/report.pdf" Height="80vh" />
```

## What you get

- A scrollable page area with a text layer, links and form fields.
- A toolbar with thumbnails, page navigation, zoom, rotate, find, print, download and fullscreen. You choose which controls show.
- A light and a dark theme, and CSS custom properties for your own colours.
- Two-way binding for the page, zoom, rotation and thumbnail sidebar.
- Events for loading, page changes, zoom, find results and errors.
- Methods to drive the viewer from code.
- Labels you can replace to localise every string.

The package targets .NET 10 and .NET 11. It works in Blazor Server, Blazor WebAssembly and Blazor Auto.

## Where to go next

- [Getting started](getting-started) installs the package and renders a first document.
- [Live demo](live-demo) runs the component in your browser as Blazor WebAssembly.
- [Configuration](configuration) lists every parameter and toolbar flag.
- [Events and methods](events-and-methods) covers the callbacks and the calls you can make.
- [Theming and localisation](theming-and-localisation) covers colours and labels.

The source is on [GitHub](https://github.com/PinataLabs/BlazorPdf). The code is under the Apache License 2.0. pdf.js is bundled under the same license.
