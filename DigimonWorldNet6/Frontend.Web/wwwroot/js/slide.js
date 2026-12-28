// A button of the menu slides the page out and the new one in, from the side the button is on. The movement itself is in app.css.
let currentSlide;

document.addEventListener('click', event => {
    const link = event.target.closest('.site-header a');
    if (!link || event.button !== 0 || event.ctrlKey || event.shiftKey || event.altKey || event.metaKey
        || !document.startViewTransition || matchMedia('(prefers-reduced-motion: reduce)').matches) {
        return;
    }

    // The name of the site opens the first page, so it counts as the first button.
    const links = [...document.querySelectorAll('.site-header nav a')];
    const from = links.findIndex(other => other.classList.contains('active'));
    const to = links.findIndex(other => other.href === link.href);
    if (from === to) {
        return;
    }

    // Blazor leaves this click alone now. It gets the new page when the browser has a picture of the old one.
    event.preventDefault();
    document.documentElement.dataset.slide = to < from ? 'from-left' : 'from-right';

    const transition = document.startViewTransition(() => new Promise(resolve => {
        const observer = new MutationObserver(done);
        observer.observe(document.querySelector('main'), { childList: true });
        const timeout = setTimeout(done, 1000);
        Blazor.navigateTo(link.href);

        function done() {
            observer.disconnect();
            clearTimeout(timeout);
            resolve();
        }
    }));

    // A click during the movement starts a new one, which then uses the same attribute.
    currentSlide = transition;
    transition.ready.catch(() => { });
    transition.finished.finally(() => {
        if (currentSlide === transition) {
            delete document.documentElement.dataset.slide;
        }
    });
}, true);
