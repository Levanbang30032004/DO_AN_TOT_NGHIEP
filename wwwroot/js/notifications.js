(function () {
    'use strict';
    var center = document.querySelector('[data-notice-center]');
    if (!center || !window.signalR) return;
    var toggle = center.querySelector('[data-notice-toggle]'), panel = center.querySelector('.notice-dropdown');
    var token = center.querySelector('[name="__RequestVerificationToken"]').value;
    var connection = new signalR.HubConnectionBuilder().withUrl('/hubs/notifications', { headers: { RequestVerificationToken: token } })
        .withAutomaticReconnect([0, 2000, 10000, 30000]).configureLogging(signalR.LogLevel.None).build();
    var latestId = null, busy = false, queued = false, sessionEnded = false, toastTimer, reconnectTimer;
    function text(node, value) { node.textContent = value; }
    function closed() { panel.hidden = true; toggle.setAttribute('aria-expanded', 'false'); }
    function status(value) { text(center.querySelector('[data-notice-connection]'), value); }
    function toast(value) {
        var node = document.querySelector('[data-notice-toast]');
        text(node, value + ' '); var link = document.createElement('a'); link.href = '/Notifications'; text(link, 'Mở hộp thư'); node.append(link);
        node.hidden = false; clearTimeout(toastTimer); toastTimer = setTimeout(function () { node.hidden = true; }, 7000);
    }
    async function refreshInbox() {
        if (!document.querySelector('[data-notice-inbox]')) return;
        var response = await fetch(location.pathname + location.search, { cache: 'no-store', credentials: 'same-origin' });
        if (!response.ok || response.redirected) return;
        var doc = new DOMParser().parseFromString(await response.text(), 'text/html');
        ['[data-notice-list]', '[data-notice-pagination]'].forEach(function (selector) {
            var source = doc.querySelector(selector), target = document.querySelector(selector);
            if (source && target) target.replaceWith(source);
        });
    }
    async function sync(announce) {
        if (sessionEnded) return;
        if (busy) { queued = true; return; } busy = true;
        try {
            var response = await fetch('/Notifications/Summary', { cache: 'no-store', credentials: 'same-origin' });
            if (!response.ok || response.redirected) {
                status('Phiên đăng nhập cần được kiểm tra lại.');
                if (response.status === 401 || response.status === 403 || response.redirected) {
                    sessionEnded = true; clearTimeout(reconnectTimer); closed();
                    text(center.querySelector('[data-notice-count]'), '0');
                    text(center.querySelector('[data-notice-latest]'), 'Vui lòng đăng nhập lại để xem thông báo.');
                    var inbox = document.querySelector('[data-notice-list]');
                    if (inbox) text(inbox, 'Phiên đăng nhập đã kết thúc. Vui lòng đăng nhập lại.');
                    await connection.stop();
                }
                return;
            }
            var data = await response.json();
            text(center.querySelector('[data-notice-count]'), data.unread);
            toggle.setAttribute('aria-label', 'Thông báo: ' + data.unread + ' chưa đọc');
            var unread = document.querySelector('[data-inbox-unread]'); if (unread) text(unread, data.unread);
            var list = center.querySelector('[data-notice-latest]'); list.replaceChildren();
            if (!data.latest.length) { var empty = document.createElement('p'); text(empty, 'Bạn chưa có thông báo.'); list.append(empty); }
            data.latest.forEach(function (item) {
                var row = document.createElement('article'); row.className = 'notice-preview ' + (item.read ? '' : 'notice-preview-unread');
                var title = document.createElement('strong'); text(title, item.title); row.append(title);
                var message = document.createElement('p'); text(message, item.message); row.append(message);
                var time = document.createElement('time'); text(time, new Intl.DateTimeFormat('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh', dateStyle: 'short', timeStyle: 'short' }).format(new Date(item.createdAt.replace(/Z$/, '') + 'Z')) + ' (UTC+7)'); row.append(time);
                if (item.url) { var link = document.createElement('a'); link.setAttribute('href', item.url); text(link, 'Xem nội dung liên quan'); row.append(link); }
                list.append(row);
            });
            if (announce && latestId !== null && data.latestId > latestId) toast('Bạn có thông báo mới.');
            latestId = data.latestId;
            if (announce) await refreshInbox();
        } catch (_) { status('Chưa đồng bộ được hộp thư. Sẽ tự thử lại.'); }
        finally { busy = false; if (queued) { queued = false; sync(true); } }
    }
    toggle.addEventListener('click', function (event) { event.preventDefault(); panel.hidden = !panel.hidden; toggle.setAttribute('aria-expanded', String(!panel.hidden)); if (!panel.hidden) sync(false); });
    center.querySelector('[data-notice-close]').addEventListener('click', function () { closed(); toggle.focus(); });
    document.addEventListener('click', function (event) { if (!center.contains(event.target)) closed(); });
    document.addEventListener('keydown', function (event) { if (event.key === 'Escape' && !panel.hidden) { closed(); toggle.focus(); } });
    document.addEventListener('submit', async function (event) {
        var form = event.target.closest('[data-notice-post]'); if (!form) return;
        event.preventDefault(); var button = form.querySelector('button'); if (button.disabled) return; button.disabled = true;
        try {
            var response = await fetch(form.action, { method: 'POST', body: new FormData(form), credentials: 'same-origin', headers: { RequestVerificationToken: token } });
            if (!response.ok || (response.redirected && new URL(response.url).pathname.startsWith('/Account/'))) throw new Error();
            await sync(false); await refreshInbox();
            var notice = document.querySelector('[data-notice-status]'); if (notice) text(notice, 'Đã cập nhật trạng thái thông báo.');
        } catch (_) { toast('Chưa cập nhật được thông báo. Vui lòng thử lại.'); }
        finally { button.disabled = false; }
    });
    connection.on('NotificationsChanged', function () { sync(true); });
    connection.onreconnecting(function () { status('Đang kết nối lại…'); });
    connection.onreconnected(function () { status('Đang nhận cập nhật trực tiếp'); sync(true); });
    connection.onclose(function () { clearTimeout(reconnectTimer); if (sessionEnded) return; status('Kết nối tạm ngắt; hộp thư vẫn được lưu.'); reconnectTimer = setTimeout(start, 10000); });
    async function start() {
        if (sessionEnded || connection.state !== signalR.HubConnectionState.Disconnected) return;
        try { await connection.start(); status('Đang nhận cập nhật trực tiếp'); await sync(false); }
        catch (_) { status('Chưa kết nối trực tiếp; hộp thư vẫn được lưu.'); reconnectTimer = setTimeout(start, 10000); }
    }
    document.addEventListener('visibilitychange', function () { if (!document.hidden) sync(true); });
    window.addEventListener('online', function () { sync(true); start(); });
    setInterval(function () { if (!document.hidden) sync(true); if (connection.state === signalR.HubConnectionState.Connected) connection.invoke('CheckSession').catch(function () {}); }, 60000);
    sync(false); start();
})();
