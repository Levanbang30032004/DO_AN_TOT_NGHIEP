(() => {
    'use strict';
    document.querySelectorAll('form[data-recruitment-confirm]').forEach(form => {
        form.addEventListener('submit', event => {
            const button = event.submitter;
            if (!button) return;
            const message = button.dataset.confirm || form.dataset.recruitmentConfirm;
            if (message && !window.confirm(message)) { event.preventDefault(); return; }
            // Preserve the clicked Decision button in the request.
            setTimeout(() => form.querySelectorAll('button[type="submit"],button:not([type])').forEach(b => b.disabled = true), 0);
        });
    });
})();
