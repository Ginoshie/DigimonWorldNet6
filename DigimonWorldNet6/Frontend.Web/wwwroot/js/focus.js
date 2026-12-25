// The yellow outline is for a visitor who goes through the page with the Tab key. By itself a browser also shows it on a clicked input or dropdown.
document.addEventListener('keydown', event => {
    if (event.key === 'Tab') {
        document.documentElement.classList.add('tabbing');
    }
}, true);

document.addEventListener('pointerdown', () => document.documentElement.classList.remove('tabbing'), true);
