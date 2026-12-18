import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiError, api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { ChildResponse, DailyPlan } from "../lib/types";
import { LeitplankenSection } from "./ChildCarePanels";
import { TagesplanerSection, auftragText, dazugelegtVon, dosisText, planWirkung, planerSchalterHinweis, spaetFrage, sperrGrund, stichtagBestaetigt } from "./Tagesplaene";
import { heuteImLerntag } from "../lib/datum";
import type { DailyTaskCandidates } from "../lib/types";

/*
 * B-734: der Tagesplaner im Vater-Web. Geplant wird am Server; hier steht, dass der Schalter nur mit Leitplanken schaltet,
 * jeder Plan seine Begründung je Aufgabe zeigt und ein Schattenplan nie als wirksam beschriftet ist (AK 11).
 */
const gesetzt = { dailyTasksMin: 1, dailyTasksMax: 4, dailyNewWordsMin: 2, dailyNewWordsMax: 6, penaltyCoinsPerMissedTask: 0 };

const kind = (extra: Partial<ChildResponse> = {}): ChildResponse => ({
  id: 4, name: "Friedrich", birthYear: null, grade: 7, schoolType: "Gymnasium", gender: "Male", interests: [],
  profileNotes: null, allowedContentRating: "Everyone", createdAt: "2026-11-01T00:00:00Z", coins: 0, gems: 0,
  bonusDailyCoinCap: null, towerGameMinutesPerDay: null, homeworkCoins: null, homeworkPenaltyCoins: null,
  dailyTasksMin: null, dailyTasksMax: null, dailyNewWordsMin: null, dailyNewWordsMax: null, penaltyCoinsPerMissedTask: null,
  plannerMode: "Off", plannerSince: null,
  ...extra,
} as ChildResponse);

const plan: DailyPlan = {
  day: "2026-11-30", createdAt: "2026-11-30T05:00:00Z", mode: "Shadow", newWordsBudget: 2,
  warnings: ["Nur 1 Positionen in den aktiven Plänen – weniger als der Boden von 2 Aufgaben."],
  tasks: [{
    planPositionId: 7, exerciseId: 9, exerciseTitle: "Unité 5", subjectId: 1, subjectName: "Französisch", order: 1,
    dueReviews: 3, newWords: 2, stage: null, reason: "3 fällige Wiederholungen; 2 neue Karten (Boden 2, noch kein Tempo)",
    id: 11, struckAt: null, strikable: false, addedByAdultId: null, addedByName: null, addedByYou: false,
  }],
};

