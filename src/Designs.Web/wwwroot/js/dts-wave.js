// A one-second signal trace across a left-panel button when it's clicked.
// Buttons take turns down the panel: sine, triangle, amplitude modulated, frequency modulated.
// The trace runs behind the lettering and is removed when it ends.
(function () {
    var MS = 1000, TAU = Math.PI * 2;
    // each takes x in pixels and gives a height from -1 to 1
    var shapes = {
        sine: function (x) { return Math.sin(TAU * x / 34); },
        triangle: function (x) { return 2 / Math.PI * Math.asin(Math.sin(TAU * x / 34)); },
        am: function (x) { return Math.sin(TAU * x / 8) * (0.55 + 0.45 * Math.sin(TAU * x / 72)); },
        fm: function (x) { return Math.sin(TAU * x / 15 + 3.2 * Math.sin(TAU * x / 88)); }
    };
    var order = ['sine', 'triangle', 'am', 'fm'];

    function run(a) {
        // people who turn animations off in Windows or the browser don't get it
        if (matchMedia('(prefers-reduced-motion: reduce)').matches || !a.animate) return;
        var old = a.querySelector('.wave');
        if (old) old.remove();
        var all = Array.prototype.slice.call(document.querySelectorAll('.rail .nav a'));
        var kind = order[all.indexOf(a) % order.length], f = shapes[kind];
        var w = a.clientWidth, h = a.clientHeight, travel = 130, mid = h / 2, amp = h / 2 - 4, d = '';
        for (var x = 0; x <= w + travel; x += 0.5)
            d += (x ? 'L' : 'M') + x + ' ' + (mid - amp * f(x)).toFixed(2);

        var box = document.createElement('span');
        box.className = 'wave';
        box.dataset.wave = kind;
        box.setAttribute('aria-hidden', 'true');
        box.innerHTML = '<svg width="' + (w + travel) + '" height="' + h + '"><path d="' + d + '"/></svg>';
        a.appendChild(box);
        box.firstChild.animate([{ transform: 'translateX(-' + travel + 'px)' }, { transform: 'none' }], { duration: MS, easing: 'linear' });
        box.animate([{ opacity: 1 }, { opacity: 1, offset: 0.45 }, { opacity: 0 }], { duration: MS, fill: 'forwards' })
            .onfinish = function () { box.remove(); };
    }

    document.addEventListener('click', function (e) {
        var a = e.target.closest && e.target.closest('.rail .nav a');
        if (a) run(a);
    }, true);
})();
