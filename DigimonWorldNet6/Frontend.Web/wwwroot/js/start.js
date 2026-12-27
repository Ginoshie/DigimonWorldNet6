// Starts the app. By itself Blazor never checks the files a browser kept. During a release Cloudflare can answer with the index page for a new file,
// and a visitor who got that could not open the site any more. An unchanged file is not downloaded again.
Blazor.start({
    loadBootResource: (type, name, url, integrity) =>
        // Blazor only takes an address for these. The browser checks them, because _headers has no Cache-Control for them.
        type === 'dotnetjs' || type === 'manifest' ? undefined : load(url, integrity, 10)
}).then(() => sessionStorage.removeItem('reloads'));

// The files above that only get an address cannot be tried again, so then the whole page is. Not forever, because something else can be wrong.
// Blazor.start does not tell that it failed, there is only this error.
window.addEventListener('unhandledrejection', event => {
    const reloads = Number(sessionStorage.getItem('reloads'));
    if (String(event.reason).includes('Failed to start platform') && reloads < 5) {
        sessionStorage.setItem('reloads', reloads + 1);
        setTimeout(() => location.reload(), 3000);
    }
});

// The new file is there a few seconds later, so try again every second.
async function load(url, integrity, retries) {
    try {
        return await fetch(url, { integrity, cache: 'no-cache' });
    } catch (error) {
        if (retries === 0) {
            throw error;
        }
        await new Promise(resolve => setTimeout(resolve, 1000));
        return load(url, integrity, retries - 1);
    }
}