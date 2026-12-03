import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  api, forgetEndedImpersonation, restoreImpersonation, setImpersonationExpiredHandler, setToken, setUnauthorizedHandler,
  writeImpersonation,
} from "./api";

/**
 * Die Token-Wahl der „Ansicht als Kind" (B-1442), gefahren am echten API-Client gegen ein nachgebautes `fetch` (Vorbild
 * `interestOptions.test.ts`). Je Fall steht dabei, welche Änderung ihn rot macht.
 */
const originalFetch = globalThis.fetch;
const inHour = () => new Date(Date.now() + 3_600_000).toISOString();
let sent: (string | null)[] = [];
let status = 200;

beforeEach(() => {
  sent = [];
  status = 200;
  globalThis.fetch = vi.fn(async (_url: RequestInfo | URL, init?: RequestInit) => {
    sent.push((init?.headers as Record<string, string> | undefined)?.Authorization ?? null);
    return new Response(status === 200 ? "{}" : "", { status, headers: { "content-type": "application/json" } });
  }) as unknown as typeof fetch;
  setToken("vater");
});

afterEach(() => {
  globalThis.fetch = originalFetch;
  writeImpersonation(null);
  forgetEndedImpersonation();
  setToken(null);
  setUnauthorizedHandler(null);
  setImpersonationExpiredHandler(null);
  window.history.pushState(null, "", "/");
});

describe("Ansicht als Kind: welches Token eine Anfrage trägt", () => {
  // Rot, wenn das Ansicht-Token nicht gewählt wird – die Arcade spräche dann mit dem Vater-Token und bekäme 403.
  it("nimmt in der Arcade das Ansicht-Token", async () => {
    writeImpersonation({ token: "kind", childId: 1, name: "Theo", expiresAt: inHour() });
    window.history.pushState(null, "", "/sohn");
    await api.today(1);
    expect(sent).toEqual(["Bearer kind"]);
  });

  // Rot, wenn die Wahl nicht am Pfad hängt – das Vater-Web im selben Tab bekäme sonst überall 403.
  it("nimmt im Vater-Web weiter das Vater-Token", async () => {
    writeImpersonation({ token: "kind", childId: 1, name: "Theo", expiresAt: inHour() });
    window.history.pushState(null, "", "/vater/kind/1");
    await api.today(1);
    expect(sent).toEqual(["Bearer vater"]);
  });

  // Rot, wenn eine abgelaufene Ansicht auf das Vater-Token zurückfällt: unter ihm bucht eine Übungsrunde als Nachtrag
  // echt. Das Ansicht-Token geht weiter mit, der Server antwortet 401, und die Ansicht endet.
  it("fällt mit einer abgelaufenen Ansicht nie auf das Vater-Token zurück", async () => {
    writeImpersonation({ token: "kind", childId: 1, name: "Theo", expiresAt: new Date(Date.now() - 1000).toISOString() });
    window.history.pushState(null, "", "/sohn");
    await api.today(1);
    expect(sent).toEqual(["Bearer kind"]);
  });

  // Rot, wenn ein Neuladen eine abgelaufene Ansicht übernimmt – ein vergessener Tab bliebe über die Stunde hinaus „das Kind".
  it("ein Neuladen übernimmt keine abgelaufene Ansicht", () => {
    sessionStorage.setItem("pugling.impersonation",
      JSON.stringify({ token: "kind", childId: 1, name: "Theo", expiresAt: new Date(Date.now() - 1000).toISOString() }));
    expect(restoreImpersonation()).toBeNull();
  });

  // Rot, wenn die Token-Wahl am Tab-Speicher hängt: scheitert sein Schreiben (privates Fenster), liefe die Ansicht mit
  // dem Vater-Token und buchte echt.
  it("hält die Ansicht auch ohne Tab-Speicher", async () => {
    const setItem = vi.spyOn(sessionStorage, "setItem").mockImplementation(() => { throw new Error("voll"); });
    try {
      writeImpersonation({ token: "kind", childId: 1, name: "Theo", expiresAt: inHour() });
    } finally {
      setItem.mockRestore();
    }
    // Der Fall trägt nur, wenn das Schreiben wirklich gescheitert ist.
    expect(sessionStorage.getItem("pugling.impersonation")).toBeNull();
    window.history.pushState(null, "", "/sohn");
    await api.today(1);
    expect(sent).toEqual(["Bearer kind"]);
  });

  // Rot, wenn das Aufräumen nach „Beenden" das Vater-Token trägt: der Server fände die Runde dann nicht, sie bliebe offen.
  // Das übrige Vater-Web bleibt dabei beim Vater-Token.
  it("nach „Beenden“ räumt die Runde mit dem Ansicht-Token auf, alles andere geht als Vater", async () => {
    writeImpersonation({ token: "kind", childId: 1, name: "Theo", expiresAt: inHour() });
    writeImpersonation(null);
    window.history.pushState(null, "", "/vater/kind/1");
    await api.endSession(7, 8, 9);
    await api.today(1);
    expect(sent).toEqual(["Bearer kind", "Bearer vater"]);
  });

  // Rot, wenn die Ausnahme den ganzen Zweig `student/study-plans/` fasst: die Plan-Seite des Vaters liest dort den
  // Fortschritt – mit dem Ansicht-Token scheiterte er für den Plan jedes anderen Kindes.
  it.each([
    ["nach „Beenden“", true],
    ["bei laufender Ansicht (Browser-Zurück)", false],
  ])("die Plan-Seite des Vaters liest den Fortschritt als Vater: %s", async (_fall, beendet) => {
    writeImpersonation({ token: "kind", childId: 1, name: "Theo", expiresAt: inHour() });
    if (beendet) writeImpersonation(null);
    window.history.pushState(null, "", "/vater/plaene/7");
    await api.overviewProgress(7);
    expect(sent).toEqual(["Bearer vater"]);
  });

  // Rot, wenn ein 401 auf das Ansicht-Token die Vater-Sitzung beendet – AK 9 verlangt, dass sie angemeldet bleibt.
  it("ein 401 auf das Ansicht-Token beendet nur die Ansicht", async () => {
    const vaterAbgemeldet = vi.fn();
    const ansichtBeendet = vi.fn();
    setUnauthorizedHandler(vaterAbgemeldet);
    setImpersonationExpiredHandler(ansichtBeendet);
    writeImpersonation({ token: "kind", childId: 1, name: "Theo", expiresAt: inHour() });
    window.history.pushState(null, "", "/sohn");
    status = 401;

    await expect(api.today(1)).rejects.toThrow();

    expect(ansichtBeendet).toHaveBeenCalledOnce();
    expect(vaterAbgemeldet).not.toHaveBeenCalled();
  });

  // Rot, wenn die Trennung zu weit greift: ein 401 auf das Vater-Token muss die Sitzung weiter beenden.
  it("ein 401 auf das Vater-Token beendet weiter die Sitzung", async () => {
    const vaterAbgemeldet = vi.fn();
    setUnauthorizedHandler(vaterAbgemeldet);
    window.history.pushState(null, "", "/vater");
    status = 401;

    await expect(api.today(1)).rejects.toThrow();

    expect(vaterAbgemeldet).toHaveBeenCalledOnce();
  });
});
