// Code blocks in blog content: syntax highlighting (highlight.js), editor-like frame, line numbers, copy button.
// Used by the public post page and the admin editor preview: window.BlogCode.enhance(rootElement).
(function () {
    'use strict';
    var LANG_NAMES = {
        csharp: 'C#', cs: 'C#', sql: 'SQL', tsql: 'SQL', powershell: 'PowerShell', ps1: 'PowerShell', ps: 'PowerShell',
        javascript: 'JavaScript', js: 'JavaScript', typescript: 'TypeScript', ts: 'TypeScript', json: 'JSON',
        xml: 'XML', html: 'HTML', cshtml: 'Razor', css: 'CSS', scss: 'SCSS', bash: 'Bash', sh: 'Shell', shell: 'Shell',
        python: 'Python', py: 'Python', yaml: 'YAML', yml: 'YAML', dos: 'CMD', bat: 'CMD', cmd: 'CMD',
        vbnet: 'VB.NET', vb: 'VB.NET', ini: 'INI', diff: 'Diff', markdown: 'Markdown', md: 'Markdown',
        java: 'Java', php: 'PHP', go: 'Go', plaintext: 'Metin', text: 'Metin', txt: 'Metin'
    };
    // Markdown fence names highlight.js does not know by that name.
    var ALIASES = { tsql: 'sql', ps1: 'powershell', ps: 'powershell', cmd: 'dos', bat: 'dos', cshtml: 'xml', html: 'xml', txt: 'plaintext', text: 'plaintext', vb: 'vbnet' };

    function copyText(text) {
        if (navigator.clipboard && window.isSecureContext) return navigator.clipboard.writeText(text);
        return new Promise(function (resolve, reject) {
            var ta = document.createElement('textarea');
            ta.value = text; ta.setAttribute('readonly', ''); ta.style.position = 'fixed'; ta.style.opacity = '0';
            document.body.appendChild(ta); ta.select();
            try { document.execCommand('copy') ? resolve() : reject(); } catch (e) { reject(e); }
            document.body.removeChild(ta);
        });
    }

    function enhance(root) {
        if (!root) return;
        root.querySelectorAll('pre > code').forEach(function (code) {
            var pre = code.parentElement;
            if (pre.parentElement && pre.parentElement.classList.contains('code-block-body')) return; // already done
            var m = /(?:^|\s)language-([\w#+-]+)/.exec(code.className || '');
            var lang = m ? m[1].toLowerCase() : '';
            if (ALIASES[lang]) { code.classList.remove('language-' + lang); lang = ALIASES[lang]; code.classList.add('language-' + lang); }
            var raw = code.textContent.replace(/\n$/, '');

            if (window.hljs) {
                try {
                    if (lang && window.hljs.getLanguage(lang)) window.hljs.highlightElement(code);
                    else if (!lang) { code.classList.add('hljs'); }
                    else { code.classList.add('hljs'); }
                } catch (e) { /* leave as plain text */ }
            }

            var wrapper = document.createElement('div');
            wrapper.className = 'code-block';
            var header = document.createElement('div');
            header.className = 'code-block-header';
            header.innerHTML = '<span class="code-block-dots" aria-hidden="true"><i></i><i></i><i></i></span><span class="code-block-lang"></span>' +
                '<button type="button" class="code-block-copy" aria-label="Kodu kopyala"><span class="bi bi-clipboard" aria-hidden="true"></span><span class="code-block-copy-text">Kopyala</span></button>';
            header.querySelector('.code-block-lang').textContent = LANG_NAMES[lang] || (lang ? lang.toUpperCase() : 'Kod');

            var body = document.createElement('div');
            body.className = 'code-block-body';
            var lines = raw.split('\n').length;
            if (lines > 1) {
                var gutter = document.createElement('div');
                gutter.className = 'code-block-gutter';
                gutter.setAttribute('aria-hidden', 'true');
                var nums = [];
                for (var i = 1; i <= lines; i++) nums.push(i);
                gutter.textContent = nums.join('\n');
                body.appendChild(gutter);
            }

            pre.parentNode.insertBefore(wrapper, pre);
            body.appendChild(pre);
            wrapper.appendChild(header);
            wrapper.appendChild(body);

            var btn = header.querySelector('.code-block-copy');
            btn.addEventListener('click', function () {
                copyText(raw).then(function () {
                    btn.classList.add('copied');
                    btn.querySelector('.code-block-copy-text').textContent = 'Kopyalandı';
                    btn.querySelector('.bi').className = 'bi bi-check2';
                    setTimeout(function () {
                        btn.classList.remove('copied');
                        btn.querySelector('.code-block-copy-text').textContent = 'Kopyala';
                        btn.querySelector('.bi').className = 'bi bi-clipboard';
                    }, 1800);
                });
            });
        });

        // "#" link next to h2/h3 for sharing a section.
        root.querySelectorAll('h2[id], h3[id]').forEach(function (h) {
            if (h.querySelector('.heading-anchor')) return;
            var a = document.createElement('a');
            a.className = 'heading-anchor';
            a.href = '#' + encodeURIComponent(h.id);
            a.setAttribute('aria-label', 'Bu bölümün bağlantısı');
            a.textContent = '#';
            h.appendChild(a);
        });
    }

    window.BlogCode = { enhance: enhance, copyText: copyText };
})();
