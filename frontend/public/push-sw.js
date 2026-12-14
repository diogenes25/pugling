// Web-Push-Handler (B-3205). Wird vom generierten Service Worker per `importScripts` geladen (vite.config.ts), damit der
// Precache der App unberührt bleibt. Die Nachricht ist JSON { title, body, url } und kommt verschlüsselt vom Server.
self.addEventListener("push", (event) => {
  let data = {};
  try {
    data = event.data ? event.data.json() : {};
  } catch {
    data = { body: event.data ? event.data.text() : "" };
  }
  event.waitUntil(
    self.registration.showNotification(data.title || "Pugling", {
      body: data.body || "",
      icon: "/icon-192.png",
      badge: "/icon-192.png",
      // Ein Tag je Absender: eine zweite Erinnerung ersetzt die erste, statt sich zu stapeln.
      tag: "pugling-erinnerung",
      data: { url: typeof data.url === "string" ? data.url : "/" },
    }),
  );
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  // Only an address on this origin is followed: "//host" and "/\\host" start with a slash but resolve to another site.
  const resolved = new URL(String(event.notification.data?.url || "/"), self.location.origin);
  const target = resolved.origin === self.location.origin ? resolved.href : self.location.origin + "/";
  event.waitUntil(
    self.clients.matchAll({ type: "window", includeUncontrolled: true }).then((windows) => {
      const open = windows.find((w) => w.url.startsWith(self.location.origin));
      // navigate() rejects for a window this worker does not control; then a new window is the fallback, never silence.
      if (open && "focus" in open) return open.navigate(target).then((c) => (c || open).focus(), () => self.clients.openWindow(target));
      return self.clients.openWindow(target);
    }),
  );
});
