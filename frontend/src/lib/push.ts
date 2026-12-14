import { api } from "./api";

/**
 * Web-Push dieses Geräts (B-3205). Zustände: `unsupported` (kein Service Worker, kein Push – etwa ein iPhone, auf dem die App nicht auf
 * dem Home-Bildschirm liegt, oder die Entwicklung ohne Worker), `denied` (der Browser hat die Erlaubnis abgelehnt – nur der Nutzer kann
 * sie in den Browser-Einstellungen zurücknehmen), `off`, `on`.
 */
export type PushState = "unsupported" | "denied" | "off" | "on";

/** Kann dieser Browser überhaupt Push? */
export function pushSupported(): boolean {
  return typeof navigator !== "undefined" && "serviceWorker" in navigator && typeof window !== "undefined"
    && "PushManager" in window && "Notification" in window;
}

/** base64url → Bytes, wie `applicationServerKey` sie will. */
export function keyToBytes(b64url: string): Uint8Array<ArrayBuffer> {
  const padded = b64url.replace(/-/g, "+").replace(/_/g, "/").padEnd(Math.ceil(b64url.length / 4) * 4, "=");
  const raw = atob(padded);
  const out = new Uint8Array(new ArrayBuffer(raw.length));
  for (let i = 0; i < raw.length; i++) out[i] = raw.charCodeAt(i);
  return out;
}

/** Bytes → base64url, wie der Server die Schlüssel liest. */
export function bytesToKey(buffer: ArrayBuffer): string {
  let s = "";
  for (const b of new Uint8Array(buffer)) s += String.fromCharCode(b);
  return btoa(s).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}

/** Der Worker dieser Seite, falls einer läuft – `ready` allein würde in der Entwicklung (kein Worker) ewig warten. */
async function registration(): Promise<ServiceWorkerRegistration | null> {
  return (await navigator.serviceWorker.getRegistration()) ?? null;
}

/** Wie steht dieses Gerät da? */
export async function pushState(): Promise<PushState> {
  if (!pushSupported()) return "unsupported";
  const reg = await registration();
  if (!reg) return "unsupported";
  if (Notification.permission === "denied") return "denied";
  return (await reg.pushManager.getSubscription()) ? "on" : "off";
}

/** Fragt die Erlaubnis, abonniert beim Browser und meldet das Gerät dem Server. Wirft bei Ablehnung/Fehler. */
export async function enablePush(): Promise<void> {
  const reg = await registration();
  if (!pushSupported() || !reg) throw new Error("push_unsupported");
  if ((await Notification.requestPermission()) !== "granted") throw new Error("push_denied");
  const { publicKey } = await api.pushSettings();
  const existing = await reg.pushManager.getSubscription();
  const sub = existing ?? (await reg.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: keyToBytes(publicKey) }));
  const p256dh = sub.getKey("p256dh");
  const auth = sub.getKey("auth");
  try {
    if (!p256dh || !auth) throw new Error("push_unsupported");
    await api.pushSubscribe({ endpoint: sub.endpoint, p256dh: bytesToKey(p256dh), auth: bytesToKey(auth) });
  } catch (e) {
    // A subscription made just now that the server never learned of would show "on" and hide the button; take it back.
    if (!existing) await sub.unsubscribe().catch(() => false);
    throw e;
  }
}

/** Meldet das Gerät beim Server ab und kündigt das Abo im Browser. */
export async function disablePush(): Promise<void> {
  const reg = await registration();
  const sub = await reg?.pushManager.getSubscription();
  if (!sub) return;
  await api.pushUnsubscribe(sub.endpoint);
  await sub.unsubscribe();
}
