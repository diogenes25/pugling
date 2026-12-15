import { fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import type { PositionStatus, QueueEntry, QueueResponse } from "../lib/types";

const setPlanId = vi.fn();
vi.mock("./SohnApp", () => ({ useSohn: () => ({ setPlanId }) }));

const { OFFEN_KEY, Warteschlange, ueberfaelligStand } = await import("./Warteschlange");
const { bekannteEintraege, queueFrist } = await import("./tagessicht");

const TAG = "2026-11-18"; // ein Mittwoch

const eintrag = (over: Partial<QueueEntry>): QueueEntry => ({
  kind: "duty", title: "Wörter 1", subjectName: "Englisch", dueBy: TAG, duty: true, penaltyCoins: 0, count: 0,
  cadence: "Daily", positionId: null, planId: null, missionId: null, objectiveId: null, ...over,
} as QueueEntry);

const queue = (over: Partial<QueueResponse>): QueueResponse =>
  ({ childId: 7, day: TAG, today: [], thisWeek: [], overdue: [], ...over } as QueueResponse);

// Ein Ziel nach seinem Tag: das, was seit B-1637 unter „Überfällig“ steht (überfällige Karten haben ihre eigene Gruppe).
const ziel = (objectiveId: number, title = "Ziel") =>
  eintrag({ kind: "objective", title, objectiveId, dueBy: "2026-11-17", duty: false, cadence: "None" });

const position = (positionId: number): PositionStatus => ({
  positionId, exerciseId: 1, exerciseTitle: "Wörter 1", exerciseType: "Vocabulary", renderer: "flashcards", order: 1,
  cadence: "Daily", checkMode: "StudyPlanTest", useLeitner: true, testable: true, goalMet: false, goalProgress: 0,
  dueCount: 3, poolSize: 10, pointsGoalMet: 20, introducedCount: 4, imprintedCount: 4, penaltyCoins: 20, owesDuty: true,
  seriesUnitId: 1, seriesUnitLabel: "Unit 1", planId: 3,
} as PositionStatus);

const zeige = (q: QueueResponse, positions: PositionStatus[] = []) =>
  render(<MemoryRouter><Warteschlange queue={q} positions={positions} /></MemoryRouter>);

// Die Überschrift einer Gruppe trägt seit B-1418 ihre Anzahl („Heute 3“) – darum der Anfang des Namens.
const gruppe = (titel: string) => screen.getByRole("heading", { name: new RegExp(`^${titel}`) }).parentElement!;
const kopf = (titel: string) => screen.getByRole("button", { name: new RegExp(`^${titel}`) });

// Alle Gruppen offen, wie das Kind sie aufgeklappt hätte: die Fälle über den Inhalt einer Zeile handeln nicht vom Zuklappen.
const allesAuf = () => localStorage.setItem(OFFEN_KEY(7), JSON.stringify({ heute: true, woche: true, ueberfaellig: true, lust: true }));

/*
 * B-220 AK 10 – der Block „Was steht an?“ auf der Startseite. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Warteschlange auf der Startseite", () => {
  beforeEach(() => { localStorage.clear(); allesAuf(); });

  it("zeigt die drei Gruppen mit ihren Einträgen", () => {
    // Rot, wenn der Block fehlt oder eine Gruppe nicht rendert.
    zeige(queue({
      today: [eintrag({ title: "Tagespflicht", penaltyCoins: 20 })],
      thisWeek: [eintrag({ title: "Wochenpflicht", dueBy: "2026-11-22", cadence: "Weekly" })],
      overdue: [ziel(1, "Altes Ziel")],
    }));
    expect(screen.getByRole("heading", { name: "Was steht an?" })).toBeTruthy();
    expect(within(gruppe("Heute")).getByText("Tagespflicht")).toBeTruthy();
    expect(within(gruppe("Diese Woche")).getByText("Wochenpflicht")).toBeTruthy();
    expect(within(gruppe("Überfällig")).getByText("Altes Ziel")).toBeTruthy();
  });

  it("zeigt die Bonusrunde des Planers als freiwilligen Eintrag mit ihrem Grund (B-1205)", () => {
    // Rot, wenn die Art „bonus“ als unbekannt übersprungen wird oder ohne Preis-Pille „freiwillig“ und ohne Grund erscheint.
    zeige(queue({
      today: [eintrag({ kind: "bonus", title: "Unité 4", duty: false, cadence: "None", reason: "Heute über dem Tagesziel." })],
    }));
    const zeile = within(gruppe("Heute")).getByText("Unité 4").closest(".queue-text")!;
    expect(zeile.textContent).toContain("Heute über dem Tagesziel.");
    expect(zeile.textContent).toContain("freiwillig");
  });

  it("führt das Aufwärmen in den Lauf ohne Münzen (B-2301)", () => {
    // Rot, wenn die Art „prep“ übersprungen wird oder der Eintrag nicht auf warm-up/{Übung} zeigt.
    zeige(queue({
      today: [eintrag({ kind: "prep", title: "Wörter Unit 3", duty: false, cadence: "None", exerciseId: 13, subjectName: "Englisch" })],
    }));
    const link = within(gruppe("Heute")).getByText("Wörter Unit 3").closest("a")!;
    expect(link.getAttribute("href")).toBe("/sohn/warm-up/13");
    expect(link.textContent).toContain("Zum Aufwärmen vor der nächsten Stunde");
    expect(link.textContent).toContain("freiwillig");
  });

  it("überspringt eine unbekannte Art still und zeigt den Rest", () => {
    // Rot, wenn der Block bei einer neuen `kind` bricht oder sie mit leerem Symbol anzeigt.
    zeige(queue({ today: [eintrag({ kind: "classTest", title: "Klassenarbeit Mathe" }), eintrag({ title: "Bekannt" })] }));
    expect(screen.queryByText("Klassenarbeit Mathe")).toBeNull();
    expect(screen.getByText("Bekannt")).toBeTruthy();
  });

  it("nennt den Preis einer Pflicht und kennzeichnet Kür als freiwillig", () => {
    // Entscheidung 6. Rot, wenn die Kür ohne Kennzeichen wie eine Pflicht aussieht oder der Preis fehlt.
    zeige(queue({
      today: [
        eintrag({ title: "Pflicht", penaltyCoins: 20 }),
        eintrag({ kind: "cards", title: "Kür", duty: false, count: 2, cadence: "None" }),
      ],
    }));
    const zeilen = within(gruppe("Heute")).getAllByRole("listitem");
    expect(zeilen[0].textContent).toContain("sonst −20 Münzen");
    expect(zeilen[1].textContent).toContain("freiwillig");
    expect(zeilen[1].textContent).toContain("2 Karten fällig");
  });

  it("führt Pflicht und Karten in den Weg ihrer Position und merkt deren Plan", () => {
    // B-1413. Rot, wenn nur eine der beiden Arten ein Link ist, eine Zeile an der falschen Position hängt oder der Tipp den
    // Plan der Position nicht merkt (Üben spielte dann den bisher gemerkten Plan).
    zeige(queue({
      today: [
        eintrag({ title: "Pflicht mit Weg", positionId: 5, planId: 3 }),
        eintrag({ kind: "cards", title: "Karten mit Weg", positionId: 6, planId: 4, duty: false, count: 2, cadence: "None" }),
      ],
    }), [position(5), { ...position(6), planId: 4 }]);
    expect(screen.getByRole("link", { name: /^Pflicht mit Weg/ }).getAttribute("href")).toBe("/sohn/practice/5");
    const karten = screen.getByRole("link", { name: /^Karten mit Weg/ });
    expect(karten.getAttribute("href")).toBe("/sohn/practice/6");
    setPlanId.mockClear();
    fireEvent.click(karten);
    expect(setPlanId).toHaveBeenCalledWith(4);
  });

  it("zeigt die Reihenfolge des Servers, ohne neu zu sortieren", () => {
    // B-1413. Rot, wenn der Block die Zeilen selbst ordnet – nach Preis, Titel oder Fach: die Zeilen kommen hier absichtlich
    // in keiner dieser Ordnungen an (Entscheidung 5, die Reihenfolge gehört dem Server).
    zeige(queue({
      today: [
        eintrag({ title: "Zebra", subjectName: "Mathe", penaltyCoins: 5 }),
        eintrag({ title: "Apfel", subjectName: "Englisch", penaltyCoins: 20 }),
        eintrag({ title: "Mango", subjectName: "Biologie", penaltyCoins: 10 }),
      ],
    }));
    const titel = within(gruppe("Heute")).getAllByRole("listitem").map((z) => z.querySelector("b")?.textContent);
    expect(titel).toEqual(["Zebra", "Apfel", "Mango"]);
  });

  it("trägt an der Pflicht ihre Karten und den Hinweis auf überfällige Karten (B-1414)", () => {
    // AK 4 von B-1414. Rot, wenn der Client die Kartenzahl an der Pflicht oder den Überfällig-Hinweis nicht zeigt.
    zeige(queue({ today: [eintrag({ title: "Pflicht", penaltyCoins: 10, count: 3, cardsOverdue: true })] }));
    const zeile = within(gruppe("Heute")).getByRole("listitem");
    expect(zeile.textContent).toContain("+ 3 Karten fällig");
    expect(zeile.textContent).toContain("davon welche schon überfällig");
    expect(zeile.textContent).not.toContain("freiwillig");
  });

  it("nennt eine Kartenzeile freiwillig, auch die einer erfüllten Pflicht (B-1414)", () => {
    // Rot, wenn die Kartenzeile einer erfüllten Pflicht (duty = true, ohne Preis) wieder unbeschriftet bleibt.
    zeige(queue({ today: [eintrag({ kind: "cards", title: "Nach dem Ziel", duty: true, count: 2, cadence: "None" })] }));
    expect(within(gruppe("Heute")).getByRole("listitem").textContent).toContain("freiwillig");
  });

  it("gibt dem Link einen Vorlesenamen mit Trennern (B-1412)", () => {
    // Rot, wenn der Name wieder aus den Kindern zusammenklebt („Wörter 1Englisch …“) oder der Preis fehlt.
    zeige(queue({ today: [eintrag({ title: "Wörter 1", positionId: 5, planId: 3, penaltyCoins: 20, count: 3 })] }), [position(5)]);
    expect(screen.getByRole("link", { name: "Wörter 1, Englisch · + 3 Karten fällig · heute, sonst −20 Münzen" })).toBeTruthy();
  });

  it("sagt, wenn nichts offen ist", () => {
    // Rot, wenn der leere Block stumm bleibt oder Gruppen ohne Einträge zeigt.
    zeige(queue({ today: [eintrag({ kind: "unbekannt" })] }));
    expect(screen.getByText("Nichts offen – alles erledigt.")).toBeTruthy();
    expect(screen.queryByRole("heading", { name: /^Heute/ })).toBeNull();
  });
});

/*
 * B-1418 – der Block startet zugeklappt; jede Gruppe ist eine Kopfzeile mit ihrer Anzahl. Je Fall steht, welche Änderung ihn
 * rot macht.
 */
describe("Zuklappen der Warteschlange (B-1418)", () => {
  beforeEach(() => { vi.unstubAllGlobals(); localStorage.clear(); vi.restoreAllMocks(); });

  const drei = () => queue({
    today: [eintrag({ title: "A", penaltyCoins: 5 }), eintrag({ title: "B" })],
    thisWeek: [eintrag({ title: "W", dueBy: "2026-11-22", cadence: "Weekly" })],
  });

  it("startet zugeklappt und nennt je Gruppe die Anzahl", () => {
    // AK 1. Rot, wenn eine Gruppe offen startet (dann stünden ihre Zeilen da) oder die Zahl fehlt.
    zeige(drei());
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("false");
    // The visible number, not the screen-reader text: "2 Einträge" alone kept this green without the visible count.
    expect(kopf("Heute").querySelector(".queue-anzahl")?.textContent).toBe("2");
    expect(kopf("Diese Woche").getAttribute("aria-expanded")).toBe("false");
    expect(kopf("Diese Woche").querySelector(".queue-anzahl")?.textContent).toBe("1");
    expect(screen.queryAllByRole("listitem")).toHaveLength(0);
  });

  it("öffnet „Überfällig“, wenn es Überfälliges gibt", () => {
    // AK 2. Rot, wenn auch „Überfällig“ zugeklappt startet.
    zeige(queue({ ...drei(), overdue: [ziel(1, "Alt")] }));
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("true");
    expect(within(gruppe("Überfällig")).getByText("Alt")).toBeTruthy();
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("false");
  });

  it("liest eine nicht gemerkte Gruppe mit ihrem Standard", () => {
    // Rot, wenn ein fehlender Schlüssel als „zu“ gelesen wird: dann hielte ein gemerktes „Heute auf“ „Überfällig“ zu. (Dass
    // nur Umgeschaltetes gespeichert wird, hält die letzte Zusicherung von „klappt per Tipp auf …“.)
    localStorage.setItem(OFFEN_KEY(7), JSON.stringify({ heute: true }));
    zeige(queue({ ...drei(), overdue: [ziel(1, "Alt")] }));
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("true");
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("true");
  });

  it("klappt per Tipp auf und weiß es nach dem Neuladen noch", () => {
    // AK 3. Rot, wenn der Tipp nichts tut oder der Zustand nicht gemerkt wird.
    const erst = zeige(drei());
    fireEvent.click(kopf("Heute"));
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("true");
    expect(within(gruppe("Heute")).getAllByRole("listitem")).toHaveLength(2);
    erst.unmount();
    zeige(drei());
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("true");
    fireEvent.click(kopf("Heute"));
    expect(JSON.parse(localStorage.getItem(OFFEN_KEY(7))!)).toEqual({ heute: false });
  });

  it("öffnet „Überfällig“ wieder, sobald sich der überfällige Stand ändert", () => {
    // Review B-1418. Red if a "closed" tapped once covers every later overdue card.
    const alt = ziel(1, "Alt");
    const neu = ziel(2, "Neu");
    const erst = zeige(queue({ ...drei(), overdue: [alt] }));
    fireEvent.click(kopf("Überfällig"));
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("false");
    erst.unmount();
    // Derselbe Stand: das „zu“ gilt weiter.
    const zweit = zeige(queue({ ...drei(), overdue: [alt] }));
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("false");
    zweit.unmount();
    // Etwas Neues ist überfällig: wieder offen.
    zeige(queue({ ...drei(), overdue: [alt, neu] }));
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("true");
  });

  it("öffnet „Überfällig“ wieder an einem anderen Tag (B-1419)", () => {
    // Red if the fingerprint drops the day (the same goal overdue again next week).
    const erst = zeige(queue({ ...drei(), overdue: [ziel(4)] }));
    fireEvent.click(kopf("Überfällig"));
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("false");
    erst.unmount();
    zeige(queue({ ...drei(), day: "2026-11-25", overdue: [ziel(4)] }));
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("true");
  });

  it("nimmt die Menge in den Stand von „Überfällig“ (B-1419)", () => {
    // Red if the fingerprint drops the count: more cards of the same position would stay hidden behind an old "closed".
    const karten = (count: number) => eintrag({ kind: "cards", positionId: 4, count });
    expect(ueberfaelligStand(TAG, [karten(2)])).not.toBe(ueberfaelligStand(TAG, [karten(9)]));
    expect(ueberfaelligStand(TAG, [karten(2)])).not.toBe(ueberfaelligStand("2026-11-25", [karten(2)]));
    expect(ueberfaelligStand(TAG, [karten(2)])).toBe(ueberfaelligStand(TAG, [karten(2)]));
  });

  it("stellt überfällige Karten unter „Wenn du Lust hast“, nicht unter „Überfällig“ (B-1637)", () => {
    // Red if overdue cards stay in the overdue group (the observed fault: three voluntary rows push the first duty off the screen)
    // or if the new group starts open.
    localStorage.clear();
    const karten = eintrag({ kind: "cards", title: "Alte Karten", count: 20, cadence: "None", duty: false });
    zeige(queue({ ...drei(), overdue: [karten] }));
    expect(screen.queryByRole("button", { name: /^Überfällig/ })).toBeNull();
    expect(kopf("Wenn du Lust hast").getAttribute("aria-expanded")).toBe("false");
    expect(screen.queryByText("Alte Karten")).toBeNull();
    fireEvent.click(kopf("Wenn du Lust hast"));
    expect(within(gruppe("Wenn du Lust hast")).getByText("Alte Karten")).toBeTruthy();
  });

  it("öffnet „Überfällig“ nicht wegen überfälliger Karten, wohl wegen eines Ziels (B-1637)", () => {
    // Red if a card row alone opens "Überfällig", or if the goal stops opening it.
    localStorage.clear();
    zeige(queue({
      ...drei(),
      overdue: [eintrag({ kind: "cards", title: "Alte Karten", count: 2, cadence: "None", duty: false }), ziel(1, "Altes Ziel")],
    }));
    expect(kopf("Überfällig").getAttribute("aria-expanded")).toBe("true");
    expect(within(gruppe("Überfällig")).queryByText("Alte Karten")).toBeNull();
    expect(within(gruppe("Überfällig")).getByText("Altes Ziel")).toBeTruthy();
    expect(kopf("Wenn du Lust hast").getAttribute("aria-expanded")).toBe("false");
  });

  it("liest einen kaputten Speicher wie keinen", () => {
    // Review B-1418 (🟢). Rot, wenn ein Nicht-Wahrheitswert durchkommt: „yes“ öffnete die Gruppe mit ungültigem aria-expanded.
    localStorage.setItem(OFFEN_KEY(7), JSON.stringify({ heute: "yes", woche: 0 }));
    zeige(drei());
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("false");
    expect(kopf("Diese Woche").getAttribute("aria-expanded")).toBe("false");
  });

  it("liest die Anzahl einer Gruppe als Einträge vor", () => {
    // Review B-1418 (🟢). Rot, wenn der Name der Kopfzeile wieder nur „Heute 2“ lautet.
    zeige(drei());
    expect(screen.getByRole("button", { name: "Heute 2 Einträge" })).toBeTruthy();
  });

  it("rendert ohne Speicher mit dem Standard und klappt trotzdem auf", () => {
    // AK 4. Rot, wenn ein werfendes localStorage (privater Modus) den Block bricht.
    // A stubbed global, not a spy on Storage.prototype: happy-dom's localStorage does not go through the prototype, so that
    // spy never threw and the case stayed green without the try/catch (mutant probe B-1418).
    const wirft = () => { throw new Error("privat"); };
    vi.stubGlobal("localStorage", { getItem: wirft, setItem: wirft, removeItem: wirft, clear: wirft, key: wirft, length: 0 });
    zeige(drei());
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("false");
    fireEvent.click(kopf("Heute"));
    expect(kopf("Heute").getAttribute("aria-expanded")).toBe("true");
    vi.unstubAllGlobals();
  });

  it("stellt den Preis unter den Titel", () => {
    // AK 5. Rot, wenn die Preis-Pille wieder neben der Textspalte steht (dann brechen Titel mehrfach um).
    allesAuf();
    zeige(queue({ today: [eintrag({ title: "Mit Preis", penaltyCoins: 20 })] }));
    const pille = within(gruppe("Heute")).getByText("sonst −20 Münzen");
    expect(pille.closest(".queue-text")).not.toBeNull();
  });
});

describe("Frist eines Eintrags", () => {
  it("liest heute, Sonntag, Datum, bis erledigt und ohne Frist aus dueBy", () => {
    // Rot je Zeile, wenn eine Regel kippt: Wochenpflicht als Datum, null-Pflicht als „ohne Frist“, Mission als „bis erledigt“.
    expect(queueFrist(eintrag({}), TAG, "heute")).toEqual({ art: "heute" });
    expect(queueFrist(eintrag({ dueBy: "2026-11-22", cadence: "Weekly" }), TAG, "woche")).toEqual({ art: "sonntag" });
    expect(queueFrist(eintrag({ kind: "mission", dueBy: "2026-11-20" }), TAG, "woche")).toEqual({ art: "datum", datum: "2026-11-20" });
    expect(queueFrist(eintrag({ dueBy: null, cadence: "UntilDone" }), TAG, "heute")).toEqual({ art: "erledigt" });
    expect(queueFrist(eintrag({ kind: "mission", dueBy: null }), TAG, "heute")).toEqual({ art: "ohne" });
  });

  it("nennt unter überfällig den Tag eines Ziels und bei Karten keinen", () => {
    // Rot, wenn überfällige Karten „heute“ sagen oder das Ziel seinen Fälligkeitstag verliert.
    expect(queueFrist(eintrag({ kind: "objective", dueBy: "2026-11-17" }), TAG, "ueberfaellig"))
      .toEqual({ art: "warFaellig", datum: "2026-11-17" });
    expect(queueFrist(eintrag({ kind: "cards", dueBy: TAG }), TAG, "ueberfaellig")).toBeNull();
  });

  it("filtert unbekannte Arten, ohne die Reihenfolge zu ändern", () => {
    // Absichtserklärung (B-1413): ein reiner Filter kann nicht umordnen; die Reihenfolge prüft der Fall „zeigt die
    // Reihenfolge des Servers“ oben am gerenderten Block. Rot hier nur, wenn der Filter eine bekannte Art verliert.
    const liste = [eintrag({ title: "B" }), eintrag({ kind: "neu", title: "X" }), eintrag({ kind: "cards", title: "A" })];
    expect(bekannteEintraege(liste).map((e) => e.title)).toEqual(["B", "A"]);
  });
});
