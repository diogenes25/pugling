import { act, cleanup, fireEvent, render, renderHook, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ActivationRequest, ChildrenDashboard, ChildrenGlance, ChildrenOverview, FeedbackEntry } from "../lib/types";
import { offeneJeKind, VaterDashboard } from "./VaterDashboard";
import { useOffeneEinloesungenZahl } from "./einloesungen";

/*
 * B-749: die Betreuen-Startseite zeigt je Kind Antwortzahl, Tagesziel und Münzen, darunter die offenen Einlöse-Wünsche
 * aller Kinder – und keine Verwaltung mehr. Gefälscht werden die Abrufe der Seite, nicht das `fetch`.
 */
const tag = {
  date: "2026-11-20",
  children: [
    { childId: 1, name: "Friedrich", activePlans: 2, goalsTotal: 4, goalsMet: 3, coinsToday: 40, dutyDone: false, practiced: true, answersToday: 37,
      dailyGoalsTotal: 3, dailyGoalsMet: 2, weeklyGoalsTotal: 1, weeklyGoalsMet: 1 },
    { childId: 3, name: "Theodor", activePlans: 1, goalsTotal: 2, goalsMet: 2, coinsToday: 25, dutyDone: true, practiced: true, answersToday: 1,
      dailyGoalsTotal: 2, dailyGoalsMet: 2, weeklyGoalsTotal: 0, weeklyGoalsMet: 0 },
  ],
} as unknown as ChildrenDashboard;

// Der Blick je Kind: Friedrich hängt hinterher und hat eine Arbeit morgen, Theodor ist auf Kurs ohne geplante Arbeit.
const blick = {
  date: "2026-11-20",
  children: [
    {
      childId: 1, name: "Friedrich", ungradedClassTests: 1,
      duty: { track: "Behind", dutyDaysLastWeek: 6, missedDaysLastWeek: 2, goalsMetLastWeek: 18, goalsTotalLastWeek: 24, goalsTotalToday: 4, goalsMetToday: 3, dutyDoneToday: false, answersToday: 37,
        penaltyCoinsToday: 20, penaltyCoinsThisWeek: 5 },
      homework: { open: 2, doneToday: 0, missed: 1, awaitingReview: 0 },
      nextClassTest: { id: 7, title: "Englisch", subjectName: "Englisch", scheduledDate: "2026-11-21", daysUntil: 1, totalItems: 30, secureItems: 12,
        expectedGrade: 5, outlook: "AtRisk", expectedGradeSource: "SubjectLevel" },
      lastDutyDay: { date: "2026-11-19", outcome: "Missed" },
      level: { subjectId: 2, subjectName: "Englisch", level: 5 },
    },
    {
      childId: 3, name: "Theodor", ungradedClassTests: 0,
      duty: { track: "OnTrack", dutyDaysLastWeek: 6, missedDaysLastWeek: 0, goalsMetLastWeek: 12, goalsTotalLastWeek: 12, goalsTotalToday: 2, goalsMetToday: 2, dutyDoneToday: true, answersToday: 1,
        penaltyCoinsToday: 0, penaltyCoinsThisWeek: 0 },
      homework: { open: 0, doneToday: 0, missed: 0, awaitingReview: 0 },
      nextClassTest: null,
      lastDutyDay: { date: "2026-11-19", outcome: "Done" },
      level: null,
    },
  ],
} as unknown as ChildrenGlance;

const anfrage = (id: number, childId: number, articleTitle: string) => ({
  id, childId, articleTitle, requestedQuantity: 30, unitType: "Minute", status: "Pending",
  requestedAt: "2026-11-20T07:00:00Z", canApprove: true, canReject: true,
}) as unknown as ActivationRequest;

beforeEach(() => {
  localStorage.setItem("pugling.session", JSON.stringify({
    token: "t", role: "Supervisor", id: 1, name: "Papa", expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
  }));
  vi.stubGlobal("confirm", () => true);
  vi.spyOn(api, "childrenDaily").mockResolvedValue(tag);
  vi.spyOn(api, "childrenGlance").mockResolvedValue(blick);
  vi.spyOn(api, "childrenOverview").mockResolvedValue({ children: [] } as unknown as ChildrenOverview);
  vi.spyOn(api, "listFeedback").mockResolvedValue([]);
  vi.spyOn(api, "childTargetStatus").mockResolvedValue([]);
});
afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); localStorage.removeItem("pugling.session"); });

