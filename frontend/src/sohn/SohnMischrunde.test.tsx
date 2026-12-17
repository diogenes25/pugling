import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { StrictMode } from "react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { DEFAULT_SKIN } from "../lib/skins";
import type { ExtraTrainingOverview, MixedReviewAnswer, MixedReviewOverview, MixedReviewResult, MixedReviewRunResponse } from "../lib/types";

vi.mock("./SohnApp", () => ({
  useSohn: () => ({ childId: 7, skin: DEFAULT_SKIN, refreshWallet: () => {}, celebrate: () => {} }),
}));
vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));

const extraTraining = vi.fn<(childId: number) => Promise<ExtraTrainingOverview>>();
const mixedReview = vi.fn<(childId: number) => Promise<MixedReviewOverview>>();
const startMixedReview = vi.fn<(childId: number) => Promise<MixedReviewRunResponse>>();
const submitMixedReview = vi.fn<(childId: number, runId: number, answers: MixedReviewAnswer[]) => Promise<MixedReviewResult>>();
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      ...original.api,
      extraTraining: (childId: number) => extraTraining(childId),
      mixedReview: (childId: number) => mixedReview(childId),
      startMixedReview: (childId: number) => startMixedReview(childId),
      submitMixedReview: (childId: number, runId: number, answers: MixedReviewAnswer[]) => submitMixedReview(childId, runId, answers),
    },
  };
});

const { ApiError } = await import("../lib/api");
const { SohnBonus } = await import("./SohnBonus");
const { MischrundeEinstieg, Ergebnis, SohnMischrunde } = await import("./SohnMischrunde");
const { AnsichtAlsKindProvider } = await import("./AnsichtAlsKind");

afterEach(() => { vi.clearAllMocks(); sessionStorage.clear(); });

const bonus = (unlocked: boolean): ExtraTrainingOverview => ({
  unlocked, lockReason: unlocked ? null : "duty_open", outstanding: unlocked ? [] : ["Wörter (Tagesziel) offen"],
  coinsToday: 0, dailyCoinCap: 90, exercises: [], rewardCadence: "Daily", goalsMissing: unlocked ? 0 : 1,
} as ExtraTrainingOverview);

const misch = (over: Partial<MixedReviewOverview>): MixedReviewOverview => ({
  unlocked: true, lockReason: null, outstanding: [], dueCards: 3, roundSize: 10, openRunId: null, coinsToday: 0,
  dailyCoinCap: 90, ...over,
});

const START = "Mischrunde starten";

/*
 * B-766 AK 1 – der Einstieg steht nur, wenn Karten fällig sind und die Sperre offen ist; gesperrt steht der Sperrgrund.
 */
describe("Mischrunde – Einstieg im Bonus-Training (B-766 AK 1)", () => {
  it("steht neben den Bonus-Übungen, wenn Karten fällig sind", async () => {
    extraTraining.mockResolvedValue(bonus(true));
    mixedReview.mockResolvedValue(misch({ dueCards: 3 }));
    render(<MemoryRouter><SohnBonus /></MemoryRouter>);
    expect(await screen.findByRole("button", { name: START })).toBeTruthy();
    expect(screen.getByText(/^3 fällige Karten aus all deinen Plänen – freiwillig, ohne Malus/)).toBeTruthy();
  });

  it("fehlt, wenn nichts fällig ist", async () => {
    extraTraining.mockResolvedValue(bonus(true));
    mixedReview.mockResolvedValue(misch({ dueCards: 0 }));
    render(<MemoryRouter><SohnBonus /></MemoryRouter>);
    await screen.findByRole("heading", { name: "Bonus-Training" });
    await act(async () => {});
    expect(screen.queryByRole("button", { name: START })).toBeNull();
  });

  // Sichert den Sperrgrund der Seite; dass der Einstieg selbst bei Sperre keinen Start anbietet, trägt der nächste Fall.
  it("zeigt bei gesperrtem Bonus-Training den Grund statt des Einstiegs", async () => {
    extraTraining.mockResolvedValue(bonus(false));
    mixedReview.mockResolvedValue(misch({ unlocked: false, lockReason: "duty_open", dueCards: 3 }));
    render(<MemoryRouter><SohnBonus /></MemoryRouter>);
    expect(await screen.findByText("Noch 1 Tagesziel – dann öffnet das Bonus-Training.")).toBeTruthy();
    await act(async () => {});
    expect(screen.queryByRole("button", { name: START })).toBeNull();
  });

  // Rot, wenn der Einstieg die Sperre nicht selbst liest: allein gerendert (ein künftiger Platz außerhalb des offenen
  // Zweigs) böte er sonst den Start an, den der Server mit extra_training_locked abwiese.
  it("bietet allein gerendert bei Sperre keinen Start an", async () => {
    mixedReview.mockResolvedValue(misch({ unlocked: false, lockReason: "duty_open", dueCards: 3 }));
    render(<MemoryRouter><MischrundeEinstieg /></MemoryRouter>);
    await act(async () => {});
    expect(screen.queryByRole("button", { name: START })).toBeNull();
  });
});

