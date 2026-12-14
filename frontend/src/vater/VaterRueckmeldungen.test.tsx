import { act, fireEvent, render, screen, within } from "@testing-library/react";
import { MemoryRouter, useLocation } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import type { FeedbackEntry } from "../lib/types";
import { VaterRueckmeldungen } from "./VaterRueckmeldungen";

const offen: FeedbackEntry = {
  id: 11, childId: 2, childName: "Theo", studyPlanId: 5, planPositionId: 8, exerciseId: 9, exerciseTitle: "Unit 1",
  itemIndex: 0, cue: "voyage", solution: "Reise", childAnswer: "Reiße", reason: "WrongTranslation", reach: "Everyone",
  count: 1, text: "stimmt nicht", status: "Open", createdAt: "2026-11-18T20:00:00Z", lastReportedAt: "2026-11-18T20:00:00Z",
  doneAt: null, testItemResultId: null, testAnswerCorrect: null, outcome: null,
  replyText: null, repliedAt: null, repliedByName: null, replySeenAt: null,
  repliedByMe: false,
};

// B-767: eine Meldung, die auf eine im Test falsch gewertete Antwort zeigt.
const mitTestAntwort: FeedbackEntry = { ...offen, id: 12, reason: "TooStrict", testItemResultId: 77, testAnswerCorrect: false };

/**
 * B-629 AK 4, Review-Fund: nach einem Filterwechsel stehen bis zur Antwort die alten Zeilen da – ihre Knöpfe sind gesperrt.
 * Rot, wenn die Seite `stale` nicht liest (ein Klick im Ladefenster erledigte eine Meldung des vorigen Filters).
 */
