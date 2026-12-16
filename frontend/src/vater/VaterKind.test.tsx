import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ChildrenDashboard, ChildResponse, ExtraTrainingOverview, StudyTimeResponse, TowerGameOverview } from "../lib/types";
import { BonusSection, CoreDataSection, StudyTimeSection, TowerGameSection, useMuenzenHeute } from "./VaterKind";

/*
 * B-380: der Name des Kindes ist Pflicht. Leer ist „Speichern" gesperrt, das Label sagt „(Pflicht)", und Enter schickt
 * nichts – ohne Meldung. Die Stammdaten rufen erst beim Absenden das Netz; darum ein Baustein-Test (frontend/CLAUDE.md).
 */
const KIND = {
  id: 7, name: "Theo", birthYear: 2014, grade: 7, schoolType: "Gymnasium", gender: "None", interests: [], profileNotes: null,
} as unknown as ChildResponse;

const absatz = (anfang: string) => (_: string, el: Element | null) => el?.tagName === "P" && (el.textContent ?? "").includes(anfang);

const zeige = () => render(<MemoryRouter><CoreDataSection child={KIND} onSaved={() => {}} /></MemoryRouter>);

describe("Kind-Stammdaten – Pflichtfeld Name (B-380)", () => {
  afterEach(() => vi.restoreAllMocks());

  // AK 1. Rot, wenn am Knopf das `|| !form.name.trim()` fehlt.
  it("sperrt „Speichern“ bei leerem Namen", () => {
    zeige();
    const knopf = screen.getByRole("button", { name: "Speichern" }) as HTMLButtonElement;
    expect(knopf.disabled).toBe(false);
    fireEvent.change(screen.getByLabelText("Name (Pflicht)"), { target: { value: "  " } });
    expect(knopf.disabled).toBe(true);
  });

  // AK 1. Rot, wenn die `fail`-Zeile zurückkommt („Der Name darf nicht leer sein.") oder trotzdem gespeichert wird.
  it("schickt nach Enter mit leerem Namen nichts und meldet nichts", () => {
    const speichern = vi.spyOn(api, "updateChild");
    const { container } = zeige();
    fireEvent.change(screen.getByLabelText("Name (Pflicht)"), { target: { value: "" } });
    fireEvent.submit(container.querySelector("form")!);
    expect(speichern).not.toHaveBeenCalled();
    expect(screen.queryByText(/darf nicht leer/)).toBeNull();
  });

  // AK 3. Die PIN-Regel ist keine Pflichtfeld-Prüfung und meldet weiter nach dem Klick. Rot, wenn sie mit verschwand.
  it("meldet eine zu kurze PIN weiter nach dem Absenden", () => {
    const speichern = vi.spyOn(api, "updateChild");
    zeige();
    fireEvent.change(screen.getByLabelText(/^PIN/), { target: { value: "12" } });
    fireEvent.click(screen.getByRole("button", { name: "Speichern" }));
    expect(screen.getAllByRole("status").some((st) => /PIN/.test(st.textContent ?? ""))).toBe(true);
    expect(speichern).not.toHaveBeenCalled();
  });
});

/*
 * B-955: ein Wort, eine Zahl. „Münzen heute“ ist die Summe aller Münzen des Tages – auf der Startseite und als Kopfzahl im
 * Kind-Hub, aus demselben Tagesüberblick; die Abschnitte zählen nur ihren Teil und sagen das im Namen.
 */