/* B-766 AK 2 – das Starten ist beim Senden gesperrt: zweimal tippen startet einen Lauf. */
describe("Mischrunde – Start beim Senden gesperrt (B-766 AK 2)", () => {
  it("schickt bei einem Doppeltipp einen Start und sperrt den Knopf", async () => {
    mixedReview.mockResolvedValue(misch({}));
    startMixedReview.mockReturnValue(new Promise(() => {}));
    render(<MemoryRouter><MischrundeEinstieg /></MemoryRouter>);
    const knopf = await screen.findByRole("button", { name: START });
    await act(async () => { fireEvent.click(knopf); fireEvent.click(knopf); });
    expect(startMixedReview).toHaveBeenCalledTimes(1);
    expect((knopf as HTMLButtonElement).disabled).toBe(true);
  });
});

/* B-766 AK 4 – ein vom Server abgewiesener Start zeigt die Meldung am Platz. */
describe("Mischrunde – abgewiesener Start (B-766 AK 4)", () => {
  it("nennt mixed_review_empty am Einstieg", async () => {
    mixedReview.mockResolvedValue(misch({}));
    startMixedReview.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-9", "mixed_review_empty"));
    render(<MemoryRouter><MischrundeEinstieg /></MemoryRouter>);
    fireEvent.click(await screen.findByRole("button", { name: START }));
    expect(await screen.findByText("Gerade ist keine Karte fällig, die in eine Mischrunde darf.")).toBeTruthy();
  });
});

const ergebnis = (over: Partial<MixedReviewResult>): MixedReviewResult => ({
  runId: 1, total: 2, correct: 2, coinsAwarded: 6, coinsEarned: 6, capReached: false, coinsToday: 20, dailyCoinCap: 90,
  items: [
    { cardId: 1, positionId: 3, exerciseTitle: "Tiere", prompt: "Hund", expected: "dog", givenAnswer: "dog", wasCorrect: true,
      skipped: false, coinsAwarded: 3, box: 4, dueOn: "2026-11-30", gapIndex: null },
    { cardId: 2, positionId: 4, exerciseTitle: "Farben", prompt: null, expected: "", givenAnswer: null, wasCorrect: false,
      skipped: true, coinsAwarded: 0, box: null, dueOn: null, gapIndex: null },
  ],
  ...over,
} as MixedReviewResult);

/* B-5203 – in der Ansicht als Kind ist die Mischrunde spielbar, ihr Ergebnis sagt, dass es nicht zählt. */
describe("Mischrunde – Ansicht als Kind (B-5203)", () => {
  it("lässt den Start offen und nennt die Münzen ohne Zählung", async () => {
    // Rot, wenn der Startknopf in der Ansicht wieder gesperrt ist (die Bonus-Runde wäre für den Vater unerreichbar) oder
    // das Ergebnis die Münzen ohne den Zusatz „zählt nicht“ nennt (der Vater hielte sie für gebucht).
    extraTraining.mockResolvedValue(bonus(true));
    mixedReview.mockResolvedValue(misch({ dueCards: 3 }));
    const { unmount } = render(<AnsichtAlsKindProvider value><MemoryRouter><SohnBonus /></MemoryRouter></AnsichtAlsKindProvider>);
    const knopf = await screen.findByRole("button", { name: START });
    expect((knopf as HTMLButtonElement).disabled).toBe(false);
    unmount();

    render(<AnsichtAlsKindProvider value><Ergebnis result={ergebnis({})} getippt={[1, 2]} onZurueck={() => {}} skin={DEFAULT_SKIN} /></AnsichtAlsKindProvider>);
    expect(screen.getByText("+6 🪙 verdient (zählt nicht)")).toBeTruthy();
  });
});

