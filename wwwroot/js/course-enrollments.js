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
            group.disabled = !active;
            // Only the source file/manual textarea is required. Picker filters and checkboxes are optional.
            if (group.dataset.inputKind !== 'Existing') group.querySelectorAll('input[type="file"],textarea').forEach(input => { input.disabled = !active; input.required = active; });
        });
    }
    mode.addEventListener('change', showMode);
    showMode();
    const round = form.querySelector('[name="RoundId"]');
    const scope = form.querySelector('[data-scope-select]');
    const help = form.querySelector('[data-scope-help]');
    const setup = form.querySelector('[data-scope-setup]');
    if (!scope || !round || !help) return;
    let pending = null, loading = false;
    async function loadScopes() {
        pending?.abort();pending = new AbortController();const signal = pending.signal;
        scope.replaceChildren(new Option('Chọn phạm vi đúng đợt và chương trình', ''));
        scope.value = '';scope.setCustomValidity('');
        scope.dispatchEvent(new Event('change'));
        if (setup) {const link=new URL(setup.href);link.searchParams.set('roundId',round.value||'0');setup.href=link.href;}
        if (!round.value) {loading = false;scope.disabled = false;help.textContent = 'Chọn đợt để tải các phạm vi chương trình đã duyệt.';return;}
        loading = true;scope.disabled = true;help.textContent = 'Đang tải phạm vi của đợt đang chọn…';
        const url = new URL(scope.dataset.scopesUrl, location.origin);
        url.searchParams.set('module', form.querySelector('[name="Module"]').value);url.searchParams.set('roundId', round.value);
        const selectedRound = round.value;
        try {
            const response = await fetch(url, {signal, credentials:'same-origin', headers:{'X-Requested-With':'XMLHttpRequest'}});
            if (!response.ok) throw new Error('Chưa tải được phạm vi. Chọn lại đợt hoặc tải lại trang.');
            const choices = await response.json();if (signal.aborted) return;
            if (!Array.isArray(choices)) throw new Error('Phiên đăng nhập đã thay đổi. Hãy tải lại trang.');
            choices.forEach(choice => scope.add(new Option(choice.name, String(choice.id))));
            help.textContent = choices.length ? `Chỉ hiển thị phạm vi thuộc đợt #${selectedRound} đang chọn. Hãy chọn chương trình phù hợp.` : `Đợt #${selectedRound} chưa có phạm vi chương trình đã duyệt. Cần thiết lập theo căn cứ được xác nhận trước khi tiếp nhận.`;
        } catch (error) {if (error.name !== 'AbortError') help.textContent = 'Chưa tải được phạm vi. Chọn lại đợt hoặc tải lại trang.';}
        finally {if (!signal.aborted) {loading = false;scope.disabled = false;}}
    }
    round.addEventListener('change', loadScopes);
    form.addEventListener('submit', event => {if (loading) {event.preventDefault();help.textContent = 'Chờ tải xong phạm vi của đợt trước khi xem trước.';}});
})();
