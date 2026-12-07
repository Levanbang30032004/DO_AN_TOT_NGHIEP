(() => {
    'use strict';
    const form = document.querySelector('[data-supervision-filter]');
    const module = form?.querySelector('[name="module"]');
    const round = form?.querySelector('[name="roundId"]');
    module?.addEventListener('change', () => {
        // Round IDs belong to different modules. Let the server choose that
        // module's accepted round rather than submitting the previous ID.
        round.disabled = true;
        form.requestSubmit();
    });
    const adjustment = document.querySelector('#adjust-plan');
    const isDirty = () => !!adjustment && (Array.from(document.querySelectorAll('.supervision-move')).some(select => select.value !== select.dataset.saved)
        || adjustment.querySelector('[name="Reason"]').value !== adjustment.dataset.savedReason);
    const markDirty = () => {
        if (!adjustment) return;
        const dirty = isDirty();
        const warning = document.querySelector('[data-supervision-unsaved]');
        if (warning) warning.hidden = !dirty;
        document.querySelectorAll('[data-supervision-commit] button[type="submit"]').forEach(button => button.disabled = dirty);
    };
    document.querySelectorAll('.supervision-move').forEach(select => select.addEventListener('change', markDirty));
    adjustment?.querySelector('[name="Reason"]')?.addEventListener('input', markDirty);
    document.querySelectorAll('[data-supervision-commit]').forEach(target => target.addEventListener('submit', event => {
        if (isDirty()) { event.preventDefault(); markDirty(); document.querySelector('[data-supervision-unsaved]')?.focus(); }
    }));
    document.querySelectorAll('[data-supervision-busy]').forEach(target => {
        target.addEventListener('submit', event => {
            if (event.defaultPrevented) return;
            if (target.dataset.supervisionConfirm && !window.confirm(target.dataset.supervisionConfirm)) {
                event.preventDefault(); return;
            }
            if (target.getAttribute('aria-busy') === 'true') { event.preventDefault(); return; }
            target.setAttribute('aria-busy', 'true');
            target.querySelectorAll('button[type="submit"]').forEach(button => button.disabled = true);
            const status = target.querySelector('[data-busy-status]');
            if (status) status.textContent = 'Đang kiểm tra dữ liệu và xử lý, vui lòng chờ…';
        });
    });
    window.addEventListener('pageshow', () => {
        document.querySelectorAll('[data-supervision-busy]').forEach(target => {
            target.removeAttribute('aria-busy');
            target.querySelectorAll('button[type="submit"]').forEach(button => button.disabled = false);
        });
        markDirty();
    });
})();