const zeige = async () => {
  render(<AuthProvider><MemoryRouter><VaterDashboard /></MemoryRouter></AuthProvider>);
  await act(async () => {});
};

/*
 * B-1636 AK 2 und 3: ein Kind nur mit Wochenzielen hat kein „kein Tagesziel“, sondern seine Woche; ein Kind ohne Ziel
 * behält „kein Tagesziel“. Rot, wenn die Pille an den Tageszielen statt an allen Zielen hängt, wenn die Zeile die Woche
 * verschweigt oder einen leeren Teil „heute 0/0“ nennt.
 */
describe("Ziele heute und diese Woche (B-1636)", () => {
  const zeile = (over: Partial<ChildrenDashboard["children"][number]>) => ({
    childId: 5, name: "Wochenkind", activePlans: 1, goalsTotal: 1, goalsMet: 0, coinsToday: 0, dutyDone: false,
    practiced: false, answersToday: 0, dailyGoalsTotal: 0, dailyGoalsMet: 0, weeklyGoalsTotal: 1, weeklyGoalsMet: 0, madeGoodCoins: 0, ...over,
  });

  it("zeigt bei nur Wochenzielen die Woche und kein „kein Tagesziel“", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childrenDaily").mockResolvedValue({ date: "2026-11-20", children: [zeile({})] } as unknown as ChildrenDashboard);
    vi.spyOn(api, "childrenGlance").mockResolvedValue({ date: "2026-11-20", children: [] } as unknown as ChildrenGlance);
    await zeige();

    const kind = within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem")[0];
    expect(kind.textContent).toContain("Ziele Woche 0/1");
    expect(kind.textContent).not.toContain("kein Tagesziel");
    expect(kind.textContent).not.toContain("heute 0/0");
  });

  it("behält „kein Tagesziel“ für ein Kind ganz ohne Ziel", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childrenDaily").mockResolvedValue({ date: "2026-11-20", children: [
      zeile({ goalsTotal: 0, weeklyGoalsTotal: 0 }),
    ] } as unknown as ChildrenDashboard);
    vi.spyOn(api, "childrenGlance").mockResolvedValue({ date: "2026-11-20", children: [] } as unknown as ChildrenGlance);
    await zeige();

    const kind = within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem")[0];
    expect(kind.textContent).toContain("kein Tagesziel");
    expect(kind.textContent).toContain("Ziele –");
  });
});

/*
 * B-1693: die Pille „✓ Tagesziel geschafft“ und die Hervorhebung lesen die Tagesziele, wo es welche gibt – ein offenes
 * Wochenziel nimmt dem geschafften Tag nichts. Ein Kind nur mit Wochenzielen behält die Lesart „alle Ziele“ (B-1636 E1).
 */
