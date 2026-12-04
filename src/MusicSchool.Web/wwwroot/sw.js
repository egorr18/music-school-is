// Service worker: кешує статичні файли (CSS, JS, шрифти, іконки) для швидкого завантаження,
// а сторінки з даними завжди бере з сервера (дані мають бути актуальними й захищеними).
// Якщо мережі немає, показує сторінку /Offline.
const CACHE = 'ms-static-v1';
const PRECACHE = ['/Offline', '/css/site.css', '/js/site.js', '/js/theme.js', '/lib/bootstrap/css/bootstrap.min.css',
  '/lib/bootstrap/js/bootstrap.bundle.min.js', '/lib/htmx/htmx.min.js', '/lib/bootstrap-icons/bootstrap-icons.min.css',
  '/lib/bootstrap-icons/fonts/bootstrap-icons.woff2', '/icons/icon-192.png'];

self.addEventListener('install', e => {
  e.waitUntil(caches.open(CACHE).then(c => c.addAll(PRECACHE)).then(() => self.skipWaiting()));
});
self.addEventListener('activate', e => {
  e.waitUntil(caches.keys().then(keys => Promise.all(keys.filter(k => k !== CACHE).map(k => caches.delete(k)))).then(() => self.clients.claim()));
});
self.addEventListener('fetch', e => {
  const req = e.request;
  if (req.method !== 'GET') return;
  const url = new URL(req.url);
  if (url.origin !== location.origin) return;
  const isStatic = /\.(css|js|woff2?|png|ico|webmanifest)$/.test(url.pathname);
  if (isStatic) {
    e.respondWith(caches.match(req, { ignoreSearch: true }).then(hit => hit || fetch(req).then(res => {
      const copy = res.clone();
      caches.open(CACHE).then(c => c.put(req, copy));
      return res;
    })));
  } else if (req.mode === 'navigate') {
    e.respondWith(fetch(req).catch(() => caches.match('/Offline')));
  }
});
