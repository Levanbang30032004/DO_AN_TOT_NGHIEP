(() => {
    'use strict';
    const root = document.querySelector('.thesis-workflow');
    if (!root) return;
    root.querySelector('.workflow-errors')?.focus();
    root.querySelectorAll('form[method="post"]').forEach(form => form.addEventListener('submit', event => {
        if (form.dataset.submitting || (form.dataset.confirm && !window.confirm(form.dataset.confirm))) { event.preventDefault(); return; }
        form.dataset.submitting = 'true';
        form.querySelectorAll('button[type="submit"]').forEach(button => { button.disabled = true; });
    }));
    window.addEventListener('pageshow', () => root.querySelectorAll('form').forEach(form => {
        delete form.dataset.submitting;
        form.querySelectorAll('button[type="submit"]').forEach(button => { button.disabled = false; });
    }));
})();
