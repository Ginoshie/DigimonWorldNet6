// A browser drags a link or an image when the mouse moves a little during a click. Then there is no click: the button looks pressed, but nothing happens.
document.addEventListener('dragstart', event => {
    if (event.target.closest?.('a, button')) {
        event.preventDefault();
    }
});