describe("VaterRueckmeldungen", () => {
  afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });

  it("sperrt die Knöpfe der alten Zeilen, solange der neue Filter lädt", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    const list = vi.spyOn(api, "listFeedback")
      .mockResolvedValueOnce([offen])
      .mockImplementationOnce(() => new Promise(() => {}));
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});
    const knopf = screen.getByRole("button", { name: /^Erledigt:/ }) as HTMLButtonElement;
    expect(knopf.disabled).toBe(false);

    fireEvent.change(screen.getByLabelText("Status"), { target: { value: "Done" } });
    await act(async () => {});

    expect(list).toHaveBeenLastCalledWith(undefined, "Done");
    expect((screen.getByRole("button", { name: /^Erledigt:/ }) as HTMLButtonElement).disabled).toBe(true);
  });

  // B-950: der Link der Startseite wählt das Kind vor. Rot, wenn die Seite `?childId=` nicht liest (sie fragt dann alle Kinder ab).
  it("wählt das Kind aus dem Link vor", async () => {
    vi.spyOn(api, "children").mockResolvedValue([{ id: 2, name: "Theo" }] as never);
    const list = vi.spyOn(api, "listFeedback").mockResolvedValue([offen]);
    render(<AuthProvider><MemoryRouter initialEntries={["/vater/rueckmeldungen?childId=2"]}><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});
    expect(list).toHaveBeenCalledWith(2, "Open");
  });

  // Review-Fund: ein Kind, das es nicht gibt, gilt als „alle Kinder“ – sonst zeigte die Auswahl „alle“, während die Liste
  // nach einer fremden Id filtert. Rot, wenn die Seite die Id ungeprüft übernimmt.
  it("nimmt ein unbekanntes Kind aus dem Link als „alle Kinder“", async () => {
    vi.spyOn(api, "children").mockResolvedValue([{ id: 5, name: "Fritz" }] as never);
    const list = vi.spyOn(api, "listFeedback").mockResolvedValue([]);
    render(<AuthProvider><MemoryRouter initialEntries={["/vater/rueckmeldungen?childId=2"]}><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});
    expect(list).toHaveBeenLastCalledWith(undefined, "Open");
    // Rot, wenn die Seite vor dem Laden der Kinder schon mit der ungeprüften Id fragt.
    expect(list).not.toHaveBeenCalledWith(2, "Open");
    expect((screen.getByLabelText("Kind") as HTMLSelectElement).value).toBe("");
  });

  // Review-Fund: scheitert das Laden der Kinder, kann die Auswahl nur „alle Kinder“ zeigen – die Liste muss dazu passen.
  // Rot, wenn die Seite dann bei der Id aus dem Link bleibt oder gar nicht mehr fragt.
  it("fragt alle Kinder ab, wenn die Kinder nicht laden", async () => {
    vi.spyOn(api, "children").mockRejectedValue(new Error("kaputt"));
    const list = vi.spyOn(api, "listFeedback").mockResolvedValue([]);
    render(<AuthProvider><MemoryRouter initialEntries={["/vater/rueckmeldungen?childId=2"]}><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});
    expect(list).toHaveBeenLastCalledWith(undefined, "Open");
    expect(list).not.toHaveBeenCalledWith(2, "Open");
  });

  // Review-Fund: die Auswahl schreibt in die URL zurück, „alle Kinder“ entfernt den Parameter. Rot, wenn der Wechsel nur im
  // State lebt (F5 oder Zurück brächte das alte Kind wieder).
  it("schreibt die Auswahl in die URL", async () => {
    vi.spyOn(api, "children").mockResolvedValue([{ id: 2, name: "Theo" }] as never);
    vi.spyOn(api, "listFeedback").mockResolvedValue([]);
    let ort = "";
    const Ort = () => { ort = useLocation().search; return null; };
    render(<AuthProvider><MemoryRouter initialEntries={["/vater/rueckmeldungen?childId=2"]}><VaterRueckmeldungen /><Ort /></MemoryRouter></AuthProvider>);
    await act(async () => {});
    fireEvent.change(screen.getByLabelText("Kind"), { target: { value: "" } });
    await act(async () => {});
    expect(ort).toBe("");
  });

  // B-769 AK 1: das Urteil gibt es nur für eine Meldung mit Test-Antwort, ohne sie bleibt „Erledigt“. Rot, wenn „Berechtigt“
  // auch ohne Bezug erscheint oder mit Bezug fehlt.
  it("zeigt Berechtigt und Abgewiesen nur an einer Meldung mit Test-Antwort", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    vi.spyOn(api, "listFeedback").mockResolvedValue([offen, mitTestAntwort]);
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    const zeilen = screen.getAllByRole("row").slice(1);
    expect(within(zeilen[0]).getByRole("button", { name: /^Erledigt:/ })).toBeTruthy();
    expect(within(zeilen[0]).queryByRole("button", { name: /^Berechtigt:/ })).toBeNull();
    expect(within(zeilen[1]).getByRole("button", { name: /^Berechtigt:/ })).toBeTruthy();
    expect(within(zeilen[1]).getByRole("button", { name: /^Abgewiesen:/ })).toBeTruthy();
    expect(within(zeilen[1]).queryByRole("button", { name: /^Erledigt:/ })).toBeNull();
    expect(within(zeilen[1]).getByText("im Test als falsch gewertet")).toBeTruthy();
  });

  // Review-Fund nach dem Merge der Nachtläufe: hat der Test die gemeldete Antwort richtig gewertet, rechnet „Berechtigt“
  // nichts nach – das Kind läse trotzdem „der Test ist nachgerechnet“. Rot, wenn das Urteil nur an `testItemResultId` hängt.
  it("bietet an einer im Test richtig gewerteten Antwort kein Urteil an", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    vi.spyOn(api, "listFeedback").mockResolvedValue([{ ...mitTestAntwort, testAnswerCorrect: true }]);
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    const zeile = screen.getAllByRole("row")[1];
    expect(within(zeile).getByRole("button", { name: /^Erledigt:/ })).toBeTruthy();
    expect(within(zeile).queryByRole("button", { name: /^Berechtigt:/ })).toBeNull();
  });

  // B-769 AK 2: während „Berechtigt“ unterwegs ist, sind die Knöpfe gesperrt, und ein zweiter Klick sendet nichts. Rot, wenn
  // `disabled={busy}` fehlt (der Knopf bliebe klickbar) oder das Urteil nicht mitgeschickt wird.
  it("sperrt die Knöpfe, solange das Urteil gesendet wird", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    vi.spyOn(api, "listFeedback").mockResolvedValue([mitTestAntwort]);
    vi.stubGlobal("confirm", () => true);
    const update = vi.spyOn(api, "updateFeedback").mockImplementation(() => new Promise(() => {}));
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    const berechtigt = screen.getByRole("button", { name: /^Berechtigt:/ }) as HTMLButtonElement;
    fireEvent.click(berechtigt);
    await act(async () => {});
    fireEvent.click(berechtigt);

    expect(update).toHaveBeenCalledTimes(1);
    expect(update).toHaveBeenCalledWith(12, "Done", "Justified", undefined);
    expect(berechtigt.disabled).toBe(true);
    expect((screen.getByRole("button", { name: /^Abgewiesen:/ }) as HTMLButtonElement).disabled).toBe(true);
  });

  // B-767: „berechtigt“ ist endgültig – die erledigte Meldung zeigt ihr Urteil und kein „Wieder öffnen“, eine abgewiesene
  // schon. Rot, wenn der Knopf an einer berechtigten Meldung steht (der Server lehnte ihn mit 409 ab).
  it("bietet an einer berechtigten Meldung kein Wieder öffnen an", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    vi.spyOn(api, "listFeedback").mockResolvedValue([
      { ...mitTestAntwort, status: "Done", outcome: "Justified" },
      { ...mitTestAntwort, id: 13, status: "Done", outcome: "Rejected" },
    ]);
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    const zeilen = screen.getAllByRole("row").slice(1);
    expect(within(zeilen[0]).getByText("berechtigt")).toBeTruthy();
    expect(within(zeilen[0]).queryByRole("button", { name: /^Wieder öffnen:/ })).toBeNull();
    expect(within(zeilen[1]).getByText("abgewiesen")).toBeTruthy();
    expect(within(zeilen[1]).getByRole("button", { name: /^Wieder öffnen:/ })).toBeTruthy();
  });

  // Review-Fund: „Berechtigt“ ist endgültig, darum fragt die Seite vorher. Rot, wenn ein „Abbrechen“ trotzdem sendet oder
  // einen Erfolg meldet (die Rückfrage fehlt oder steht in `run`).
  it("sendet nach Abbrechen der Rückfrage nichts", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    vi.spyOn(api, "listFeedback").mockResolvedValue([mitTestAntwort]);
    vi.stubGlobal("confirm", () => false);
    const update = vi.spyOn(api, "updateFeedback");
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    fireEvent.click(screen.getByRole("button", { name: /^Berechtigt:/ }));
    await act(async () => {});

    expect(update).not.toHaveBeenCalled();
    expect(screen.queryByText(/Als berechtigt erledigt/)).toBeNull();
  });

  // B-1580: „Wieder öffnen“ verwirft die Antwort ans Kind, darum fragt die Seite vorher – nur, wenn es eine Antwort gibt.
  // Rot, wenn „Abbrechen“ trotzdem sendet (Fall 1: 1 Aufruf statt 0) oder eine Meldung ohne Antwort (Fall 2) eine
  // Rückfrage bekommt (Fall 2 rechnet auf 1 Aufruf trotz confirm=false).
  it("fragt vor Wieder öffnen nur nach, wenn eine Antwort verworfen wird", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    vi.spyOn(api, "listFeedback").mockResolvedValue([
      { ...mitTestAntwort, status: "Done", outcome: "Rejected", replyText: "Zwei l." },
      { ...mitTestAntwort, id: 13, status: "Done", outcome: "Rejected", replyText: null },
    ]);
    vi.stubGlobal("confirm", () => false);
    const update = vi.spyOn(api, "updateFeedback").mockImplementation(() => new Promise(() => {}));
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    const knoepfe = screen.getAllByRole("button", { name: /^Wieder öffnen:/ });
    fireEvent.click(knoepfe[0]);
    await act(async () => {});
    expect(update).not.toHaveBeenCalled();
    fireEvent.click(knoepfe[1]);
    await act(async () => {});
    expect(update).toHaveBeenCalledTimes(1);
  });

  // B-586 AK 9: die Antwort geht mit „Erledigt“ mit, und während der Anfrage sind Feld und Knöpfe gesperrt. Rot, wenn das
  // Feld fehlt, der Text nicht mitgeschickt wird oder `disabled={busy}` am Feld oder Knopf fehlt.
  it("schickt die Antwort mit Erledigt und sperrt Feld und Knopf währenddessen", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    vi.spyOn(api, "listFeedback").mockResolvedValue([offen]);
    const update = vi.spyOn(api, "updateFeedback").mockImplementation(() => new Promise(() => {}));
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    const feld = screen.getByLabelText("Antwort an Theo zu „voyage“") as HTMLTextAreaElement;
    fireEvent.change(feld, { target: { value: "  Reise mit einem s.  " } });
    const erledigt = screen.getByRole("button", { name: /^Erledigt:/ }) as HTMLButtonElement;
    fireEvent.click(erledigt);
    await act(async () => {});
    fireEvent.click(erledigt);

    expect(update).toHaveBeenCalledTimes(1);
    expect(update).toHaveBeenCalledWith(11, "Done", undefined, "Reise mit einem s.");
    expect(erledigt.disabled).toBe(true);
    expect(feld.disabled).toBe(true);
  });

  // B-586 AK 9: eine erledigte Meldung zeigt ihre Antwort; solange das Kind sie nicht gelesen hat, lässt sie sich ersetzen
  // („Antwort senden“, nur mit Text), danach steht sie nur noch da. Rot, wenn die Antwort fehlt, nach dem Lesen noch ein
  // Feld steht oder ein leerer Entwurf gesendet werden kann.
  it("zeigt die Antwort und lässt sie nur bis zum Lesen ersetzen", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    const beantwortet = { ...offen, status: "Done" as const, doneAt: "2026-11-19T08:00:00Z", replyText: "Mit s.",
      repliedAt: "2026-11-19T08:00:00Z", repliedByName: "Papa", repliedByMe: true };
    vi.spyOn(api, "listFeedback").mockResolvedValue([
      beantwortet, { ...beantwortet, id: 14, replySeenAt: "2026-11-19T15:00:00Z" },
      // Review-Fund: die ungelesene Antwort eines anderen Betreuers ersetzt nur ihr Autor – hier kein Feld.
      { ...beantwortet, id: 15, repliedByName: "Mama", repliedByMe: false },
    ]);
    const update = vi.spyOn(api, "updateFeedback").mockResolvedValue(beantwortet);
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    const zeilen = screen.getAllByRole("row").slice(1);
    expect(within(zeilen[0]).getByText("Mit s.")).toBeTruthy();
    expect(within(zeilen[0]).getByText(/Papa · noch nicht gelesen/)).toBeTruthy();
    const senden = within(zeilen[0]).getByRole("button", { name: /^Antwort senden:/ }) as HTMLButtonElement;
    expect(senden.disabled).toBe(true);
    fireEvent.change(within(zeilen[0]).getByLabelText("Antwort an Theo zu „voyage“"), { target: { value: "Reise, mit s." } });
    fireEvent.click(senden);
    await act(async () => {});
    expect(update).toHaveBeenCalledWith(11, "Done", undefined, "Reise, mit s.");

    expect(within(zeilen[1]).getByText(/vom Kind gelesen/)).toBeTruthy();
    expect(within(zeilen[1]).queryByLabelText(/^Antwort an Theo/)).toBeNull();
    expect(within(zeilen[1]).queryByRole("button", { name: /^Antwort senden:/ })).toBeNull();
    expect(within(zeilen[2]).getByText(/Mama · noch nicht gelesen/)).toBeTruthy();
    expect(within(zeilen[2]).queryByLabelText(/^Antwort an Theo/)).toBeNull();
  });

  // Review-Fund: weist der Server die Antwort ab (inzwischen gelesen, ein anderer Betreuer war schneller), lädt die Liste
  // neu und der Entwurf bleibt. Rot, wenn nach dem Fehlschlag nicht neu geladen wird.
  it("lädt nach einer abgewiesenen Antwort neu und behält den Entwurf", async () => {
    vi.spyOn(api, "children").mockResolvedValue([]);
    const list = vi.spyOn(api, "listFeedback").mockResolvedValue([offen]);
    vi.spyOn(api, "updateFeedback").mockRejectedValue(new Error("feedback_replied"));
    render(<AuthProvider><MemoryRouter><VaterRueckmeldungen /></MemoryRouter></AuthProvider>);
    await act(async () => {});

    fireEvent.change(screen.getByLabelText("Antwort an Theo zu „voyage“"), { target: { value: "Mit s." } });
    fireEvent.click(screen.getByRole("button", { name: /^Erledigt:/ }));
    await act(async () => {});
    expect(list).toHaveBeenCalledTimes(2);
    expect((screen.getByLabelText("Antwort an Theo zu „voyage“") as HTMLTextAreaElement).value).toBe("Mit s.");
  });
});
