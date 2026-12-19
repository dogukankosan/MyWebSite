// Client-side form rules. The values and messages come from Business/BlogRules.cs through HTML attributes
// (required, minlength, maxlength, min, max, data-pattern, data-max-items, data-item-max, data-msg-*),
// so the browser checks exactly what FluentValidation checks on the server. The server always validates again.
(function (w) {
    'use strict';

    function listItems(v) { return v.split(/[,;]/).map(function (s) { return s.trim(); }).filter(Boolean); }

    // Returns the error message for one field, or '' when it is valid. Values are trimmed like on the server.
    function check(el) {
        var v = (el.value || '').trim(), d = el.dataset;
        if (el.required && !v) return d.msgRequired || 'Bu alan zorunludur.';
        if (!v) return '';
        if (el.type === 'number') {
            var n = Number(v);
            var min = el.min !== '' ? Number(el.min) : -Infinity, max = el.max !== '' ? Number(el.max) : Infinity;
            return !Number.isInteger(n) || n < min || n > max ? (d.msgRange || 'Geçersiz sayı.') : '';
        }
        var minLen = el.minLength > 0 ? el.minLength : 0, maxLen = el.maxLength > 0 ? el.maxLength : 0;
        if (v.length < minLen || (maxLen && v.length > maxLen)) return d.msgLength || 'Uzunluk geçersiz.';
        if (d.pattern && !new RegExp(d.pattern, 'u').test(v)) return d.msgPattern || 'Biçim geçersiz.';
        if (d.maxItems) {
            var items = listItems(v);
            if (items.length > Number(d.maxItems)) return d.msgItems || 'Çok fazla öğe.';
            if (d.itemMax && items.some(function (i) { return i.length > Number(d.itemMax); })) return d.msgItemLength || 'Öğe çok uzun.';
        }
        return '';
    }

    function show(scope, el, msg) {
        var key = el.dataset.errorKey || el.name || el.id;
        var box = scope.querySelector('[data-error-for="' + key + '"]');
        if (box) { box.textContent = msg || ''; box.style.display = msg ? 'block' : ''; }
        el.classList.toggle('is-invalid', !!msg);
    }

    function fieldOf(e) { return e.target && e.target.closest ? e.target.closest('[data-rules]') : null; }

    w.FormRules = {
        check: check,
        show: show,
        // Checks every [data-rules] field in scope, shows the messages and focuses the first invalid
        // visible field. Returns true when all fields are valid.
        validate: function (scope) {
            var first = null;
            scope.querySelectorAll('[data-rules]').forEach(function (el) {
                var msg = check(el);
                show(scope, el, msg);
                if (msg && !first) first = el;
            });
            if (first && first.offsetParent !== null) first.focus();
            return first === null;
        },
        // Checks a field when it loses focus (if filled in) and re-checks it while typing once it is marked invalid.
        live: function (scope) {
            scope.addEventListener('focusout', function (e) {
                var el = fieldOf(e);
                if (el && (el.value.trim() || el.classList.contains('is-invalid'))) show(scope, el, check(el));
            });
            scope.addEventListener('input', function (e) {
                var el = fieldOf(e);
                if (el && el.classList.contains('is-invalid')) show(scope, el, check(el));
            });
        }
    };
})(window);