/* B-766 AK 3 – das Ergebnis zeigt Münzen und Deckelstand; ohne Münzen steht der Grund. */
describe("Mischrunde – Ergebnis mit Deckelstand (B-766 AK 3)", () => {
  it("nennt die Münzen und den Tagesdeckel über beide Quellen", () => {
    render(<Ergebnis result={ergebnis({})} getippt={[1, 2]} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText("+6 🪙 verdient")).toBeTruthy();
    expect(screen.getByText("Heute verdient: 20 / 90 🪙")).toBeTruthy();
    expect(screen.getByText("Farben: übersprungen – inzwischen geübt oder geändert, zählt nicht")).toBeTruthy();
  });

  it("nennt bei Deckel 0 ohne Münzen den Grund", () => {
    render(<Ergebnis result={ergebnis({ coinsAwarded: 0, coinsEarned: 6, capReached: true, coinsToday: 0, dailyCoinCap: 0 })}
      getippt={[1, 2]} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText("Ohne Münzen: Bonus-Münzen gibt es gerade keine.")).toBeTruthy();
    expect(screen.getByText("Heute verdient: 0 / 0 🪙")).toBeTruthy();
  });

  it("nennt bei heute schon gesehenen Wörtern den Grund", () => {
    render(<Ergebnis result={ergebnis({ coinsAwarded: 0, coinsEarned: 0 })} getippt={[1, 2]} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText("Ohne Münzen: diese Wörter hattest du heute schon gesehen – sie rücken trotzdem in ihrem Kasten vor.")).toBeTruthy();
  });

  // B-624: ein Akzentfehler steht als solcher da, nicht als „falsch“. Rot, wenn die Zeile `accentSlip` nicht liest.
  it("nennt den Akzentfehler als halb gewertet", () => {
    const items = [{ cardId: 1, positionId: 3, exerciseTitle: "Lieux", prompt: "Schule", expected: "école", givenAnswer: "ecole",
      wasCorrect: false, skipped: false, coinsAwarded: 0, box: 4, dueOn: "2026-11-30", gapIndex: null, accentSlip: true }];
    render(<Ergebnis result={ergebnis({ items, total: 1, correct: 0, coinsAwarded: 0, coinsEarned: 0 } as Partial<MixedReviewResult>)}
      getippt={[1]} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText(/nur der Akzent – zählt halb/, { selector: ".falsch" })).toBeTruthy();
  });

  // B-625: eine Teilantwort ab der Hälfte zählte halb wie im Üben. Rot, wenn das Ergebnis `partlyRight` nicht an die
  // Zeile reicht.
  it("nennt die Teilantwort als halb gewertet", () => {
    const items = [{ cardId: 1, positionId: 3, exerciseTitle: "Formen", prompt: "welcher", expected: "quel / quelle",
      givenAnswer: "quel / quell", wasCorrect: false, skipped: false, coinsAwarded: 0, box: 4, dueOn: "2026-11-30", gapIndex: null,
      fieldResults: [true, false], partlyRight: true }];
    render(<Ergebnis result={ergebnis({ items, total: 1, correct: 0, coinsAwarded: 0, coinsEarned: 0 } as Partial<MixedReviewResult>)}
      getippt={[1]} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText("nicht alle Formen – zählt halb", { selector: ".falsch" })).toBeTruthy();
  });

  // Rot, wenn das Ergebnis jeden Treffer ohne Münzen für „heute schon gesehen" hält: selbst eingeschätzte Karten zahlen nie.
  it("nennt bei nur selbst eingeschätzten Treffern deren eigenen Grund", () => {
    render(<Ergebnis result={ergebnis({ coinsAwarded: 0, coinsEarned: 0 })} getippt={[]} onZurueck={() => {}} skin={DEFAULT_SKIN} />);
    expect(screen.getByText("Ohne Münzen: selbst eingeschätzte Karten bringen keine – sie rücken aber in ihrem Kasten vor.")).toBeTruthy();
  });
});

const runde: MixedReviewRunResponse = {
  runId: 51, coinsLeftToday: 90,
  cards: [{ cardId: 9, positionId: 3, planTitle: "Englisch-Plan", subjectName: "Englisch", exerciseTitle: "Tiere", stage: 4, typed: true,
    card: { itemIndex: 0, prompt: "Hund", coinsPerHit: 3, answerLength: null } }],
} as unknown as MixedReviewRunResponse;

// Zeigt den Verlaufs-State der Seite, damit ein Fall sehen kann, ob die mitgegebene Runde verbraucht wurde.
function StateZeiger() {
  return <output data-testid="state">{JSON.stringify(useLocation().state)}</output>;
}

const spiele = (state: unknown) => render(
  <MemoryRouter initialEntries={[{ pathname: "/sohn/bonus/misch", state }]}>
    <Routes><Route path="/sohn/bonus/misch" element={<><SohnMischrunde /><StateZeiger /></>} /></Routes>
  </MemoryRouter>,
);

