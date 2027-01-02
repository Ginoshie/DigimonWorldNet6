// Starts the service worker and reloads the page when it has a new version. Not a component, so it also works when the app itself does not start.
if ('serviceWorker' in navigator) {
    let controlled = navigator.serviceWorker.controller !== null;
    let newVersion = false;
    let used = false;
    let registration;

    // Only at a moment that does not interrupt the visitor: before the first click or scroll, or on the way to another page.
    const reload = () => {
        if (registration?.waiting) {
            // The page reloads when the new version has taken over.
            registration.waiting.postMessage('activate');
        } else {
            location.reload();
        }
    };

    const reloadWhenUnused = () => {
        if (newVersion && !used) {
            reload();
        }
    };

    for (const type of ['pointerdown', 'keydown', 'wheel']) {
        addEventListener(type, () => used = true, { capture: true, passive: true });
    }

    window.navigation?.addEventListener('currententrychange', event => {
        if (newVersion && event.navigationType !== 'replace') {
            used = false;
            reload();
        }
    });

    navigator.serviceWorker.addEventListener('controllerchange', () => {
        if (controlled) {
            // Another tab can also have started the new version. This one then reloads at its own moment.
            newVersion = true;
            reloadWhenUnused();
        } else {
            controlled = true;

            // First visit: these images were loaded before the worker started, maybe on a page the visitor already left. Asking again lets it keep them.
            for (const { name } of performance.getEntriesByType('resource')) {
                if (name.startsWith(`${location.origin}/Images/`)) {
                    fetch(name).catch(() => { });
                }
            }
        }
    });

    // The installed app works completely offline, so it downloads all images and asks the browser to keep them.
    const downloadImages = async () => {
        navigator.storage?.persist?.().catch(() => { });
        (await navigator.serviceWorker.ready).active.postMessage('download-images');
    };

    addEventListener('appinstalled', downloadImages);

    if (matchMedia('(display-mode: standalone)').matches || navigator.standalone) {
        downloadImages();
    }

    navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' }).then(result => {
        registration = result;

        const checkWaiting = () => {
            if (registration.waiting && navigator.serviceWorker.controller) {
                newVersion = true;
                reloadWhenUnused();
            }
        };

        checkWaiting();
        registration.addEventListener('updatefound', () => {
            const worker = registration.installing;
            const message = document.getElementById('new-version');

            // Not on the first visit: then there is no older version on the screen.
            message.hidden = !navigator.serviceWorker.controller;
            worker.addEventListener('statechange', () => {
                message.hidden = true;
                checkWaiting();
            });
        });

        // An installed app can stay open for days without loading a page.
        document.addEventListener('visibilitychange', () => {
            if (!document.hidden) {
                registration.update().catch(() => { });
            }
        });
    });
}