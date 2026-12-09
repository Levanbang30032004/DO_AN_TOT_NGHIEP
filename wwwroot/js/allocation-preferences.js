(() => {
    'use strict';
    const page = document.querySelector('[data-allocation-review]');
    if (!page) return;
    const key = 'allocation-preferences:' + page.dataset.token;
    const status = page.querySelector('#allocation-draft-status');
    const adjust = page.querySelector('#allocation-adjust-form');
    const confirm = page.querySelector('#allocation-confirm-form');
    let changes = new Map(), retained = true;
    try {
        const values = JSON.parse(page.dataset.pending || sessionStorage.getItem(key) || '[]');
        for (const value of values) if (Number.isInteger(value.StudentId) && (value.PositionId === null || Number.isInteger(value.PositionId))) changes.set(value.StudentId, value.PositionId);
    } catch { retained = false; }
    function update() {
        const values = [...changes].map(([StudentId, PositionId]) => ({ StudentId, PositionId }));
        page.querySelector('#allocation-changes').value = JSON.stringify(values);
        try { if (values.length) sessionStorage.setItem(key, JSON.stringify(values)); else sessionStorage.removeItem(key); } catch { retained = false; }
        status.textContent = values.length ? `${values.length} điều chỉnh chưa áp dụng trên toàn bộ các trang. Kiểm tra và áp dụng trước khi chốt.` : 'Phương án chưa có điều chỉnh đang chờ áp dụng.';
        if (!retained) status.textContent += ' Trình duyệt không giữ được bản tạm; giữ trang này mở và áp dụng trước khi tìm hoặc chuyển trang.';
        if (confirm) confirm.querySelector('button').disabled = values.length > 0;
    }
    page.querySelectorAll('.allocation-target').forEach(select => {
        const id = Number(select.dataset.studentId);
        if (changes.has(id)) select.value = changes.get(id) ?? '';
        select.addEventListener('change', () => { changes.set(id, select.value ? Number(select.value) : null); update(); });
    });
    adjust.addEventListener('submit', () => { update(); adjust.querySelector('button').disabled = true; });
    if (confirm) confirm.addEventListener('submit', event => {
        if (changes.size || !window.confirm('Chốt phương án đã kiểm tra? Hệ thống sẽ tạo bố trí chờ doanh nghiệp tiếp nhận và gửi thông báo, giữ nguyên các bố trí đã có.')) { event.preventDefault(); return; }
        confirm.querySelector('button').disabled = true;
    });
    window.addEventListener('beforeunload', event => { if (changes.size && !retained) { event.preventDefault(); event.returnValue = ''; } });
    update();
})();