describe("Tagesziel geschafft trotz offenem Wochenziel (B-1693)", () => {
  const zeile = (over: Partial<ChildrenDashboard["children"][number]>) => ({
    childId: 5, name: "Wochenkind", activePlans: 1, goalsTotal: 4, goalsMet: 3, coinsToday: 0, dutyDone: false,
    practiced: true, answersToday: 9, dailyGoalsTotal: 3, dailyGoalsMet: 3, weeklyGoalsTotal: 1, weeklyGoalsMet: 0, madeGoodCoins: 0, ...over,
  });
  const zeigeKind = async (over: Partial<ChildrenDashboard["children"][number]>) => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "praiseSent").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childrenDaily").mockResolvedValue({ date: "2026-11-20", children: [zeile(over)] } as unknown as ChildrenDashboard);
    vi.spyOn(api, "childrenGlance").mockResolvedValue({ date: "2026-11-20", children: [] } as unknown as ChildrenGlance);
    await zeige();
    return within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem")[0];
  };

  // AK 1. Rot, wenn Pille oder Hervorhebung an `dutyDone` hängen (dann „dran“, nicht hervorgehoben, Loben zurückhaltend).
  it("Tagesziele 3/3, Wochenziel 0/1: Pille geschafft, Zeile hervorgehoben, Loben Hauptknopf", async () => {
    const kind = await zeigeKind({});
    expect(kind.textContent).toContain("Ziele heute 3/3 · Woche 0/1");
    expect(kind.textContent).toContain("✓ Tagesziel geschafft");
    expect(kind.getAttribute("data-erfolg")).toBe("true");
    expect(within(kind).getByRole("button", { name: "Wochenkind loben" }).className).toContain("lime");
  });

  // AK 2. Rot, wenn `dailyGoalsMet === dailyGoalsTotal` ohne `dailyGoalsTotal > 0` gilt: 0 = 0 hieße „geschafft“.
  it("nur ein offenes Wochenziel: nicht geschafft", async () => {
    const kind = await zeigeKind({ goalsTotal: 1, goalsMet: 0, dailyGoalsTotal: 0, dailyGoalsMet: 0, practiced: false });
    expect(kind.textContent).not.toContain("Tagesziel geschafft");
    expect(kind.textContent).toContain("offen");
    expect(kind.getAttribute("data-erfolg")).toBeNull();
  });

  // AK 3. Rot, wenn nur noch Tagesziele zählen: ein Kind nur mit erfülltem Wochenziel bliebe dann ohne „geschafft“.
  it("nur ein erfülltes Wochenziel: geschafft wie bisher", async () => {
    const kind = await zeigeKind({ goalsTotal: 1, goalsMet: 1, dutyDone: true, dailyGoalsTotal: 0, dailyGoalsMet: 0,
      weeklyGoalsMet: 1 });
    expect(kind.textContent).toContain("✓ Tagesziel geschafft");
    expect(kind.getAttribute("data-erfolg")).toBe("true");
  });
});

describe("Morgenblick je Kind (B-748, B-592)", () => {
  // B-748 AK 4: die drei Antworten stehen oben auf der Karte, vor Kurs und Hausaufgaben. Rot, wenn eine fehlt, der Ausgang nur
  // über die Farbe kommt, die Chance fehlt oder doppelt steht, oder die Reihenfolge kippt.
  it("zeigt letzten Pflichttag, Notenstufe und Chance zuerst", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    await zeige();

    const friedrich = screen.getByRole("group", { name: "Friedrich auf einen Blick" });
    const zeilen = Array.from(friedrich.querySelectorAll("p")).map((p) => p.textContent ?? "");
    expect(zeilen[0]).toContain("Gestern (Do 19.11.): Tagesmission verpasst");
    // Die erwartete Note ist die Notenstufe des Fachs: einmal genannt, mit dem Wort der Ampel auf ihrer Zeile.
    expect(zeilen[1]).toContain("Notenstufe Englisch: 5 · nächste Arbeit gefährdet");
    expect(zeilen[2]).toContain("Englisch · morgen");
    expect(zeilen[2]).not.toContain("Einschätzung");
    expect(friedrich.querySelectorAll("p")[0].getAttribute("data-ton")).toBe("rot");
    expect(friedrich.querySelectorAll("p")[1].getAttribute("data-ton")).toBe("rot");
    expect(zeilen.findIndex((z) => z.includes("verpasst · 75"))).toBeGreaterThan(2);
    expect(within(friedrich).getByRole("link", { name: /Notenstufe/ }).getAttribute("href")).toBe("/vater/kind/1");

    const theodor = screen.getByRole("group", { name: "Theodor auf einen Blick" });
    expect(theodor.textContent).toContain("Gestern (Do 19.11.): Tagesmission geschafft");
    expect(theodor.textContent).toContain("Notenstufe: noch keine Einschätzung");
  });

  // B-1851: „noch keine Einschätzung“ steht je Karte höchstens einmal. Theodor bekommt eine Arbeit ohne Einschätzung: ohne Stufe
  // sagt es nur die Notenstufen-Zeile (rot, wenn die Arbeitszeile es wiederholt); mit der Stufe eines anderen Fachs (Arbeit ohne
  // Fach, WebUntis-Import) sagt es die Arbeitszeile (rot, wenn sie dann schweigt).
  it("nennt die fehlende Einschätzung einmal", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    const mathe = { id: 9, title: "Mathe", subjectName: null, scheduledDate: "2026-11-23", daysUntil: 3, totalItems: null, secureItems: null,
      expectedGrade: null, outlook: null, expectedGradeSource: null };
    const mitArbeit = (level: unknown) => ({
      ...blick, children: [blick.children[0], { ...blick.children[1], nextClassTest: mathe, level }],
    }) as unknown as ChildrenGlance;
    const zaehle = () => (screen.getByRole("group", { name: "Theodor auf einen Blick" }).textContent ?? "")
      .split("noch keine Einschätzung").length - 1;

    vi.spyOn(api, "childrenGlance").mockResolvedValue(mitArbeit(null));
    await zeige();
    expect(zaehle()).toBe(1);
    cleanup();

    vi.spyOn(api, "childrenGlance").mockResolvedValue(mitArbeit({ subjectId: 2, subjectName: "Englisch", level: 3 }));
    await zeige();
    expect(zaehle()).toBe(1);
    expect(screen.getByRole("group", { name: "Theodor auf einen Blick" }).querySelectorAll("p")[2].textContent)
      .toContain("noch keine Einschätzung");
  });

  // B-592 AK 2: die Drohung steht als Text, nur wenn etwas droht. Rot, wenn sie bei 0 erscheint oder die Woche fehlt.
  it("nennt, was heute noch droht – und schweigt bei nichts", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    await zeige();

    expect(screen.getByRole("group", { name: "Friedrich auf einen Blick" }).textContent)
      .toContain("offen · heute droht −20 Münzen · bis Sonntag −5");
    expect(screen.getByRole("group", { name: "Theodor auf einen Blick" }).textContent).not.toContain("droht");
  });
});