describe("Kind-Hub – Münzen-Begriffe (B-955)", () => {
  afterEach(() => vi.restoreAllMocks());

  const tagesueberblick = (): ChildrenDashboard => ({
    date: "2026-12-03",
    children: [
      { childId: 6, name: "Theodor", activePlans: 1, goalsTotal: 2, goalsMet: 2, coinsToday: 40, dutyDone: true, practiced: true, answersToday: 9,
        dailyGoalsTotal: 2, dailyGoalsMet: 2, weeklyGoalsTotal: 0, weeklyGoalsMet: 0, madeGoodCoins: 0 },
      { childId: 7, name: "Theo", activePlans: 1, goalsTotal: 2, goalsMet: 1, coinsToday: 12, dutyDone: false, practiced: true, answersToday: 4,
        dailyGoalsTotal: 2, dailyGoalsMet: 1, weeklyGoalsTotal: 0, weeklyGoalsMet: 0, madeGoodCoins: 0 },
    ],
  });

  // AK 1. Rot, wenn die Kopfzahl fehlt, anders heißt oder die Zahl eines anderen Kindes zeigt (erste Zeile statt dieses Kindes).
  it("zeigt die Tagessumme dieses Kindes als „Münzen heute“", async () => {
    vi.spyOn(api, "childrenDaily").mockResolvedValue(tagesueberblick());
    render(<AuthProvider><Kopf childId={7} /></AuthProvider>);
    expect(await screen.findByText("Münzen heute: 12")).toBeTruthy();
    expect(screen.queryByText("Münzen heute: 40")).toBeNull();
  });

  // AK 1. Rot, wenn ein gescheiterter Abruf still bliebe statt mit „Erneut laden“ zu melden, was fehlt (B-183).
  it("meldet einen gescheiterten Abruf mit dem Weg zurück", async () => {
    vi.spyOn(api, "childrenDaily").mockRejectedValue(new Error("offline"));
    render(<AuthProvider><Kopf childId={7} /></AuthProvider>);
    expect(await screen.findByText(/Die Münzen von heute konnten nicht geladen werden/)).toBeTruthy();
    expect(screen.getByRole("button", { name: "Erneut laden" })).toBeTruthy();
  });

  // Beide Teile des Hooks an einer Stelle – im Kind-Hub stehen sie in und unter der Kopfzeile.
  function Kopf({ childId }: { childId: number }) {
    const { pill, ausfall } = useMuenzenHeute(childId);
    return <>{pill}{ausfall}</>;
  }

  // AK 2. Rot, wenn der Bonus-Abschnitt wieder „Heute verdient“ sagt – dasselbe Wort wie die Tagessumme anderswo.
  it("nennt die Bonus-Zahl „Bonus-Münzen heute“", async () => {
    vi.spyOn(api, "extraTraining").mockResolvedValue({ coinsToday: 3, dailyCoinCap: 10, exercises: [] } as unknown as ExtraTrainingOverview);
    render(<AuthProvider><BonusSection child={{ ...KIND, bonusDailyCoinCap: 10 } as ChildResponse} onSaved={() => {}} /></AuthProvider>);
    expect(await screen.findByText(absatz("Bonus-Münzen heute: 3 von 10 🪙"))).toBeTruthy();
    expect(screen.queryByText(absatz("Heute verdient"))).toBeNull();
  });

  // AK 2. Rot, wenn der Türme-Abschnitt wieder „Münzen heute“ für seine Spiel-Münzen sagt.
  it("nennt die Spiel-Zahl „Spiel-Münzen heute“", async () => {
    vi.spyOn(api, "towerGame").mockResolvedValue(
      { playedSecondsToday: 0, limitSeconds: 1800, coinsToday: 2, dailyCoinCap: 20 } as unknown as TowerGameOverview);
    render(<AuthProvider><TowerGameSection child={KIND} onSaved={() => {}} /></AuthProvider>);
    const zeile = await screen.findByText(absatz("Heute gespielt"));
    expect(zeile.textContent).toContain("· Spiel-Münzen heute: 2 von 20 🪙");
    expect(zeile.textContent).not.toContain("· Münzen heute");
  });
});

/*
 * B-5212: Mindestlernzeit je Kind. Beide Werte gehen als Ganzes per PUT; „Auf Vorgabe zurück“ schickt zweimal null.
 */
