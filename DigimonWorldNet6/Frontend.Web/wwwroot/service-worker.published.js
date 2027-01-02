// Keeps the files of the site in the browser, so it also works offline. The build makes the list of files with their hashes.
self.importScripts('./service-worker-assets.js');

const CACHE = 'files';
const INDEX = '/index.html';

// Downloaded at once. Every other image is kept after the visitor has seen it, because all of them together are about 40 MB. The installed app gets those too.
const NEEDED_AT_ONCE = [
    /^\/index\.html$/,
    /^\/manifest\.webmanifest$/,
    /^\/(_framework|css|js|Fonts)\//,
    /^\/Images\/(Icons|Web)\/Digimon\//,
    /^\/Images\/Web\/Menu\//
];

const files = new Map(self.assetsManifest.assets.map(asset => {
    const path = new URL(asset.url, self.location).pathname;

    // The hash is in the key, so a new version only downloads what changed. The stored index.html also has the security policy,
    // which can change while the page does not: that one is stored again for every version.
    const version = path === INDEX ? self.assetsManifest.version : asset.hash;

    return [path, { path, hash: asset.hash, key: `${path}?${encodeURIComponent(version)}` }];
}));

async function load(file) {
    const cache = await caches.open(CACHE);
    const stored = await cache.match(file.key);

    if (stored) {
        return stored;
    }

    // Cloudflare redirects /index.html to /, and a browser does not accept a redirected answer for a page.
    // It also answers with the index page when a file does not exist. The hash keeps that out of the cache.
    const response = await fetch(file.path === INDEX ? '/' : file.path, { integrity: file.hash, cache: 'no-cache' });

    if (!response.ok) {
        throw new Error(`${file.path}: ${response.status}`);
    }

    await cache.put(file.key, response.clone());

    return response;
}

async function removeOldFiles() {
    const cache = await caches.open(CACHE);
    const current = new Set([...files.values()].map(file => new URL(file.key, self.location).href));

    await Promise.all((await cache.keys()).filter(request => !current.has(request.url)).map(request => cache.delete(request)));
}

self.addEventListener('install', event => {
    const needed = [...files.values()].filter(file => NEEDED_AT_ONCE.some(pattern => pattern.test(file.path)));

    event.waitUntil(Promise.all(needed.map(load)));
});

self.addEventListener('activate', event => event.waitUntil(removeOldFiles().then(() => self.clients.claim())));

self.addEventListener('fetch', event => {
    const url = new URL(event.request.url);

    if (event.request.method !== 'GET' || url.origin !== self.location.origin) {
        return;
    }

    // Every address that is not a file is a page of the app.
    const file = files.get(url.pathname) ?? (event.request.mode === 'navigate' ? files.get(INDEX) : undefined);

    if (file) {
        event.respondWith(load(file).catch(() => fetch(event.request)).catch(() => Response.error()));
    }
});

let downloadingImages;

// What is stored already is skipped, so a download that was interrupted goes on the next time the app opens.
async function downloadImages() {
    const images = [...files.values()].filter(file => file.path.startsWith('/Images/'));

    // A few at the same time, so the page itself stays fast.
    await Promise.all(Array.from({ length: 6 }, async () => {
        while (images.length > 0) {
            await load(images.shift()).catch(() => { });
        }
    }));

    downloadingImages = undefined;
}

// A new version waits until the page asks for it at a moment that does not interrupt the visitor, or until all tabs of the site are closed.
self.addEventListener('message', event => {
    if (event.data === 'activate') {
        self.skipWaiting();
    } else if (event.data === 'download-images') {
        event.waitUntil(downloadingImages ??= downloadImages());
    }
});
