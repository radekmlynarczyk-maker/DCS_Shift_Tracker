// DCS Shift Tracker - wykres trendu punktu pomiarowego (Chart.js, dołączony lokalnie w /lib/chartjs)
(function () {
    'use strict';

    // Zmiana tagu, parametru lub gotowego okresu od razu przeładowuje stronę
    document.querySelectorAll('[data-autosubmit="true"]').forEach(function (el) {
        el.addEventListener('change', function () { el.form.submit(); });
    });

    // Wpisanie własnych dat przełącza okres na "Własny"
    ['trendFrom', 'trendTo'].forEach(function (id) {
        const el = document.getElementById(id);
        const custom = document.getElementById('range_custom');
        if (el && custom) el.addEventListener('change', function () { custom.checked = true; });
    });

    const dataEl = document.getElementById('trendData');
    const canvas = document.getElementById('trendChart');
    if (!dataEl || !canvas || !window.Chart) return;

    const data = JSON.parse(dataEl.textContent);
    const colorInput = document.getElementById('trendColor');
    const lowInput = document.getElementById('trendLow');
    const highInput = document.getElementById('trendHigh');
    const unit = data.unit ? ' ' + data.unit : '';
    const storageKey = 'dcs.trend.' + data.tag + '.' + data.param;

    // Czas w danych to czas lokalny zapisany w bazie - formatowany bez przeliczania strefy
    const fmtShort = new Intl.DateTimeFormat('pl-PL', { timeZone: 'UTC', day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });
    const fmtLong = new Intl.DateTimeFormat('pl-PL', { timeZone: 'UTC', dateStyle: 'short', timeStyle: 'short' });

    function parseNumber(text) {
        if (text === null || text === undefined) return null;
        const s = String(text).trim().replace(',', '.');
        if (s === '') return null;
        const n = Number(s);
        return Number.isFinite(n) ? n : null;
    }

    function readLimits() {
        let lo = parseNumber(lowInput.value);
        let hi = parseNumber(highInput.value);
        if (lo !== null && hi !== null && lo > hi) { const t = lo; lo = hi; hi = t; }
        return { lo: lo, hi: hi };
    }

    function outOfBand(value, limits) {
        return (limits.lo !== null && value < limits.lo) || (limits.hi !== null && value > limits.hi);
    }

    function limitLine(value) {
        return value === null ? [] : [{ x: data.from, y: value }, { x: data.to, y: value }];
    }

    // Ustawienia zapamiętane dla tego punktu w przeglądarce (gdy nie podano ich w adresie)
    if (!data.settingsFromQuery) {
        try {
            const saved = JSON.parse(localStorage.getItem(storageKey));
            if (saved) {
                if (/^#[0-9a-f]{6}$/i.test(saved.color)) colorInput.value = saved.color;
                lowInput.value = saved.low || '';
                highInput.value = saved.high || '';
            }
        } catch (e) { /* brak dostępu do pamięci przeglądarki */ }
    }

    Chart.defaults.color = '#adb5bd';
    Chart.defaults.borderColor = 'rgba(255, 255, 255, 0.08)';
    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;

    const chart = new Chart(canvas, {
        type: 'line',
        data: {
            datasets: [
                {
                    label: data.tag + ' ' + data.param,
                    data: data.points,
                    stepped: 'before',                // wartość obowiązuje od chwili zmiany do następnej zmiany
                    borderWidth: 2,
                    pointRadius: function (ctx) { return ctx.raw && ctx.raw.e !== null ? 4 : 0; },
                    pointHoverRadius: function (ctx) { return ctx.raw && ctx.raw.e !== null ? 6 : 0; },
                    order: 0
                },
                {
                    label: 'Dolna granica',
                    data: [],
                    borderColor: '#ffc107',
                    borderDash: [6, 4],
                    borderWidth: 1.5,
                    pointRadius: 0,
                    pointHoverRadius: 0,
                    fill: false,
                    order: 1
                },
                {
                    label: 'Górna granica',
                    data: [],
                    borderColor: '#ffc107',
                    backgroundColor: 'rgba(255, 193, 7, 0.08)',
                    borderDash: [6, 4],
                    borderWidth: 1.5,
                    pointRadius: 0,
                    pointHoverRadius: 0,
                    fill: false,
                    order: 1
                }
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            animation: false,
            interaction: { mode: 'nearest', axis: 'x', intersect: false },
            scales: {
                x: {
                    type: 'linear',
                    min: data.from,
                    max: data.to,
                    ticks: {
                        maxRotation: 0,
                        maxTicksLimit: 6,
                        callback: function (value) { return fmtShort.format(new Date(value)); }
                    }
                },
                y: {
                    grace: '5%',
                    title: { display: !!data.unit, text: data.unit || '' }
                }
            },
            plugins: {
                legend: {
                    labels: {
                        filter: function (item, chartData) {
                            return chartData.datasets[item.datasetIndex].data.length > 0;
                        }
                    }
                },
                tooltip: {
                    filter: function (item) { return item.datasetIndex === 0 && item.raw && item.raw.e !== null; },
                    callbacks: {
                        title: function (items) { return items.length ? fmtLong.format(new Date(items[0].parsed.x)) : ''; },
                        label: function (item) { return 'Wartość: ' + item.parsed.y + unit; },
                        afterLabel: function (item) {
                            const ev = data.events[item.raw.e];
                            if (!ev) return '';
                            const kind = ev.revert ? 'Przywrócenie' : (ev.cont ? 'Kontynuacja' : 'Zmiana');
                            const lines = [kind + ': ' + ev.from + ' → ' + ev.to + unit, 'Operator: ' + ev.op];
                            if (ev.note) lines.push('Notatka: ' + ev.note);
                            return lines;
                        }
                    }
                }
            }
        }
    });

    // Kolor i widełki zmieniane na żywo, bez przeładowania strony
    function apply() {
        const color = colorInput.value || '#0dcaf0';
        const limits = readLimits();
        const pointColor = function (ctx) {
            return ctx.raw && outOfBand(ctx.raw.y, limits) ? '#dc3545' : color;
        };

        const line = chart.data.datasets[0];
        line.borderColor = color;
        line.backgroundColor = color;
        line.pointBackgroundColor = pointColor;
        line.pointBorderColor = pointColor;

        chart.data.datasets[1].data = limitLine(limits.lo);
        chart.data.datasets[2].data = limitLine(limits.hi);
        chart.data.datasets[2].fill = limits.lo !== null && limits.hi !== null ? '-1' : false;   // pole między granicami
        chart.update();

        // Wiersze zdarzeń poza widełkami i licznik
        let count = 0;
        document.querySelectorAll('[data-trend-row]').forEach(function (row) {
            const out = outOfBand(Number(row.dataset.value), limits);
            row.classList.toggle('table-danger', out);
            if (out) count++;
        });
        const counter = document.getElementById('outOfBandCount');
        if (counter) {
            const hasLimits = limits.lo !== null || limits.hi !== null;
            counter.textContent = hasLimits ? String(count) : '—';
            counter.closest('.stat-tile').classList.toggle('stat-danger', count > 0);
        }

        // Zapamiętanie ustawień dla punktu i aktualizacja adresu (link można przesłać dalej)
        try {
            localStorage.setItem(storageKey, JSON.stringify({ color: color, low: lowInput.value, high: highInput.value }));
        } catch (e) { /* tryb prywatny */ }
        const url = new URL(window.location.href);
        url.searchParams.set('tag', data.tag);
        url.searchParams.set('param', data.param);
        url.searchParams.set('color', color);
        if (limits.lo !== null) url.searchParams.set('low', String(limits.lo)); else url.searchParams.delete('low');
        if (limits.hi !== null) url.searchParams.set('high', String(limits.hi)); else url.searchParams.delete('high');
        history.replaceState(null, '', url);
    }

    [colorInput, lowInput, highInput].forEach(function (el) {
        el.addEventListener('input', apply);
        el.addEventListener('change', apply);
    });
    apply();
})();