describe("Tagesplaner (B-734 AK 11)", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn der Schalter ohne alle vier Grenzen schalten ließe – der Server lehnte dann mit 400 ab.
  it("verlangt alle vier Leitplanken vor dem Einschalten", () => {
    expect(planerSchalterHinweis(kind(gesetzt))).toBeNull();
    expect(planerSchalterHinweis(kind({ ...gesetzt, dailyNewWordsMax: null }))).toMatch(/Leitplanken/);
  });

  // Rot, wenn ein Schattenplan als wirksam oder ohne seinen Modus beschriftet wäre.
  it("nennt einen Schattenplan nie wirksam", () => {
    const text = planWirkung(plan, "Friedrich");
    expect(text).toContain("wirkt nicht auf Pflicht, Malus und die App von Friedrich");
    expect(text).not.toMatch(/wirksam/);
  });

  // Rot, wenn der Knopf ohne Leitplanken aktiv wäre oder nach dem Einschalten etwas anderes schickt als den Schattenmodus.
  it("schaltet mit Leitplanken in den Schattenmodus und lädt das Kind neu", async () => {
    const schalten = vi.spyOn(api, "updateChild").mockResolvedValue(kind({ ...gesetzt, plannerMode: "Shadow" }));
    const neuLaden = vi.fn();
    const { rerender } = render(<AuthProvider><TagesplanerSection child={kind()} onSaved={neuLaden} /></AuthProvider>);
    expect((screen.getByRole("button", { name: "Im Schattenmodus einschalten" }) as HTMLButtonElement).disabled).toBe(true);

    rerender(<AuthProvider><TagesplanerSection child={kind(gesetzt)} onSaved={neuLaden} /></AuthProvider>);
    fireEvent.click(screen.getByRole("button", { name: "Im Schattenmodus einschalten" }));
    await act(async () => {});

    expect(schalten).toHaveBeenCalledWith(4, { plannerMode: "Shadow" });
    expect(neuLaden).toHaveBeenCalled();
  });

  // B-1205. Rot, wenn die Bonusrunde des Plans nicht erscheint oder ohne den Zusatz „kostet nichts“ wie eine Aufgabe wirkt.
  it("zeigt die freiwillige Bonusrunde des Plans", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([{
      ...plan, bonus: { planPositionId: 8, exerciseTitle: "Unité 4", reason: "Heute über dem Tagesziel." },
    }]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    render(<AuthProvider>
      <TagesplanerSection child={kind({ ...gesetzt, plannerMode: "Shadow", plannerSince: "2026-11-25" })} onSaved={vi.fn()} />
    </AuthProvider>);
    expect((await screen.findByText(/Bonusrunde/)).textContent).toContain("freiwillig, kostet nichts): Unité 4 – Heute über dem Tagesziel.");
  });

  // Rot, wenn eine Aufgabe ohne ihre Begründung erscheint, die Warnung fehlt oder die Tage ohne Plan nicht gemeldet werden.
  it("zeigt je Aufgabe die Begründung und meldet Tage ohne Plan", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([plan]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue(["2026-11-27"]);
    render(<AuthProvider>
      <TagesplanerSection child={kind({ ...gesetzt, plannerMode: "Shadow", plannerSince: "2026-11-25" })} onSaved={vi.fn()} />
    </AuthProvider>);

    const zeile = await screen.findByRole("row", { name: /Unité 5/ });
    expect(zeile.textContent).toContain("3 fällige Wiederholungen; 2 neue Karten (Boden 2, noch kein Tempo)");
    expect(screen.getByText(/Schattenplan – wirkt nicht/)).toBeTruthy();
    expect(screen.getByText(/weniger als der Boden von 2 Aufgaben/)).toBeTruthy();
    expect((await screen.findByText(/Ohne Plan/)).textContent).toMatch(/27\.11\.2026.*zählen wie eine Pause/);
  });

  // Review-Fund: nach dem Einschalten trug `useAsync` noch das Ergebnis des ausgeschalteten Stands. Rot, wenn der
  // ausgeschaltete Stand „leer“ statt „nichts geladen“ liefert: dann erscheint „Noch kein Plan“, während der Server den
  // heutigen Plan erst anlegt (und bliebe bei einem Ladefehler stehen).
  it("sagt nach dem Einschalten nicht „Noch kein Plan“ aus dem alten Stand", async () => {
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childDailyPlans").mockReturnValue(new Promise<DailyPlan[]>(() => {}));
    const { rerender } = render(<AuthProvider><TagesplanerSection child={kind(gesetzt)} onSaved={vi.fn()} /></AuthProvider>);
    await act(async () => {});

    rerender(<AuthProvider><TagesplanerSection child={kind({ ...gesetzt, plannerMode: "Shadow" })} onSaved={vi.fn()} /></AuthProvider>);
    await act(async () => {});
    expect(screen.queryByText(/Noch kein Plan/)).toBeNull();
    expect(screen.getByText("Lade…")).toBeTruthy();

  });

  // Rot, wenn „Leitplanken entfernen“ bei laufendem Planer klickbar bliebe – der Server lehnte mit 400 ab.
  it("sperrt das Entfernen der Leitplanken, solange der Planer läuft", () => {
    render(<LeitplankenSection child={kind({ ...gesetzt, plannerMode: "Shadow" })} onSaved={vi.fn()} />);

    expect((screen.getByRole("button", { name: "Leitplanken entfernen" }) as HTMLButtonElement).disabled).toBe(true);
    expect(screen.getByText(/erst den Planer ausschalten/)).toBeTruthy();
  });
});

