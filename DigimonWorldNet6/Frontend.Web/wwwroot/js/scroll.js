// Glides to an element that is not completely in view, so the visitor sees where the page goes.
window.glideTo = element => element.scrollIntoView({
    behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
    block: element.getBoundingClientRect().top < 0 ? 'start' : 'nearest'
});
