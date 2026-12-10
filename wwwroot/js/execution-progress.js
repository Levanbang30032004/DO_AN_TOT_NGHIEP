(() => {
    'use strict';
    const module = document.querySelector('[name="Module"]');
    module?.addEventListener('change', () => { const round = document.querySelector('[name="RoundId"]'); if (round) round.value = ''; });
    const input = document.getElementById('task-filter');
    input?.addEventListener('input', () => {
        const query = input.value.normalize('NFC').toLocaleLowerCase('vi');
        const tasks = [...document.querySelectorAll('[data-task]')];
        let count = 0;
        tasks.forEach(task => { task.hidden = !task.dataset.title.normalize('NFC').toLocaleLowerCase('vi').includes(query); if (!task.hidden) count++; });
        document.getElementById('task-count').textContent = `${count} / ${tasks.length} nội dung`;
        document.getElementById('task-empty').hidden = count > 0;
    });
    document.querySelector('[data-appraisal]')?.addEventListener('submit', event => {
        if (!window.confirm('Xác nhận thao tác thẩm định nội dung này? Thao tác được lưu cùng căn cứ và phiên bản hiện hành.')) event.preventDefault();
    });
})();
