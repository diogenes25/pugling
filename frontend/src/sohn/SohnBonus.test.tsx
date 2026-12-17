import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { DEFAULT_SKIN } from "../lib/skins";
import type { ExtraAnswer, ExtraExercise, ExtraRunResponse, ExtraRunResult, ExtraTrainingOverview } from "../lib/types";

vi.mock("./SohnApp", () => ({
  useSohn: () => ({ childId: 7, skin: DEFAULT_SKIN, refreshWallet: () => {}, celebrate: () => {} }),
}));
vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));

const extraTraining = vi.fn<(childId: number) => Promise<ExtraTrainingOverview>>();
const startExtraRun = vi.fn<(childId: number, exerciseId: number) => Promise<ExtraRunResponse>>();
const startWarmUp = vi.fn<(childId: number, exerciseId: number) => Promise<ExtraRunResponse>>();
const checkWarmUp = vi.fn<(childId: number, exerciseId: number, answers: ExtraAnswer[]) => Promise<ExtraRunResult>>();
const startPlacement = vi.fn<(planId: number, positionId: number) => Promise<ExtraRunResponse>>();
const checkPlacement = vi.fn<(planId: number, positionId: number, answers: ExtraAnswer[]) => Promise<ExtraRunResult>>();
const submitExtraRun = vi.fn<(childId: number, runId: number, answers: ExtraAnswer[]) => Promise<ExtraRunResult>>();
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      ...original.api,
      extraTraining: (childId: number) => extraTraining(childId),
      startExtraRun: (childId: number, exerciseId: number) => startExtraRun(childId, exerciseId),
      startWarmUp: (childId: number, exerciseId: number) => startWarmUp(childId, exerciseId),
      checkWarmUp: (childId: number, exerciseId: number, answers: ExtraAnswer[]) => checkWarmUp(childId, exerciseId, answers),
      startPlacement: (planId: number, positionId: number) => startPlacement(planId, positionId),
      checkPlacement: (planId: number, positionId: number, answers: ExtraAnswer[]) => checkPlacement(planId, positionId, answers),
      submitExtraRun: (childId: number, runId: number, answers: ExtraAnswer[]) => submitExtraRun(childId, runId, answers),
      // B-766: the overview also loads the mixed review's entry; here it has nothing due, so it stays away.
      mixedReview: () => Promise.resolve({ unlocked: true, lockReason: null, outstanding: [], dueCards: 0, roundSize: 10,
        openRunId: null, coinsToday: 0, dailyCoinCap: null }),
    },
  };
});

const { ApiError } = await import("../lib/api");
const { BonusEinstieg, SohnBonus, SohnBonusRun } = await import("./SohnBonus");
const { AnsichtAlsKindProvider } = await import("./AnsichtAlsKind");

afterEach(() => sessionStorage.clear());

const uebung = (over: Partial<ExtraExercise>): ExtraExercise => ({
  exerciseId: 1, title: "Tiere", type: "Vocabulary", unitLabel: "Unit 1", itemCount: 4, repeatable: true,
  completedRuns: 0, done: false, nextForm: "Typed", coinsPerHit: 3, openRunId: null, nextRunPercent: 100, mixedRates: false,
  ownGoalOpen: false,
  ...over,
});

/*
 * B-612 AK 4 – die Sperre nennt die Zielart, an der sie hängt. Rot mit dem festen `bonus.lockedDuty`: dann hieße es auch
 * bei reinen Wochenzielen „Erst die Tagesziele“.
 */
describe("Bonus-Sperre – Zielart (B-612)", () => {
  const gesperrt = async (rewardCadence: ExtraTrainingOverview["rewardCadence"], goalsMissing = 0) => {
    extraTraining.mockResolvedValue({
      unlocked: false, lockReason: "duty_open", outstanding: ["Wörter (Wochenziel) offen"], goalsMissing, coinsToday: 0,
      dailyCoinCap: null, exercises: [], rewardCadence,
    } as ExtraTrainingOverview);
    render(<MemoryRouter><SohnBonus /></MemoryRouter>);
    await screen.findByText("Wörter (Wochenziel) offen");
  };

  it("sagt bei Wochenzielen „Erst die Wochenziele“", async () => {
    await gesperrt("Weekly", 1);
    expect(screen.getByText("Erst die Wochenziele – dann öffnet das Bonus-Training.")).toBeTruthy();
  });

  it("sagt bei Tageszielen weiter „Erst die Tagesziele“", async () => {
    await gesperrt("Daily");
    expect(screen.getByText("Erst die Tagesziele – dann öffnet das Bonus-Training.")).toBeTruthy();
  });

  // B-1562: Tagesziele öffnen ab der Schwelle. Rot, wenn die Sperre `goalsMissing` übergeht (dann „Erst die Tagesziele“,
  // obwohl zwei reichen) oder ihn bei Wochenzielen nennt (oben: Wochen-Fall mit goalsMissing 1).
  it("nennt bei Tageszielen, wie viele bis zur Schwelle fehlen (B-1562)", async () => {
    await gesperrt("Daily", 2);
    expect(screen.getByText("Noch 2 Tagesziele – dann öffnet das Bonus-Training.")).toBeTruthy();
  });
});

const zeige = async (coinsToday: number, dailyCoinCap: number | null) => {
  extraTraining.mockResolvedValue({
    unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday, dailyCoinCap,
    exercises: [
      uebung({ exerciseId: 1, title: "Tiere" }),
      uebung({ exerciseId: 2, title: "Rechnen", type: "Arithmetic", repeatable: false }),
      uebung({ exerciseId: 3, title: "Lücken", type: "Cloze", repeatable: false, openRunId: 9 }),
    ],
  } as ExtraTrainingOverview);
  render(<MemoryRouter><SohnBonus /></MemoryRouter>);
  await screen.findByText("Tiere");
};

/*
 * B-538 AK 6 – der Vorrat zeigt, was der nächste Lauf heute wert ist, und eine Übung, die heute nichts mehr bringt, bietet
 * keinen Start an.
 */