describe("Stichtag (B-737 AK 8)", () => {
  afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });
  const schatten = () => kind({ ...gesetzt, plannerMode: "Shadow", plannerSince: "2026-11-25" });
  const ergebnis = {
    mode: "Enforced" as const, plannerSince: "2026-11-30", studyPlans: 2, planPositions: 7, practiceSessions: 9, testAttempts: 3,
    itemProgress: 40, itemReviewEvents: 120, dailyPlans: 5, dailyEvaluations: 4,
  };

  // Rot, wenn die Freigabe einen anderen Namen durchließe oder Groß-/Kleinschreibung und Rand-Leerzeichen anders als der Server zählte.
  it("gibt den Stichtag nur mit dem Namen des Kindes frei", () => {
    expect(stichtagBestaetigt(schatten(), "Friedrich")).toBe(true);
    expect(stichtagBestaetigt(schatten(), "  friedrich ")).toBe(true);
    expect(stichtagBestaetigt(schatten(), "Friedric")).toBe(false);
    expect(stichtagBestaetigt(schatten(), "")).toBe(false);
  });

  // Rot, wenn der Knopf ohne Namen klickbar wäre, nach der Rückfrage nicht den eingetippten Namen schickte oder das Kind nicht
  // neu lädt – dann stünde der Modus nicht vom Server da.
  it("sperrt den Knopf bis zum Namen, fragt nach und lädt das Kind neu", async () => {
    const plaene = vi.spyOn(api, "childDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    const setzen = vi.spyOn(api, "plannerCutoff").mockResolvedValue(ergebnis);
    const frage = vi.fn(() => true);
    vi.stubGlobal("confirm", frage);
    const neuLaden = vi.fn();
    const { rerender } = render(<AuthProvider><TagesplanerSection child={schatten()} onSaved={neuLaden} /></AuthProvider>);

    const knopf = screen.getByRole("button", { name: "Stichtag setzen" }) as HTMLButtonElement;
    expect(knopf.disabled).toBe(true);
    expect(screen.getByText(/kein Zurück außer der Datensicherung/)).toBeTruthy();
    fireEvent.change(screen.getByLabelText(/Namen „Friedrich“ eintippen/), { target: { value: "friedrich" } });
    expect(knopf.disabled).toBe(false);
    fireEvent.click(knopf);
    await act(async () => {});

    expect(frage).toHaveBeenCalled();
    expect(setzen).toHaveBeenCalledWith(4, "friedrich");
    expect(neuLaden).toHaveBeenCalled();
    expect(screen.getByText(/Stichtag gesetzt – der Tagesplaner ist wirksam\. Gelöscht: 2 Pläne mit 7 Positionen/)).toBeTruthy();

    // Das neu geladene Kind ist scharf: der Schritt verschwindet, die Meldung bleibt, und die gelöschten Tagespläne werden neu
    // gelesen. Rot, wenn die Meldung am Schritt hinge oder die Liste nur am Ein/Aus-Schalter neu lüde.
    const geladen = plaene.mock.calls.length;
    rerender(<AuthProvider><TagesplanerSection child={kind({ ...gesetzt, plannerMode: "Enforced", plannerSince: "2026-11-30" })} onSaved={neuLaden} /></AuthProvider>);
    await act(async () => {});
    expect(screen.queryByRole("button", { name: "Stichtag setzen" })).toBeNull();
    expect(screen.getByText(/Stichtag gesetzt – der Tagesplaner ist wirksam/)).toBeTruthy();
    expect(plaene.mock.calls.length).toBeGreaterThan(geladen);
  });

  // Rot, wenn ein abgelehnter Stichtag still bliebe oder das Kind trotzdem neu lüde, als wäre er gesetzt.
  it("meldet einen abgelehnten Stichtag und lädt nichts neu", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "plannerCutoff").mockRejectedValue(new ApiError(409, "The cutoff day is set.", "trace-1", "planner_already_live"));
    vi.stubGlobal("confirm", () => true);
    const neuLaden = vi.fn();
    render(<AuthProvider><TagesplanerSection child={schatten()} onSaved={neuLaden} /></AuthProvider>);

    fireEvent.change(screen.getByLabelText(/Namen „Friedrich“ eintippen/), { target: { value: "Friedrich" } });
    fireEvent.click(screen.getByRole("button", { name: "Stichtag setzen" }));
    await act(async () => {});

    expect(screen.getByText(/Der Stichtag ist schon gesetzt/)).toBeTruthy();
    expect(neuLaden).not.toHaveBeenCalled();
  });

  // Rot, wenn ein „Abbrechen“ in der Rückfrage den Stichtag trotzdem setzte.
  it("setzt nach „Abbrechen“ nichts", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    const setzen = vi.spyOn(api, "plannerCutoff").mockResolvedValue(ergebnis);
    vi.stubGlobal("confirm", () => false);
    render(<AuthProvider><TagesplanerSection child={schatten()} onSaved={vi.fn()} /></AuthProvider>);

    fireEvent.change(screen.getByLabelText(/Namen „Friedrich“ eintippen/), { target: { value: "Friedrich" } });
    fireEvent.click(screen.getByRole("button", { name: "Stichtag setzen" }));
    await act(async () => {});

    expect(setzen).not.toHaveBeenCalled();
  });

  // Rot, wenn der Schritt ausgeschaltet oder nach dem Stichtag noch angeboten würde (der Server antwortete dann 400 bzw. 409)
  // oder nach dem Stichtag der Ausschalter stünde.
  it("bietet den Stichtag nur im Schattenmodus an", () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    const { rerender } = render(<AuthProvider><TagesplanerSection child={kind(gesetzt)} onSaved={vi.fn()} /></AuthProvider>);
    expect(screen.queryByRole("button", { name: "Stichtag setzen" })).toBeNull();
    rerender(<AuthProvider><TagesplanerSection child={kind({ ...gesetzt, plannerMode: "Enforced" })} onSaved={vi.fn()} /></AuthProvider>);
    expect(screen.queryByRole("button", { name: "Stichtag setzen" })).toBeNull();
    // Nach dem Stichtag lehnt der Server das Ausschalten ab (409) – die Fläche bietet es nicht an und sagt warum.
    expect(screen.queryByRole("button", { name: "Tagesplaner ausschalten" })).toBeNull();
    expect(screen.getByText(/lässt sich nicht mehr ausschalten/)).toBeTruthy();
  });
});