describe("Vater-Startseite (B-749)", () => {
  // AK 1. Rot, wenn die Antwortzahl fehlt oder aus den Münzen kommt (37 ≠ 40), die Ziele nicht heute und Woche trennen (B-1636),
  // oder Tabelle, Anlegeformular bzw. Pläne-Karte zurück auf die Startseite wandern.
  it("zeigt je Kind Antworten, Tagesziel und Münzen – ohne Verwaltung", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    await zeige();

    const friedrich = within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem")[0];
    expect(friedrich.textContent).toContain("37 Antworten");
    // B-1636 AK 1: rot, wenn die Summe wieder als „Tagesziel 3 von 4“ steht.
    expect(friedrich.textContent).toContain("Ziele heute 2/3 · Woche 1/1");
    // B-954: die Münzen des Tages kommen aus `coinsToday`. Rot, wenn die Beschriftung zurück zu „Punkte“ wandert.
    expect(friedrich.textContent).toContain("Münzen heute: 40");
    expect(friedrich.textContent).not.toContain("Punkte");
    const theodor = within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem")[1];
    expect(theodor.textContent).toContain("1 Antwort");
    expect(theodor.textContent).toContain("Tagesziel geschafft");

    expect(screen.queryByRole("button", { name: "Kind anlegen" })).toBeNull();
    expect(screen.queryByRole("heading", { name: "Kinder" })).toBeNull();
    expect(screen.queryByText("🎯 Lehrpläne")).toBeNull();
    // Ohne offenen Wunsch kein leerer Abschnitt, der die Kinder-Karten am Handy nach oben wegschiebt.
    expect(screen.queryByRole("heading", { name: "Einlösen" })).toBeNull();
  });

  // Die drei Fragen des Vaters je Kind. Rot, wenn eine Zeile fehlt, ein Link das Kind nicht mitnimmt, die fehlende Note
  // verschwiegen wird oder ein Kind ohne geplante Arbeit leer bleibt.
  it("beantwortet je Kind Kurs, Hausaufgaben und nächste Klassenarbeit", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    await zeige();

    const friedrich = screen.getByRole("group", { name: "Friedrich auf einen Blick" });
    expect(friedrich.textContent).toContain("2 von 6 Tagen verpasst · 75\u00a0% der Ziele");
    expect(friedrich.textContent).toContain("Hausaufgaben: 1 versäumt · 2 offen");
    expect(friedrich.textContent).toContain("Englisch · morgen");
    expect(friedrich.textContent).toContain("12 von 30 Wörtern sicher");
    expect(friedrich.textContent).toContain("1 Note fehlt");
    expect(within(friedrich).getByRole("link", { name: /^Englisch/ }).getAttribute("href")).toBe("/vater/class-tests?childId=1");
    expect(within(friedrich).getByRole("link", { name: /versäumt/ }).getAttribute("href")).toBe("/vater/kind/1?bereich=hausaufgaben");

    const theodor = screen.getByRole("group", { name: "Theodor auf einen Blick" });
    expect(theodor.textContent).toContain("Auf Kurs · 6 von 6 Tagen geschafft");
    expect(theodor.textContent).toContain("Hausaufgaben: nichts offen");
    expect(theodor.textContent).toContain("Keine Klassenarbeit geplant");
  });

  // Fällt der Blick aus, bleibt der Tag stehen und der Fehler ist zu sehen. Rot, wenn die Karten mit dem Blick verschwinden.
  it("zeigt den Tag auch, wenn der Blick nicht lädt", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childrenGlance").mockRejectedValue(new Error("kaputt"));
    await zeige();

    expect(within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem")).toHaveLength(2);
    expect(screen.queryByRole("group", { name: "Friedrich auf einen Blick" })).toBeNull();
    expect(screen.getByRole("button", { name: /erneut|wiederholen/i })).toBeTruthy();
  });

  // AK 2. Rot, wenn die Liste ein Kind wählen lässt statt alle zu zeigen oder der Name fehlt (dann stünde „Kind #3").
  it("listet die offenen Wünsche aller Kinder mit Namen", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({
      items: [anfrage(9, 3, "Fernsehen"), anfrage(8, 1, "Konsole")], total: 2,
    });
    await zeige();

    const zeilen = within(screen.getByRole("list", { name: "Offene Einlöse-Wünsche" })).getAllByRole("listitem");
    expect(zeilen.map((z) => z.textContent?.split(":")[0])).toEqual(["Theodor", "Friedrich"]);
    expect(screen.queryByRole("combobox")).toBeNull();
  });

  // AK 3, Liste. Rot, wenn Freigeben am falschen Kind entscheidet oder die Liste danach nicht neu lädt.
  it("gibt am Kind der Zeile frei und lädt die Liste neu", async () => {
    const liste = vi.spyOn(api, "allActivations")
      .mockResolvedValueOnce({ items: [anfrage(9, 3, "Fernsehen")], total: 1 })
      .mockResolvedValue({ items: [], total: 0 });
    const freigeben = vi.spyOn(api, "approveActivation").mockResolvedValue(anfrage(9, 3, "Fernsehen"));
    await zeige();

    fireEvent.click(screen.getByRole("button", { name: "Theodor: „Fernsehen\" freigeben" }));
    await act(async () => {});

    expect(freigeben).toHaveBeenCalledWith(3, 9);
    expect(liste).toHaveBeenCalledTimes(2);
    // Der Abschnitt bleibt für die Meldung stehen, die Liste ist leer.
    expect(screen.getByText("Nichts mehr einzulösen.")).toBeTruthy();
  });

  // Review-Fund: lag die Rückfrage in `action.run`, meldete ein „Abbrechen" „freigegeben". Rot, wenn sie dorthin zurückwandert
  // (die Meldung erscheint) oder trotz Abbruch entschieden wird.
  it("meldet nach abgebrochener Rückfrage nichts und entscheidet nichts", async () => {
    vi.stubGlobal("confirm", () => false);
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [anfrage(9, 3, "Fernsehen")], total: 1 });
    const freigeben = vi.spyOn(api, "approveActivation");
    await zeige();

    fireEvent.click(screen.getByRole("button", { name: "Theodor: „Fernsehen\" freigeben" }));
    await act(async () => {});

    expect(freigeben).not.toHaveBeenCalled();
    expect(screen.queryByText(/freigegeben/)).toBeNull();
  });

  // Mehr als eine Seite offen: die Liste verschweigt den Rest nicht. Rot, wenn der Hinweis fehlt.
  it("nennt offene Wünsche jenseits der ersten Seite", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [anfrage(9, 3, "Fernsehen")], total: 104 });
    await zeige();
    expect(screen.getByText(/und 103 weitere/)).toBeTruthy();
  });
});

