// Admin blog editor: Markdown textarea + toolbar + live server-rendered preview + image/file uploads + save.
(function () {
    'use strict';
    var root = document.getElementById('blogEditor');
    if (!root) return;

    var $ = function (id) { return document.getElementById(id); };
    var ta = $('ContentMarkdown');
    var preview = $('preview');
    var panes = $('editorPanes');
    var saveState = $('saveState');
    var postId = parseInt(root.dataset.id || '0', 10);
    var coverId = root.dataset.cover ? parseInt(root.dataset.cover, 10) : null;
    var dirty = false, saving = false, leaving = false;
    var slugTouched = !!$('Slug').value;

    // ---------- State ----------
    function setDirty(v) {
        dirty = v;
        saveState.textContent = v ? '● Kaydedilmemiş değişiklik' : '';
        saveState.classList.toggle('dirty', v);
        saveState.classList.remove('saved');
    }
    ['Title', 'Slug', 'Summary', 'Tags', 'CategoryId', 'IsActive'].forEach(function (id) {
        $(id).addEventListener('input', function () { setDirty(true); });
        $(id).addEventListener('change', function () { setDirty(true); });
    });
    // Closing the tab / reload / browser back: only the browser's own dialog is allowed here (it can't be styled).
    window.addEventListener('beforeunload', function (e) {
        if (dirty && !saving && !leaving) { e.preventDefault(); e.returnValue = ''; }
    });

    // Links inside the admin panel (menu, "Yazılar", ...): ask with SweetAlert instead.
    document.addEventListener('click', function (e) {
        if (!dirty || saving || e.defaultPrevented || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
        var a = e.target.closest('a[href]');
        if (!a || a.target === '_blank' || a.hasAttribute('download') || a.closest('.media-list')) return;
        var href = a.getAttribute('href');
        if (!href || href.charAt(0) === '#' || href.indexOf('javascript:') === 0) return;
        e.preventDefault();
        Swal.fire({
            icon: 'warning',
            title: 'Kaydedilmemiş değişiklikler var',
            text: 'Sayfadan çıkarsan yaptığın değişiklikler kaybolacak.',
            showDenyButton: true,
            showCancelButton: true,
            confirmButtonText: '<i class="fa fa-save"></i> Kaydet ve çık',
            denyButtonText: 'Kaydetmeden çık',
            cancelButtonText: 'Sayfada kal',
            confirmButtonColor: '#0d6efd',
            denyButtonColor: '#d33',
            reverseButtons: false
        }).then(function (r) {
            if (r.isConfirmed) {
                save({ leave: true }).then(function (ok) { if (ok) { leaving = true; window.location.href = a.href; } });
            } else if (r.isDenied) {
                leaving = true;
                window.location.href = a.href;
            }
        });
    }, true);

    function toast(icon, title, timer) {
        Swal.fire({ toast: true, position: 'top-end', icon: icon, title: title, timer: timer || 2200, showConfirmButton: false });
    }

    // ---------- Textarea helpers ----------
    function sel() { return { start: ta.selectionStart, end: ta.selectionEnd, text: ta.value.substring(ta.selectionStart, ta.selectionEnd) }; }

    // Replace a range through execCommand when possible so Ctrl+Z keeps working.
    function replaceRange(start, end, text, selStart, selEnd) {
        ta.focus();
        ta.setSelectionRange(start, end);
        var ok = false;
        // A hidden textarea (preview mode) can't take focus; execCommand would then drop the text silently.
        if (document.activeElement === ta) {
            try { ok = document.execCommand('insertText', false, text); } catch (e) { ok = false; }
        }
        if (!ok) {
            ta.value = ta.value.substring(0, start) + text + ta.value.substring(end);
        }
        var s = selStart != null ? selStart : start + text.length;
        var en = selEnd != null ? selEnd : s;
        ta.setSelectionRange(s, en);
        onContentChanged();
    }

    function surround(before, after, placeholder) {
        var s = sel();
        var inner = s.text || placeholder;
        // Toggle off when the selection is already wrapped.
        var pre = ta.value.substring(s.start - before.length, s.start), post = ta.value.substring(s.end, s.end + after.length);
        if (s.text && pre === before && post === after) {
            replaceRange(s.start - before.length, s.end + after.length, s.text, s.start - before.length, s.end - before.length);
            return;
        }
        replaceRange(s.start, s.end, before + inner + after, s.start + before.length, s.start + before.length + inner.length);
    }

    function lineBounds(start, end) {
        var ls = ta.value.lastIndexOf('\n', start - 1) + 1;
        var le = ta.value.indexOf('\n', end);
        if (le < 0) le = ta.value.length;
        return { start: ls, end: le };
    }

    function prefixLines(prefixFn, stripRegex) {
        var s = sel(), b = lineBounds(s.start, s.end);
        var lines = ta.value.substring(b.start, b.end).split('\n');
        // Toggle off only when every non-empty line already has the prefix (an empty line gets one).
        var allHave = lines.some(function (l) { return l.trim(); }) &&
                      lines.every(function (l) { return !l.trim() || stripRegex.test(l); });
        var out = lines.map(function (l, i) {
            if (!l.trim() && lines.length > 1) return l;
            return allHave ? l.replace(stripRegex, '') : prefixFn(i) + l.replace(stripRegex, '');
        }).join('\n');
        // No selection: keep typing after the prefix. With a selection: keep the changed lines selected.
        if (s.start === s.end) replaceRange(b.start, b.end, out, b.start + out.length, b.start + out.length);
        else replaceRange(b.start, b.end, out, b.start, b.start + out.length);
    }

    // Insert a block on its own lines (blank line before/after).
    function insertBlock(text, cursorOffset) {
        var s = sel();
        // Caret inside a paragraph/table/list (no selection): insert after that block, never in the middle of a line.
        if (s.start === s.end) {
            var lb = lineBounds(s.start, s.end);
            if (ta.value.substring(lb.start, lb.end).trim()) {
                var blockEnd = ta.value.indexOf('\n\n', s.start);
                var pos = blockEnd < 0 ? ta.value.length : blockEnd;
                ta.setSelectionRange(pos, pos);
                s = sel();
            }
        }
        var before = ta.value.substring(0, s.start), after = ta.value.substring(s.end);
        var lead = before.length === 0 || /\n\n$/.test(before) ? '' : (/\n$/.test(before) ? '\n' : '\n\n');
        var trail = after.length === 0 || /^\n\n/.test(after) ? '' : (/^\n/.test(after) ? '\n' : '\n\n');
        var full = lead + text + trail;
        var caret = s.start + lead.length + (cursorOffset != null ? cursorOffset : text.length);
        replaceRange(s.start, s.end, full, caret, caret);
    }

    var commands = {
        h2: function () { prefixLines(function () { return '## '; }, /^#{1,6}\s+/); },
        h3: function () { prefixLines(function () { return '### '; }, /^#{1,6}\s+/); },
        bold: function () { surround('**', '**', 'kalın metin'); },
        italic: function () { surround('*', '*', 'italik metin'); },
        strike: function () { surround('~~', '~~', 'çizili metin'); },
        mark: function () { surround('==', '==', 'vurgulu metin'); },
        code: function () { surround('`', '`', 'kod'); },
        quote: function () { prefixLines(function () { return '> '; }, /^>\s?/); },
        ul: function () { prefixLines(function () { return '- '; }, /^\s*[-*+]\s+(\[[ xX]\]\s+)?/); },
        ol: function () { prefixLines(function (i) { return (i + 1) + '. '; }, /^\s*\d+[.)]\s+/); },
        task: function () { prefixLines(function () { return '- [ ] '; }, /^\s*[-*+]\s+(\[[ xX]\]\s+)?/); },
        hr: function () { insertBlock('---'); },
        table: function () {
            insertBlock('| Başlık | Başlık |\n|--------|--------|\n| Hücre  | Hücre  |', 2);
        },
        link: function () {
            var s = sel();
            var text = s.text || 'bağlantı metni';
            var full = '[' + text + '](https://)';
            var urlStart = s.start + text.length + 3;
            replaceRange(s.start, s.end, full, urlStart, urlStart + 8);
        },
        codeblock: function (lang) {
            var s = sel();
            var fence = '```';
            if (s.text) {
                var body = s.text.replace(/\n$/, '');
                if (body.indexOf('```') >= 0) fence = '~~~';
                insertBlock(fence + lang + '\n' + body + '\n' + fence);
            } else {
                insertBlock(fence + lang + '\n\n' + fence, fence.length + lang.length + 1);
            }
        },
        image: function () { $('fileInputImage').click(); },
        file: function () { $('fileInputFile').click(); },
        fullscreen: function () {
            var card = document.querySelector('.editor-card');
            card.classList.toggle('fullscreen');
            document.body.style.overflow = card.classList.contains('fullscreen') ? 'hidden' : '';
            ta.focus();
        }
    };

    root.addEventListener('click', function (e) {
        var b = e.target.closest('[data-cmd]');
        if (!b || !root.contains(b)) return;
        e.preventDefault();
        var fn = commands[b.dataset.cmd];
        if (fn) fn(b.dataset.lang);
    });

    // ---------- Keyboard ----------
    ta.addEventListener('keydown', function (e) {
        var mod = e.ctrlKey || e.metaKey;
        if (mod && !e.shiftKey && !e.altKey) {
            var k = e.key.toLowerCase();
            if (k === 'b') { e.preventDefault(); commands.bold(); return; }
            if (k === 'i') { e.preventDefault(); commands.italic(); return; }
            if (k === 'k') { e.preventDefault(); commands.link(); return; }
        }
        if (e.key === 'Tab') {
            e.preventDefault();
            var s = sel();
            if (s.start === s.end && !e.shiftKey) { replaceRange(s.start, s.end, '    '); return; }
            var b = lineBounds(s.start, s.end);
            var lines = ta.value.substring(b.start, b.end).split('\n');
            var out = lines.map(function (l) { return e.shiftKey ? l.replace(/^( {1,4}|\t)/, '') : '    ' + l; }).join('\n');
            replaceRange(b.start, b.end, out, b.start, b.start + out.length);
            return;
        }
        // Enter continues lists / task lists / quotes; on an empty item it ends the list.
        if (e.key === 'Enter' && !e.shiftKey && !mod) {
            var st = ta.selectionStart;
            if (st !== ta.selectionEnd) return;
            var lb = lineBounds(st, st);
            var line = ta.value.substring(lb.start, st);
            var m = /^(\s*)([-*+] \[[ xX]\] |[-*+] |(\d+)([.)]) |> )/.exec(line);
            if (!m) return;
            // Inside a fenced code block: leave Enter alone.
            var fences = (ta.value.substring(0, lb.start).match(/^(```|~~~)/gm) || []).length;
            if (fences % 2 === 1) return;
            e.preventDefault();
            if (line.trim() === m[2].trim()) { replaceRange(lb.start, st, ''); return; }
            var next = m[3] ? m[1] + (parseInt(m[3], 10) + 1) + m[4] + ' ' : m[1] + m[2].replace(/\[[xX]\]/, '[ ]');
            replaceRange(st, st, '\n' + next);
        }
    });

    document.addEventListener('keydown', function (e) {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') { e.preventDefault(); save(); }
        if (e.key === 'Escape') {
            var card = document.querySelector('.editor-card.fullscreen');
            if (card) commands.fullscreen();
        }
    });

    // ---------- View ----------
    function setView(v) {
        panes.classList.remove('view-write', 'view-split', 'view-preview');
        panes.classList.add('view-' + v);
        root.querySelectorAll('[data-view]').forEach(function (b) { b.classList.toggle('active', b.dataset.view === v); });
        try { localStorage.setItem('blogEditorView', v); } catch (e) { }
        if (v !== 'write') renderPreview(true);
    }
    root.querySelectorAll('[data-view]').forEach(function (b) { b.addEventListener('click', function () { setView(b.dataset.view); }); });

    // Scroll sync (editor -> preview, proportional).
    ta.addEventListener('scroll', function () {
        var pane = preview.parentElement;
        var ratio = ta.scrollTop / Math.max(1, ta.scrollHeight - ta.clientHeight);
        pane.scrollTop = ratio * (pane.scrollHeight - pane.clientHeight);
    });

    // ---------- Preview ----------
    var previewTimer = null, previewSeq = 0, lastRendered = null;
    function renderPreview(now) {
        clearTimeout(previewTimer);
        previewTimer = setTimeout(doRender, now ? 0 : 450);
    }
    // Also runs in "write" view (preview hidden): the word count and reading time come from the same server render.
    function doRender() {
        var md = ta.value;
        if (md === lastRendered) return;
        var seq = ++previewSeq;
        var fd = new FormData();
        fd.append('markdown', md);
        fetch('/AdminBlog/Onizleme', { method: 'POST', body: fd })
            .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
            .then(function (res) {
                if (seq !== previewSeq) return;
                lastRendered = md;
                // Drafts' images are not public yet: show them through the admin image endpoint.
                preview.innerHTML = res.html.replace(/(src=")\/img\/blog\/(\d+)/g, '$1/AdminBlog/Medya/$2');
                window.BlogCode && window.BlogCode.enhance(preview);
                $('statWords').textContent = res.words + ' kelime';
                $('statMinutes').textContent = '~' + res.minutes + ' dk okuma';
            })
            .catch(function () { /* keep the last preview */ });
    }

    function onContentChanged() {
        setDirty(true);
        renderPreview(false);
    }
    ta.addEventListener('input', onContentChanged);

    // ---------- Summary / tags ----------
    function updateSummaryCount() {
        var s = $('Summary'), n = s.value.trim().length;
        var el = $('summaryCount');
        el.textContent = n + '/' + s.maxLength;
        el.className = 'ms-auto ' + (n < s.minLength ? 'text-danger' : n >= 120 && n <= 160 ? 'text-success' : 'text-muted');
    }
    $('Summary').addEventListener('input', updateSummaryCount);

    function renderTagChips() {
        var box = $('tagChips');
        box.innerHTML = '';
        $('Tags').value.split(/[,;]/).map(function (t) { return t.trim(); }).filter(Boolean).slice(0, Number($('Tags').dataset.maxItems)).forEach(function (t) {
            var c = document.createElement('span');
            c.className = 'tag-chip';
            c.textContent = t;
            box.appendChild(c);
        });
    }
    $('Tags').addEventListener('input', renderTagChips);
    root.querySelectorAll('.add-tag').forEach(function (b) {
        b.addEventListener('click', function () {
            var list = $('Tags').value.split(/[,;]/).map(function (t) { return t.trim(); }).filter(Boolean);
            if (list.some(function (t) { return t.toLowerCase() === b.dataset.tag.toLowerCase(); })) return;
            list.push(b.dataset.tag);
            $('Tags').value = list.join(', ');
            renderTagChips();
            setDirty(true);
        });
    });

    // ---------- Slug ----------
    function fetchSlug() {
        var title = $('Title').value.trim();
        if (!title) return;
        fetch('/AdminBlog/Slug?text=' + encodeURIComponent(title))
            .then(function (r) { return r.json(); })
            .then(function (res) { $('Slug').value = res.slug; setDirty(true); });
    }
    $('btnSlug').addEventListener('click', function () { slugTouched = true; fetchSlug(); });
    $('Slug').addEventListener('input', function () { slugTouched = $('Slug').value.length > 0; });
    var slugTimer = null;
    $('Title').addEventListener('input', function () {
        if (postId !== 0 || slugTouched) return; // only new posts follow the title automatically
        clearTimeout(slugTimer);
        slugTimer = setTimeout(function () {
            var title = $('Title').value.trim();
            if (!title) { $('Slug').value = ''; return; }
            fetch('/AdminBlog/Slug?text=' + encodeURIComponent(title)).then(function (r) { return r.json(); })
                .then(function (res) { if (!slugTouched) $('Slug').value = res.slug; });
        }, 350);
    });

    // ---------- Uploads ----------
    function humanSize(b) { return b >= 1048576 ? (b / 1048576).toFixed(1) + ' MB' : (b / 1024).toFixed(1) + ' KB'; }
    function escapeMd(s) { return String(s).replace(/([\[\]\\])/g, '\\$1'); }
    function altFromName(name) { return name.replace(/\.[^.]+$/, '').replace(/[-_]+/g, ' ').trim() || 'resim'; }

    function addImageItem(id, name) {
        var div = document.createElement('div');
        div.className = 'image-item';
        div.dataset.mediaId = id; div.dataset.kind = 'image'; div.dataset.name = name;
        div.innerHTML = '<img alt="" loading="lazy" /><div class="image-actions">' +
            '<button type="button" class="btn btn-sm" data-insert title="Yazıya ekle"><i class="fa fa-level-down-alt"></i></button>' +
            '<button type="button" class="btn btn-sm" data-set-cover title="Kapak yap"><i class="fa fa-star"></i></button>' +
            '<button type="button" class="btn btn-sm text-danger" data-remove title="Sil"><i class="fa fa-trash"></i></button></div>';
        div.querySelector('img').src = '/AdminBlog/Medya/' + id;
        $('imageList').appendChild(div);
        markCover();
    }
    function addFileItem(id, name, size) {
        var li = document.createElement('li');
        li.dataset.mediaId = id; li.dataset.kind = 'file'; li.dataset.name = name;
        li.innerHTML = '<i class="fa fa-file-alt text-secondary"></i><a class="media-name"></a><small class="text-muted"></small>' +
            '<span class="media-actions"><button type="button" class="btn btn-link btn-sm p-0" data-insert title="Yazıya link ekle"><i class="fa fa-level-down-alt"></i></button>' +
            '<button type="button" class="btn btn-link btn-sm p-0 text-danger" data-remove title="Sil"><i class="fa fa-trash"></i></button></span>';
        var a = li.querySelector('.media-name');
        a.textContent = name; a.title = name; a.href = '/AdminBlog/Dosya/' + id;
        li.querySelector('small').textContent = humanSize(size) + ' · yeni';
        $('fileList').appendChild(li);
    }

    function markdownFor(kind, id, name) {
        return kind === 'image'
            ? '![' + escapeMd(altFromName(name)) + '](/img/blog/' + id + ')'
            : '[📎 ' + escapeMd(name) + '](/Blog/dosya/' + id + ')';
    }

    // Same limit as BlogUpload.MaxBytes; checked before sending (IIS rejects large bodies before the app sees them).
    var maxBytes = parseInt(root.dataset.maxBytes, 10) || 10 * 1024 * 1024;
    var tooBigMessage = 'Dosya en fazla ' + Math.round(maxBytes / 1024 / 1024) + ' MB olabilir.';

    function upload(file, kind) {
        if (file.size > maxBytes) {
            toast('error', file.name + ': ' + tooBigMessage, 4000);
            return Promise.resolve(null);
        }
        var fd = new FormData();
        fd.append('file', file);
        fd.append('kind', kind);
        return fetch('/AdminBlog/MedyaYukle', { method: 'POST', body: fd })
            .then(function (r) {
                if (r.status === 413 || r.status === 404) return { success: false, message: tooBigMessage };
                return r.json();
            })
            .then(function (res) {
                if (!res.success) { toast('error', file.name + ': ' + (res.message || 'Yüklenemedi')); return null; }
                if (res.kind === 'image') addImageItem(res.id, res.name); else addFileItem(res.id, res.name, res.size);
                setDirty(true);
                return res;
            })
            .catch(function () { toast('error', file.name + ': Yükleme başarısız.'); return null; });
    }

    function uploadAndInsert(files, kind) {
        var list = Array.prototype.slice.call(files || []);
        if (!list.length) return;
        toast('info', list.length + ' dosya yükleniyor...', 1500);
        var chain = Promise.resolve([]);
        list.forEach(function (f) {
            var k = kind || (/^image\/(jpeg|png|gif|webp)$/.test(f.type) ? 'image' : 'file');
            chain = chain.then(function (acc) { return upload(f, k).then(function (r) { if (r) acc.push(r); return acc; }); });
        });
        chain.then(function (done) {
            if (!done.length) return;
            insertBlock(done.map(function (r) { return markdownFor(r.kind, r.id, r.name); }).join('\n\n'));
            toast('success', done.length + ' dosya eklendi.');
        });
    }

    $('fileInputImage').addEventListener('change', function () { uploadAndInsert(this.files, 'image'); this.value = ''; });
    $('fileInputFile').addEventListener('change', function () { uploadAndInsert(this.files, 'file'); this.value = ''; });

    // Paste screenshots straight into the editor.
    ta.addEventListener('paste', function (e) {
        var items = (e.clipboardData && e.clipboardData.files) || [];
        var images = Array.prototype.filter.call(items, function (f) { return /^image\//.test(f.type); });
        if (!images.length) return;
        e.preventDefault();
        uploadAndInsert(images.map(function (f, i) {
            return new File([f], f.name && f.name !== 'image.png' ? f.name : 'ekran-goruntusu-' + Date.now() + '-' + i + '.png', { type: f.type });
        }), 'image');
    });

    var writePane = ta.parentElement;
    ['dragenter', 'dragover'].forEach(function (ev) {
        writePane.addEventListener(ev, function (e) {
            if (e.dataTransfer && Array.prototype.indexOf.call(e.dataTransfer.types, 'Files') >= 0) { e.preventDefault(); writePane.classList.add('dragover'); }
        });
    });
    ['dragleave', 'drop'].forEach(function (ev) { writePane.addEventListener(ev, function () { writePane.classList.remove('dragover'); }); });
    writePane.addEventListener('drop', function (e) {
        if (!e.dataTransfer || !e.dataTransfer.files.length) return;
        e.preventDefault();
        uploadAndInsert(e.dataTransfer.files, null);
    });

    // ---------- Cover ----------
    function markCover() {
        root.querySelectorAll('.image-item').forEach(function (it) { it.classList.toggle('is-cover', parseInt(it.dataset.mediaId, 10) === coverId); });
    }
    function setCover(id) {
        coverId = id;
        var img = $('coverImg');
        if (id) { img.src = '/AdminBlog/Medya/' + id; img.classList.remove('d-none'); $('coverEmpty').classList.add('d-none'); }
        else { img.removeAttribute('src'); img.classList.add('d-none'); $('coverEmpty').classList.remove('d-none'); }
        markCover();
        setDirty(true);
    }
    $('btnCover').addEventListener('click', function () { $('fileInputCover').click(); });
    $('coverBox').addEventListener('click', function () { $('fileInputCover').click(); });
    $('btnCoverRemove').addEventListener('click', function () { setCover(null); });
    $('fileInputCover').addEventListener('change', function () {
        var f = this.files[0];
        this.value = '';
        if (!f) return;
        upload(f, 'image').then(function (r) { if (r) { setCover(r.id); toast('success', 'Kapak yüklendi.'); } });
    });
    markCover();

    // ---------- Media list actions ----------
    root.addEventListener('click', function (e) {
        var item = e.target.closest('[data-media-id]');
        if (!item) return;
        var id = parseInt(item.dataset.mediaId, 10), kind = item.dataset.kind, name = item.dataset.name;
        if (e.target.closest('[data-insert]')) {
            e.preventDefault();
            insertBlock(markdownFor(kind, id, name));
        } else if (e.target.closest('[data-set-cover]')) {
            e.preventDefault();
            setCover(id);
        } else if (e.target.closest('[data-remove]')) {
            e.preventDefault();
            Swal.fire({
                title: 'Silinsin mi?', text: '"' + name + '" kalıcı olarak silinecek ve yazıdaki bağlantıları kaldırılacak.',
                icon: 'warning', showCancelButton: true, confirmButtonColor: '#d33', confirmButtonText: 'Sil', cancelButtonText: 'Vazgeç'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('/AdminBlog/MedyaSil/' + id, { method: 'POST' }).then(function (x) { return x.json(); }).then(function (res) {
                    if (!res.success) { toast('error', 'Silinemedi.'); return; }
                    item.remove();
                    if (coverId === id) setCover(null);
                    var re = new RegExp('\\n?!?\\[[^\\]\\n]*\\]\\(/(?:img/blog|Blog/dosya)/' + id + '\\)\\n?', 'g');
                    if (re.test(ta.value)) { ta.value = ta.value.replace(re, '\n'); onContentChanged(); }
                    toast('success', 'Silindi.');
                });
            });
        }
    });

    // ---------- Save ----------
    function clearErrors() {
        root.querySelectorAll('[data-error-for]').forEach(function (el) { el.textContent = ''; });
        root.querySelectorAll('.is-invalid').forEach(function (el) { el.classList.remove('is-invalid'); });
    }
    function showErrors(errors) {
        var first = null;
        Object.keys(errors || {}).forEach(function (k) {
            var key = k.indexOf('.') >= 0 ? k.split('.').pop() : k;
            // Server-built error objects come back camelCased ("slug"); field ids are PascalCase.
            key = key.charAt(0).toUpperCase() + key.slice(1);
            var box = root.querySelector('[data-error-for="' + key + '"]');
            if (box) { box.textContent = errors[k]; box.style.display = 'block'; }
            var input = $(key);
            if (input) { input.classList.add('is-invalid'); if (!first) first = input; }
        });
        if (first) first.focus();
    }

    // Resolves true when saved. opts.leave: the caller navigates away (no redirect to the new post's edit page).
    function save(opts) {
        if (saving) return Promise.resolve(false);
        opts = opts || {};
        var ok = false;
        clearErrors();
        // Same rules as the server (BlogRules via HTML attributes); the server still checks everything.
        if (!FormRules.validate(root)) {
            toast('error', 'İşaretli alanları kontrol et.', 3000);
            return Promise.resolve(false);
        }
        saving = true;
        var btn = $('btnSave');
        btn.disabled = true;
        btn.innerHTML = '<span class="spinner-border spinner-border-sm"></span> Kaydediliyor';
        var fd = new FormData();
        fd.append('Id', postId);
        fd.append('Title', $('Title').value);
        fd.append('Slug', $('Slug').value);
        fd.append('Summary', $('Summary').value);
        fd.append('ContentMarkdown', ta.value);
        fd.append('Tags', $('Tags').value);
        fd.append('CategoryId', $('CategoryId').value);
        fd.append('IsActive', $('IsActive').checked ? 'true' : 'false');
        if (coverId) fd.append('CoverMediaId', coverId);
        var ids = Array.prototype.map.call(root.querySelectorAll('[data-media-id]'), function (el) { return el.dataset.mediaId; });
        fd.append('attachmentIds', ids.join(','));

        return fetch('/AdminBlog/Kaydet', { method: 'POST', body: fd })
            .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
            .then(function (res) {
                if (!res.success) {
                    if (res.errors) showErrors(res.errors);
                    toast('error', res.message || 'Kaydedilemedi, işaretli alanları kontrol et.', 3500);
                    return;
                }
                setDirty(false);
                ok = true;
                if (opts.leave) return;
                if (postId === 0) { window.location.href = res.redirectUrl; return; }
                $('Slug').value = res.slug;
                var view = $('viewOnSite');
                var catOpt = $('CategoryId').selectedOptions[0];
                if (view) { view.href = '/Blog/' + res.slug; view.classList.toggle('disabled', !$('IsActive').checked || !!(catOpt && catOpt.dataset.inactive)); }
                saveState.textContent = '✓ Kaydedildi ' + new Date().toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
                saveState.classList.add('saved');
                toast('success', 'Kaydedildi.');
            })
            .catch(function () { toast('error', 'Sunucu hatası, kaydedilemedi.', 3500); })
            .then(function () {
                saving = false;
                btn.disabled = false;
                btn.innerHTML = '<i class="fa fa-save"></i> Kaydet';
                return ok;
            });
    }
    $('btnSave').addEventListener('click', function () { save(); });

    // Inactive category: warn that the post won't show on the site.
    function updateCategoryNote() {
        var opt = $('CategoryId').selectedOptions[0];
        $('categoryInactiveNote').classList.toggle('d-none', !(opt && opt.dataset.inactive));
    }
    $('CategoryId').addEventListener('change', updateCategoryNote);
    FormRules.live(root);

    // ---------- Init ----------
    var savedView = null;
    try { savedView = localStorage.getItem('blogEditorView'); } catch (e) { }
    setView(window.innerWidth < 992 ? 'write' : (savedView || 'split'));
    updateSummaryCount();
    renderTagChips();
    updateCategoryNote();
    renderPreview(true);
})();