/* B-5203 – die Ansicht als Kind spielt den Bonusbereich: die Übung hat ihren Link und der Bereich keinen „gesperrt“-Satz mehr. */
describe("Bonus-Übersicht – Ansicht als Kind (B-5203)", () => {
  it("bietet das Spielen an und sagt nicht mehr „nicht verfügbar“", async () => {
    // Rot, wenn die Zeile in der Ansicht ihren Spielen-Link verliert oder der alte Sperrsatz wieder unter dem Kopf steht.
    extraTraining.mockResolvedValue({
      unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 0, dailyCoinCap: 90,
      exercises: [uebung({ exerciseId: 1, title: "Tiere" })],
    } as ExtraTrainingOverview);
    render(<AnsichtAlsKindProvider value><MemoryRouter><SohnBonus /></MemoryRouter></AnsichtAlsKindProvider>);
    await screen.findByText("Tiere");

    expect(screen.getByRole("link", { name: "Spielen: Tiere" })).toBeTruthy();
    expect(screen.queryByText("In der Ansicht als Kind nicht verfügbar.")).toBeNull();
  });
});

describe("Bonus-Runde – Ergebnis in der Ansicht als Kind (B-5203)", () => {
  it("nennt die Münzen mit dem Zusatz „zählt nicht“", async () => {
    // Rot, wenn das Ergebnis der Bonus-Runde die Münzen ohne den Zusatz nennt: der Vater hielte sie für gebucht.
    startExtraRun.mockResolvedValue({
      runId: 600, exerciseId: 2, title: "Rechnen", type: "Arithmetic", form: "Typed", stage: 1, typed: true, coinsPerHit: 3,
      runPercent: 100, cards: [{ itemIndex: 0, coinsPerHit: 3, prompt: "1 + 1" }],
    } as unknown as ExtraRunResponse);
    submitExtraRun.mockResolvedValue({
      runId: 600, form: "Typed", total: 1, correct: 1, coinsAwarded: 3, capReached: false, coinsToday: 3, dailyCoinCap: null,
      coinsPerHit: 3, runPercent: 100, coinsEarned: 3, coinsForHits: 3,
      items: [{ itemIndex: 0, prompt: "1 + 1", expected: "2", givenAnswer: "2", wasCorrect: true }],
    } as ExtraRunResult);
    extraTraining.mockResolvedValue({ unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 3, dailyCoinCap: null, exercises: [] } as ExtraTrainingOverview);
    sessionStorage.setItem("pugling.bonus.run.600", JSON.stringify([{ itemIndex: 0, givenAnswer: "2" }]));
    render(
      <AnsichtAlsKindProvider value>
        <MemoryRouter initialEntries={["/sohn/bonus/2"]}>
          <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
        </MemoryRouter>
      </AnsichtAlsKindProvider>,
    );
    await screen.findByText("1 / 1 richtig");
    expect(screen.getByText("+3 🪙 verdient (zählt nicht)")).toBeTruthy();
  });
});

describe("Bonus-Übersicht – Wert des nächsten Laufs (B-538)", () => {
  it("nennt den Prozentwert ab der zweiten Runde und sperrt eine Übung, die heute nichts mehr bringt", async () => {
    // Rot, wenn die Zeile `nextRunPercent` nicht zeigt (dann fehlte „heute noch 50 % wert“), ihn auch bei 100 % zeigte,
    // oder wenn eine erledigte Übung weiter einen Link hätte.
    extraTraining.mockResolvedValue({
      unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 9, dailyCoinCap: 90,
      exercises: [
        uebung({ exerciseId: 1, title: "Tiere" }),
        uebung({ exerciseId: 2, title: "Rechnen", type: "Arithmetic", repeatable: false, nextRunPercent: 50 }),
        uebung({ exerciseId: 3, title: "Lücken", type: "Cloze", repeatable: false, nextRunPercent: 0, done: true }),
      ],
    } as ExtraTrainingOverview);
    render(<MemoryRouter><SohnBonus /></MemoryRouter>);
    await screen.findByText("Tiere");

    expect(screen.getAllByText(/heute noch 50 % wert/)).toHaveLength(1);
    expect(screen.getByRole("link", { name: "Spielen: Rechnen" })).toBeTruthy();
    expect(screen.queryByRole("link", { name: /Lücken/ })).toBeNull();
    expect(screen.getByText(/Für heute geschafft – morgen zählt sie wieder voll/)).toBeTruthy();
    expect(screen.queryByText(/100 % wert/)).toBeNull();
  });

  // Review-Fund. Rot, wenn eine Vokabel-Übung bei 0 % wie eine Übung fester Form gesperrt wird (der Server lässt sie ohne
  // Münzen weiterspielen), oder wenn am vollen Deckel noch ein Prozentwert steht, der dort nichts mehr bedeutet.
  it("lässt Vokabeln bei 0 % weiterspielen und nennt am vollen Deckel keinen Prozentwert", async () => {
    extraTraining.mockResolvedValue({
      unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 90, dailyCoinCap: 90,
      exercises: [
        uebung({ exerciseId: 1, title: "Tiere", nextRunPercent: 0, done: true, completedRuns: 3 }),
        uebung({ exerciseId: 2, title: "Wörter", nextRunPercent: 50 }),
      ],
    } as ExtraTrainingOverview);
    render(<MemoryRouter><SohnBonus /></MemoryRouter>);
    await screen.findByText("Tiere");

    expect(screen.getByRole("link", { name: "Spielen: Tiere" })).toBeTruthy();
    expect(screen.queryByText(/Für heute geschafft/)).toBeNull();
    expect(screen.queryByText(/% wert/)).toBeNull();
  });
});

/*
 * B-538, Review-Fund – die Runde nennt ihren heutigen Wert, nicht den vollen Satz: der Hinweis über den Karten versprach
 * sonst „3 🪙 je Treffer“, während die Abgabe nur die Hälfte bucht.
 */
