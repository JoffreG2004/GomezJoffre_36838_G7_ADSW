// Permite abrir la pantalla de marcación cuando no hay conexión. No guarda páginas con datos personales:
// solo la pantalla vacía y sus archivos. Los datos están cifrados aparte (ver js/marcar.js).
const CAJA = "sca-rbg-4", ARCHIVOS = ["/sinconexion.html", "/css/site.css", "/js/marcar.js", "/lib/jsQR.js",
    "/img/logo-claro.png", "/img/obra-marcar.webp", "/fuentes/roboto-latin-wght-normal.woff2"];
self.addEventListener("install", e => e.waitUntil(caches.open(CAJA).then(c => c.addAll(ARCHIVOS)).then(() => self.skipWaiting())));
self.addEventListener("activate", e => e.waitUntil(caches.keys().then(l => Promise.all(l.filter(n => n !== CAJA).map(n => caches.delete(n)))).then(() => self.clients.claim())));
self.addEventListener("fetch", e => {
    const url = new URL(e.request.url);
    if (e.request.method !== "GET" || url.origin !== location.origin) return;
    if (e.request.mode === "navigate") e.respondWith(fetch(e.request).catch(() => caches.match("/sinconexion.html")));
    else if (ARCHIVOS.includes(url.pathname)) e.respondWith(fetch(e.request).then(r => {
        if (r.ok) { const copia = r.clone(); caches.open(CAJA).then(c => c.put(url.pathname, copia)); }
        return r;
    }).catch(() => caches.match(url.pathname)));
});
