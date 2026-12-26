// Theme: the layout already applied the saved or system theme; the button switches and saves it.
// Until a choice is saved, the page follows changes of the system theme.
(() => {
    const root = document.documentElement;
    const apply = theme => root.setAttribute('data-bs-theme', theme);
    const saved = () => {
        try { return localStorage.getItem('pf-theme'); } catch { return null; }
    };

    document.addEventListener('click', event => {
        if (!event.target.closest('[data-theme-toggle]')) {
            return;
        }

        const next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        apply(next);
        try { localStorage.setItem('pf-theme', next); } catch { }
    });

    window.matchMedia('(prefers-color-scheme: light)').addEventListener('change', event => {
        if (saved() !== 'light' && saved() !== 'dark') {
            apply(event.matches ? 'light' : 'dark');
        }
    });
})();

// Forms with a data-confirm attribute ask before they are sent.
document.addEventListener('submit', event => {
    const message = event.target.dataset.confirm;
    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});

// File inputs with data-max-bytes refuse files that are too large before the upload starts.
document.addEventListener('change', event => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || input.type !== 'file' || !input.dataset.maxBytes) {
        return;
    }

    const tooLarge = [...input.files].some(file => file.size > Number(input.dataset.maxBytes));
    input.setCustomValidity(tooLarge ? input.dataset.maxBytesMessage : '');
    input.reportValidity();
});