describe("Streichen einer Tagesaufgabe (B-1203 AK 6)", () => {
  afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });
  const aufgabe = (id: number, titel: string, extra: Partial<DailyPlan["tasks"][number]> = {}): DailyPlan["tasks"][number] => ({
    // Rang und Id bewusst verschieden: ein Streichen über `order` statt `id` fiele sonst nicht auf.
    ...plan.tasks[0], id, order: id + 100, exerciseTitle: titel, ...extra,
  });
  const heute: DailyPlan = {
    ...plan, mode: "Enforced",
    tasks: [aufgabe(1, "Offen", { strikable: true }), aufgabe(2, "Angefangen"), aufgabe(3, "Weg", { struckAt: "2026-11-30T08:15:00Z" })],
  };
  const scharf = () => kind({ ...gesetzt, plannerMode: "Enforced", plannerSince: "2026-11-25" });

  // Rot, wenn eine angefangene oder gestrichene Aufgabe einen Streich-Knopf bekäme (der Server lehnte mit 409 ab) oder der Vermerk fehlte.
  it("bietet Streichen nur an, wo der Server es erlaubt, und zeigt den Vermerk", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([heute]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);

    const offen = await screen.findByRole("row", { name: /Offen/ });
    expect(offen.querySelector("button")?.textContent).toBe("Streichen");
    // Der Knopfname trägt die Übung, sonst hört ein Screenreader in jeder Zeile nur „Streichen“.
    expect(screen.getByRole("button", { name: "„Offen“ streichen" })).toBeTruthy();
    expect(screen.getByRole("row", { name: /Angefangen/ }).querySelector("button")).toBeNull();
    const weg = screen.getByRole("row", { name: /Weg/ });
    expect(weg.querySelector("button")).toBeNull();
    expect(weg.textContent).toMatch(/gestrichen am 30\.11\.2026/);
  });

  // Rot, wenn Streichen ohne Rückfrage liefe, eine andere Aufgabe träfe oder die Liste danach nicht neu läse.
  it("fragt nach, streicht die Aufgabe und liest den Plan neu", async () => {
    const liste = vi.spyOn(api, "childDailyPlans").mockResolvedValue([heute]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    const streichen = vi.spyOn(api, "strikeDailyTask").mockResolvedValue(undefined);
    const frage = vi.fn(() => true);
    vi.stubGlobal("confirm", frage);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);

    const knopf = (await screen.findByRole("row", { name: /Offen/ })).querySelector("button")!;
    const gelesen = liste.mock.calls.length;
    fireEvent.click(knopf);
    await act(async () => {});

    expect(frage).toHaveBeenCalled();
    expect(streichen).toHaveBeenCalledWith(4, 1);
    expect(liste.mock.calls.length).toBeGreaterThan(gelesen);
    expect(screen.getByText("„Offen“ gestrichen.")).toBeTruthy();
  });

  // Rot, wenn die Liste nur nach Erfolg neu läse: nach einem 409 bliebe der Streich-Knopf an einer inzwischen begonnenen Aufgabe stehen.
  it("liest den Plan auch nach einer Ablehnung neu", async () => {
    const liste = vi.spyOn(api, "childDailyPlans").mockResolvedValue([heute]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "strikeDailyTask").mockRejectedValue(new ApiError(409, "The task has been started.", "trace-2", "task_started"));
    vi.stubGlobal("confirm", () => true);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);

    const knopf = await screen.findByRole("button", { name: "„Offen“ streichen" });
    const gelesen = liste.mock.calls.length;
    fireEvent.click(knopf);
    await act(async () => {});
    expect(liste.mock.calls.length).toBeGreaterThan(gelesen);
  });

  // Rot, wenn ein „Abbrechen“ trotzdem striche.
  it("streicht nach „Abbrechen“ nichts", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([heute]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    const streichen = vi.spyOn(api, "strikeDailyTask").mockResolvedValue(undefined);
    vi.stubGlobal("confirm", () => false);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);

    fireEvent.click((await screen.findByRole("row", { name: /Offen/ })).querySelector("button")!);
    await act(async () => {});
    expect(streichen).not.toHaveBeenCalled();
  });
});

