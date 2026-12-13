// Service worker DCS Shift Tracker.
// Zapisuje w pamięci podręcznej wyłącznie pliki statyczne. Strony z danymi wpisów
// zawsze pochodzą z serwera (nie są przechowywane na urządzeniu).
const CACHE_NAME = 'dcs-static-v1';

const STATIC_ASSETS = [
    '/offline.html',
    '/manifest.webmanifest',
    '/favicon.ico',
    '/icons/icon-192.png',
    '/icons/icon-512.png',
    '/lib/bootstrap/css/bootstrap.min.css',
    '/lib/bootstrap/js/bootstrap.bundle.min.js',
    '/lib/bootstrap-icons/bootstrap-icons.min.css',
    '/lib/bootstrap-icons/fonts/bootstrap-icons.woff2',
    '/css/site.css',
    '/js/site.js'
];

self.addEventListener('install', function (event) {
    event.waitUntil(
        caches.open(CACHE_NAME)
            .then(function (cache) { return cache.addAll(STATIC_ASSETS); })
            .then(function () { return self.skipWaiting(); })
    );
});

self.addEventListener('activate', function (event) {
    event.waitUntil(
        caches.keys()
            .then(function (keys) {
                return Promise.all(keys
                    .filter(function (key) { return key !== CACHE_NAME; })
                    .map(function (key) { return caches.delete(key); }));
            })
            .then(function () { return self.clients.claim(); })
    );
});

self.addEventListener('fetch', function (event) {
    const request = event.request;
    if (request.method !== 'GET') return;

    const url = new URL(request.url);
    if (url.origin !== self.location.origin) return;

    // Nawigacja (strony aplikacji): zawsze sieć, bez sieci - strona offline
    if (request.mode === 'navigate') {
        event.respondWith(
            fetch(request).catch(function () { return caches.match('/offline.html'); })
        );
        return;
    }

    // Biblioteki i ikony: najpierw pamięć podręczna
    if (url.pathname.startsWith('/lib/') || url.pathname.startsWith('/icons/')) {
        event.respondWith(
            caches.match(request, { ignoreSearch: true }).then(function (cached) {
                return cached || fetch(request);
            })
        );
        return;
    }

    // Własne style i skrypty: najpierw sieć (aktualna wersja), awaryjnie pamięć podręczna
    if (url.pathname.startsWith('/css/') || url.pathname.startsWith('/js/')) {
        event.respondWith(
            fetch(request).catch(function () {
                return caches.match(request, { ignoreSearch: true });
            })
        );
    }
});
