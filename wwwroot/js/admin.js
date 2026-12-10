// Tìm kiếm/phân trang các bản ghi đã tải; không gửi yêu cầu ghi dữ liệu.
(() => {
    const role=document.querySelector('.workspace-sidebar')?.getAttribute('aria-label')||'';
    const groups=[...document.querySelectorAll('[data-nav-group]')];
    groups.forEach(group=>{
        const button=group.querySelector('.workspace-group-toggle'),list=group.querySelector('.workspace-links');
        const key='workspace-menu:'+role+':'+group.dataset.navGroup;
        let saved;try{saved=sessionStorage.getItem(key);}catch{}
        const active=!!group.querySelector('[aria-current="page"]');
        const show=active||saved==='open'||saved===null&&button.getAttribute('aria-expanded')==='true';
        button.setAttribute('aria-expanded',String(show));list.hidden=!show;
        button.addEventListener('click',()=>{const expanded=button.getAttribute('aria-expanded')!=='true';button.setAttribute('aria-expanded',String(expanded));list.hidden=!expanded;try{sessionStorage.setItem(key,expanded?'open':'closed');}catch{}});
    });
    // Contain legacy tables locally; never hide the whole page's overflow.
    document.querySelectorAll('#admin-main table').forEach(table=>{
        if(!table.closest('.table-responsive,[data-table-scroll]')){const scroll=document.createElement('div');scroll.className='table-responsive';scroll.setAttribute('data-table-scroll','');table.parentNode.insertBefore(scroll,table);scroll.appendChild(table);}
    });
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
            menuButton.setAttribute('aria-label', expanded ? 'Thu gọn menu' : 'Mở rộng menu');
        });
    });
})();
