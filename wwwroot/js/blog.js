// Blog post page: code blocks, like, share, comments (math captcha), reading progress, TOC highlight, image lightbox.
(function () {
    'use strict';
    var $ = function (id) { return document.getElementById(id); };

    var content = $('postContent');
    if (content && window.BlogCode) window.BlogCode.enhance(content);

    // ---------- Reading progress ----------
    var bar = $('readingProgress');
    if (bar && content) {
        var onScroll = function () {
            var rect = content.getBoundingClientRect();
            var total = content.offsetHeight - window.innerHeight * 0.6;
            var done = Math.min(1, Math.max(0, -rect.top / Math.max(1, total)));
            bar.style.transform = 'scaleX(' + done + ')';
        };
        window.addEventListener('scroll', onScroll, { passive: true });
        onScroll();
    }

    // ---------- TOC: highlight the section in view ----------
    var tocLinks = document.querySelectorAll('.post-toc a[href^="#"]');
    if (tocLinks.length && 'IntersectionObserver' in window) {
        var map = {};
        tocLinks.forEach(function (a) { map[decodeURIComponent(a.getAttribute('href').slice(1))] = a; });
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (en) {
                if (!en.isIntersecting) return;
                tocLinks.forEach(function (a) { a.classList.remove('active'); });
                var a = map[en.target.id];
                if (a) a.classList.add('active');
            });
        }, { rootMargin: '0px 0px -70% 0px' });
        Object.keys(map).forEach(function (id) { var h = document.getElementById(id); if (h) io.observe(h); });
    }

    // ---------- Lightbox ----------
    var lb = $('lightbox');
    if (lb && content) {
        content.addEventListener('click', function (e) {
            var img = e.target.closest('img');
            if (!img) return;
            lb.querySelector('img').src = img.currentSrc || img.src;
            lb.querySelector('img').alt = img.alt || '';
            lb.hidden = false;
        });
        lb.addEventListener('click', function () { lb.hidden = true; });
        document.addEventListener('keydown', function (e) { if (e.key === 'Escape') lb.hidden = true; });
    }

    // ---------- Like ----------
    var likeBtn = $('likeBtn');
    if (likeBtn) {
        likeBtn.addEventListener('click', function () {
            if (likeBtn.disabled) return;
            likeBtn.disabled = true;
            fetch('/Blog/' + likeBtn.dataset.id + '/begen', { method: 'POST' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res.success) return;
                    likeBtn.classList.toggle('liked', res.liked);
                    likeBtn.setAttribute('aria-pressed', res.liked ? 'true' : 'false');
                    likeBtn.querySelector('i').className = 'bi ' + (res.liked ? 'bi-heart-fill' : 'bi-heart');
                    likeBtn.querySelector('.like-label').textContent = res.liked ? 'Beğendin' : 'Beğen';
                    $('likeCount').textContent = res.count;
                    if (res.liked) { likeBtn.classList.remove('pop'); void likeBtn.offsetWidth; likeBtn.classList.add('pop'); }
                })
                .catch(function () { })
                .then(function () { likeBtn.disabled = false; });
        });
    }

    // ---------- Copy link ----------
    var copyBtn = $('copyLink');
    if (copyBtn) {
        copyBtn.addEventListener('click', function () {
            var copy = window.BlogCode ? window.BlogCode.copyText : function (t) { return navigator.clipboard.writeText(t); };
            copy(copyBtn.dataset.url).then(function () {
                copyBtn.innerHTML = '<i class="bi bi-check2"></i>';
                setTimeout(function () { copyBtn.innerHTML = '<i class="bi bi-link-45deg"></i>'; }, 1600);
            });
        });
    }

    // ---------- Comments ----------
    var form = $('commentForm');
    if (!form) return;
    var captchaLoaded = false;
    function loadCaptcha() {
        captchaLoaded = true;
        fetch('/Home/Captcha', { cache: 'no-store' }).then(function (r) { return r.json(); }).then(function (c) {
            $('captchaQuestion').textContent = c.question;
            $('captchaToken').value = c.token;
            $('cCaptcha').value = '';
        });
    }
    // Load the question only when the visitor starts writing (no request for readers who never comment).
    form.addEventListener('focusin', function () { if (!captchaLoaded) loadCaptcha(); });
    $('captchaRefresh').addEventListener('click', loadCaptcha);

    var body = $('cBody');
    body.addEventListener('input', function () { $('cBodyCount').textContent = body.value.length + '/' + body.maxLength; });

    function setError(field, msg) {
        var input = form.querySelector('[name="' + field + '"]');
        if (input) { FormRules.show(form, input, msg); return; }
        var box = form.querySelector('[data-error-for="' + field + '"]');
        if (box) { box.textContent = msg || ''; box.style.display = msg ? 'block' : ''; }
    }

    // Same rules as the server (BlogRules via HTML attributes): checked on blur and before sending.
    FormRules.live(form);

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        if (!FormRules.validate(form)) return;

        var btn = $('commentSubmit');
        btn.disabled = true;
        fetch('/Blog/' + form.dataset.id + '/yorum', { method: 'POST', body: new FormData(form) })
            .then(function (r) { if (r.status === 429) return { success: false, message: 'Çok fazla istek gönderildi. Biraz sonra tekrar deneyin.' }; return r.json(); })
            .then(function (res) {
                if (res.success) {
                    form.innerHTML = '<div class="comment-sent"><i class="bi bi-check-circle"></i><div><strong>Teşekkürler!</strong><br>' +
                        (res.message || 'Yorumun alındı.') + '</div></div>';
                    return;
                }
                if (res.errors) Object.keys(res.errors).forEach(function (k) { setError(k.split('.').pop(), res.errors[k]); });
                if (res.captchaError) setError('MathCaptcha', res.message);
                else if (res.message) setError('Body', res.message);
                loadCaptcha();
            })
            .catch(function () { setError('Body', 'Gönderilemedi. Bağlantını kontrol edip tekrar dene.'); })
            .then(function () { btn.disabled = false; });
    });
})();