describe("Eigene Aufgabe dazulegen (B-1204 AK 9)", () => {
  afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });
  const heute: DailyPlan = { ...plan, day: heuteImLerntag(), mode: "Enforced", tasks: [{ ...plan.tasks[0], strikable: true }] };
  const scharf = () => kind({ ...gesetzt, plannerMode: "Enforced", plannerSince: "2026-11-25" });
  const vorschau = (extra: Partial<DailyTaskCandidates> = {}): DailyTaskCandidates => ({
    day: heuteImLerntag(), newWordsLeft: 0, confirmLate: false, hoursLeft: 9, penaltyCoins: 5,
    positions: [
      { planPositionId: 7, exerciseId: 9, exerciseTitle: "Unité 5", subjectId: 1, subjectName: "Französisch", dueReviews: 3,
        newWords: 0, selectable: false, blocked: "task_exists_for_position" },
      { planPositionId: 8, exerciseId: 10, exerciseTitle: "Unit 2", subjectId: 2, subjectName: "Englisch", dueReviews: 3,
        newWords: 0, selectable: true, blocked: null },
      { planPositionId: 9, exerciseId: 11, exerciseTitle: "Lektion 4", subjectId: 3, subjectName: "Latein", dueReviews: 0,
        newWords: 0, selectable: false, blocked: "task_has_nothing_to_do" },
    ],
    ...extra,
  });
  const neu: DailyPlan["tasks"][number] = {
    ...plan.tasks[0], id: 12, planPositionId: 8, order: 2, exerciseTitle: "Unit 2", addedByAdultId: 1, addedByName: "Papa", addedByYou: true,
  };

  async function oeffnen(v: DailyTaskCandidates) {
    const liste = vi.spyOn(api, "childDailyPlans").mockResolvedValue([heute]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    const lesen = vi.spyOn(api, "dailyTaskCandidates").mockResolvedValue(v);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);
    fireEvent.click(await screen.findByRole("button", { name: "Eigene Aufgabe dazulegen" }));
    await act(async () => {});
    return { liste, lesen };
  }

  // Rot, wenn die Vorschau die Dosis falsch zählt, eine wortlose Position als „0 neu“ wie „nichts“ liest (B-1820) oder ein Code
  // ohne Satz durchrutscht.
  it("beschreibt Dosis, Sperrgrund und Vermerk in Worten", () => {
    expect(dosisText({ dueReviews: 3, newWords: 0, selectable: true })).toBe("3 Wiederholungen, 0 neu");
    expect(dosisText({ dueReviews: 1, newWords: 2, selectable: true })).toBe("1 Wiederholung, 2 neu");
    expect(sperrGrund("task_exists_for_position")).toMatch(/schon eine Aufgabe/);
    expect(dosisText({ dueReviews: 0, newWords: 0, selectable: true })).toBe("üben, nichts fällig, nichts neu");
    expect(dosisText({ dueReviews: 0, newWords: 0, selectable: false })).toBe("nichts fällig, nichts neu");
    expect(sperrGrund("task_has_nothing_to_do")).toBe("noch kein Wort eingeführt, und heute ist keine neue Karte mehr frei");
    expect(dazugelegtVon({ addedByAdultId: null, addedByName: null, addedByYou: false })).toBeNull();
    expect(dazugelegtVon({ addedByAdultId: 1, addedByName: "Papa", addedByYou: true })).toBe("von dir dazugelegt");
    expect(dazugelegtVon({ addedByAdultId: 5, addedByName: "Mama", addedByYou: false })).toBe("von Mama dazugelegt");
  });

  // Rot, wenn die Spätfrage Restzeit oder Malus wegließe oder einen Malus nennt, wo keiner gilt.
  it("nennt in der Spätfrage Restzeit und Malus", () => {
    const text = spaetFrage({ hoursLeft: 4, penaltyCoins: 5 }, "Friedrich", "Unit 2");
    expect(text).toContain("noch 4 Stunden");
    expect(text).toContain("5 Münzen");
    expect(spaetFrage({ hoursLeft: 1, penaltyCoins: 0 }, "Friedrich", "Unit 2")).toMatch(/noch 1 Stunde\b.*keinen Malus/);
  });

  // Rot, wenn eine gesperrte Position wählbar wäre oder der Knopf ohne Wahl schickte.
  it("graut gesperrte Positionen aus und schickt nur eine wählbare", async () => {
    await oeffnen(vorschau());
    const radios = screen.getAllByRole("radio") as HTMLInputElement[];
    expect(radios.map((r) => r.disabled)).toEqual([true, false, true]);
    expect(screen.getByText(/Unité 5 – 3 Wiederholungen, 0 neu/).textContent).toMatch(/schon eine Aufgabe/);
    // B-1820: die abgelehnte leere Zeile sagt nicht „üben“ neben ihrem Grund.
    expect(screen.getByText(/Lektion 4 – /).textContent).toBe(
      "Latein: Lektion 4 – nichts fällig, nichts neu (noch kein Wort eingeführt, und heute ist keine neue Karte mehr frei)");
    const knopf = screen.getByRole("button", { name: "Zum heutigen Plan dazulegen" }) as HTMLButtonElement;
    expect(knopf.disabled).toBe(true);
    fireEvent.click(radios[1]);
    expect(knopf.disabled).toBe(false);
  });

  // Rot, wenn das Dazulegen eine andere Position schickte, vor 18 Uhr nachfragte oder Plan und Auswahl danach nicht neu läse
  // (gemessen am Angezeigten: nach dem Dazulegen meldet der Server „Unit 2“ gesperrt).
  it("legt die gewählte Position dazu und liest Plan und Auswahl neu", async () => {
    const frage = vi.fn(() => true);
    vi.stubGlobal("confirm", frage);
    const { liste, lesen } = await oeffnen(vorschau());
    const danach = vorschau();
    danach.positions[1] = { ...danach.positions[1], selectable: false, blocked: "task_exists_for_position" };
    lesen.mockResolvedValue(danach);
    const dazu = vi.spyOn(api, "addDailyTask").mockResolvedValue(neu);
    fireEvent.click(screen.getAllByRole("radio")[1]);
    const gelesenPlan = liste.mock.calls.length;
    fireEvent.click(screen.getByRole("button", { name: "Zum heutigen Plan dazulegen" }));
    await act(async () => {});
    expect(frage).not.toHaveBeenCalled();
    expect(dazu).toHaveBeenCalledWith(4, 8);
    expect(liste.mock.calls.length).toBeGreaterThan(gelesenPlan);
    expect((screen.getAllByRole("radio")[1] as HTMLInputElement).disabled).toBe(true);
    expect(screen.getByText("„Unit 2“ dazugelegt.")).toBeTruthy();
  });

  // Rot, wenn die Auswahl nach einem Streichen daneben veraltet bliebe: das „Streichen und wieder dazulegen“ (Entscheidung 5)
  // wäre dann bis zum Neuöffnen gesperrt.
  it("gibt eine gestrichene Position in der offenen Auswahl frei", async () => {
    vi.stubGlobal("confirm", () => true);
    const gestrichen: DailyPlan = { ...heute, tasks: [{ ...heute.tasks[0], struckAt: "2026-12-12T10:00:00Z", strikable: false }] };
    vi.spyOn(api, "childDailyPlans").mockResolvedValueOnce([heute]).mockResolvedValue([gestrichen]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    const frei = vorschau();
    frei.positions[0] = { ...frei.positions[0], selectable: true, blocked: null };
    vi.spyOn(api, "dailyTaskCandidates").mockResolvedValueOnce(vorschau()).mockResolvedValue(frei);
    vi.spyOn(api, "strikeDailyTask").mockResolvedValue(undefined);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);
    fireEvent.click(await screen.findByRole("button", { name: "Eigene Aufgabe dazulegen" }));
    await act(async () => {});
    expect((screen.getAllByRole("radio")[0] as HTMLInputElement).disabled).toBe(true);

    fireEvent.click(screen.getByRole("button", { name: "„Unité 5“ streichen" }));
    await act(async () => {});
    await act(async () => {});
    expect((screen.getAllByRole("radio")[0] as HTMLInputElement).disabled).toBe(false);
  });

  // Rot, wenn ab 18 Uhr nicht nachgefragt würde, die Frage den Stand vom Öffnen des Panels läse (geöffnet 17:55, geklickt
  // 18:05) oder ein „Abbrechen“ trotzdem dazulegte.
  it("fragt ab 18 Uhr nach und legt nach Abbrechen nichts dazu", async () => {
    const frage = vi.fn(() => false);
    vi.stubGlobal("confirm", frage);
    const { lesen } = await oeffnen(vorschau());
    lesen.mockResolvedValue(vorschau({ confirmLate: true, hoursLeft: 3 }));
    const dazu = vi.spyOn(api, "addDailyTask").mockResolvedValue(neu);
    fireEvent.click(screen.getAllByRole("radio")[1]);
    fireEvent.click(screen.getByRole("button", { name: "Zum heutigen Plan dazulegen" }));
    await act(async () => {});
    expect(frage).toHaveBeenCalledWith(expect.stringContaining("noch 3 Stunden"));
    expect(dazu).not.toHaveBeenCalled();
  });

  // Rot, wenn die Tabelle den Vermerk der dazugelegten Aufgabe nicht zeigte.
  it("zeigt in der Liste, wer dazugelegt hat", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([{ ...heute, tasks: [heute.tasks[0], { ...neu, addedByYou: false, addedByName: "Mama" }] }]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);
    expect((await screen.findByRole("row", { name: /Unit 2/ })).textContent).toMatch(/von Mama dazugelegt/);
  });

  // Rot, wenn das Panel an einem Plan stünde, zu dem der Server nichts annimmt (Schattenplan, anderer Tag).
  it("bietet das Dazulegen nur am heutigen scharfen Plan an", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([{ ...heute, mode: "Shadow" }, { ...heute, day: "2026-11-30" }]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    render(<AuthProvider><TagesplanerSection child={scharf()} onSaved={vi.fn()} /></AuthProvider>);
    await screen.findAllByRole("table");
    expect(screen.queryByRole("button", { name: "Eigene Aufgabe dazulegen" })).toBeNull();
  });
});

