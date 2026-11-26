/* =========================================================
   Pearl Poetry - live search dropdown in the navbar
   Calls /Product/Suggest?q=...  (JSON)
   ========================================================= */
(function () {
    const wrap = document.querySelector('[data-search]');
    if (!wrap) return;

    const form = wrap.querySelector('form');
    const input = wrap.querySelector('input[name="q"]');
    const box = wrap.querySelector('.search-suggest');
    if (!form || !input || !box) return;

    const MIN_CHARS = 2;
    const DELAY = 250;          // ms to wait after the last key press

    let timer = null;
    let controller = null;      // to cancel an old request
    let lastQuery = '';
    let activeIndex = -1;       // keyboard selection

    // ---------- helpers ----------
    const escapeHtml = (s) => String(s ?? '')
        .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;').replace(/'/g, '&#39;');

    const money = (n) => (window.PP && PP.money)
        ? PP.money(n)
        : '৳ ' + Number(n || 0).toLocaleString('en-US', { minimumFractionDigits: 2 });

    const searchUrl = (q) => form.action + '?q=' + encodeURIComponent(q);

    // "gold" + "gold bangles"  =>  gold <b>bangles</b>
    function highlight(text, q) {
        if (text.toLowerCase().startsWith(q.toLowerCase())) {
            return escapeHtml(text.slice(0, q.length)) +
                '<b>' + escapeHtml(text.slice(q.length)) + '</b>';
        }
        return escapeHtml(text);
    }

    function open() {
        box.hidden = false;
        input.setAttribute('aria-expanded', 'true');
    }

    function close() {
        box.hidden = true;
        activeIndex = -1;
        input.setAttribute('aria-expanded', 'false');
    }

    function items() {
        return Array.from(box.querySelectorAll('.ss-item'));
    }

    function setActive(i) {
        const list = items();
        if (list.length === 0) return;

        activeIndex = (i + list.length) % list.length;
        list.forEach((el, n) => el.classList.toggle('is-active', n === activeIndex));
        list[activeIndex].scrollIntoView({ block: 'nearest' });
    }

    // ---------- draw the dropdown ----------
    function render(data, q) {
        const suggestions = data.suggestions || [];
        const products = data.products || [];

        if (suggestions.length === 0 && products.length === 0) {
            box.innerHTML =
                '<div class="ss-empty">No products found for “' + escapeHtml(q) + '”</div>' +
                '<a class="ss-item ss-all" href="' + searchUrl(q) + '">' +
                'Search for “' + escapeHtml(q) + '” <i class="fa-solid fa-arrow-right"></i></a>';
            open();
            return;
        }

        const left = suggestions.map(s =>
            '<a class="ss-item ss-word" href="' + searchUrl(s) + '">' + highlight(s, q) + '</a>'
        ).join('');

        const right = products.map(p => {
            const price = p.salePrice
                ? '<s>' + money(p.price) + '</s> <span class="ss-sale">' + money(p.salePrice) + '</span>'
                : '<span>' + money(p.price) + '</span>';

            return '<a class="ss-item ss-product" href="' + escapeHtml(p.url) + '">' +
                '<img src="' + escapeHtml(p.image) + '" alt="" loading="lazy">' +
                '<div><p class="ss-title">' + escapeHtml(p.title) + '</p>' +
                '<p class="ss-price">' + price + '</p></div></a>';
        }).join('');

        box.innerHTML =
            '<div class="ss-cols">' +
            (left ? '<div class="ss-col"><h6>Suggestions</h6>' + left + '</div>' : '') +
            (right ? '<div class="ss-col"><h6>Products</h6>' + right + '</div>' : '') +
            '</div>' +
            '<a class="ss-item ss-all" href="' + searchUrl(q) + '">' +
            'Search for “' + escapeHtml(q) + '” <i class="fa-solid fa-arrow-right"></i></a>';

        activeIndex = -1;
        open();
    }

    // ---------- ask the server ----------
    async function load(q) {
        if (controller) controller.abort();
        controller = new AbortController();

        try {
            const res = await fetch('/Product/Suggest?q=' + encodeURIComponent(q), {
                signal: controller.signal,
                headers: { 'Accept': 'application/json' }
            });
            if (!res.ok) return;

            const data = await res.json();

            // the user kept typing: ignore an old answer
            if (input.value.trim() !== q) return;

            render(data, q);
        } catch (err) {
            if (err.name !== 'AbortError') console.warn('Search suggestions failed', err);
        }
    }

    // ---------- events ----------
    input.addEventListener('input', function () {
        const q = input.value.trim();
        clearTimeout(timer);

        if (q.length < MIN_CHARS) {
            lastQuery = '';
            if (controller) controller.abort();
            close();
            return;
        }

        if (q === lastQuery) return;

        timer = setTimeout(function () {
            lastQuery = q;
            load(q);
        }, DELAY);
    });

    input.addEventListener('focus', function () {
        if (box.innerHTML.trim() && input.value.trim().length >= MIN_CHARS) open();
    });

    input.addEventListener('keydown', function (e) {
        if (box.hidden) return;

        if (e.key === 'ArrowDown') {
            e.preventDefault();
            setActive(activeIndex + 1);
        } else if (e.key === 'ArrowUp') {
            e.preventDefault();
            setActive(activeIndex - 1);
        } else if (e.key === 'Enter' && activeIndex >= 0) {
            e.preventDefault();
            items()[activeIndex].click();
        } else if (e.key === 'Escape') {
            close();
        }
    });

    // click outside => close
    document.addEventListener('click', function (e) {
        if (!wrap.contains(e.target)) close();
    });
})();