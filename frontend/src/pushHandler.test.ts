import { describe, expect, it, vi } from "vitest";
import handler from "../public/push-sw.js?raw";

/** Lädt den Handler gegen ein nachgebautes `self` und liefert die registrierten Listener. */
function load(windows: { url: string; navigate: (u: string) => Promise<unknown>; focus: () => Promise<unknown> }[]) {
  const listeners: Record<string, (e: unknown) => void> = {};
  const openWindow = vi.fn().mockResolvedValue(undefined);
  const self = {
    location: { origin: "https://pugling.example" },
    addEventListener: (type: string, fn: (e: unknown) => void) => { listeners[type] = fn; },
    clients: { matchAll: vi.fn().mockResolvedValue(windows), openWindow },
    registration: { showNotification: vi.fn().mockResolvedValue(undefined) },
  };
  new Function("self", handler)(self);
  return { listeners, openWindow, self };
}

async function klick(listeners: Record<string, (e: unknown) => void>, url: string) {
  const waits: Promise<unknown>[] = [];
  listeners.notificationclick({ notification: { close: () => {}, data: { url } }, waitUntil: (p: Promise<unknown>) => waits.push(p) });
  await Promise.all(waits);
}

describe("push-sw.js", () => {
  it("folgt nur Adressen dieser Herkunft; „//host“ führt auf die Startseite statt hinaus", async () => {
    const { listeners, openWindow } = load([]);
    await klick(listeners, "//evil.example/x");
    await klick(listeners, "/\\evil.example");
    await klick(listeners, "/sohn");
    expect(openWindow.mock.calls.map((c) => c[0])).toEqual([
      "https://pugling.example/", "https://pugling.example/", "https://pugling.example/sohn",
    ]);
  });

  it("öffnet ein neues Fenster, wenn das vorhandene sich nicht navigieren lässt", async () => {
    const { listeners, openWindow } = load([
      { url: "https://pugling.example/vater", navigate: () => Promise.reject(new Error("uncontrolled")), focus: () => Promise.resolve() },
    ]);
    await klick(listeners, "/vater");
    expect(openWindow).toHaveBeenCalledWith("https://pugling.example/vater");
  });

  it("zeigt die Nachricht mit Titel und Text aus dem JSON", async () => {
    const { listeners, self } = load([]);
    const waits: Promise<unknown>[] = [];
    listeners.push({ data: { json: () => ({ title: "T", body: "B", url: "/sohn" }) }, waitUntil: (p: Promise<unknown>) => waits.push(p) });
    await Promise.all(waits);
    expect(self.registration.showNotification).toHaveBeenCalledWith("T", expect.objectContaining({ body: "B", data: { url: "/sohn" } }));
  });
});