describe("Entwurf und Hausaufgaben ohne Übung (B-6200)", () => {
  afterEach(() => vi.restoreAllMocks());

  const rendern = () => render(<AuthProvider>
    <TagesplanerSection child={kind({ ...gesetzt, plannerMode: "Shadow", plannerSince: "2026-11-25" })} onSaved={vi.fn()} />
  </AuthProvider>);

  // Rot, wenn der Entwurf fehlt oder als eingefrorener Plan statt als Entwurf beschriftet ist.
  it("zeigt den Entwurf mit Begründung und nennt ihn Entwurf", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childNextDailyPlan").mockResolvedValue({ ...plan, day: "2026-12-01" });
    vi.spyOn(api, "childHomeworkExerciseRequests").mockResolvedValue([]);
    rendern();
    expect(await screen.findByRole("heading", { name: "Entwurf für 01.12.2026" })).toBeTruthy();
    expect(screen.getByText(/Noch kein Plan: so käme der Tag/)).toBeTruthy();
    expect(screen.getByRole("list", { name: /Aufgaben im Entwurf/ }).textContent).toContain("3 fällige Wiederholungen");
  });

  // Rot, wenn ein 204 (kein Entwurf) eine leere Karte oder einen Fehler zeigt.
  it("zeigt ohne Entwurf und ohne Aufträge nichts davon", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childNextDailyPlan").mockResolvedValue(undefined);
    vi.spyOn(api, "childHomeworkExerciseRequests").mockResolvedValue([]);
    rendern();
    await screen.findByText(/Noch kein Plan – er entsteht/);
    await act(async () => {});
    expect(screen.queryByText(/Entwurf für/)).toBeNull();
    expect(screen.queryByText("Hausaufgaben ohne Übung")).toBeNull();
  });

  // Rot, wenn die Aufträge nicht mit Stoff und Fälligkeit erscheinen.
  it("listet Hausaufgaben ohne Übung mit Stoff und Fälligkeit", async () => {
    vi.spyOn(api, "childDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childMissingDailyPlans").mockResolvedValue([]);
    vi.spyOn(api, "childNextDailyPlan").mockResolvedValue(undefined);
    vi.spyOn(api, "childHomeworkExerciseRequests").mockResolvedValue([
      { homeworkId: 5, seriesUnitId: 2, wordFrom: 3, wordTo: 9, text: "Vokabeln lernen", dueOn: "2026-12-04", subjectId: 1 }]);
    rendern();
    expect((await screen.findByRole("list", { name: "Hausaufgaben ohne Übung" })).textContent)
      .toBe("Vokabeln lernen – Wörter 3–9, fällig am 04.12.2026");
  });

  it("nennt ohne Wortbereich die ganze Unit", () => {
    expect(auftragText({ wordFrom: null, wordTo: null, text: "S. 5", dueOn: "2026-12-04" })).toBe("S. 5 – ganze Unit, fällig am 04.12.2026");
  });
});
