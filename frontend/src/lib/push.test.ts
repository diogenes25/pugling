import { afterEach, describe, expect, it, vi } from "vitest";

const api = vi.hoisted(() => ({
  pushSettings: vi.fn(),
  pushSubscribe: vi.fn(),
  pushUnsubscribe: vi.fn(),
}));
vi.mock("./api", () => ({ api }));

import { bytesToKey, disablePush, enablePush, keyToBytes, pushState } from "./push";

function bytes(...values: number[]): ArrayBuffer {
  return new Uint8Array(values).buffer;
}

/** Ein Browser mit Worker; `subscription` ist das bestehende Abo (oder keins). */
function browser(opts: { permission?: NotificationPermission; subscription?: unknown; granted?: NotificationPermission; reg?: boolean }) {
  const subscribe = vi.fn().mockResolvedValue(fakeSub());
  const pushManager = { getSubscription: vi.fn().mockResolvedValue(opts.subscription ?? null), subscribe };
  const registration = opts.reg === false ? undefined : { pushManager };
  vi.stubGlobal("navigator", { serviceWorker: { getRegistration: vi.fn().mockResolvedValue(registration) } });
  vi.stubGlobal("PushManager", class {});
  vi.stubGlobal("Notification", Object.assign(vi.fn(), {
    permission: opts.permission ?? "default",
    requestPermission: vi.fn().mockResolvedValue(opts.granted ?? "granted"),
  }));
  return { subscribe, pushManager };
}

function fakeSub() {
  return {
    endpoint: "https://push.example.net/x",
    getKey: (name: string) => (name === "p256dh" ? bytes(1, 2, 3) : bytes(250, 251)),
    unsubscribe: vi.fn().mockResolvedValue(true),
  };
}

afterEach(() => {
  vi.unstubAllGlobals();
  vi.clearAllMocks();
});

describe("push", () => {
  it("wandelt base64url in Bytes und zurück, ohne Padding und mit - und _", () => {
    // 0xfb 0xff 0xfe heißt in base64 "+//+" und in base64url "-__-" – die Zeichen, an denen ein falscher Alphabet-Tausch auffällt.
    expect(Array.from(keyToBytes("-__-"))).toEqual([0xfb, 0xff, 0xfe]);
    expect(bytesToKey(bytes(0xfb, 0xff, 0xfe))).toBe("-__-");
    expect(bytesToKey(bytes(1, 2))).toBe("AQI"); // kein „=“ am Ende
    expect(Array.from(keyToBytes("AQI"))).toEqual([1, 2]);
  });

  it("meldet unsupported ohne Worker-Registrierung und ohne PushManager", async () => {
    browser({ reg: false });
    expect(await pushState()).toBe("unsupported");
    vi.stubGlobal("navigator", {});
    expect(await pushState()).toBe("unsupported");
  });

  it("unterscheidet denied, off und on", async () => {
    browser({ permission: "denied" });
    expect(await pushState()).toBe("denied");
    browser({});
    expect(await pushState()).toBe("off");
    browser({ subscription: fakeSub() });
    expect(await pushState()).toBe("on");
  });

  it("abonniert mit dem Server-Schlüssel und schickt Endpunkt und beide Schlüssel", async () => {
    const { subscribe } = browser({});
    api.pushSettings.mockResolvedValue({ publicKey: "AQI" });
    await enablePush();
    expect(Array.from((subscribe.mock.calls[0][0].applicationServerKey as Uint8Array))).toEqual([1, 2]);
    expect(subscribe.mock.calls[0][0].userVisibleOnly).toBe(true);
    expect(api.pushSubscribe).toHaveBeenCalledWith({ endpoint: "https://push.example.net/x", p256dh: "AQID", auth: "-vs" });
  });

  it("nimmt ein eben angelegtes Abo zurück, wenn der Server es nicht annimmt – ein bestehendes lässt es stehen", async () => {
    const created = fakeSub();
    const { subscribe } = browser({});
    subscribe.mockResolvedValue(created);
    api.pushSettings.mockResolvedValue({ publicKey: "AQI" });
    api.pushSubscribe.mockRejectedValue(new Error("500"));
    await expect(enablePush()).rejects.toThrow("500");
    expect(created.unsubscribe).toHaveBeenCalled();

    const old = fakeSub();
    browser({ subscription: old });
    await expect(enablePush()).rejects.toThrow("500");
    expect(old.unsubscribe).not.toHaveBeenCalled();
  });

  it("fragt den Server nicht, wenn die Erlaubnis abgelehnt wird", async () => {
    browser({ granted: "denied" });
    await expect(enablePush()).rejects.toThrow("push_denied");
    expect(api.pushSettings).not.toHaveBeenCalled();
    expect(api.pushSubscribe).not.toHaveBeenCalled();
  });

  it("meldet beim Ausschalten erst den Server ab und kündigt dann das Abo", async () => {
    const sub = fakeSub();
    browser({ subscription: sub });
    await disablePush();
    expect(api.pushUnsubscribe).toHaveBeenCalledWith("https://push.example.net/x");
    expect(sub.unsubscribe).toHaveBeenCalled();
  });
});
