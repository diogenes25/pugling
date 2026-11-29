import { render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { TURM_APK_URL, TURM_WEB_URL, TurmSpielImBrowser, TurmSpielInstallieren } from "./TurmSpielInstallieren";

const ANDROID = "Mozilla/5.0 (Linux; Android 14; Xiaomi) Chrome/120 Mobile";
const IPHONE = "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) Safari/604";

function setUserAgent(ua: string) {
  Object.defineProperty(navigator, "userAgent", { value: ua, configurable: true });
}
const reply = (contentType: string, ok = true) =>
  vi.fn().mockResolvedValue({ ok, headers: new Headers({ "content-type": contentType }) });

afterEach(() => vi.unstubAllGlobals());

describe("TurmSpielInstallieren", () => {
  it("zeigt den Knopf auf Android, wenn der Server die APK ausliefert", async () => {
    setUserAgent(ANDROID);
    const fetchMock = reply("application/vnd.android.package-archive");
    vi.stubGlobal("fetch", fetchMock);
    render(<TurmSpielInstallieren />);
    const link = await screen.findByRole("link");
    expect(link.getAttribute("href")).toBe(TURM_APK_URL);
    expect(fetchMock).toHaveBeenCalledWith(TURM_APK_URL, { method: "HEAD" });
  });

  it("bleibt weg, wenn der Server eine Webseite statt der APK liefert (SPA-Fallback)", async () => {
    setUserAgent(ANDROID);
    const fetchMock = reply("text/html");
    vi.stubGlobal("fetch", fetchMock);
    render(<TurmSpielInstallieren />);
    await waitFor(() => expect(fetchMock).toHaveBeenCalled());
    expect(screen.queryByRole("link")).toBeNull();
  });

  it("bleibt weg bei 404", async () => {
    setUserAgent(ANDROID);
    const fetchMock = reply("application/vnd.android.package-archive", false);
    vi.stubGlobal("fetch", fetchMock);
    render(<TurmSpielInstallieren />);
    await waitFor(() => expect(fetchMock).toHaveBeenCalled());
    expect(screen.queryByRole("link")).toBeNull();
  });

  it("fragt auf einem iPhone gar nicht erst an", () => {
    setUserAgent(IPHONE);
    const fetchMock = reply("application/vnd.android.package-archive");
    vi.stubGlobal("fetch", fetchMock);
    render(<TurmSpielInstallieren />);
    expect(fetchMock).not.toHaveBeenCalled();
    expect(screen.queryByRole("link")).toBeNull();
  });
});

describe("TurmSpielImBrowser", () => {
  it("zeigt den Knopf auf jedem Gerät, wenn der Server den Web-Build ausliefert", async () => {
    setUserAgent(IPHONE);
    const fetchMock = reply("application/octet-stream");
    vi.stubGlobal("fetch", fetchMock);
    render(<TurmSpielImBrowser />);
    const link = await screen.findByRole("link");
    expect(link.getAttribute("href")).toBe(TURM_WEB_URL);
  });

  it("bleibt weg, wenn der Server eine Webseite liefert (SPA-Fallback ohne Build)", async () => {
    const fetchMock = reply("text/html");
    vi.stubGlobal("fetch", fetchMock);
    render(<TurmSpielImBrowser />);
    await waitFor(() => expect(fetchMock).toHaveBeenCalled());
    expect(screen.queryByRole("link")).toBeNull();
  });
});
