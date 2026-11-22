// Scoped to account profiles. File checks here improve feedback; the server validates again.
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
    document.querySelectorAll('[data-avatar-form]').forEach((form) => {
        const input = form.querySelector('input[type="file"]');
        const preview = form.querySelector('[data-avatar-preview]');
        const image = preview.querySelector('img');
        const message = form.querySelector('[data-avatar-message]');
        const save = form.querySelector('button[type="submit"]');
        let objectUrl = null;
        let ready = false;
        const clear = () => {
            ready = false;
            save.disabled = true;
            if (objectUrl) URL.revokeObjectURL(objectUrl);
            objectUrl = null;
            image.removeAttribute('src');
            preview.hidden = true;
            message.textContent = '';
        };
        clear();
        input.addEventListener('change', () => {
            clear();
            const file = input.files[0];
            if (!file) return;
            if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || !/\.(jpe?g|png|webp)$/i.test(file.name)) {
                message.textContent = 'Vui lòng chọn ảnh JPG, PNG hoặc WebP.'; return;
            }
            if (!file.size || file.size > 2 * 1024 * 1024) {
                message.textContent = 'Ảnh đại diện phải có dung lượng từ 1 byte đến 2 MB.'; return;
            }
            objectUrl = URL.createObjectURL(file);
            image.src = objectUrl;
        });
        image.addEventListener('load', () => {
            if (!objectUrl) return;
            if (image.naturalWidth > 4096 || image.naturalHeight > 4096) {
                clear(); message.textContent = 'Kích thước ảnh tối đa 4096 × 4096 pixel.'; return;
            }
            preview.hidden = false;
            ready = true;
            save.disabled = false;
            message.textContent = 'Ảnh đã sẵn sàng. Chọn Lưu ảnh để cập nhật.';
        });
        image.addEventListener('error', () => { clear(); message.textContent = 'Không đọc được ảnh. Vui lòng chọn tệp khác.'; });
        form.addEventListener('reset', () => {
            clear();
            form.closest('[data-avatar-editor]').open = false;
        });
        form.addEventListener('submit', (event) => {
            if (!ready) { event.preventDefault(); return; }
            save.disabled = true;
            message.textContent = 'Đang lưu ảnh đại diện…';
        });
        window.addEventListener('pagehide', clear);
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
