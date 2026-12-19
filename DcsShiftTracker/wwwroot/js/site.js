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

    // 2a. Kontynuacja wpisu: formularz wypełniany danymi poprzedniej zmiany tego parametru
    const modal = document.getElementById('quickAddModal');
    if (modal) {
        const prevInput = document.getElementById('Input_PreviousLogId');
        const tagInput = document.getElementById('Input_TagName');
        const oldInput = document.getElementById('Input_OldValue');
        const newInput = document.getElementById('Input_NewValue');
        const areaSelect = document.getElementById('Input_AreaId');
        const revertSwitch = document.getElementById('Input_RequiresRevert');
        const info = document.getElementById('continueInfo');
        const title = document.getElementById('modalLabel');
        const paramRadios = modal.querySelectorAll('input[name="Input.ParameterType"]');

        const resetContinuation = function () {
            if (prevInput) prevInput.value = '';
            if (tagInput) tagInput.readOnly = false;
            paramRadios.forEach(function (r) { r.disabled = false; });
            if (info) { info.classList.add('d-none'); info.textContent = ''; }
            if (title) title.textContent = title.dataset.defaultTitle;
        };

        modal.addEventListener('show.bs.modal', function (e) {
            const btn = e.relatedTarget;
            if (!btn || !btn.dataset.continueId) {
                resetContinuation();
                return;
            }
            const d = btn.dataset;
            prevInput.value = d.continueId;
            tagInput.value = d.tag;
            tagInput.readOnly = true;                     // tag i parametr wynikają z poprzedniego wpisu
            paramRadios.forEach(function (r) {
                r.checked = r.value === d.param;
                r.disabled = r.value !== d.param;
            });
            oldInput.value = d.old;                       // "było" = aktualna wartość po poprzedniej zmianie
            newInput.value = '';
            if (unitInput) {
                unitInput.value = d.unit || '';
                document.querySelectorAll('.unit-chip').forEach(function (c) {
                    c.classList.toggle('active', c.dataset.unit === d.unit);
                });
            }
            if (areaSelect) areaSelect.value = d.area || '';
            if (revertSwitch) revertSwitch.checked = d.revert === 'true';
            title.textContent = 'Kontynuacja: ' + d.tag + ' ' + d.param;
            info.textContent = 'Kolejna zmiana tego parametru. Wartość do przywrócenia pozostaje: ' + d.base + (d.unit ? ' ' + d.unit : '') + '.';
            info.classList.remove('d-none');
        });

        modal.addEventListener('shown.bs.modal', function () {
            if (prevInput && prevInput.value && newInput) newInput.focus();
        });
    }

    // 2b. Widok grupowany: zapamiętanie rozwiniętych grup na czas sesji przeglądarki
    const GROUPS_KEY = 'dcs.openGroups';
    const groups = document.querySelectorAll('details.log-group');
    if (groups.length) {
        let open = [];
        try { open = JSON.parse(sessionStorage.getItem(GROUPS_KEY)) || []; } catch (e) { open = []; }
        groups.forEach(function (g) {
            if (open.indexOf(g.dataset.groupKey) !== -1) g.open = true;
            g.addEventListener('toggle', function () {
                const keys = Array.prototype.filter.call(groups, function (x) { return x.open; })
                    .map(function (x) { return x.dataset.groupKey; });
                try { sessionStorage.setItem(GROUPS_KEY, JSON.stringify(keys)); } catch (e) { /* tryb prywatny */ }
            });
        });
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
