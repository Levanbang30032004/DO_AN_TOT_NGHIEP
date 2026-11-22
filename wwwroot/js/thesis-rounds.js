(() => {
    const summary = document.getElementById('thesis-errors');
    summary?.focus();
    document.querySelectorAll('[data-thesis-submit]').forEach(form => {
        form.addEventListener('submit', () => {
            form.querySelectorAll('button[type="submit"]').forEach(button => {
                button.disabled = true;
                button.setAttribute('aria-busy', 'true');
            });
        });
    });
    window.addEventListener('pageshow', () => {
        document.querySelectorAll('[data-thesis-submit] button[aria-busy="true"]').forEach(button => {
            button.disabled = false;
            button.removeAttribute('aria-busy');
        });
    });
})();
