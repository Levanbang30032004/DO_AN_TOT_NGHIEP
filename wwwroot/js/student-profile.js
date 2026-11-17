// Only Student profile/edit views load this file. No authentication or upload logic.
(() => {
    document.querySelectorAll('[data-student-avatar]').forEach((image) => {
        const fallback = () => {
            if (image.getAttribute('src') !== image.dataset.fallbackSrc) {
                image.src = image.dataset.fallbackSrc;
                image.alt = 'Ảnh đại diện mặc định';
            }
        };
        image.addEventListener('error', fallback, { once: true });
        if (image.complete && !image.naturalWidth) fallback();
    });
    const summary = document.querySelector('[data-profile-errors]');
    if (summary) {
        summary.focus();
        summary.querySelectorAll('a[href^="#"]').forEach((link) => {
            link.addEventListener('click', (event) => {
                const input = document.getElementById(link.getAttribute('href').slice(1));
                if (input) { event.preventDefault(); input.focus(); }
            });
        });
    }
})();
