(() => {
    const errors = document.querySelector('[data-preparation-errors]');
    if (errors && errors.querySelector('li')) errors.focus();
    const form = document.querySelector('[data-course-preparation]');
    if (!form) return;
    const mode = form.querySelector('[name="InputKind"]');
    function showMode() {
        form.querySelectorAll('[data-input-kind]').forEach(group => {
            const active = group.dataset.inputKind === mode.value;
            group.hidden = !active;
            group.querySelectorAll('input,textarea').forEach(input => { input.disabled = !active; input.required = active; });
        });
    }
    mode.addEventListener('change', showMode);
    showMode();
})();
