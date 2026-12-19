// Small browser helpers shared by every tracker.
window.kit = {
    theme: function () { return document.documentElement.dataset.theme || 'light'; },
    setTheme: function (t) {
        document.documentElement.dataset.theme = t;
        try { localStorage.setItem('kit-theme', t); } catch (e) { }
    },
    // Ctrl+K / Cmd+K / "/" opens project search.
    hookPalette: function (dotnet) {
        if (window.__kitPalette) document.removeEventListener('keydown', window.__kitPalette);
        window.__kitPalette = function (e) {
            var typing = /^(INPUT|TEXTAREA|SELECT)$/.test(document.activeElement && document.activeElement.tagName);
            if ((e.key === 'k' && (e.ctrlKey || e.metaKey)) || (e.key === '/' && !typing)) {
                e.preventDefault();
                dotnet.invokeMethodAsync('OpenPalette');
            }
        };
        document.addEventListener('keydown', window.__kitPalette);
    },
    focus: function (id) { var el = document.getElementById(id); if (el) { el.focus(); if (el.select) el.select(); } },
    scrollTop: function () { window.scrollTo({ top: 0 }); },
    download: function (name, type, text) {
        var blob = new Blob(['\ufeff' + text], { type: type });
        var a = document.createElement('a');
        a.href = URL.createObjectURL(blob); a.download = name;
        document.body.appendChild(a); a.click(); a.remove();
        setTimeout(function () { URL.revokeObjectURL(a.href); }, 2000);
    }
};
