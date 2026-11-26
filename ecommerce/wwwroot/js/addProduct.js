// ===================== Add Product page =====================

// ---------- success alert: fade out after 3s ----------
setTimeout(function () {
    const alert = document.querySelector('.alert-success-custom');

    if (alert) {
        alert.style.transition = '0.5s';
        alert.style.opacity = '0';

        setTimeout(() => alert.remove(), 500);
    }
}, 3000);


// ---------- variants ----------
(function () {
    const body = document.getElementById('variantBody');
    const addBtn = document.getElementById('addVariantBtn');
    const template = document.getElementById('variantRowTemplate');
    const form = document.querySelector('form.product-form');

    const stockInput = document.querySelector('#productStockGroup input');
    const stockHint = document.getElementById('productStockHint');

    if (!body || !addBtn || !template) return;

    // give every input the right name: Variants[0].Color, Variants[1].Color ...
    // (ASP.NET model binding needs the indexes to start at 0 with no gaps)
    function reindex() {
        body.querySelectorAll('tr.variant-row').forEach((row, i) => {
            row.querySelectorAll('input').forEach(input => {
                const field = input.dataset.field
                    || (input.name.match(/\]\.(\w+)$/) || [])[1];

                if (!field) return;

                input.dataset.field = field;
                input.name = `Variants[${i}].${field}`;
            });
        });

        updateStock();
    }

    // with variants, the product stock = total of variant stock (read only)
    function updateStock() {
        if (!stockInput) return;

        const rows = body.querySelectorAll('tr.variant-row');

        if (rows.length === 0) {
            stockInput.readOnly = false;
            if (stockHint) stockHint.style.display = 'none';
            return;
        }

        let total = 0;
        body.querySelectorAll('.variant-qty').forEach(q => {
            const n = parseInt(q.value, 10);
            if (!isNaN(n) && n > 0) total += n;
        });

        stockInput.value = total;
        stockInput.readOnly = true;
        if (stockHint) stockHint.style.display = 'block';
    }

    addBtn.addEventListener('click', function () {
        const row = template.content.firstElementChild.cloneNode(true);
        body.appendChild(row);
        reindex();
        row.querySelector('input')?.focus();
    });

    body.addEventListener('click', function (e) {
        const btn = e.target.closest('.btn-remove-variant');
        if (!btn) return;

        btn.closest('tr').remove();
        reindex();
    });

    body.addEventListener('input', function (e) {
        if (e.target.classList.contains('variant-qty')) updateStock();
    });

    if (form) form.addEventListener('submit', reindex);

    // rows that came back after a validation error
    reindex();
})();