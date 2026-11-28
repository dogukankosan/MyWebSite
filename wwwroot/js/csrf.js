// Attaches the antiforgery token to every same-origin state-changing request
// (XHR / jQuery.ajax, fetch, and classic form posts). Token is read from <meta name="csrf-token">.
(function () {
    'use strict';
    var meta = document.querySelector('meta[name="csrf-token"]');
    if (!meta) return;
    var token = meta.getAttribute('content');
    var HEADER = 'RequestVerificationToken';
    var FIELD = '__RequestVerificationToken';
    var SAFE = /^(GET|HEAD|OPTIONS|TRACE)$/i;

    function isSameOrigin(url) {
        try { return new URL(url, window.location.href).origin === window.location.origin; }
        catch (e) { return false; }
    }

    // XMLHttpRequest (covers jQuery.ajax)
    var origOpen = XMLHttpRequest.prototype.open;
    var origSend = XMLHttpRequest.prototype.send;
    XMLHttpRequest.prototype.open = function (method, url) {
        this.__csrfMethod = method;
        this.__csrfUrl = url;
        return origOpen.apply(this, arguments);
    };
    XMLHttpRequest.prototype.send = function () {
        if (!SAFE.test(this.__csrfMethod || 'GET') && isSameOrigin(this.__csrfUrl)) {
            try { this.setRequestHeader(HEADER, token); } catch (e) { }
        }
        return origSend.apply(this, arguments);
    };

    // fetch
    if (window.fetch) {
        var origFetch = window.fetch;
        window.fetch = function (input, init) {
            init = init || {};
            var url = (typeof input === 'string' || input instanceof URL) ? String(input) : input.url;
            var method = init.method || (input instanceof Request ? input.method : 'GET');
            if (!SAFE.test(method) && isSameOrigin(url)) {
                var headers = new Headers(init.headers || (input instanceof Request ? input.headers : undefined));
                if (!headers.has(HEADER)) headers.set(HEADER, token);
                init = Object.assign({}, init, { headers: headers });
            }
            return origFetch.call(this, input, init);
        };
    }

    // Classic forms (including programmatic form.submit(), which skips the submit event)
    function addTokenToForm(form) {
        if ((form.getAttribute('method') || 'get').toLowerCase() !== 'post') return;
        if (form.querySelector('input[name="' + FIELD + '"]')) return;
        var input = document.createElement('input');
        input.type = 'hidden';
        input.name = FIELD;
        input.value = token;
        form.appendChild(input);
    }
    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('form').forEach(addTokenToForm);
    });
    document.addEventListener('submit', function (e) { addTokenToForm(e.target); }, true);

    // Helper for links/buttons that must POST (e.g. delete actions): postTo('/X/Sil/5')
    window.postTo = function (url) {
        var form = document.createElement('form');
        form.method = 'post';
        form.action = url;
        form.style.display = 'none';
        addTokenToForm(form);
        document.body.appendChild(form);
        form.submit();
    };
})();
