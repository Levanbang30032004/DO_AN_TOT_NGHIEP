(function () {
    'use strict';
    var form = document.querySelector('[data-report-filter]');
    if (!form) return;
    var kind = form.elements.Kind, status = form.elements.Status, module = form.elements.Module;
    var statuses = {
        Placements: [['Active', 'Đang thực hiện'], ['Completed', 'Hoàn thành'], ['Dropped', 'Dừng thực tập']],
        Groups: [['Matched', 'Đã ghép'], ['Unmatched', 'Chưa ghép']],
        Progress: [['OnTime', 'Đã nộp đúng hạn'], ['Late', 'Đã nộp trễ'], ['Missing', 'Chưa nộp, quá hạn'], ['Upcoming', 'Chưa nộp, còn hạn']],
        Evaluations: [['Recorded', 'Đã chấm']]
    };
    kind.addEventListener('change', function () {
        status.replaceChildren(new Option('Tất cả trạng thái', ''));
        (statuses[kind.value] || []).forEach(function (item) { status.add(new Option(item[1], item[0])); });
        module.disabled = kind.value !== 'Evaluations';
        var company = form.elements.CompanyId;
        if (company) { company.disabled = kind.value === 'Groups' || kind.value === 'Progress'; if (company.disabled) company.value = ''; }
    });
    form.elements.DepartmentId.addEventListener('change', function () {
        // A round from the previous department must not silently narrow the new department.
        form.elements.InternshipRoundId.value = '';
        form.elements.ThesisRoundId.value = '';
        if (form.elements.MajorId) form.elements.MajorId.value = '';
    });
    if (form.elements.CompanyId) form.elements.CompanyId.addEventListener('change', function () {
        if (this.value && kind.value === 'Evaluations') module.value = 'Internship';
    });
})();