describe("Zähler offener Einlösungen (B-749 AK 3)", () => {
  // Rot, wenn der Zähler nach einer Entscheidung stehen bleibt (keine Meldung, kein Neuladen) oder ohne `aktiv` abfragt.
  it("lädt nach einer Entscheidung neu und fragt für ein Lehrer-Konto nicht", async () => {
    const liste = vi.spyOn(api, "allActivations")
      .mockResolvedValueOnce({ items: [], total: 2 })
      .mockResolvedValue({ items: [], total: 1 });
    vi.spyOn(api, "approveActivation").mockResolvedValue(anfrage(9, 3, "Fernsehen"));

    const { result } = renderHook(() => useOffeneEinloesungenZahl(true, "/vater"));
    await act(async () => {});
    expect(result.current).toBe(2);

    const { entscheideEinloesung } = await import("./einloesungen");
    await act(async () => { await entscheideEinloesung(anfrage(9, 3, "Fernsehen"), true); });
    expect(result.current).toBe(1);

    liste.mockClear();
    renderHook(() => useOffeneEinloesungenZahl(false, "/vater"));
    await act(async () => {});
    expect(liste).not.toHaveBeenCalled();
  });
});

/*
 * B-950: offene Kartenmeldungen stehen auf „Heute“, je Kind gezählt, mit Link zur Rückmeldungs-Seite.
 */
