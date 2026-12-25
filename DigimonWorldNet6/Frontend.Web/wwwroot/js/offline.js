// Starts the service worker and tells the visitor when it has a new version. Not a component, so it also works when the app itself does not start.
if ('serviceWorker' in navigator) {
    const notice = document.getElementById('update-notice');
    let reloading = false;

    navigator.serviceWorker.addEventListener('controllerchange', () => {
        if (reloading) {
            location.reload();
        } else {
            // First visit: these images were loaded before the worker started, maybe on a page the visitor already left. Asking again lets it keep them.
            for (const { name } of performance.getEntriesByType('resource')) {
                if (name.startsWith(`${location.origin}/Images/`)) {
                    fetch(name).catch(() => { });
                }
            }
        }
    });

    navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' }).then(registration => {
        const showNotice = () => {
            if (registration.waiting && navigator.serviceWorker.controller) {
                notice.hidden = false;
            }
        };

        showNotice();
        registration.addEventListener('updatefound', () => registration.installing.addEventListener('statechange', showNotice));

        notice.querySelector('button').addEventListener('click', () => {
            reloading = true;

            if (registration.waiting) {
                registration.waiting.postMessage('activate');
            } else {
                location.reload();
            }
        });

        // An installed app can stay open for days without loading a page.
        document.addEventListener('visibilitychange', () => {
            if (!document.hidden) {
                registration.update().catch(() => { });
            }
        });
    });
}
