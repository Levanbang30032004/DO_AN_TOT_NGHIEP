(() => {
    document.getElementById('grading-errors')?.focus();
    document.querySelectorAll('#grading-errors a[href^="#"]').forEach(link => link.addEventListener('click', event => {
        const input = document.getElementById(link.getAttribute('href').slice(1));
        if (input) { event.preventDefault(); input.focus(); }
    }));
    const rubric = document.querySelector('[data-rubric-form]');
    if (rubric) {
        const list = rubric.querySelector('[data-criteria-list]');
        const total = rubric.querySelector('[data-weight-total]');
        const add = rubric.querySelector('[data-add-criterion]');
        const module = rubric.querySelector('[data-rubric-module]');
        const evaluator = rubric.querySelector('[data-rubric-evaluator]');
        const pair = () => {
            for (const option of evaluator.options) option.disabled = option.dataset.module !== module.value;
            if (evaluator.selectedOptions[0]?.disabled) evaluator.value = [...evaluator.options].find(option => !option.disabled).value;
        };
        const validate = () => {
            const rows = [...list.querySelectorAll('[data-criterion]')];
            const weights = rows.map(row => row.querySelector('[data-weight]'));
            const sum = weights.reduce((value, input) => value + Math.round((Number(input.value) || 0) * 100), 0);
            total.textContent = 'Tổng trọng số: ' + (sum / 100).toFixed(2) + '%';
            weights.forEach(input => input.setCustomValidity(''));
            if (weights.length && sum !== 10000) weights[0].setCustomValidity('Tổng trọng số phải đúng 100%.');
            const orders = rows.map(row => row.querySelector('[data-order]'));
            orders.forEach(input => input.setCustomValidity(orders.filter(other => Number(other.value) === Number(input.value)).length > 1 ? 'Thứ tự tiêu chí không được trùng.' : ''));
            add.disabled = rows.length >= 50;
        };
        const reindex = () => {
            [...list.querySelectorAll('[data-criterion]')].forEach((row, index) => {
                row.querySelector('[data-criterion-number]').textContent = index + 1;
                row.querySelectorAll('[name],[id],[for],[data-valmsg-for]').forEach(element => {
                    for (const attribute of ['name', 'id', 'for', 'data-valmsg-for']) {
                        const value = element.getAttribute(attribute);
                        if (value) element.setAttribute(attribute, value.replace(/Criteria\[\d+\]/g, 'Criteria[' + index + ']').replace(/Criteria_\d+__/g, 'Criteria_' + index + '__'));
                    }
                });
            });
            validate();
        };
        add.addEventListener('click', () => {
            if (list.querySelectorAll('[data-criterion]').length >= 50) return;
            const row = document.createElement('fieldset');
            row.className = 'gr-criterion'; row.setAttribute('data-criterion', '');
            row.innerHTML = '<legend>Tiêu chí <span data-criterion-number></span></legend>' +
                '<input type="hidden" name="Criteria[999].CriteriaId" value="0">' +
                '<div class="form-group"><label for="Criteria_999__CriteriaName">Tên tiêu chí</label><input id="Criteria_999__CriteriaName" name="Criteria[999].CriteriaName" class="form-control" maxlength="250" required></div>' +
                '<div class="gr-criterion-numbers"><div><label for="Criteria_999__MaxScore">Điểm tối đa</label><input id="Criteria_999__MaxScore" name="Criteria[999].MaxScore" type="number" step="0.01" min="0.01" max="10" value="10" class="form-control" required></div>' +
                '<div><label for="Criteria_999__WeightPercent">Trọng số (%)</label><input id="Criteria_999__WeightPercent" name="Criteria[999].WeightPercent" type="number" step="0.01" min="0.01" max="100" class="form-control" data-weight required></div>' +
                '<div><label for="Criteria_999__OrderIndex">Thứ tự</label><input id="Criteria_999__OrderIndex" name="Criteria[999].OrderIndex" type="number" min="1" class="form-control" data-order required></div></div>' +
                '<button type="button" class="btn btn-default gr-remove" data-remove-criterion>Xóa tiêu chí</button>';
            const maxOrder = Math.max(0, ...[...list.querySelectorAll('[data-order]')].map(input => Number(input.value) || 0));
            row.querySelector('[data-order]').value = maxOrder + 1;
            list.append(row); reindex(); row.querySelector('input:not([type="hidden"])').focus();
        });
        list.addEventListener('click', event => { const button = event.target.closest('[data-remove-criterion]'); if (button) { button.closest('[data-criterion]').remove(); reindex(); } });
        rubric.addEventListener('input', validate); module.addEventListener('change', pair);
        rubric.addEventListener('submit', event => {
            validate();
            if (!list.querySelector('[data-criterion]')) { event.preventDefault(); total.textContent = 'Cần ít nhất một tiêu chí.'; add.focus(); }
        });
        pair(); validate();
    }
    const grade = document.querySelector('[data-grade-form]');
    if (grade) {
        const total = grade.querySelector('[data-grade-total]');
        const cents = value => {
            if (!/^\d+(\.\d{0,2})?$/.test(value)) return null;
            const [integer, fraction = ''] = value.split('.');
            return BigInt(integer) * 100n + BigInt((fraction + '00').slice(0, 2));
        };
        const gcd = (a, b) => { while (b) { const remainder = a % b; a = b; b = remainder; } return a; };
        const calculate = () => {
            let numerator = 0n, denominator = 1n;
            for (const row of grade.querySelectorAll('[data-score-row]')) {
                const input = row.querySelector('[data-score]');
                const score = cents(input.value), max = cents(row.dataset.max), weight = cents(row.dataset.weight);
                if (score === null || max === null || !input.validity.valid || score > max || max <= 0n) { total.textContent = 'Chưa đủ điểm hợp lệ'; return; }
                const n = score * weight, d = max * 10n;
                numerator = numerator * d + n * denominator; denominator *= d;
                const divisor = gcd(numerator, denominator); numerator /= divisor; denominator /= divisor;
            }
            const rounded = (numerator * 2n + denominator) / (denominator * 2n);
            total.textContent = (rounded / 100n).toString() + '.' + (rounded % 100n).toString().padStart(2, '0') + ' / 10';
        };
        grade.addEventListener('input', calculate); calculate();
    }
    document.querySelectorAll('[data-grading-submit]').forEach(form => form.addEventListener('submit', event => {
        if (event.defaultPrevented || !form.checkValidity()) return;
        form.querySelectorAll('button[type="submit"]').forEach(button => { button.disabled = true; button.setAttribute('aria-busy', 'true'); });
    }));
    window.addEventListener('pageshow', () => document.querySelectorAll('[data-grading-submit] button[aria-busy="true"]').forEach(button => {
        button.disabled = false; button.removeAttribute('aria-busy');
    }));
})();