const meldung = (id: number, childId: number, childName: string, count = 1) =>
  ({ id, childId, childName, count, status: "Open" }) as unknown as FeedbackEntry;

describe("Offene Rückmeldungen auf der Startseite (B-950)", () => {
  // AK 1, 3. Rot, wenn die Seite nicht nur „Open“ abfragt, nicht je Kind zählt oder nach `count` statt je Meldung zählt
  // (Friedrichs zweite Meldung trägt count 2 – gezählt werden zwei Meldungen, nicht drei), oder der Link das Kind nicht mitnimmt.
  it("zählt je Kind die offenen Meldungen und verlinkt", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    const abruf = vi.spyOn(api, "listFeedback").mockResolvedValue(
      [meldung(1, 3, "Theodor"), meldung(2, 1, "Friedrich"), meldung(3, 3, "Theodor", 2)]);
    await zeige();

    expect(abruf).toHaveBeenCalledWith(undefined, "Open");
    const zeilen = within(screen.getByRole("list", { name: "Offene Rückmeldungen" })).getAllByRole("listitem");
    expect(zeilen.map((z) => z.textContent)).toEqual([
      "Theodor: 2 offene Rückmeldungen ansehen →", "Friedrich: 1 offene Rückmeldung ansehen →",
    ]);
    expect(within(zeilen[0]).getByRole("link").getAttribute("href")).toBe("/vater/rueckmeldungen?childId=3");
  });

  // AK 2. Rot, wenn der Abschnitt auch ohne offene Meldung (als leere Überschrift) erscheint.
  it("zeigt ohne offene Meldung keinen Abschnitt", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    await zeige();
    expect(screen.queryByRole("heading", { name: "Rückmeldungen" })).toBeNull();
  });

  // AK 4. Rot, wenn ein Ladefehler den Abschnitt still verschwinden lässt.
  it("zeigt einen Ladefehler mit Wiederholen", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "listFeedback").mockRejectedValue(new Error("kaputt"));
    await zeige();
    expect(screen.getByRole("heading", { name: "Rückmeldungen" })).toBeTruthy();
    expect(screen.getByRole("button", { name: /erneut|wiederholen/i })).toBeTruthy();
  });

  // Die reine Zählung. Rot, wenn sie nach `count` summiert.
  it("zählt Meldungen, nicht Wiederholungen", () => {
    expect(offeneJeKind([meldung(1, 3, "Theodor", 5)])).toEqual([{ childId: 3, name: "Theodor", anzahl: 1 }]);
  });

  // Review-Fund: „Erneut laden“ darf den Abschnitt samt Fehlerkasten nicht aushängen (B-216). Rot, wenn die Bedingung nur
  // `error` und Treffer kennt – der Retry setzt `error` zurück, bevor eine Antwort da ist.
  it("bleibt beim erneuten Laden stehen", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "listFeedback").mockRejectedValueOnce(new Error("kaputt")).mockImplementationOnce(() => new Promise(() => {}));
    await zeige();
    fireEvent.click(screen.getByRole("button", { name: /erneut|wiederholen/i }));
    await act(async () => {});
    expect(screen.getByRole("heading", { name: "Rückmeldungen" })).toBeTruthy();
  });
});

