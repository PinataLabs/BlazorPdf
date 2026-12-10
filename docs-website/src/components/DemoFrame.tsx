import React, {useEffect, useState} from 'react';
import useBaseUrl from '@docusaurus/useBaseUrl';

type Availability = 'checking' | 'ready' | 'missing';

export default function DemoFrame(): React.JSX.Element {
  const demoUrl = useBaseUrl('/demo/');
  const [availability, setAvailability] = useState<Availability>('checking');

  // The demo is built by `pnpm run build:demo`. A dev server answers unknown paths with the site
  // shell, so a 200 is not enough. The demo page has to name the Blazor script.
  useEffect(() => {
    let cancelled = false;
    fetch(demoUrl)
      .then((response) => (response.ok ? response.text() : ''))
      .then((html) => {
        if (!cancelled) {
          setAvailability(html.includes('blazor.webassembly.js') ? 'ready' : 'missing');
        }
      })
      .catch(() => {
        if (!cancelled) {
          setAvailability('missing');
        }
      });
    return () => {
      cancelled = true;
    };
  }, [demoUrl]);

  if (availability === 'missing') {
    return (
      <div className="admonition admonition-note alert alert--info" role="note">
        The live demo is not part of this build. Run <code>pnpm run build:demo</code> in{' '}
        <code>docs-website</code>, then build the site again. It needs the .NET SDK.
      </div>
    );
  }

  return (
    <div>
      <iframe
        title="BlazorPdf live demo"
        src={demoUrl}
        loading="lazy"
        style={{
          display: availability === 'ready' ? 'block' : 'none',
          width: '100%',
          height: 'min(720px, 80vh)',
          minHeight: 420,
          border: '1px solid var(--ifm-color-emphasis-300)',
          borderRadius: 'var(--ifm-global-radius)',
        }}
      />
      {availability === 'checking' && <p>Loading the demo...</p>}
      <p style={{marginTop: '0.5rem'}}>
        <a href={demoUrl} target="_blank" rel="noopener noreferrer">
          Open the demo in its own tab
        </a>
      </p>
    </div>
  );
}
