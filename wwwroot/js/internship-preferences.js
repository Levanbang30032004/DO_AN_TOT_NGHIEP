(() => {
    'use strict';
    const form = document.querySelector('[data-preference-editor]');
    if (!form) return;
    const list = form.querySelector('#preference-choices');
    const template = form.querySelector('#preference-choice-template');
    const add = form.querySelector('#preference-add');
    const save = form.querySelector('#preference-save');
    const status = form.querySelector('#preference-edit-status');
    const count = form.querySelector('#preference-choice-count');
    const notice = form.querySelector('#preference-draft-notice');
    const conflict = form.querySelector('#preference-draft-conflict');
    const field = name => form.elements.namedItem(name);
    const key = form.dataset.draftKey;
    const server = { version: form.dataset.savedVersion, source: form.dataset.currentSource };
    const rows = () => Array.from(list.querySelectorAll('[data-choice]'));
    const selected = () => rows().map(row => Number(row.querySelector('[data-position]').value));
    let dirty = false, storageOk = true, submitting = false;
    const tell = message => { notice.hidden = false; notice.textContent = message; };
    const removeDraft = () => { try { sessionStorage.removeItem(key); } catch { storageOk = false; } };
    const remember = () => {
        if (!dirty) return;
        try {
            sessionStorage.setItem(key, JSON.stringify({ version: field('ExpectedVersion').value,
                source: field('SourceVersion').value, request: field('RequestId').value, positions: selected() }));
        } catch {
            storageOk = false;
            tell('Trình duyệt không lưu được bản tạm. Giữ trang này mở hoặc lưu thành công trước khi chuyển sang danh mục.');
        }
    };
    const update = () => {
        const items = rows();
        const selects = items.map(row => row.querySelector('[data-position]'));
        const companies = selects.map(s => s.selectedOptions[0]?.dataset.company).filter(Boolean);
        items.forEach((row, i) => {
            row.querySelector('[data-priority-label]').textContent = `Nguyện vọng ${i + 1}`;
            const priority = row.querySelector('[data-priority]');
            priority.value = i + 1;
            const select = selects[i];
            select.id = `preference-position-${i}`;
            row.querySelector('label').htmlFor = select.id;
            // One JSON field submits the complete list without MVC's default
            // form-key or collection-size limits silently truncating choices.
            select.removeAttribute('name'); priority.removeAttribute('name');
            select.setCustomValidity('');
            const company = select.selectedOptions[0]?.dataset.company;
            if (company && companies.filter(c => c === company).length > 1)
                select.setCustomValidity('Mỗi doanh nghiệp chỉ được chọn một lần.');
            if (select.selectedOptions[0]?.disabled)
                select.setCustomValidity('Vị trí đã hết hạn hoặc đủ chỉ tiêu; hãy đối chiếu và chọn lại.');
            row.querySelector('[data-move="-1"]').disabled = i === 0;
            row.querySelector('[data-move="1"]').disabled = i === items.length - 1;
            row.querySelector('[data-move="-1"]').setAttribute('aria-label', `Tăng ưu tiên nguyện vọng ${i + 1}`);
            row.querySelector('[data-move="1"]').setAttribute('aria-label', `Giảm ưu tiên nguyện vọng ${i + 1}`);
        });
        const available = new Set(Array.from(template.content.querySelector('[data-position]').options)
            .filter(o => o.value && !o.disabled).map(o => o.dataset.company));
        const used = new Set(companies);
        add.disabled = selects.some(s => !s.value) || !Array.from(available).some(c => !used.has(c));
        count.textContent = `Đã chọn ${selects.filter(s => s.value).length} nguyện vọng`;
        field('ChoicesJson').value = JSON.stringify(selected().map((id, i) => ({ Priority: i + 1, PositionId: id })));
        status.textContent = dirty ? 'Có thay đổi chưa lưu. Kiểm tra thứ tự và lưu toàn bộ danh sách.' :
            'Danh sách đang hiển thị. Chỉ lựa chọn đã lưu thành công mới được nhà trường ghi nhận.';
        remember();
    };
    const createRow = id => {
        const fragment = template.content.cloneNode(true);
        const row = fragment.querySelector('[data-choice]');
        const select = row.querySelector('[data-position]');
        if (id && !Array.from(select.options).some(o => o.value === String(id))) {
            const option = new Option(`Vị trí đã chọn #${id} — cần đối chiếu vì không còn trong danh mục`, String(id));
            select.add(option);
        }
        select.value = id ? String(id) : '';
        list.append(fragment);
        return row;
    };
    let draft;
    try { draft = JSON.parse(sessionStorage.getItem(key) || 'null'); } catch { storageOk = false; }
    if (draft && draft.request === form.dataset.acknowledgedRequest) { removeDraft(); draft = null; }
    if (draft && Array.isArray(draft.positions) && draft.positions.every(id => Number.isSafeInteger(id) && id >= 0) &&
        Number.isSafeInteger(Number(draft.version)) && typeof draft.source === 'string' && typeof draft.request === 'string') {
        if (form.dataset.serverError !== 'true') {
            list.replaceChildren(); draft.positions.forEach(createRow);
            field('ExpectedVersion').value = draft.version;
            field('SourceVersion').value = draft.source;
            field('RequestId').value = draft.request;
        }
        dirty = true;
        tell('Đã khôi phục lựa chọn chưa lưu trong thẻ này. Đây là bản tạm, chưa được nhà trường ghi nhận.');
        if (String(draft.version) !== form.dataset.savedVersion) {
            tell('Bản đã lưu đã thay đổi ở phiên khác. Lựa chọn đang sửa vẫn được giữ; đối chiếu danh sách đã lưu trước khi xác nhận dùng phiên bản mới.');
            conflict.hidden = false;
        }
    }
    const incoming = Number(form.dataset.incomingPosition);
    if (incoming > 0 && !selected().includes(incoming)) {
        const option = Array.from(template.content.querySelector('[data-position]').options).find(o => Number(o.value) === incoming);
        const used = rows().map(r => r.querySelector('[data-position]').selectedOptions[0]?.dataset.company);
        if (option && !option.disabled && !used.includes(option.dataset.company)) { createRow(incoming); dirty = true; }
        else tell('Cơ sở đã có trong lựa chọn hoặc vị trí không còn hợp lệ. Giữ nguyên danh sách đang sửa để bạn đối chiếu.');
    } else if (incoming > 0) dirty = true;
    if (form.dataset.serverError === 'true') dirty = true;
    if (!rows().length) createRow(0);
    add.addEventListener('click', () => {
        if (add.disabled) return;
        const row = createRow(0); dirty = true; update();
        row.scrollIntoView({ block: 'nearest' }); row.querySelector('[data-position]').focus({ preventScroll: true });
    });
    list.addEventListener('change', () => { dirty = true; update(); });
    list.addEventListener('click', event => {
        const button = event.target.closest('button');
        if (!button) return;
        const row = button.closest('[data-choice]');
        if (button.hasAttribute('data-remove')) row.remove();
        else if (button.dataset.move === '-1' && row.previousElementSibling) list.insertBefore(row, row.previousElementSibling);
        else if (button.dataset.move === '1' && row.nextElementSibling) list.insertBefore(row.nextElementSibling, row);
        dirty = true; update();
    });
    form.querySelector('#preference-rebase').addEventListener('click', () => {
        if (!window.confirm('Bạn đã đối chiếu bản đã lưu và muốn giữ toàn bộ lựa chọn đang sửa để gửi thành phiên bản mới?')) return;
        field('ExpectedVersion').value = server.version; field('SourceVersion').value = server.source;
        field('RequestId').value = crypto.randomUUID(); conflict.hidden = true; dirty = true;
        tell('Đã giữ lựa chọn đang sửa và dùng phiên bản nguồn vừa đối chiếu. Chưa gửi đăng ký; bấm lưu để xác nhận.'); update();
    });
    form.querySelector('#preference-discard').addEventListener('click', () => {
        if (!window.confirm('Bỏ toàn bộ lựa chọn chưa lưu trong thẻ này và tải bản đã lưu trên hệ thống?')) return;
        removeDraft(); dirty = false; location.href = form.action + '?roundId=' + field('RoundId').value;
    });
    document.querySelectorAll('[data-browse-catalog]').forEach(link => link.addEventListener('click', () => {
        remember();
        // beforeunload remains active if the browser cannot retain the draft.
        if (storageOk) submitting = true;
    }));
    form.addEventListener('submit', event => {
        update();
        if (!rows().length || !form.checkValidity()) {
            event.preventDefault(); if (!rows().length) status.textContent = 'Chọn ít nhất một nguyện vọng trước khi lưu.';
            else form.reportValidity(); return;
        }
        remember(); submitting = true; save.disabled = true;
    });
    window.addEventListener('beforeunload', event => {
        if (dirty && !submitting) { event.preventDefault(); event.returnValue = ''; }
    });
    window.addEventListener('pageshow', () => { submitting = false; save.disabled = false; });
    update();
})();
