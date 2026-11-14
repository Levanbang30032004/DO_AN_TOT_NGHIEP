// Tìm kiếm/phân trang các bản ghi đã tải; không gửi yêu cầu ghi dữ liệu.
(() => {
    function normalize(value) {
        return value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
    }

    document.querySelectorAll('[data-admin-table]').forEach((container) => {
        const search = container.querySelector('[data-table-search]');
        const status = container.querySelector('[data-table-status]');
        const rows = Array.from(container.querySelectorAll('[data-table-row]'));
        const empty = container.querySelector('[data-table-empty]');
        const count = container.querySelector('[data-table-count]');
        const pageLabel = container.querySelector('[data-table-page]');
        const previous = container.querySelector('[data-table-prev]');
        const next = container.querySelector('[data-table-next]');
        const size = Math.max(1, Number(container.dataset.pageSize) || 5);
        let page = 1;

        function render() {
            const query = normalize(search.value.trim());
            const matches = rows.filter((row) => normalize(row.textContent).includes(query) && (!status.value || row.dataset.status === status.value));
            const pages = Math.max(1, Math.ceil(matches.length / size));
            page = Math.min(page, pages);
            rows.forEach((row) => { row.hidden = true; });
            matches.slice((page - 1) * size, page * size).forEach((row) => { row.hidden = false; });
            empty.hidden = matches.length > 0;
            const start = matches.length ? (page - 1) * size + 1 : 0;
            const end = Math.min(page * size, matches.length);
            count.textContent = `Hiển thị ${start}–${end} / ${matches.length} bản ghi`;
            pageLabel.textContent = `${page} / ${pages}`;
            previous.disabled = page <= 1;
            next.disabled = page >= pages;
        }

        search.addEventListener('input', () => { page = 1; render(); });
        status.addEventListener('change', () => { page = 1; render(); });
        container.querySelector('[data-table-reset]').addEventListener('click', () => {
            search.value = '';
            status.value = '';
            page = 1;
            render();
        });
        previous.addEventListener('click', () => { if (page > 1) { page--; render(); } });
        next.addEventListener('click', () => { page++; render(); });
        render();
    });

    // Gentelella xử lý thu gọn sidebar; đồng bộ nhãn đọc màn hình sau thao tác.
    const menuButton = document.getElementById('menu_toggle');
    menuButton?.addEventListener('click', () => {
        requestAnimationFrame(() => {
            const expanded = document.body.classList.contains('nav-md');
            menuButton.setAttribute('aria-expanded', String(expanded));
            menuButton.setAttribute('aria-label', expanded ? 'Thu gọn menu quản trị' : 'Mở rộng menu quản trị');
        });
    });
})();
