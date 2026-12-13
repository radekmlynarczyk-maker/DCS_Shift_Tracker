// DCS Shift Tracker - skrypty interfejsu (bez zewnętrznych zależności poza Bootstrapem)
(function () {
    'use strict';

    // 1. Szybki wybór jednostki w formularzu nowej nastawy
    const unitInput = document.getElementById('Input_Unit');
    document.querySelectorAll('.unit-chip').forEach(function (chip) {
        chip.addEventListener('click', function () {
            if (!unitInput) return;
            unitInput.value = chip.dataset.unit;
            document.querySelectorAll('.unit-chip').forEach(function (c) {
                c.classList.toggle('active', c === chip);
            });
        });
    });

    // 2. Podpowiedzi ostatnio używanych tagów (zapamiętywane tylko w przeglądarce operatora)
    const RECENT_KEY = 'dcs.recentTags';
    const recentList = document.getElementById('recentTags');

    function readRecentTags() {
        try {
            const tags = JSON.parse(localStorage.getItem(RECENT_KEY));
            return Array.isArray(tags) ? tags : [];
        } catch (e) {
            return [];
        }
    }

    if (recentList) {
        readRecentTags().forEach(function (tag) {
            const option = document.createElement('option');
            option.value = tag;               // value ustawiane jako tekst - brak ryzyka wstrzyknięcia HTML
            recentList.appendChild(option);
        });

        const form = recentList.closest('form');
        const tagInput = document.getElementById('Input_TagName');
        if (form && tagInput) {
            form.addEventListener('submit', function () {
                const tag = tagInput.value.trim().toUpperCase();
                if (!tag) return;
                const tags = [tag].concat(readRecentTags().filter(function (t) { return t !== tag; })).slice(0, 15);
                try { localStorage.setItem(RECENT_KEY, JSON.stringify(tags)); } catch (e) { /* tryb prywatny */ }
            });
        }
    }

    // 3. Kopiowanie raportu zdania zmiany do schowka
    const copyButton = document.getElementById('copySummaryBtn');
    const summary = document.getElementById('summaryText');
    if (copyButton && summary) {
        const originalLabel = copyButton.innerHTML;
        copyButton.addEventListener('click', function () {
            const done = function () {
                copyButton.innerHTML = '<i class="bi bi-check2"></i> Skopiowano';
                setTimeout(function () { copyButton.innerHTML = originalLabel; }, 2000);
            };
            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(summary.value).then(done, function () {
                    summary.select();
                    document.execCommand('copy');
                    done();
                });
            } else {
                summary.select();
                document.execCommand('copy');
                done();
            }
        });
    }

    // 4. Rejestracja service workera (PWA - instalacja na telefonie, strona offline)
    if ('serviceWorker' in navigator) {
        window.addEventListener('load', function () {
            navigator.serviceWorker.register('/sw.js').catch(function () { /* brak wsparcia lub HTTP */ });
        });
    }
})();