/*
 * B-377 AK 7 – „Loben“ aus der Zeile „Heute“: jede Zeile trägt den Knopf, eine Zeile mit geschafftem Tagesziel ist
 * hervorgehoben und der Knopf dort Hauptknopf; das Panel bietet vier Sätze und ein Feld mit 140 Zeichen.
 */
describe("Loben aus „Heute“ (B-377)", () => {
  beforeEach(() => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "praiseSent").mockResolvedValue({ items: [], total: 0 });
  });

  // Rot, wenn die Hervorhebung an `practiced` statt an `dutyDone` hängt (Friedrich hat geübt, aber nicht geschafft).
  it("hebt nur die Zeile mit geschafftem Tagesziel hervor und macht dort Loben zum Hauptknopf", async () => {
    await zeige();
    const [friedrich, theodor] = within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem");
    expect(theodor.getAttribute("data-erfolg")).toBe("true");
    expect(friedrich.getAttribute("data-erfolg")).toBeNull();
    expect(within(theodor).getByRole("button", { name: "Theodor loben" }).className).toContain("lime");
    expect(within(friedrich).getByRole("button", { name: "Friedrich loben" }).className).toContain("ghost");
  });

  // Rot, wenn Senden bei leerem Feld freigegeben ist, das Feld keine 140er-Grenze trägt oder ein Satz nicht ins Feld kommt.
  it("bietet vier Sätze, begrenzt auf 140 Zeichen und sperrt Senden bei leerem Feld", async () => {
    const send = vi.spyOn(api, "sendPraise").mockResolvedValue({ id: 1, childId: 3, text: "x", createdAt: "2026-11-25T08:00:00Z", seenAt: null });
    await zeige();
    fireEvent.click(screen.getByRole("button", { name: "Theodor loben" }));
    await act(async () => {});

    const saetze = within(screen.getByRole("group", { name: "Fertige Sätze" })).getAllByRole("button");
    expect(saetze).toHaveLength(4);
    const feld = screen.getByLabelText(/^Dein Lob an Theodor/) as HTMLInputElement;
    expect(feld.maxLength).toBe(140);
    const senden = screen.getByRole("button", { name: "Senden" }) as HTMLButtonElement;
    expect(senden.disabled).toBe(true);
    fireEvent.change(feld, { target: { value: "   " } });
    expect(senden.disabled).toBe(true);

    fireEvent.click(saetze[2]);
    expect(feld.value).toBe(saetze[2].textContent);
    expect(senden.disabled).toBe(false);
    fireEvent.click(senden);
    await act(async () => {});
    expect(send).toHaveBeenCalledWith(3, saetze[2].textContent);
  });

  // Entscheidung 7: die eigene Liste schließt den Kreis. Rot, wenn „gelesen am“ fehlt oder ein ungelesenes als gelesen gilt.
  it("zeigt die eigenen letzten Lobe mit gelesen am", async () => {
    vi.spyOn(api, "praiseSent").mockResolvedValue({ items: [
      { id: 2, childId: 3, text: "Klasse!", createdAt: "2026-11-24T08:00:00Z", seenAt: "2026-11-24T15:00:00Z" },
      { id: 1, childId: 3, text: "Weiter so!", createdAt: "2026-11-23T08:00:00Z", seenAt: null },
    ], total: 2 });
    await zeige();
    fireEvent.click(screen.getByRole("button", { name: "Theodor loben" }));
    await act(async () => {});
    const [neu, alt] = within(screen.getByRole("list", { name: "Deine Lobe an Theodor" })).getAllByRole("listitem");
    expect(neu.textContent).toContain("gelesen am 24.11.2026");
    expect(alt.textContent).toContain("noch nicht gelesen");
  });
});