/* Review-Fund Sprint 131 (🟡 3): die Spielseite selbst. */
describe("Mischrunde – Spielseite", () => {
  // Rot, wenn die Seite die mitgegebene Runde ignoriert und noch einmal startet.
  it("spielt die vom Einstieg mitgegebene Runde ohne zweiten Start", async () => {
    spiele({ run: runde });
    expect(await screen.findByText("Karte 1 / 1")).toBeTruthy();
    expect(startMixedReview).not.toHaveBeenCalled();
    // Verbraucht: ein „Zurück" nach dem Ergebnis fände die abgegebene Runde sonst wieder im Verlauf (Review-Fund 🟡 1).
    expect(screen.getByTestId("state").textContent).toBe("null");
  });

  // B-1000: the server drops only the separator hint from a set card. Red when the mixed review hides every hint on
  // `setAnswer` cards again.
  it("zeigt einen echten Hinweis auch auf einer Mengen-Karte", async () => {
    const menge = {
      runId: 52, coinsLeftToday: 90,
      cards: [{ cardId: 10, positionId: 3, planTitle: "Mathe-Plan", subjectName: "Mathe", exerciseTitle: "Gleichungen", stage: 1, typed: true,
        card: { itemIndex: 0, prompt: "x^2 - 6x + 8 = 0", hint: "Erst ausklammern", setAnswer: true, coinsPerHit: 3, answerLength: null } }],
    } as unknown as MixedReviewRunResponse;
    spiele({ run: menge });
    expect(await screen.findByText(/Erst ausklammern/)).toBeTruthy();
  });

  // B-638 AK 2 (Review): die aufgedeckte Lösung der Mischrunde setzt eine Formel. Rot, wenn `→ card.reveal` roh rendert.
  it("setzt eine Formel in der aufgedeckten Lösung", async () => {
    const selbst = {
      runId: 54, coinsLeftToday: 90,
      cards: [{ cardId: 12, positionId: 3, planTitle: "Mathe-Plan", subjectName: "Mathe", exerciseTitle: "Formeln", stage: 2, typed: false,
        card: { itemIndex: 0, prompt: "Pythagoras", reveal: "$a^2 + b^2 = c^2$", coinsPerHit: 3, answerLength: null } }],
    } as unknown as MixedReviewRunResponse;
    spiele({ run: selbst });
    fireEvent.click(await screen.findByRole("button", { name: /Aufdecken/ }));
    await waitFor(() => expect(document.querySelector(".rev .katex")).toBeTruthy());
  });

  // B-638 AK 2: ein Hinweis setzt eine Formel. Rot, wenn die Hinweiszeile der Mischrunde `card.hint` roh rendert.
  it("setzt eine Formel im Hinweis", async () => {
    const mitFormel = {
      runId: 53, coinsLeftToday: 90,
      cards: [{ cardId: 11, positionId: 3, planTitle: "Mathe-Plan", subjectName: "Mathe", exerciseTitle: "Gleichungen", stage: 4, typed: true,
        card: { itemIndex: 0, prompt: "Löse die Gleichung", hint: "Denk an $p = -6$", coinsPerHit: 3, answerLength: null } }],
    } as unknown as MixedReviewRunResponse;
    spiele({ run: mitFormel });
    const zeile = (await screen.findByText(/Denk an/)).closest(".sub")!;
    await waitFor(() => expect(zeile.querySelector(".katex")).toBeTruthy());
  });

  // Rot, wenn die Seite ohne mitgegebene Runde nicht selbst startet (Neuladen).
  it("startet ohne mitgegebene Runde selbst und setzt fort", async () => {
    startMixedReview.mockResolvedValue(runde);
    spiele(null);
    expect(await screen.findByText("Karte 1 / 1")).toBeTruthy();
    expect(startMixedReview).toHaveBeenCalledTimes(1);
  });

  // Rot, wenn die gespeicherten Antworten einer verworfenen Runde liegen bleiben.
  it("räumt die Antworten und nennt den Grund, wenn die Abgabe mixed_review_stale bekommt", async () => {
    const saved: MixedReviewAnswer[] = [{ cardId: 9, givenAnswer: "dog", wasKnown: null }];
    sessionStorage.setItem("pugling.mix.run.51", JSON.stringify(saved));
    submitMixedReview.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-3", "mixed_review_stale"));
    spiele({ run: runde });
    expect((await screen.findByRole("alert")).textContent).toBe("Diese Mischrunde ist von gestern – starte eine neue.");
    expect(submitMixedReview).toHaveBeenCalledWith(7, 51, saved);
    expect(sessionStorage.getItem("pugling.mix.run.51")).toBeNull();
  });

  // Review Sprint 221 (🟡), Absichtserklärung: unter StrictMode geht genau ein Start-POST. Gemessen 2026-12-12: das Ref-Gate
  // `started` allein zu entfernen bleibt grün – die Sperre von `useAction` verwirft den zweiten Lauf schon; rot erst, wenn
  // beide fallen (Mutanten M9/M10, Nachtlauf b).
  it("startet unter StrictMode genau einmal", async () => {
    startMixedReview.mockResolvedValue(runde);
    render(<StrictMode><MemoryRouter initialEntries={[{ pathname: "/sohn/bonus/misch", state: null }]}>
      <Routes><Route path="/sohn/bonus/misch" element={<SohnMischrunde />} /></Routes>
    </MemoryRouter></StrictMode>);
    expect(await screen.findByText("Karte 1 / 1")).toBeTruthy();
    expect(startMixedReview).toHaveBeenCalledTimes(1);
  });

  // B-1774 AK 3. Rot, wenn ein gescheiterter Start keinen Kasten oder keinen Fokus bekommt.
  it("fokussiert den Kasten nach einem gescheiterten Start", async () => {
    startMixedReview.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-4", "mixed_review_stale"));
    spiele(null);
    const kasten = await screen.findByRole("alert");
    expect(kasten.textContent).toBe("Diese Mischrunde ist von gestern – starte eine neue.");
    expect(document.activeElement).toBe(kasten);
  });

  // B-1774 AK 3. Rot, wenn die abgewiesene Abgabe den Kasten ohne Fokus zeigt.
  it("fokussiert den Kasten nach einer abgewiesenen Abgabe", async () => {
    submitMixedReview.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-5", "mixed_review_completed"));
    spiele({ run: runde });
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "dog" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
    const kasten = await screen.findByRole("alert");
    expect(document.activeElement).toBe(kasten);
  });
});

