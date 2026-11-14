// Điều hướng thẳng đến tab hoặc vai trò từ các liên kết trong trang.
(() => {
    const tabs = document.getElementById('workflow-tabs');
    const roleAccordion = document.getElementById('role-accordion');
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function followHash(shouldScroll) {
        if (!window.bootstrap) return;
        const originalHash = window.location.hash.slice(1);
        const hash = originalHash === 'quan-ly' ? 'quan-tri' : originalHash;
        if (tabs && (hash === 'thuc-tap' || hash === 'khoa-luan')) {
            const button = tabs.querySelector(`[data-guide-hash="${hash}"]`);
            bootstrap.Tab.getOrCreateInstance(button).show();
            if (shouldScroll) document.getElementById('quy-trinh').scrollIntoView({ behavior: reducedMotion ? 'auto' : 'smooth' });
        }
        const roleIds = ['sinh-vien', 'giang-vien', 'doanh-nghiep', 'quan-tri'];
        if (roleAccordion && roleIds.includes(hash)) {
            const item = document.getElementById(hash);
            const panel = item.querySelector('.accordion-collapse');
            const scroll = () => item.scrollIntoView({ behavior: reducedMotion ? 'auto' : 'smooth', block: 'start' });
            if (!panel.classList.contains('show')) {
                if (shouldScroll) panel.addEventListener('shown.bs.collapse', scroll, { once: true });
                bootstrap.Collapse.getOrCreateInstance(panel, { toggle: false }).show();
            } else if (shouldScroll) scroll();
        }
    }

    tabs?.addEventListener('shown.bs.tab', (event) => {
        // Đổi fragment mà không thêm một bước vào lịch sử chuyển trang.
        const hash = event.target.dataset.guideHash;
        if (hash) history.replaceState(null, '', `#${hash}`);
    });
    window.addEventListener('hashchange', () => followHash(true));
    followHash(true);

    // Đóng menu điện thoại sau khi chọn liên kết.
    document.querySelectorAll('#main-navigation a').forEach((link) => {
        link.addEventListener('click', () => {
            const navigation = document.getElementById('main-navigation');
            if (navigation.classList.contains('show') && window.bootstrap) {
                bootstrap.Collapse.getOrCreateInstance(navigation, { toggle: false }).hide();
            }
        });
    });
})();
