import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import type { ItemOutcome, TestSubmitResponse } from "../lib/types";
import { KartenMeldung, MeldungsHinweis } from "./KartenMeldung";
import { TestResult } from "./SohnTest";

/**
 * B-629: der Rückmelde-Knopf an der Karte, sein Formular und der Hinweis nach „erledigt“. Je Fall steht, welche Änderung
 * ihn rot macht.
 */
describe("KartenMeldung", () => {
  afterEach(() => vi.restoreAllMocks());

  // AK 1: rot, wenn der Knopf fehlt, weniger als acht Gründe kommen oder Absenden ohne Grund und Text frei ist.
  it("öffnet acht Gründe und sperrt Absenden ohne Grund und Text", () => {
    render(<KartenMeldung planId={3} positionId={7} itemIndex={1} />);
    fireEvent.click(screen.getByRole("button", { name: /Rückmeldung/ }));

    expect(screen.getAllByRole("button", { pressed: false })).toHaveLength(8);
    const senden = screen.getByRole("button", { name: "Absenden" }) as HTMLButtonElement;
    expect(senden.disabled).toBe(true);
    fireEvent.change(screen.getByLabelText("Willst du noch etwas dazu schreiben?"), { target: { value: "  " } });
    expect(senden.disabled).toBe(true);
    fireEvent.change(screen.getByLabelText("Willst du noch etwas dazu schreiben?"), { target: { value: "komisch" } });
    expect(senden.disabled).toBe(false);
  });

  // AK 1 + AK 3: rot, wenn die Auswahl nicht mehrfach geht, die Karte nicht mitreist oder nach dem Absenden kein Dank steht.
  it("schickt mehrere Gründe mit der Karte und dankt danach", async () => {
    const report = vi.spyOn(api, "reportFeedback").mockResolvedValue({ ids: [1, 2] });
    render(<KartenMeldung planId={3} positionId={7} itemIndex={1} />);
    fireEvent.click(screen.getByRole("button", { name: /Rückmeldung/ }));
    fireEvent.click(screen.getByRole("button", { name: "Falsch übersetzt" }));
    fireEvent.click(screen.getByRole("button", { name: "Zu schwer" }));
    expect(screen.getByRole("button", { name: "Falsch übersetzt" }).getAttribute("aria-pressed")).toBe("true");

    fireEvent.click(screen.getByRole("button", { name: "Absenden" }));
    await act(async () => {});

    expect(report).toHaveBeenCalledWith(3, 7, { reasons: ["WrongTranslation", "TooHard"], text: null, itemIndex: 1 });
    expect(screen.getByRole("status").textContent).toBe("Danke, ist angekommen!");
    expect(screen.queryByRole("button", { name: /Rückmeldung/ })).toBeNull();
  });

  // Review-Fund: rot, wenn der Knopf beim Öffnen verschwindet bzw. `aria-expanded` nicht folgt, oder wenn der Fokus beim
  // Öffnen, Abbrechen und Absenden nicht dorthin geht, wo die Handlung weitergeht (sonst fiele er auf die Seite).
  it("führt den Fokus und sagt, ob das Formular offen ist", async () => {
    vi.spyOn(api, "reportFeedback").mockResolvedValue({ ids: [1] });
    render(<KartenMeldung planId={3} positionId={7} itemIndex={0} />);
    const knopf = screen.getByRole("button", { name: /Rückmeldung/ });
    expect(knopf.getAttribute("aria-expanded")).toBe("false");

    fireEvent.click(knopf);
    await act(async () => {});
    expect(knopf.getAttribute("aria-expanded")).toBe("true");
    expect(document.activeElement?.tagName).toBe("FIELDSET");

    fireEvent.click(screen.getByRole("button", { name: "Abbrechen" }));
    await act(async () => {});
    expect(document.activeElement).toBe(knopf);

    fireEvent.click(knopf);
    fireEvent.click(screen.getByRole("button", { name: "Zu leicht" }));
    fireEvent.click(screen.getByRole("button", { name: "Absenden" }));
    await act(async () => {});
    expect(document.activeElement).toBe(screen.getByRole("status"));
  });

  // Rot, wenn die Reihenfolge der Gründe nicht die des Kindes ist (B-623, Entscheidung 4) oder ein Grund fehlt.
  it("zeigt die acht Gründe in der festen Reihenfolge", () => {
    render(<KartenMeldung planId={3} positionId={7} itemIndex={0} />);
    fireEvent.click(screen.getByRole("button", { name: /Rückmeldung/ }));
    expect(screen.getAllByRole("button", { pressed: false }).map((b) => b.textContent)).toEqual([
      "Zu schwer", "Zu leicht", "Hatten wir noch nicht im Unterricht", "Falsch übersetzt",
      "Zu viel verlangt (mehr als die Vokabel)", "Zu streng bewertet (Akzent, ein Buchstabe)",
      "Wort hat mehrere Bedeutungen", "Gut so 👍",
    ]);
  });

  // Absichtserklärung (Risiko 1): heute hört kein Vorfahre der Meldung auf Tasten; der Fall hält, dass das Formular keine
  // Taste hinauslässt, falls die Arcade einmal Tastenkürzel bekommt. Rot ohne das `stopPropagation`.
  it("lässt keinen Tastendruck aus dem Formular hinaus", () => {
    const arcade = vi.fn();
    render(<div onKeyDown={arcade}><KartenMeldung planId={3} positionId={7} itemIndex={0} /></div>);
    fireEvent.click(screen.getByRole("button", { name: /Rückmeldung/ }));
    fireEvent.keyDown(screen.getByLabelText("Willst du noch etwas dazu schreiben?"), { key: "Enter" });
    expect(arcade).not.toHaveBeenCalled();
  });
});

