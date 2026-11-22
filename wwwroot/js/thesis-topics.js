(() => {
    document.getElementById('topic-errors')?.focus();
    const round = document.querySelector('[data-topic-round]');
    const size = document.querySelector('[data-topic-group-size]');
    const updateLimit = () => {
        const max = round?.selectedOptions[0]?.dataset.maxSize;
        if (max && size) size.max = max;
        else if (size && round) size.removeAttribute('max');
    };
    round?.addEventListener('change', updateLimit);
    updateLimit();
    document.querySelectorAll('[data-topic-review]').forEach(form => {
        const updateReason = () => { form.elements.Note.required = form.elements.Decision.value === 'Rejected'; };
        form.addEventListener('change', updateReason);
        updateReason();
    });
    document.querySelectorAll('[data-topic-submit]').forEach(form => form.addEventListener('submit', () => {
        form.querySelectorAll('button[type="submit"]').forEach(button => { button.disabled = true; button.setAttribute('aria-busy', 'true'); });
    }));
    window.addEventListener('pageshow', () => document.querySelectorAll('[data-topic-submit] button[aria-busy="true"]').forEach(button => {
        button.disabled = false; button.removeAttribute('aria-busy');
    }));
})();
