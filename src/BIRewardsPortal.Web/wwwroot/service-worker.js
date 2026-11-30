// Minimal service worker - exists only to satisfy Chrome's PWA installability
// requirement (a registered service worker + a fetch handler), so "Add to Home
// Screen" produces a real installed app (WebAPK) that honors manifest.json's
// start_url/display:standalone, instead of a plain bookmark shortcut to whatever
// page happened to be open at install time.
//
// This deliberately does NOT implement offline caching. It passes every request
// straight through to the network. Add real caching here later if offline support
// is ever wanted - that's a separate feature, not part of this.

self.addEventListener('install', (event) => {
    self.skipWaiting();
});

self.addEventListener('activate', (event) => {
    event.waitUntil(self.clients.claim());
});

self.addEventListener('fetch', (event) => {
    event.respondWith(fetch(event.request));
});
