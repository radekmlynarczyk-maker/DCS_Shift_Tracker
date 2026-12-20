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

    // 1a. Pole tagu: tylko wielkie litery i cyfry (spacje, myślniki i inne znaki usuwane od razu)
    const TAG_ALLOWED = /^[A-Z0-9]+$/;
    document.querySelectorAll('[data-tag-input]').forEach(function (input) {
        input.addEventListener('input', function () {
            const clean = input.value.toUpperCase().replace(/[^A-Z0-9]/g, '');
            if (clean === input.value) return;
            const removed = input.value.length - clean.length;
            const pos = Math.max(0, (input.selectionStart || clean.length) - removed);
            input.value = clean;
            try { input.setSelectionRange(pos, pos); } catch (e) { /* pole bez kursora */ }
        });
    });

    // 1b. MODE: wartości wybierane z listy trybów zamiast wpisywania; jednostka ukryta
    function currentParam(form) {
        const checked = form.querySelector('input[name$="ParameterType"]:checked');
        if (checked) return checked.value;
        const select = form.querySelector('select[name$="ParameterType"]');
        return select ? select.value : '';
    }

    function applyParam(form) {
        const fields = form.querySelector('[data-value-fields]');
        if (!fields) return;
        const param = currentParam(form);
        const isMode = param === 'MODE';
        fields.querySelectorAll('[data-value-text]').forEach(function (el) {
            el.classList.toggle('d-none', isMode);
            el.disabled = isMode;                                   // wyłączone pole nie jest wysyłane
            el.setAttribute('inputmode', param === 'TUNING' ? 'text' : 'decimal');
        });
        fields.querySelectorAll('[data-value-mode]').forEach(function (el) {
            el.classList.toggle('d-none', !isMode);
            el.disabled = !isMode;
        });
        const unit = form.querySelector('[data-unit-field]');
        if (unit) unit.classList.toggle('d-none', isMode);
    }

    // index 0 = wartość PRZED, 1 = wartość PO
    function setValue(form, index, value) {
        const fields = form.querySelector('[data-value-fields]');
        if (!fields) return;
        const text = fields.querySelectorAll('[data-value-text]')[index];
        const mode = fields.querySelectorAll('[data-value-mode]')[index];
        if (text) text.value = value || '';
        if (mode && Array.prototype.some.call(mode.options, function (o) { return o.value === value; }))
            mode.value = value;
    }

    document.querySelectorAll('form').forEach(function (form) {
        if (!form.querySelector('[data-value-fields]')) return;
        form.querySelectorAll('[name$="ParameterType"]').forEach(function (el) {
            el.addEventListener('change', function () { applyParam(form); });
        });
        applyParam(form);
    });

    // 2. Podpowiedzi ostatnio używanych tagów (zapamiętywane tylko w przeglądarce operatora)
    const RECENT_KEY = 'dcs.recentTags';
    const recentList = document.getElementById('recentTags');

    function readRecentTags() {
        try {
            const tags = JSON.parse(localStorage.getItem(RECENT_KEY));
            return Array.isArray(tags) ? tags.filter(function (t) { return TAG_ALLOWED.test(t); }) : [];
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
                if (!TAG_ALLOWED.test(tag)) return;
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
        const newInput = document.getElementById('Input_NewValue');
        const areaSelect = document.getElementById('Input_AreaId');
        const revertSwitch = document.getElementById('Input_RequiresRevert');
        const info = document.getElementById('continueInfo');
        const title = document.getElementById('modalLabel');
        const paramRadios = modal.querySelectorAll('input[name="Input.ParameterType"]');
        const quickForm = modal.querySelector('form');

        const resetContinuation = function () {
            if (prevInput) prevInput.value = '';
            if (tagInput) tagInput.readOnly = false;
            paramRadios.forEach(function (r) { r.disabled = false; });
            if (info) { info.classList.add('d-none'); info.textContent = ''; }
            if (title) title.textContent = title.dataset.defaultTitle;
            if (quickForm) applyParam(quickForm);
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
            applyParam(quickForm);                        // MODE -> listy trybów
            setValue(quickForm, 0, d.old);                // "było" = aktualna wartość po poprzedniej zmianie
            setValue(quickForm, 1, '');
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
            if (!prevInput || !prevInput.value) return;
            const target = currentParam(quickForm) === 'MODE'
                ? document.getElementById('Input_NewValue_Mode')
                : newInput;
            if (target) target.focus();
        });
    }

    // 2c. Przywrócenie parametru: potwierdzenie w oknie przed zapisem
    const revertModalEl = document.getElementById('revertModal');
    if (revertModalEl && window.bootstrap) {
        const revertModal = bootstrap.Modal.getOrCreateInstance(revertModalEl);
        const confirmButton = revertModalEl.querySelector('[data-revert-confirm]');
        let pendingForm = null;
        const fill = function (selector, text) {
            const el = revertModalEl.querySelector(selector);
            if (el) el.textContent = text;                         // textContent - bez ryzyka wstrzyknięcia HTML
        };

        document.querySelectorAll('form.revert-form').forEach(function (form) {
            form.addEventListener('submit', function (e) {
                e.preventDefault();
                pendingForm = form;
                const d = form.dataset;
                const unit = d.unit ? ' ' + d.unit : '';
                fill('[data-revert-tag]', d.tag);
                fill('[data-revert-param]', d.param);
                fill('[data-revert-current]', d.current + unit);
                fill('[data-revert-target]', d.target + unit);
                confirmButton.disabled = false;
                revertModal.show();
            });
        });

        confirmButton.addEventListener('click', function () {
            if (!pendingForm) return;
            confirmButton.disabled = true;                         // ochrona przed podwójnym kliknięciem
            pendingForm.submit();                                  // submit() nie wywołuje ponownie zdarzenia "submit"
        });

        revertModalEl.addEventListener('hidden.bs.modal', function () { pendingForm = null; });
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

    // 3a. Kopiowanie wartości pola (np. hasła tymczasowego) przyciskiem z data-copy-target
    document.querySelectorAll('[data-copy-target]').forEach(function (button) {
        const field = document.getElementById(button.dataset.copyTarget);
        if (!field) return;
        const original = button.innerHTML;
        button.addEventListener('click', function () {
            const done = function () {
                button.innerHTML = '<i class="bi bi-check2"></i>';
                setTimeout(function () { button.innerHTML = original; }, 2000);
            };
            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(field.value).then(done, function () { field.select(); document.execCommand('copy'); done(); });
            } else {
                field.select();
                document.execCommand('copy');
                done();
            }
        });
    });

    // 3b. Formularze wymagające potwierdzenia (np. reset hasła)
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (!window.confirm(form.dataset.confirm)) e.preventDefault();
        });
    });

    // 4. Rejestracja service workera (PWA - instalacja na telefonie, strona offline)
    if ('serviceWorker' in navigator) {
        window.addEventListener('load', function () {
            navigator.serviceWorker.register('/sw.js').catch(function () { /* brak wsparcia lub HTTP */ });
        });
    }
})();