describe("TestResult mit Rückmeldung (B-629 AK 2)", () => {
  const result: TestSubmitResponse = {
    attemptId: 1, stage: 4, totalItems: 2, correctItems: 1, scorePercent: 50, passed: false, passPercent: 80,
    attemptsRemaining: 1, wrongMentions: [],
    items: [
      { itemIndex: 0, prompt: "hello", expected: "hallo", givenAnswer: "halo", wasCorrect: false, gapIndex: null },
      { itemIndex: 1, prompt: "goodbye", expected: "tschüss", givenAnswer: "tschüss", wasCorrect: true, gapIndex: null },
    ] satisfies ItemOutcome[],
  };

  // Rot, wenn das Ergebnisblatt keinen Knopf je Karte trägt – oder ihn auch ohne Plan (Vorschau) zeigt.
  it("trägt je Karte einen Knopf, nur mit Plan und Position", () => {
    const { unmount } = render(<TestResult result={result} onHome={() => {}} onRetry={() => {}}
      onPractice={() => {}} rueckmeldung={{ planId: 3, positionId: 7 }} />);
    expect(screen.getAllByRole("button", { name: /Rückmeldung/ })).toHaveLength(2);
    unmount();

    render(<TestResult result={result} onHome={() => {}} onRetry={() => {}} onPractice={() => {}} />);
    expect(screen.queryByRole("button", { name: /Rückmeldung/ })).toBeNull();
  });
});

