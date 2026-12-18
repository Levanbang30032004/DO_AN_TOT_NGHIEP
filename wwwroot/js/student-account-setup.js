const form = document.getElementById('student-setup-form');
if (form) {
    const input = form.querySelector('input[name="Token"]');
    const token = window.location.hash.slice(1);
    if (token) {
        if (/^[A-Za-z0-9_-]{1,4096}$/.test(token)) input.value = token;
        history.replaceState(null, '', window.location.pathname + window.location.search);
    }
    form.querySelector('button[type="submit"]').disabled = !input.value;
    document.getElementById('student-setup-missing').hidden = Boolean(input.value);
}
