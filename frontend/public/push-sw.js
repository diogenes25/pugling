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
      data: { url: typeof data.url === "string" && data.url.startsWith("/") ? data.url : "/" },
    }),
  );
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  const target = new URL(event.notification.data?.url || "/", self.location.origin).href;
  event.waitUntil(
    self.clients.matchAll({ type: "window", includeUncontrolled: true }).then((windows) => {
      const open = windows.find((w) => w.url.startsWith(self.location.origin));
      if (open && "focus" in open) return open.navigate(target).then((c) => (c || open).focus());
      return self.clients.openWindow(target);
    }),
  );
});
