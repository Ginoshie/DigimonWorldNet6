// Text that wraps is as wide as the space it gets, also when all its lines are shorter, so it looks too far to the left.
// This moves it, so the space next to its longest line is the same on both sides.
window.centerText = element => {
    const center = () => {
        element.style.translate = '';

        const range = document.createRange();
        const texts = document.createTreeWalker(element, NodeFilter.SHOW_TEXT);
        let end = 0;
        while (texts.nextNode()) {
            range.selectNodeContents(texts.currentNode);
            for (const line of range.getClientRects()) {
                end = Math.max(end, line.right);
            }
        }

        element.style.translate = `${(element.getBoundingClientRect().right - end) / 2}px`;
    };

    new ResizeObserver(center).observe(element);
    document.fonts.ready.then(center);
};