/* B-1790: derselbe neue Versuch in der Mischrunde. Je Fall steht, welche Änderung ihn rot macht. */
describe("Mischrunde – nochmal versuchen (B-1790)", () => {
  const NOCHMAL = { name: "Nochmal versuchen" };

  // Entscheidung 1+3. Rot, wenn der Knopf nach 429 fehlt oder kein zweiter Start die Runde bringt.
  it("startet nach einer Überlastung auf Knopfdruck noch einmal und spielt die Runde", async () => {
    startMixedReview.mockRejectedValueOnce(new ApiError(429, "Too many requests.")).mockResolvedValueOnce(runde);
    spiele(null);
    fireEvent.click(await screen.findByRole("button", NOCHMAL));
    expect(await screen.findByText("Karte 1 / 1")).toBeTruthy();
    expect(startMixedReview).toHaveBeenCalledTimes(2);
  });

  // Entscheidung 1. Rot, wenn die Runde von gestern einen neuen Versuch anbietet.
  it("bietet nach einer fachlichen Absage keinen neuen Versuch an", async () => {
    startMixedReview.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-6", "mixed_review_stale"));
    spiele(null);
    await screen.findByRole("alert");
    expect(screen.queryByRole("button", NOCHMAL)).toBeNull();
  });

  // Entscheidung 2, nach einem geglückten neuen Versuch. Rot, wenn der Knopf aus dem gescheiterten Start an der
  // abgewiesenen Abgabe stehen bleibt.
  it("bietet nach geglücktem neuem Versuch an der Abgabe keinen Start mehr an", async () => {
    startMixedReview.mockRejectedValueOnce(new TypeError("Failed to fetch")).mockResolvedValueOnce(runde);
    submitMixedReview.mockRejectedValue(new ApiError(409, "Technical server line.", "trace-7", "mixed_review_completed"));
    spiele(null);
    fireEvent.click(await screen.findByRole("button", NOCHMAL));
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "dog" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
    await screen.findByRole("alert");
    expect(screen.queryByRole("button", NOCHMAL)).toBeNull();
  });

  // Entscheidung 2. Rot, wenn die abgewiesene Abgabe einer mitgegebenen Runde den Start-Knopf zeigt.
  it("bietet an der Abgabe keinen neuen Versuch an", async () => {
    submitMixedReview.mockRejectedValue(new TypeError("Failed to fetch"));
    spiele({ run: runde });
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "dog" } });
    fireEvent.click(screen.getByRole("button", { name: /Weiter/ }));
    await screen.findByRole("alert");
    expect(screen.queryByRole("button", NOCHMAL)).toBeNull();
  });
});
