(() => {
    'use strict';
    document.querySelectorAll('[data-workflow-confirm]').forEach(form => form.addEventListener('submit', event => {
        const dirty = document.querySelector('[data-supervision-unsaved]:not([hidden])');
        if (dirty || !window.confirm(form.dataset.workflowConfirm)) { event.preventDefault(); dirty?.focus(); return; }
        if (form.dataset.sending === 'true') { event.preventDefault(); return; }
        form.dataset.sending = 'true'; form.querySelectorAll('button[type="submit"]').forEach(button => button.disabled = true);
    }));
    document.querySelectorAll('[data-reply-form]').forEach(form => {
        const decision = form.querySelector('[name="Decision"]'), reason = form.querySelector('[name="Reason"]');
        const validate = () => { reason.required = decision.value === 'RequestChanges'; reason.minLength = reason.required ? 3 : 0; };
        decision.addEventListener('change', validate); validate();
    });
})();