describe("Bonus-Runde – Hinweis zum Wert", () => {
  const starte = async (runPercent: number) => {
    startExtraRun.mockResolvedValue({
      runId: 50 + runPercent, exerciseId: 2, title: "Rechnen", type: "Arithmetic", form: "Typed", stage: 1, typed: true,
      coinsPerHit: 3, runPercent, cards: [{ itemIndex: 0, coinsPerHit: 3, prompt: "1 + 1" }, { itemIndex: 1, coinsPerHit: 3, prompt: "2 + 2" }],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/2"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("1 + 1");
  };

  // Rot, wenn der Hinweis `runPercent` übergeht (dann stünde der volle Satz da), oder bei 100 % schon von Prozent spricht.
  it("nennt bei halbem Wert den Prozentsatz, bei vollem den Satz je Treffer", async () => {
    await starte(50);
    expect(screen.getByText(/Diese Runde zählt heute 50 %: 3 🪙 je richtige Antwort/)).toBeTruthy();
  });

  it("nennt bei 0 % keine Münzen", async () => {
    await starte(0);
    expect(screen.getByText(/bringt heute keine Münzen mehr/)).toBeTruthy();
    expect(screen.queryByText(/bringt 3 🪙/)).toBeNull();
  });
});

/*
 * B-1000 – the server drops only the separator hint from a set card; a real hint stays on the card.
 */
describe("Bonus-Runde – Hinweis auf einer Mengen-Karte (B-1000)", () => {
  // Red when the bonus run hides every hint on `setAnswer` cards again.
  it("zeigt einen echten Hinweis auch auf einer Mengen-Karte", async () => {
    startExtraRun.mockResolvedValue({
      runId: 1000, exerciseId: 4, title: "Gleichungen", type: "QuadraticEquation", form: "Typed", stage: 1, typed: true,
      coinsPerHit: 3, runPercent: 100,
      cards: [{ itemIndex: 0, coinsPerHit: 3, prompt: "x^2 - 6x + 8 = 0", hint: "Erst ausklammern", setAnswer: true }],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/4"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("x^2 - 6x + 8 = 0");
    expect(screen.getByText(/Erst ausklammern/)).toBeTruthy();
  });

  // B-638 AK 2: ein Hinweis setzt eine Formel. Rot, wenn die Hinweiszeile der Bonus-Runde `card.hint` roh rendert.
  it("setzt eine Formel im Hinweis", async () => {
    startExtraRun.mockResolvedValue({
      runId: 1001, exerciseId: 4, title: "Gleichungen", type: "QuadraticEquation", form: "Typed", stage: 1, typed: true,
      coinsPerHit: 3, runPercent: 100,
      cards: [{ itemIndex: 0, coinsPerHit: 3, prompt: "Löse die Gleichung", hint: "Denk an $p = -6$" }],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/4"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    const zeile = (await screen.findByText(/Denk an/)).closest(".sub")!;
    await waitFor(() => expect(zeile.querySelector(".katex")).toBeTruthy());
  });
});

/*
 * B-785 – der Aufwärm-Hinweis einer Karteikarten-Runde verspricht nur, was stimmt: die Auswahl zahlt so viel wie die
 * Karteikarte (`ExtraTrainingOptions`, 1 und 1), mehr gibt es erst beim Tippen (3). Dass die Sätze so bleiben, hält
 * `ExtraTrainingRatesTests` am Server.
 */
describe("Bonus-Runde – Aufwärm-Hinweis (B-785)", () => {
  // Rot mit dem alten Text „ab der Auswahl gibt es mehr“.
  it("verspricht mehr erst beim Tippen, nicht ab der Auswahl", async () => {
    startExtraRun.mockResolvedValue({
      runId: 785, exerciseId: 3, title: "Wörter", type: "Vocabulary", form: "SelfAssess", stage: 2, typed: false,
      coinsPerHit: 1, runPercent: 100, cards: [{ itemIndex: 0, coinsPerHit: 1, prompt: "la maison", reveal: "das Haus" }],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/3"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("la maison");
    expect(screen.getByText(/jedes gewusste Wort bringt 1 🪙, beim Tippen gibt es mehr/)).toBeTruthy();
    expect(screen.queryByText(/ab der Auswahl/)).toBeNull();
  });

  // B-638 AK 2 (Review): die aufgedeckte Lösung der Bonus-Runde setzt eine Formel. Rot, wenn `→ card.reveal` roh rendert.
  it("setzt eine Formel in der aufgedeckten Lösung", async () => {
    startExtraRun.mockResolvedValue({
      runId: 786, exerciseId: 3, title: "Formeln", type: "Vocabulary", form: "SelfAssess", stage: 2, typed: false,
      coinsPerHit: 1, runPercent: 100, cards: [{ itemIndex: 0, coinsPerHit: 1, prompt: "Pythagoras", reveal: "$a^2 + b^2 = c^2$" }],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/3"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    fireEvent.click(await screen.findByRole("button", { name: /Aufdecken/ }));
    await waitFor(() => expect(document.querySelector(".rev .katex")).toBeTruthy());
  });
});

/*
 * B-543 – bei vollem Tagesdeckel zeigt eine Übung fester Form ihre Lösungen nicht für 0 Münzen: der Server weist ihren Start ab, die
 * Zeile bietet ihn darum gar nicht erst an und sagt, wann sie wieder geht.
 */
describe("Bonus-Übersicht am Tagesdeckel", () => {
  it("bietet bei vollem Deckel nur noch Vokabeln an und sagt es den Übungen fester Form ehrlich", async () => {
    // Rot, wenn `BonusZeile` den Link ohne Blick auf `capReached`/`repeatable` rendert (dann hätten „Rechnen“ und
    // „Lücken“ einen Link), wenn der Satz an der Vokabelzeile stünde, oder wenn die Deckel-Karte den alten Text trägt.
    await zeige(30, 30);

    expect(screen.getByRole("link", { name: "Spielen: Tiere" })).toBeTruthy();
    expect(screen.queryByRole("link", { name: /Rechnen/ })).toBeNull();
    expect(screen.queryByRole("link", { name: /Lücken/ })).toBeNull();
    expect(screen.getAllByText("Morgen wieder – heute würde sie dir nur die Lösungen zeigen, ohne Münzen")).toHaveLength(2);
    expect(screen.getByText(
      "Tagesdeckel erreicht – Vokabeln üben darfst du weiter, ohne Münzen. Die anderen Übungen warten bis morgen.",
    )).toBeTruthy();
  });

  it("verspricht bei einem Deckel von 0 kein „morgen“", async () => {
    // Rot, wenn Zeile oder Karte bei Deckel 0 „morgen“ zusagen – morgen zahlt die Übung genauso wenig – oder wenn die
    // Übungen fester Form bei 0 doch einen Link bekommen.
    await zeige(0, 0);

    expect(screen.getByRole("link", { name: "Spielen: Tiere" })).toBeTruthy();
    expect(screen.queryByRole("link", { name: /Rechnen/ })).toBeNull();
    expect(screen.getAllByText("Wartet, bis es wieder Bonus-Münzen gibt")).toHaveLength(2);
    expect(screen.queryByText(/morgen/)).toBeNull();
  });

  it("lässt Übungen fester Form unter dem Deckel spielen", async () => {
    // Rot, wenn die Zeile den Start schon ohne vollen Deckel wegnimmt (etwa nur nach `repeatable` entscheidet).
    await zeige(29, 30);

    expect(screen.getByRole("link", { name: "Spielen: Rechnen" })).toBeTruthy();
    expect(screen.getByRole("link", { name: "Weiterspielen: Lücken" })).toBeTruthy();
    expect(screen.queryByText("Morgen wieder – heute würde sie dir nur die Lösungen zeigen, ohne Münzen")).toBeNull();
  });
});

/*
 * B-543 Entscheidung 2 – eine Abgabe, die am vollen Deckel abprallt, verbraucht die Runde nicht; die Antworten liegen nur
 * im Browser und müssen darum bis zur nächsten Abgabe liegen bleiben.
 */
describe("Bonus-Runde am vollen Deckel", () => {
  it("behält die Antworten und zeigt den Satz, wenn die Abgabe extra_cap_reached bekommt", async () => {
    // Rot, wenn die Lauf-Seite die gespeicherten Antworten auch bei einem Fehlschlag löscht (morgen hieße
    // „Weiterspielen“ dann „von vorn“), oder wenn die Fehlerbox den Satz zum Code nicht zeigt.
    const saved: ExtraAnswer[] = [{ itemIndex: 0, givenAnswer: "2", wasKnown: null }];
    sessionStorage.setItem("pugling.bonus.run.41", JSON.stringify(saved));
    startExtraRun.mockResolvedValue({
      runId: 41, exerciseId: 2, title: "Rechnen", type: "Arithmetic", form: "Typed", stage: 1, typed: true,
      coinsPerHit: 2, cards: [{ itemIndex: 0, coinsPerHit: 2, prompt: "1 + 1" }],
    } as unknown as ExtraRunResponse);
    submitExtraRun.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-7", "extra_cap_reached"));

    render(
      <MemoryRouter initialEntries={["/sohn/bonus/2"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );

    expect((await screen.findByRole("alert")).textContent)
      .toBe("Dein Bonus-Deckel ist voll – diese Übung würde dir jetzt nur die Lösungen zeigen, ohne Münzen. Darum geht sie gerade nicht.");
    expect(submitExtraRun).toHaveBeenCalledWith(7, 41, saved);
    expect(JSON.parse(sessionStorage.getItem("pugling.bonus.run.41") ?? "[]")).toEqual(saved);
  });
});

/*
 * B-545 – hat sich die Übung während der Runde geändert, verwirft der Server die Runde. Ihre gespeicherten Antworten
 * gehören zu Karten, die es nicht mehr gibt: sie werden geräumt, und der Satz sagt, wo es weitergeht.
 */
describe("Bonus-Runde einer geänderten Übung", () => {
  it("räumt die Antworten und nennt den Neustart, wenn die Abgabe extra_run_stale bekommt", async () => {
    // Rot, wenn die Lauf-Seite die Antworten bei extra_run_stale stehen lässt (ein Eintrag ohne Runde, den nichts mehr
    // liest – Run-Ids werden nicht wiederverwendet), oder wenn der Code keinen eigenen Satz hat.
    const saved: ExtraAnswer[] = [{ itemIndex: 0, givenAnswer: "2", wasKnown: null }];
    sessionStorage.setItem("pugling.bonus.run.42", JSON.stringify(saved));
    startExtraRun.mockResolvedValue({
      runId: 42, exerciseId: 2, title: "Rechnen", type: "Arithmetic", form: "Typed", stage: 1, typed: true,
      coinsPerHit: 2, cards: [{ itemIndex: 0, coinsPerHit: 2, prompt: "1 + 1" }],
    } as unknown as ExtraRunResponse);
    submitExtraRun.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-8", "extra_run_stale"));

    render(
      <MemoryRouter initialEntries={["/sohn/bonus/2"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );

    expect((await screen.findByRole("alert")).textContent)
      .toBe("Diese Übung wurde geändert, seit du angefangen hast – fang sie im Bonus-Training neu an.");
    expect(sessionStorage.getItem("pugling.bonus.run.42")).toBeNull();
  });
});

/*
 * Die Auswertung eines Lückentexts: jede Zeile trug vorher den ganzen Absatz mit rohen `{{n}}`, und was das Kind
 * geantwortet hatte, stand nirgends – nicht zu erkennen, was gefragt, geantwortet und richtig war.
 */
describe("Bonus-Auswertung – Frage, Antwort, Lösung", () => {
  it("zeigt je Lücke nur ihren Satz, die falsche Antwort und die Lösung", async () => {
    const text = "1. Your sister plays the drums, {{1}} 2. We aren't late, {{2}}";
    startExtraRun.mockResolvedValue({
      runId: 300, exerciseId: 4, title: "Tags", type: "Cloze", form: "Typed", stage: 1, typed: true, coinsPerHit: 3,
      runPercent: 100, cards: [{ itemIndex: 0, coinsPerHit: 3, prompt: text, gapIndex: 1 }, { itemIndex: 1, coinsPerHit: 3, prompt: text, gapIndex: 2 }],
    } as unknown as ExtraRunResponse);
    submitExtraRun.mockResolvedValue({
      runId: 300, form: "Typed", total: 2, correct: 1, coinsAwarded: 1, capReached: false, coinsToday: 1, dailyCoinCap: null,
      coinsPerHit: 3, runPercent: 50, coinsEarned: 1, coinsForHits: 3,
      items: [
        { itemIndex: 0, prompt: text, expected: "doesn't she?", givenAnswer: "doesn't she?", wasCorrect: true, gapIndex: 1 },
        { itemIndex: 1, prompt: text, expected: "are we?", givenAnswer: "aren't we?", wasCorrect: false, gapIndex: 2 },
      ],
    } as ExtraRunResult);
    extraTraining.mockResolvedValue({ unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 3, dailyCoinCap: null, exercises: [] } as ExtraTrainingOverview);
    sessionStorage.setItem("pugling.bonus.run.300", JSON.stringify([
      { itemIndex: 0, givenAnswer: "doesn't she?" }, { itemIndex: 1, givenAnswer: "aren't we?" }]));
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/4"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("1 / 2 richtig");

    // Rot, wenn die Zeile wieder den ganzen Absatz trägt: dann käme „We aren't late" auch in der ersten Zeile vor.
    expect(screen.getAllByText(/We aren't late/)).toHaveLength(1);
    // Rot, wenn rohe Platzhalter durchschlagen (Lücke nicht gezeichnet).
    expect(screen.queryByText(/\{\{/)).toBeNull();
    // Rot, wenn die eigene falsche Antwort fehlt – oder auch bei der richtigen Zeile stünde.
    expect(screen.getByText("Du: aren't we?")).toBeTruthy();
    expect(screen.queryByText("Du: doesn't she?")).toBeNull();
    expect(screen.getByText("Richtig: are we?")).toBeTruthy();
    expect(screen.getByText("Richtig: doesn't she?")).toBeTruthy();

    // Die Rechnung in einer Zeile bis zum gebuchten Betrag, und kein Betrag an den Aufgaben – „+3“ je Zeile las sich als
    // Summe. Rot, wenn ein Zeilenbetrag zurückkommt, der Prozentschritt fehlt (dann bliebe offen, warum aus 3 🪙 nur 1
    // wurde), die Summe nicht den gebuchten Betrag nennt oder der Deckel ohne Kappung erscheint.
    expect(screen.queryByText("+3 🪙")).toBeNull();
    expect(screen.getByText("+1 🪙")).toBeTruthy();
    expect(document.querySelector(".erloes-summe")?.textContent).toBe("1 richtig × 3 🪙 = 3 🪙 · heute 50 % → +1 🪙");
  });

  // B-597/B-599: Jeder Treffer zahlt nach der Form seiner Karte. Mischt die Runde Auswahl (1) und Schreiben (3), ist die
  // Summe kein „richtig × Satz“. Rot, wenn die Zeile weiter „2 richtig × 3 🪙 = 6 🪙“ rechnete, obwohl 4 verdient wurden.
  it("nennt bei gemischten Karten die Summe der Treffer statt richtig × Satz", async () => {
    startExtraRun.mockResolvedValue({
      runId: 301, exerciseId: 5, title: "Beides", type: "Vocabulary", form: "Typed", stage: 4, typed: true, coinsPerHit: 3,
      runPercent: 100, cards: [{ itemIndex: 0, coinsPerHit: 3, prompt: "walk" }, { itemIndex: 1, coinsPerHit: 3, prompt: "gehen" }],
    } as unknown as ExtraRunResponse);
    submitExtraRun.mockResolvedValue({
      runId: 301, form: "Typed", total: 2, correct: 2, coinsAwarded: 4, capReached: false, coinsToday: 4, dailyCoinCap: null,
      coinsPerHit: 3, runPercent: 100, coinsEarned: 4, coinsForHits: 4,
      items: [
        { itemIndex: 0, prompt: "walk", expected: "gehen", givenAnswer: "gehen", wasCorrect: true, gapIndex: null },
        { itemIndex: 1, prompt: "gehen", expected: "walk", givenAnswer: "walk", wasCorrect: true, gapIndex: null },
      ],
    } as ExtraRunResult);
    extraTraining.mockResolvedValue({ unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 4, dailyCoinCap: null, exercises: [] } as ExtraTrainingOverview);
    sessionStorage.setItem("pugling.bonus.run.301", JSON.stringify([
      { itemIndex: 0, givenAnswer: "gehen" }, { itemIndex: 1, givenAnswer: "walk" }]));
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/5"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("2 / 2 richtig");

    expect(document.querySelector(".erloes-summe")?.textContent)
      .toBe("2 richtig = 4 🪙 (Auswählen zählt weniger als Schreiben) → +4 🪙");
  });
});

/*
 * B-608 AK 4 – der Hinweis über der Karte nennt, was ein Treffer auf DIESER Karte zahlt: in einer Tipp-Runde über eine
 * „beides“-Liste zahlt die Auswahlkarte 1, die Schreibkarte 3. Rot, solange der Hinweis den Satz der Runde liest (dann
 * stünde auf beiden Karten 3).
 */
describe("Bonus-Runde – Satz je Karte (B-608)", () => {
  it("wechselt den genannten Satz mit der Karte", async () => {
    startExtraRun.mockResolvedValue({
      runId: 608, exerciseId: 8, title: "Beides", type: "Vocabulary", form: "Typed", stage: 4, typed: true,
      coinsPerHit: 3, runPercent: 100, cards: [
        { itemIndex: 0, coinsPerHit: 1, prompt: "die Insel", answerLength: 6 },
        { itemIndex: 1, coinsPerHit: 3, prompt: "der Weg", answerLength: 6 },
      ],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/8"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("die Insel");
    expect(screen.getByText("Jede richtige Antwort bringt 1 🪙 – ausgewertet wird am Ende.")).toBeTruthy();

    const kaestchen = screen.getByLabelText("Buchstabe 1 von 6");
    fireEvent.change(kaestchen, { target: { value: "x" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: /Weiter/ })); });
    await screen.findByText("der Weg");
    expect(screen.getByText("Jede richtige Antwort bringt 3 🪙 – ausgewertet wird am Ende.")).toBeTruthy();
  });
});

/*
 * B-608 AK 5 – die Übersicht sagt „bis zu“, wo die Karten der nächsten Runde verschieden zahlen. Rot, wenn die Zeile
 * `mixedRates` übergeht (dann stünde ein nacktes „3 🪙 je Treffer“ da).
 */
describe("Bonus-Übersicht – gemischte Sätze (B-608)", () => {
  it("nennt bei gemischten Karten „bis zu“, sonst den Satz", async () => {
    extraTraining.mockResolvedValue({
      unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 0, dailyCoinCap: null,
      exercises: [
        uebung({ exerciseId: 1, title: "Beides", mixedRates: true }),
        uebung({ exerciseId: 2, title: "Nur Tippen" }),
        // Review-Fund: auch eine Auswahlrunde mischt, wenn eine Karte keinen Ablenker hat und getippt wird.
        uebung({ exerciseId: 3, title: "Auswahl gemischt", nextForm: "Choice", mixedRates: true }),
      ],
    } as ExtraTrainingOverview);
    render(<MemoryRouter><SohnBonus /></MemoryRouter>);
    await screen.findByText("Beides");
    expect(screen.getByText(/Tippen · bis zu 3 🪙 je Treffer/)).toBeTruthy();
    expect(screen.getAllByText(/Tippen · 3 🪙 je Treffer/)).toHaveLength(1);
    expect(screen.getByText(/Auswahl · bis zu 3 🪙 je Treffer/)).toBeTruthy();
  });
});

/*
 * B-671 – nach dem Weiter einer Kästchen-Karte landet der Fokus in Kästchen 1 der neuen Karte; damit setzt die
 * Sonderzeichen-Leiste dort ein und nicht in das Kästchen, in dem die vorige Karte endete.
 */
describe("Bonus-Runde – Fokus nach dem Kartenwechsel (B-671)", () => {
  const starte = async (erste = "die Insel") => {
    startExtraRun.mockResolvedValue({
      runId: 671, exerciseId: 7, title: "Wörter", type: "Vocabulary", form: "Typed", stage: 3, typed: true,
      coinsPerHit: 1, runPercent: 100, cards: [
        { itemIndex: 0, coinsPerHit: 1, prompt: "die Insel", answerLength: 6, keyboardLang: "fr" },
        { itemIndex: 1, coinsPerHit: 1, prompt: "der Weg", answerLength: 6, keyboardLang: "fr" },
        { itemIndex: 2, coinsPerHit: 1, prompt: "das Haus", answerLength: 6, keyboardLang: "fr" },
      ],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/7"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText(erste);
  };
  const kaestchen = (n: number) => screen.getByLabelText(`Buchstabe ${n} von 6`);

  // AK 4, Festschreibung (besteht im Ausgangszustand): rot, wenn schon der erste Aufbau fokussiert (B-443).
  it("fokussiert beim Laden der Runde kein Kästchen", async () => {
    await starte();
    expect(document.activeElement).not.toBe(kaestchen(1));
  });

  // AK 4, Fortsetzung (B-443): gespeicherte Antworten setzen den Cursor beim Laden auf Karte 2 – der Effekt läuft also.
  // Rot, wenn er ohne Absicht fokussiert (Wächter `if (!focusIntent.current)` gestrichen oder `useRef(true)`).
  it("fokussiert beim Fortsetzen einer Runde kein Kästchen", async () => {
    sessionStorage.setItem("pugling.bonus.run.671", JSON.stringify([{ itemIndex: 0, givenAnswer: "x" }]));
    await starte("der Weg");
    expect(document.activeElement).not.toBe(kaestchen(1));
  });

  // AK 1 und 2: rot, wenn der Effekt fehlt oder die Absicht nicht in answer() gesetzt wird – der Fokus bliebe dann in
  // Kästchen 5, und „î einsetzen“ landete dort (`zuletzt` = 4).
  it("Enter-Weg: Fokus in Kästchen 1 der neuen Karte, das Leisten-Zeichen landet dort", async () => {
    await starte();
    kaestchen(5).focus();
    fireEvent.change(kaestchen(5), { target: { value: "x" } });
    kaestchen(5).focus();
    await act(async () => { fireEvent.keyDown(kaestchen(5), { key: "Enter" }); });
    await screen.findByText("der Weg");
    expect(document.activeElement).toBe(kaestchen(1));
    fireEvent.click(screen.getByRole("button", { name: "î einsetzen" }));
    expect((kaestchen(1) as HTMLInputElement).value).toBe("î");
    expect((kaestchen(5) as HTMLInputElement).value).toBe("");
  });

  // AK 3: rot, wenn die Absicht am Enter der Kästchen hinge statt in answer() – der Knopf-Weg bliebe dann ohne Fokus.
  it("Knopf-Weg: nach „Weiter“ steht der Fokus in Kästchen 1 der neuen Karte", async () => {
    await starte();
    kaestchen(5).focus();
    fireEvent.change(kaestchen(5), { target: { value: "x" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: /Weiter/ })); });
    await screen.findByText("der Weg");
    expect(document.activeElement).toBe(kaestchen(1));
  });
});

/*
 * B-778 – „Aufdecken“ und das Ergebnisblatt ersetzen das fokussierte Element; der Fokus fällt nicht auf `body`, sondern auf
 * das erste Urteil bzw. die Überschrift des Ergebnisses – wie im Test (`SohnTest.tsx`).
 */
describe("Bonus-Runde – Fokus nach Aufdecken und am Ergebnis (B-778)", () => {
  const starte = async (form: "SelfAssess" | "Typed", runId: number) => {
    startExtraRun.mockResolvedValue({
      runId, exerciseId: 8, title: "Wörter", type: "Vocabulary", form, stage: form === "Typed" ? 4 : 2, typed: form === "Typed",
      coinsPerHit: 1, runPercent: 100, cards: [form === "Typed"
        ? { itemIndex: 0, coinsPerHit: 1, prompt: "la maison", answerLength: 6, keyboardLang: "fr" }
        : { itemIndex: 0, coinsPerHit: 1, prompt: "la maison", reveal: "das Haus" }],
    } as unknown as ExtraRunResponse);
    submitExtraRun.mockResolvedValue({
      runId, form, total: 1, correct: 1, coinsAwarded: 1, capReached: false, coinsToday: 1, dailyCoinCap: null,
      coinsPerHit: 1, runPercent: 100, coinsEarned: 1, coinsForHits: 1,
      items: [{ itemIndex: 0, prompt: "la maison", expected: "das Haus", givenAnswer: "das Haus", wasCorrect: true, gapIndex: null }],
    } as ExtraRunResult);
    extraTraining.mockResolvedValue({ unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 1, dailyCoinCap: null, exercises: [] } as ExtraTrainingOverview);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/8"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("la maison");
  };

  // AK 1. Rot, wenn `onReveal` keine Absicht setzt oder der Effekt nicht auf `revealed` hört: der Knopf „Aufdecken“
  // verschwindet, und der Fokus fiele auf `body`.
  it("nach „Aufdecken“ steht der Fokus auf dem ersten Urteil", async () => {
    await starte("SelfAssess", 7781);
    const aufdecken = screen.getByRole("button", { name: /Aufdecken/ });
    aufdecken.focus();
    await act(async () => { fireEvent.click(aufdecken); });
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Nicht gewusst" }));
  });

  // AK 2. Rot, wenn die Absicht nach der letzten Karte verfällt, bevor das Ergebnis da ist (Ausgangszustand), oder die
  // Überschrift keinen `ref`/`tabIndex` trägt.
  it("nach der letzten Karte steht der Fokus auf der Überschrift des Ergebnisses", async () => {
    await starte("SelfAssess", 7782);
    fireEvent.click(screen.getByRole("button", { name: /Aufdecken/ }));
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Gewusst" })); });
    const titel = await screen.findByText("1 / 1 richtig");
    expect(document.activeElement).toBe(titel);
  });

  // AK 2, getippte Runde (Review): auch nach der letzten getippten Karte wartet die Absicht auf das Ergebnis. Rot, wenn
  // `answer()` für den Tipp-Weg keine Absicht setzt oder sie vor dem Ergebnis verfällt.
  it("nach der letzten getippten Karte steht der Fokus auf der Überschrift des Ergebnisses", async () => {
    await starte("Typed", 7784);
    fireEvent.change(screen.getByLabelText("Buchstabe 1 von 6"), { target: { value: "x" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: /Weiter/ })); });
    const titel = await screen.findByText("1 / 1 richtig");
    expect(document.activeElement).toBe(titel);
  });

  // AK 3, Festschreibung (besteht im Ausgangszustand): das Laden der Runde fokussiert nichts (B-443) – auch mit `revealed`
  // und `result` in den Abhängigkeiten.
  it("fokussiert beim Laden der Runde nichts", async () => {
    await starte("SelfAssess", 7783);
    expect(document.activeElement).toBe(document.body);
  });
});

/*
 * B-862 – drei Stellen versprachen Bonus-Münzen auch bei Deckel 0 oder vollem Deckel. Je Stelle ein Fall mit leerem Deckel
 * und ein Gegenfall mit Münzen übrig, damit eine dauerhaft umgestellte Zeile ebenso fällt.
 */
describe("Bonus-Versprechen am leeren Deckel (B-862)", () => {
  const zeile = (titel: string) => screen.getByText(titel).closest(".bonus-zeile")!.textContent ?? "";

  // AK 3. Rot, wenn die Vokabelzeile am vollen Deckel weiter „3 🪙 je Treffer“ zeigt, oder wenn sie es mit Münzen übrig nicht tut.
  it("nennt in der Vokabelzeile am vollen Deckel keinen Münzsatz", async () => {
    await zeige(30, 30);
    expect(zeile("Tiere")).toContain("heute ohne Münzen – üben darfst du weiter");
    expect(zeile("Tiere")).not.toContain("🪙");
  });
  it("nennt mit Münzen übrig den Satz je Treffer", async () => {
    await zeige(0, 30);
    expect(zeile("Tiere")).toContain("🪙");
    expect(zeile("Tiere")).not.toContain("heute ohne Münzen");
  });

  // AK 1. Rot, wenn der Hinweis über der Karte nur den Wert der Runde liest (100 %) und nicht, was der Deckel noch zahlt.
  it.each([
    [0, "Diese Runde bringt heute keine Münzen mehr – üben lohnt sich trotzdem."],
    [null, "Jede richtige Antwort bringt 3 🪙 – ausgewertet wird am Ende."],
  ])("Runden-Hinweis bei %s Münzen übrig", async (coinsLeftToday, hinweis) => {
    startExtraRun.mockResolvedValue({
      runId: 862, exerciseId: 8, title: "Tiere", type: "Vocabulary", form: "Typed", stage: 4, typed: true,
      coinsPerHit: 3, runPercent: 100, coinsLeftToday, cards: [{ itemIndex: 0, coinsPerHit: 3, prompt: "die Insel", answerLength: 6 }],
    } as unknown as ExtraRunResponse);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/8"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("die Insel");
    expect(screen.getByText(hinweis)).toBeTruthy();
  });

  // AK 2. Rot, wenn der offene Startseiten-Teaser bei Deckel 0 oder vollem Deckel „Extra-Münzen“ verspricht, oder wenn er
  // es mit Münzen übrig nicht mehr tut.
  it.each([
    [0, 0, "Bonus-Münzen gibt es gerade keine – Vokabeln üben darfst du weiter. Die anderen Übungen warten, bis es wieder Münzen gibt."],
    [30, 30, "Tagesdeckel erreicht – Vokabeln üben darfst du weiter, ohne Münzen. Die anderen Übungen warten bis morgen."],
    [0, 30, /^Extra-Münzen für extra Übung/],
  ])("Startseiten-Teaser bei %s von %s Münzen", async (coinsToday, dailyCoinCap, satz) => {
    extraTraining.mockResolvedValue({
      unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday, dailyCoinCap, exercises: [],
    } as unknown as ExtraTrainingOverview);
    render(<MemoryRouter><BonusEinstieg offen /></MemoryRouter>);
    // Erst nach der Antwort: vorher steht bewusst kein Satz da, der Gegenfall prüfte sonst nur den Ladezustand.
    await act(async () => {});
    expect(extraTraining).toHaveBeenCalledWith(7);
    expect(screen.getByText(satz)).toBeTruthy();
  });

  // Review B-862: bis die Übersicht da ist, verspricht der Teaser nichts – sonst blitzte „Extra-Münzen“ auch bei Deckel 0
  // auf. Rot, wenn der Ladezustand auf `teaserOpen` zurückfällt.
  it("verspricht im Ladezustand keine Münzen", async () => {
    extraTraining.mockReturnValue(new Promise(() => {}));
    render(<MemoryRouter><BonusEinstieg offen /></MemoryRouter>);
    await act(async () => {});
    expect(screen.queryByText(/Extra-Münzen/)).toBeNull();
    expect(screen.getByRole("link", { name: /Bonus-Training/ })).toBeTruthy();
  });

  // Review B-862: das Ergebnisblatt kündigt die nächste Form an – am vollen Deckel ohne Münzsatz. Rot, wenn die Vorschau
  // den Satz je Treffer auch dann nennt, oder ihn mit Münzen übrig nicht mehr nennt.
  it.each([
    [30, "Nächstes Mal wird es schwerer: Tippen"],
    [null, "Nächstes Mal wird es schwerer: Tippen · 3 🪙 je Treffer"],
  ])("Vorschau der nächsten Runde bei Deckel %s", async (dailyCoinCap, satz) => {
    startExtraRun.mockResolvedValue({
      runId: 8621, exerciseId: 8, title: "Wörter", type: "Vocabulary", form: "SelfAssess", stage: 2, typed: false,
      coinsPerHit: 1, runPercent: 100, cards: [{ itemIndex: 0, coinsPerHit: 1, prompt: "la maison", reveal: "das Haus" }],
    } as unknown as ExtraRunResponse);
    submitExtraRun.mockResolvedValue({
      runId: 8621, form: "SelfAssess", total: 1, correct: 1, coinsAwarded: 0, capReached: true, coinsToday: 30, dailyCoinCap,
      coinsPerHit: 1, runPercent: 100, coinsEarned: 1, coinsForHits: 1,
      items: [{ itemIndex: 0, prompt: "la maison", expected: "das Haus", givenAnswer: "das Haus", wasCorrect: true, gapIndex: null }],
    } as ExtraRunResult);
    extraTraining.mockResolvedValue({
      unlocked: true, lockReason: null, outstanding: [], goalsMissing: 0, rewardCadence: "Daily", coinsToday: 30, dailyCoinCap,
      exercises: [uebung({ exerciseId: 8, title: "Wörter", nextForm: "Typed", coinsPerHit: 3, completedRuns: 1 })],
    } as ExtraTrainingOverview);
    render(
      <MemoryRouter initialEntries={["/sohn/bonus/8"]}>
        <Routes><Route path="/sohn/bonus/:exerciseId" element={<SohnBonusRun />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("la maison");
    fireEvent.click(screen.getByRole("button", { name: /Aufdecken/ }));
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: "Gewusst" })); });
    expect(await screen.findByText(satz)).toBeTruthy();
  });
});

/*
 * B-3200 – das Aufwärmen der Vorab-Übung: dieselbe Runde, aber über die Aufwärm-Routen, ohne Münzen-Sprache und mit dem Rückweg
 * zur Startseite. Rot, wenn der Modus den Bonus-Pfad ruft (startExtraRun statt startWarmUp), vom Bonus-Training spricht oder
 * „keine Münzen mehr“ sagt, als hätte es je welche gegeben.
 */
describe("Aufwärmen (B-3200)", () => {
  it("läuft über die Aufwärm-Routen und endet ohne Münzen-Sprache", async () => {
    startExtraRun.mockClear(); submitExtraRun.mockClear();
    startWarmUp.mockResolvedValue({
      runId: 0, exerciseId: 5, title: "Aufwärmung", type: "Arithmetic", form: "Typed", stage: 1, typed: true,
      coinsPerHit: 0, runPercent: 0, coinsLeftToday: 0, cards: [{ itemIndex: 0, coinsPerHit: 0, prompt: "7 mal 6" }],
    } as unknown as ExtraRunResponse);
    checkWarmUp.mockResolvedValue({
      runId: 0, form: "Typed", total: 1, correct: 1, coinsAwarded: 0, capReached: false, coinsToday: 0, dailyCoinCap: null,
      items: [{ itemIndex: 0, prompt: "7 mal 6", expected: "42", givenAnswer: "42", wasCorrect: true }],
      coinsPerHit: 0, runPercent: 0, coinsEarned: 0,
    } as unknown as ExtraRunResult);
    render(
      <MemoryRouter initialEntries={["/sohn/warmup/5"]}>
        <Routes><Route path="/sohn/warmup/:exerciseId" element={<SohnBonusRun aufwaermen />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("7 mal 6");
    expect(screen.getByText(/bringt keine Münzen und zählt nicht im Lernstand/)).toBeTruthy();
    expect(screen.queryByText(/keine Münzen mehr/)).toBeNull();
    fireEvent.change(screen.getByPlaceholderText("Lösung…"), { target: { value: "42" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
    await screen.findByText(/Aufwärmen geschafft/);
    expect(screen.getByRole("button", { name: "Zurück zur Startseite" })).toBeTruthy();
    expect(startExtraRun).not.toHaveBeenCalled();
    expect(submitExtraRun).not.toHaveBeenCalled();
    expect(checkWarmUp).toHaveBeenCalledWith(7, 5, [expect.objectContaining({ itemIndex: 0 })]);
  });
});

/*
 * B-4300 – der Einstufungstest einer Vokabel-Position: dieselbe Runde über die Einstufungs-Routen (Plan + Position, nicht Übung),
 * ohne Münzen-Sprache, Ergebnis „N Wörter kannst du schon“. Rot, wenn der Modus den Bonus- oder Aufwärm-Pfad ruft, die
 * Positions-Id als Übungs-Id benutzt (Aufruf mit 5 statt 3/9), von Münzen spricht oder den Rückweg ins Bonus-Training legt.
 */
describe("Einstufungstest (B-4300)", () => {
  const lauf = () => startPlacement.mockResolvedValue({
    runId: 0, exerciseId: 5, title: "Tiere", type: "Vocabulary", form: "Typed", stage: 1, typed: true,
    coinsPerHit: 0, runPercent: 0, coinsLeftToday: 0, cards: [{ itemIndex: 0, coinsPerHit: 0, prompt: "la maison" }],
  } as unknown as ExtraRunResponse);
  const ergebnis = (correct: number) => checkPlacement.mockResolvedValue({
    runId: 0, form: "Typed", total: 1, correct, coinsAwarded: 0, capReached: false, coinsToday: 0, dailyCoinCap: null,
    items: [{ itemIndex: 0, prompt: "la maison", expected: "das Haus", givenAnswer: "das Haus", wasCorrect: correct > 0 }],
    coinsPerHit: 0, runPercent: 0, coinsEarned: 0,
  } as unknown as ExtraRunResult);
  const spiele = async () => {
    render(
      <MemoryRouter initialEntries={["/sohn/einstufung/3/9"]}>
        <Routes><Route path="/sohn/einstufung/:planId/:positionId" element={<SohnBonusRun einstufung />} /></Routes>
      </MemoryRouter>,
    );
    await screen.findByText("la maison");
    fireEvent.change(screen.getByPlaceholderText("Lösung…"), { target: { value: "das Haus" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
  };

  it("läuft über die Einstufungs-Routen und nennt, wie viele Wörter das Kind schon kann", async () => {
    startExtraRun.mockClear(); submitExtraRun.mockClear(); startWarmUp.mockClear(); checkWarmUp.mockClear();
    lauf(); ergebnis(1);
    await spiele();
    await screen.findByText(/1 Wort kannst du schon/);
    expect(screen.getByRole("button", { name: "Zurück zur Startseite" })).toBeTruthy();
    expect(startPlacement).toHaveBeenCalledWith(3, 9);
    expect(checkPlacement).toHaveBeenCalledWith(3, 9, [expect.objectContaining({ itemIndex: 0 })]);
    for (const f of [startExtraRun, submitExtraRun, startWarmUp, checkWarmUp]) expect(f).not.toHaveBeenCalled();
    expect(screen.queryByText(/Münzen verdient/)).toBeNull();
  });

  it("macht bei null Treffern keinen Mut-Satz mit Zahl", async () => {
    // Rot, wenn die Fallunterscheidung fehlt: dann stünde „0 Wörter kannst du schon“ im Ergebnis.
    lauf(); ergebnis(0);
    await spiele();
    await screen.findByText(/Kein Problem/);
    expect(screen.queryByText(/kannst du schon/)).toBeNull();
  });
});
