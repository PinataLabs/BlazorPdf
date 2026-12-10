import type * as Preset from '@docusaurus/preset-classic';
import type {Config} from '@docusaurus/types';
import {themes as prismThemes} from 'prism-react-renderer';

const organizationName = 'PinataLabs';
const projectName = 'BlazorPdf';

const config: Config = {
  title: 'BlazorPdf',
  tagline: 'A PDF viewer component for Blazor, built on pdf.js',
  favicon: 'img/favicon.svg',

  // Published to GitHub Pages at https://pinatalabs.github.io/BlazorPdf/
  url: `https://${organizationName.toLowerCase()}.github.io`,
  baseUrl: `/${projectName}/`,
  organizationName,
  projectName,
  trailingSlash: false,

  onBrokenLinks: 'throw',
  markdown: {
    hooks: {
      onBrokenMarkdownLinks: 'warn',
    },
  },

  i18n: {
    defaultLocale: 'en',
    locales: ['en'],
  },

  presets: [
    [
      'classic',
      {
        docs: {
          // Docs-only mode: the docs are served from the site root.
          routeBasePath: '/',
          sidebarPath: './sidebars.ts',
          editUrl: `https://github.com/${organizationName}/${projectName}/tree/main/docs-website/`,
        },
        blog: false,
        theme: {
          customCss: './src/css/custom.css',
        },
      } satisfies Preset.Options,
    ],
  ],

  themes: [
    [
      '@easyops-cn/docusaurus-search-local',
      {
        // Offline search: the index is built at compile time and served as
        // static assets, so it works on GitHub Pages with no search backend.
        hashed: true,
        // The site runs in docs-only mode (docs.routeBasePath === '/'), so the
        // indexer has to be pointed at the root too — it defaults to '/docs'
        // and would otherwise index nothing.
        docsRouteBasePath: '/',
        indexBlog: false,
        highlightSearchTermsOnTargetPage: true,
      },
    ],
  ],

  themeConfig: {
    colorMode: {
      respectPrefersColorScheme: true,
    },
    navbar: {
      title: 'BlazorPdf',
      logo: {
        alt: 'BlazorPdf logo',
        src: 'img/favicon.svg',
      },
      items: [
        {
          type: 'docSidebar',
          sidebarId: 'docsSidebar',
          position: 'left',
          label: 'Docs',
        },
        {
          to: '/live-demo',
          label: 'Live demo',
          position: 'left',
        },
        {
          href: 'https://www.nuget.org/packages/PinataLabs.BlazorPdf',
          label: 'NuGet',
          position: 'right',
        },
        {
          href: `https://github.com/${organizationName}/${projectName}`,
          label: 'GitHub',
          position: 'right',
        },
      ],
    },
    footer: {
      style: 'dark',
      links: [
        {
          title: 'Docs',
          items: [
            {label: 'Introduction', to: '/'},
            {label: 'Getting started', to: '/getting-started'},
            {label: 'Live demo', to: '/live-demo'},
          ],
        },
        {
          title: 'More',
          items: [
            {label: 'NuGet', href: 'https://www.nuget.org/packages/PinataLabs.BlazorPdf'},
            {label: 'GitHub', href: `https://github.com/${organizationName}/${projectName}`},
            {
              label: 'Issues',
              href: `https://github.com/${organizationName}/${projectName}/issues`,
            },
            {label: 'pdf.js', href: 'https://mozilla.github.io/pdf.js/'},
          ],
        },
      ],
      copyright: `Copyright © ${new Date().getFullYear()} BlazorPdf contributors. Apache License 2.0.`,
    },
    prism: {
      theme: prismThemes.github,
      darkTheme: prismThemes.dracula,
      additionalLanguages: ['csharp', 'cshtml', 'bash', 'css'],
    },
  } satisfies Preset.ThemeConfig,
};

export default config;
