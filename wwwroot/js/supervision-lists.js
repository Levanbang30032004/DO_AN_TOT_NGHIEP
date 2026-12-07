(() => {
    'use strict';
    const normalize = value => (value || '').normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/gi, 'd').toLocaleLowerCase('vi').trim();
    document.querySelectorAll('[data-student-list]').forEach(list => {
        const tools = list.querySelector('[data-list-tools]');
        if (!tools) return;
        const rows = Array.from(list.querySelectorAll('[data-student-row]'));
        const search = tools.querySelector('[data-list-search]'), teacher = tools.querySelector('[data-list-teacher]');
        const state = tools.querySelector('[data-list-state]'), gpa = tools.querySelector('[data-list-gpa]');
        const previous = tools.querySelector('[data-list-prev]'), next = tools.querySelector('[data-list-next]');
        const size = Number(list.dataset.pageSize) || 20;
        let page = 1;
        // All controls stay connected and enabled, including hidden pages.
        // Filtering must never discard an edit or omit Changes[index] on submit.
        const entries = rows.map(row => ({ row, text: normalize(row.dataset.code + ' ' + row.dataset.name), move: row.querySelector('.supervision-move') }));
        if (teacher) {
            const labels = new Map();
            entries.forEach(({ row, move }) => {
                if (move) Array.from(move.options).filter(o => o.value).forEach(option => {
                    labels.set(option.value, option.textContent.replace(/ · \d+\/\d+ SV$/, ''));
                });
                else if (row.dataset.teacher !== '0') labels.set(row.dataset.teacher, row.dataset.teacherName);
            });
            Array.from(labels).sort((a, b) => a[1].localeCompare(b[1], 'vi')).forEach(([value, label]) => teacher.add(new Option(label, value)));
        }
        const empty = document.createElement('p'); empty.className = 'supervision-empty'; empty.textContent = 'Không có sinh viên phù hợp. Thử xóa hoặc thay đổi bộ lọc.';
        list.append(empty);
        const render = () => {
            const term = normalize(search.value);
            const found = entries.filter(({ row, text, move }) => {
                const lecturer = move ? (move.value || '0') : row.dataset.teacher;
                const status = move && move.value !== move.dataset.saved ? 'Unsaved' : row.dataset.state;
                const value = row.dataset.gpa === '' ? NaN : Number(row.dataset.gpa);
                let inBand = true;
                if (gpa.value === 'missing') inBand = !(value >= 2 && value <= 4);
                else if (gpa.value) { const [min, max] = gpa.value.split(':').map(Number); inBand = value >= min && value < max && value <= 4; }
                return (!term || text.includes(term)) && (!teacher?.value || lecturer === teacher.value) && (!state.value || status === state.value) && inBand;
            });
            const pages = Math.max(1, Math.ceil(found.length / size)); page = Math.min(page, pages);
            rows.forEach(row => row.hidden = true);
            found.slice((page - 1) * size, page * size).forEach(({ row }) => row.hidden = false);
            tools.querySelector('[data-list-count]').textContent = `Tổng ${rows.length} sinh viên · ${found.length} kết quả đang lọc · hiển thị ${found.length ? (page - 1) * size + 1 : 0}–${Math.min(page * size, found.length)}`;
            tools.querySelector('[data-list-page]').textContent = `Trang ${page}/${pages}`;
            previous.disabled = page <= 1; next.disabled = page >= pages; empty.hidden = found.length !== 0;
        };
        tools.querySelectorAll('input,select').forEach(control => control.addEventListener(control === search ? 'input' : 'change', () => { page = 1; render(); }));
        tools.querySelector('[data-list-reset]').addEventListener('click', () => { tools.querySelectorAll('input,select').forEach(control => control.value = ''); page = 1; render(); });
        previous.addEventListener('click', () => { page--; render(); }); next.addEventListener('click', () => { page++; render(); });
        entries.forEach(({ move }) => move?.addEventListener('change', render));
        tools.hidden = false; render();
    });
    document.querySelectorAll('.supervision-balance').forEach(panel => {
        const select = panel.querySelector('[data-balance-teacher]');
        const cards = Array.from(panel.querySelectorAll('.supervision-teacher'));
        const show = () => {
            cards.forEach(card => card.hidden = !!select.value && card.dataset.lecturer !== select.value);
            panel.querySelector('[data-balance-count]').textContent = `Hiển thị ${cards.filter(card => !card.hidden).length}/${cards.length} giảng viên · thống kê và biểu đồ vẫn tính toàn đợt`;
        };
        select?.addEventListener('change', show);
        panel.querySelectorAll('a[href^="#lecturer-"]').forEach(link => link.addEventListener('click', () => { select.value = link.hash.replace('#lecturer-', ''); show(); }));
    });
})();