describe("Kind-Einstellungen – Mindestlernzeit (B-5212)", () => {
  afterEach(() => vi.restoreAllMocks());

  const stand = (over: Partial<StudyTimeResponse> = {}): StudyTimeResponse =>
    ({ day: "2026-12-16", requiredMinutes: 30, penaltyCoins: 5, doneSeconds: 600, remainingSeconds: 1200, met: false, ...over });
  const zeigeZeit = () => render(<AuthProvider><StudyTimeSection child={KIND} /></AuthProvider>);

  // Rot, wenn die Felder nicht aus dem Serverstand befüllt werden oder der heutige Stand fehlt.
  it("zeigt Serverstand und geltende Werte", async () => {
    vi.spyOn(api, "studyTime").mockResolvedValue(stand());
    zeigeZeit();
    expect(await screen.findByText(absatz("Heute geübt"))).toBeTruthy();
    expect((screen.getByLabelText("Minuten je Tag") as HTMLInputElement).value).toBe("30");
    expect((screen.getByLabelText("Malus je verpasstem Tag (Münzen)") as HTMLInputElement).value).toBe("5");
  });

  // Rot, wenn nur das geänderte Feld geschickt wird (PUT ersetzt beide als Ganzes) oder 0 zu null wird.
  it("schickt beide Werte, auch eine 0 als Minuten, per PUT", async () => {
    vi.spyOn(api, "studyTime").mockResolvedValue(stand());
    const setzen = vi.spyOn(api, "setStudyTime").mockResolvedValue(stand({ requiredMinutes: 0 }));
    zeigeZeit();
    const feld = await screen.findByLabelText("Minuten je Tag");
    await vi.waitFor(() => expect((feld as HTMLInputElement).value).toBe("30"));
    fireEvent.change(feld, { target: { value: "0" } });
    fireEvent.click(screen.getByRole("button", { name: "Speichern" }));
    await vi.waitFor(() => expect(setzen).toHaveBeenCalledWith(7, { dailyMinutes: 0, penaltyCoins: 5 }));
  });

  // Rot, wenn „Auf Vorgabe zurück“ die aktuellen Zahlen statt null schickt (dann bliebe der Wert festgeschrieben).
  it("setzt mit „Auf Vorgabe zurück“ beide Werte auf null", async () => {
    vi.spyOn(api, "studyTime").mockResolvedValue(stand({ requiredMinutes: 45 }));
    const setzen = vi.spyOn(api, "setStudyTime").mockResolvedValue(stand());
    zeigeZeit();
    await screen.findByText(absatz("Heute geübt"));
    fireEvent.click(screen.getByRole("button", { name: "Auf Vorgabe zurück" }));
    await vi.waitFor(() => expect(setzen).toHaveBeenCalledWith(7, { dailyMinutes: null, penaltyCoins: null }));
  });

  // Rot, wenn die Münz-Obergrenze 1000 fehlt oder ein unveränderter Stand speicherbar bleibt.
  it("sperrt „Speichern“ über 1000 Münzen und ohne Änderung", async () => {
    vi.spyOn(api, "studyTime").mockResolvedValue(stand());
    zeigeZeit();
    const feld = await screen.findByLabelText("Malus je verpasstem Tag (Münzen)");
    await vi.waitFor(() => expect((feld as HTMLInputElement).value).toBe("5"));
    const knopf = screen.getByRole("button", { name: "Speichern" }) as HTMLButtonElement;
    expect(knopf.disabled).toBe(true);
    fireEvent.change(feld, { target: { value: "1001" } });
    expect(knopf.disabled).toBe(true);
    fireEvent.change(feld, { target: { value: "6" } });
    expect(knopf.disabled).toBe(false);
  });

  // Rot, wenn die Obergrenze 600 nicht geprüft wird und der Server erst mit 400 antwortet.
  it("sperrt „Speichern“ über 600 Minuten", async () => {
    vi.spyOn(api, "studyTime").mockResolvedValue(stand());
    zeigeZeit();
    const feld = await screen.findByLabelText("Minuten je Tag");
    await vi.waitFor(() => expect((feld as HTMLInputElement).value).toBe("30"));
    fireEvent.change(feld, { target: { value: "601" } });
    expect((screen.getByRole("button", { name: "Speichern" }) as HTMLButtonElement).disabled).toBe(true);
  });
});