describe("MeldungsHinweis (B-629 AK 3)", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn der Hinweis das Wort der Karte nicht nennt, nach „Alles klar“ stehen bleibt oder nicht quittiert wird.
  it("zeigt den erledigten Fall einmal und quittiert ihn", async () => {
    vi.spyOn(api, "feedbackNotices").mockResolvedValue([
      { id: 5, exerciseId: 9, exerciseTitle: "Unité 5", itemIndex: 2, cue: "voyage", reason: "WrongTranslation", doneAt: "2026-11-18T20:00:00Z", outcome: null, repliedAt: null, replyWaiting: false },
    ]);
    const ack = vi.spyOn(api, "ackFeedbackNotice").mockResolvedValue(undefined);
    render(<MeldungsHinweis childId={4} />);
    await act(async () => {});

    expect(screen.getByText("Deine Meldung zu „voyage“ wurde erledigt ✔")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Alles klar" }));
    await act(async () => {});

    expect(ack).toHaveBeenCalledWith(4, 5, undefined);
    expect(screen.queryByText(/wurde erledigt/)).toBeNull();
  });

  // B-769 AK 3: nach „berechtigt“ sagt der Hinweis, dass Kasten und Missionen nicht neu gebucht werden; ohne Urteil steht der
  // Satz nicht da. Rot, wenn der Satz fehlt oder an jedem Hinweis steht.
  it("nennt nach berechtigt, was nicht nachgebucht wird", async () => {
    vi.spyOn(api, "feedbackNotices").mockResolvedValue([
      { id: 6, exerciseId: 9, exerciseTitle: "Unité 5", itemIndex: 2, cue: "voyage", reason: "TooStrict", doneAt: "2026-11-18T20:00:00Z", outcome: "Justified", repliedAt: null, replyWaiting: false },
    ]);
    const { unmount } = render(<MeldungsHinweis childId={4} />);
    await act(async () => {});
    expect(screen.getByText(/Kasten, Missionen/)).toBeTruthy();
    unmount();

    vi.spyOn(api, "feedbackNotices").mockResolvedValue([
      { id: 7, exerciseId: 9, exerciseTitle: "Unité 5", itemIndex: 2, cue: "voyage", reason: "TooStrict", doneAt: "2026-11-18T20:00:00Z", outcome: "Rejected", repliedAt: null, replyWaiting: false },
    ]);
    render(<MeldungsHinweis childId={4} />);
    await act(async () => {});
    expect(screen.getByText("Deine Meldung zu „voyage“ wurde erledigt ✔")).toBeTruthy();
    expect(screen.queryByText(/Kasten, Missionen/)).toBeNull();
  });

  // B-586 AK 10: der Hinweis trägt die Antwort des Betreuers. Rot, wenn das Frontend `replyText` nicht darstellt.
  it("zeigt die Antwort des Betreuers im Hinweis", async () => {
    vi.spyOn(api, "feedbackNotices").mockResolvedValue([
      { id: 8, exerciseId: 9, exerciseTitle: "Unité 5", itemIndex: 2, cue: "voyage", reason: null, doneAt: "2026-11-18T20:00:00Z",
        outcome: null, replyText: "Voyage heißt Reise – mit s.", repliedAt: "2026-11-18T21:00:00", replyWaiting: false },
    ]);
    const ack = vi.spyOn(api, "ackFeedbackNotice").mockResolvedValue(undefined);
    render(<MeldungsHinweis childId={4} />);
    await act(async () => {});
    expect(screen.getByText("Voyage heißt Reise – mit s.")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Alles klar" }));
    await act(async () => {});
    // Die Quittung nennt die gezeigte Antwort (Review-Fund): sonst gälte eine inzwischen ersetzte als gelesen.
    expect(ack).toHaveBeenCalledWith(4, 8, "2026-11-18T21:00:00");
  });

  // Review-Fund B-586: lehnt der Server die Quittung ab (die Antwort wurde inzwischen ersetzt), lädt der Hinweis neu und
  // zeigt den neuen Text. Rot, wenn nach einer Ablehnung der alte Text stehen bleibt.
  it("lädt nach einer abgelehnten Quittung neu und zeigt die ersetzte Antwort", async () => {
    const alt = { id: 8, exerciseId: 9, exerciseTitle: "Unité 5", itemIndex: 2, cue: "voyage", reason: null,
      doneAt: "2026-11-18T20:00:00Z", outcome: null, replyText: "Mit s.", repliedAt: "2026-11-18T21:00:00", replyWaiting: false };
    const notices = vi.spyOn(api, "feedbackNotices")
      .mockResolvedValueOnce([alt])
      .mockResolvedValueOnce([{ ...alt, replyText: "Reise – mit s, nicht ß.", repliedAt: "2026-11-18T21:05:00" }]);
    vi.spyOn(api, "ackFeedbackNotice").mockRejectedValue(new Error("feedback_reply_changed"));
    render(<MeldungsHinweis childId={4} />);
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: "Alles klar" }));
    await act(async () => {});

    expect(notices).toHaveBeenCalledTimes(2);
    expect(screen.getByText("Reise – mit s, nicht ß.")).toBeTruthy();
  });

  // B-586 Entscheidung 4: eine zurückgehaltene Antwort lässt sich nicht quittieren und steht hinter den übrigen Hinweisen;
  // allein steht sie mit dem Satz „nach dem Test“ und ohne „Alles klar“. Rot, wenn der wartende Hinweis die übrigen
  // versperrt oder einen Knopf trägt, den der Server mit 409 ablehnt.
  it("stellt einen wartenden Hinweis hinten an und bietet kein Quittieren an", async () => {
    const wartend = { id: 9, exerciseId: 9, exerciseTitle: "Unité 5", itemIndex: 3, cue: "train", reason: null,
      doneAt: "2026-11-19T20:00:00Z", outcome: null, replyText: null, repliedAt: null, replyWaiting: true };
    vi.spyOn(api, "feedbackNotices").mockResolvedValue([
      wartend,
      { id: 5, exerciseId: 9, exerciseTitle: "Unité 5", itemIndex: 2, cue: "voyage", reason: "WrongTranslation", doneAt: "2026-11-18T20:00:00Z", outcome: null, repliedAt: null, replyWaiting: false },
    ]);
    const ack = vi.spyOn(api, "ackFeedbackNotice").mockResolvedValue(undefined);
    render(<MeldungsHinweis childId={4} />);
    await act(async () => {});
    expect(screen.getByText("Deine Meldung zu „voyage“ wurde erledigt ✔")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Alles klar" }));
    await act(async () => {});
    expect(ack).toHaveBeenCalledWith(4, 5, undefined);

    expect(screen.getByText("Deine Meldung zu „train“ wurde erledigt ✔")).toBeTruthy();
    expect(screen.getByText(/sobald du den Test zu dieser Übung abgegeben hast/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Alles klar" })).toBeNull();
  });
});
