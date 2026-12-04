(() => {
    'use strict';
    const form = document.querySelector('[data-supervision-filter]');
    if (!form) return;
    const module = form.querySelector('[name="module"]');
    const round = form.querySelector('[name="roundId"]');
    module.addEventListener('change', () => {
        // Round IDs belong to different modules. Let the server choose that
        // module's accepted round rather than submitting the previous ID.
        round.disabled = true;
        form.requestSubmit();
    });
})();