/*
 * B-594: der Vater sieht, warum eine Abbuchung vom Vortag zurückgenommen wirkt – die Gutschrift und den verbrauchten Streak-Schutz.
 * Rot, wenn die Zeile fehlt, wenn sie bei 0 Münzen ohne Schutz trotzdem steht oder wenn der Schutz-Tag fehlt.
 */
describe("Wiedergutmachung und Streak-Schutz (B-594)", () => {
  const zeile = (over: Partial<ChildrenDashboard["children"][number]>) => ({
    childId: 5, name: "Schutzkind", activePlans: 1, goalsTotal: 1, goalsMet: 1, coinsToday: 4, dutyDone: true,
    practiced: true, answersToday: 3, dailyGoalsTotal: 1, dailyGoalsMet: 1, weeklyGoalsTotal: 0, weeklyGoalsMet: 0, madeGoodCoins: 0, ...over,
  });
  const lies = async (over: Partial<ChildrenDashboard["children"][number]>) => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childrenDaily").mockResolvedValue({ date: "2026-12-15", children: [zeile(over)] } as unknown as ChildrenDashboard);
    vi.spyOn(api, "childrenGlance").mockResolvedValue({ date: "2026-12-15", children: [] } as unknown as ChildrenGlance);
    await zeige();
    return within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem")[0];
  };

  it("nennt Gutschrift und Schutz-Tag", async () => {
    const kind = await lies({ madeGoodCoins: 3, shieldCoveredDay: "2026-12-12" });
    const z = within(kind).getByTestId("vater-schutz-zeile").textContent;
    expect(z).toContain("+3");
    expect(z).toContain("12.12.");
  });

  it("schweigt ohne beides", async () => {
    const kind = await lies({});
    expect(within(kind).queryByTestId("vater-schutz-zeile")).toBeNull();
  });
});

/**
 * B-3101 Entscheidung 3: der Heute-Blick nennt je Kind „x von y Wörtern sicher“ gegen den bestätigten Stoff, ohne Stoff „kein Soll
 * bekannt“. Rot, wenn die Zeile fehlt, eine Prozentzahl ohne Nenner nennt oder ein Kind die Zeile des anderen zeigt.
 */
describe("Stand zum Soll im Heute-Blick (B-3101)", () => {
  const kind = (childId: number, name: string) => ({
    childId, name, activePlans: 1, goalsTotal: 1, goalsMet: 0, coinsToday: 0, dutyDone: false, practiced: false, answersToday: 0,
    dailyGoalsTotal: 1, dailyGoalsMet: 0, weeklyGoalsTotal: 0, weeklyGoalsMet: 0, madeGoodCoins: 0,
  });

  it("zeigt je Kind seinen eigenen Stand und ohne Stoff „kein Soll bekannt“", async () => {
    vi.spyOn(api, "allActivations").mockResolvedValue({ items: [], total: 0 });
    vi.spyOn(api, "childrenDaily").mockResolvedValue({ date: "2026-11-20", children: [kind(5, "Mit Stoff"), kind(6, "Ohne Stoff")] } as unknown as ChildrenDashboard);
    vi.spyOn(api, "childrenGlance").mockResolvedValue({ date: "2026-11-20", children: [] } as unknown as ChildrenGlance);
    vi.spyOn(api, "childTargetStatus").mockImplementation(async (id: number) => id === 5
      ? [{ subjectId: 1, subjectName: "Englisch", totalWords: 100, secureWords: 31, weakBelowPercent: 50 }] : []);
    await zeige();

    const [mit, ohne] = within(screen.getByRole("list", { name: "Kinder heute" })).getAllByRole("listitem");
    expect(mit.textContent).toContain("Englisch: 31 von 100 Wörtern sicher");
    expect(mit.textContent).not.toContain("kein Soll bekannt");
    expect(ohne.textContent).toContain("kein Soll bekannt");
    expect(ohne.textContent).not.toContain("31 von 100");
  });
});
