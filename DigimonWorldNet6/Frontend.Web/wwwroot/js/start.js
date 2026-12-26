// Starts the app. By itself Blazor never checks the files a browser kept. During a release Cloudflare can answer with the index page for a new file,
// and a visitor who got that could not open the site any more. An unchanged file is not downloaded again.
Blazor.start({
    loadBootResource: (type, name, url, integrity) =>
        // Blazor only takes an address for these. The browser checks them, because _headers has no Cache-Control for them.
        type === 'dotnetjs' || type === 'manifest' ? undefined : fetch(url, { integrity, cache: 'no-cache' })
});
