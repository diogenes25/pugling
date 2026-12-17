import { StrictMode } from "react";
import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { beforeEach, describe, expect, it, onTestFinished, vi } from "vitest";
import { de } from "../i18n/de";
import { ApiError } from "../lib/api";
import { setLanguage } from "../lib/i18n";
import type { LootSummary, PracticeCard, ReviewOutcome } from "../lib/types";
import { AnsichtAlsKindProvider } from "./AnsichtAlsKind";

/**
 * B-284: eine Bewertung, die die Sperre verwirft, schaltet die Karte nicht weiter. Vorher lief `next()` nach `action.run`
 * immer – auch für den verworfenen zweiten Aufruf –, und ein doppeltes Enter übersprang eine Karte.
 */
const review = vi.fn();
const startSession = vi.fn();
const cards = vi.fn();
const endSession = vi.fn();
const heartbeat = vi.fn();
const cardShown = vi.fn();
const overview = vi.fn();
// B-660: der Leerzustand liest das Bonus-Training; vorgegeben ist eine Sperre ohne offene Ziele (der Block bleibt leer).
const extraTraining = vi.fn();
// B-223: der Tipp kommt auf Anfrage.
const hint = vi.fn();
// B-1561: der nächste Schritt des Rechenwegs.
const step = vi.fn();
// B-1720: Leichterschalten und Bildwechsel, je mit einem Fehlschlag.
const easier = vi.fn();
const reshuffleCardImage = vi.fn();

/**
 * Wartet, bis der Fokus-Effekt gelaufen ist (B-603). `findBy…` meldet den Fund, sobald das Element im DOM steht – außerhalb
 * von `act`; der Fokus kommt aus einem `useEffect` nach dem Commit und unter Last eine Aufgabe später. Die Zielfunktion
 * läuft in jedem Versuch neu, damit eine Suche (`screen.getBy…`) auch ein Element trifft, das ein späterer Render ersetzt
 * hat; eine vorab gesuchte Konstante ist unschädlich – ein abgehängtes Element ist nie `activeElement`.
 */
async function erwarteFokus(ziel: () => Element) {
  await waitFor(() => expect(document.activeElement).toBe(ziel()));
}

vi.mock("./SohnApp", () => ({
  // `skin`: die Aufgabe steht seit B-526 in der Sprechblase am Maskottchen.
  useSohn: () => ({ planId: 3, refreshWallet: () => {}, setStreak: () => {}, celebrate: () => {}, skin: { id: "pug", name: "Pug", emoji: "🐶", gradient: "", cost: 0, blurb: "" } }),
}));
// B-660: der Leerzustand lädt über `useAsync`, und das meldet bei 401 ab – die Sitzung ist hier nicht Gegenstand.
vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      startSession: (...a: unknown[]) => startSession(...a),
      cards: (...a: unknown[]) => cards(...a),
      review: (...a: unknown[]) => review(...a),
      heartbeat: (...a: unknown[]) => heartbeat(...a),
      endSession: (...a: unknown[]) => endSession(...a),
      cardShown: (...a: unknown[]) => cardShown(...a),
      overview: (...a: unknown[]) => overview(...a),
      extraTraining: (...a: unknown[]) => extraTraining(...a),
      hint: (...a: unknown[]) => hint(...a),
      step: (...a: unknown[]) => step(...a),
      easier: (...a: unknown[]) => easier(...a),
      reshuffleCardImage: (...a: unknown[]) => reshuffleCardImage(...a),
    },
  };
});

const { SohnPractice, NACH_BLATT_MS } = await import("./SohnPractice");

/** B-1154: die Beute, die der Mock-Server bei `end` meldet – 10 Basis-Münzen, wie eine richtige Karte des Mocks bringt. */
const LOOT_10: LootSummary = {
  coins: 10, gems: 0, lines: [{ kind: "Base", currency: "Coins", amount: 10 }], chestEarned: false, goalsToChest: 0,
  streakBefore: 0, streakAfter: 0, coinsToday: 10, chests: [],
};

/** Eine getippte Karte (`reveal: null`) ohne Auswahl und ohne Kästchen – also mit dem freien Textfeld. */
function card(itemIndex: number, prompt: string): PracticeCard {
  return { itemIndex, prompt, reveal: null } as PracticeCard;
}

beforeEach(() => {
  review.mockReset();
  startSession.mockReset().mockResolvedValue({ id: 11, testable: true });
  // B-1154: das Rundenende schließt die Sitzung selbst und zeigt die Beute aus der Antwort.
  endSession.mockReset().mockResolvedValue({ id: 11, loot: LOOT_10 });
  heartbeat.mockReset().mockResolvedValue(undefined);
  cardShown.mockReset().mockResolvedValue(undefined);
  overview.mockReset().mockResolvedValue({ currentStreak: 0, today: { positions: [] } });
  extraTraining.mockReset().mockResolvedValue({ unlocked: false, outstanding: [], exercises: [], rewardCadence: "Daily" });
  hint.mockReset();
  step.mockReset();
  easier.mockReset();
  reshuffleCardImage.mockReset();
  cards.mockReset().mockImplementation(() => Promise.resolve(["eins", "zwei", "drei"].map((prompt, i) => card(i, prompt))));
});

describe("SohnPractice, doppeltes Absenden", () => {
  // Rot, wenn `judge` nach einem verworfenen `action.run` wieder `next()` ruft: dann rückt der zweite Aufruf sofort eine
  // Karte weiter, der erste nach seiner Antwort noch eine – das Kind landet bei „drei", „zwei" kam nie.
  it("rückt bei zweimal Enter während der Prüfung genau eine Karte weiter", async () => {
    let answer!: (o: ReviewOutcome | null) => void;
    review.mockReturnValueOnce(new Promise((r) => { answer = r; }));
    render(
      <MemoryRouter initialEntries={["/sohn/practice/5"]}>
        <Routes><Route path="/sohn/practice/:positionId" element={<SohnPractice />} /></Routes>
      </MemoryRouter>,
    );

    const input = await screen.findByRole("textbox");
    expect(screen.getByText("eins")).toBeTruthy();
    fireEvent.change(input, { target: { value: "one" } });
    const form = input.closest("form")!;
    fireEvent.submit(form);
    fireEvent.submit(form);
    // Rot, wenn statt des laufenden der verworfene Aufruf weiterschaltet (`if (!ran)`): das Endbild wäre dasselbe. Das
    // leere `act` lässt den verworfenen Aufruf erst zu Ende laufen – ohne es prüfte die Zeile vor ihm und bliebe grün.
    await act(async () => {});
    expect(screen.getByText("eins")).toBeTruthy();
    await act(async () => { answer(null); });

    expect(await screen.findByText("zwei")).toBeTruthy();
    expect(screen.queryByText("drei")).toBeNull();
    expect(review).toHaveBeenCalledTimes(1);
  });

  // B-532, AK 1 (kehrt B-330/5 „rückt still weiter" um): eine gescheiterte Bewertung hält die Karte mit einer Meldung an.
  // Rot, wenn `next()` wieder nach jedem Fehlschlag läuft (dann steht „zwei" da), wenn die Meldung oder einer der beiden
  // Knöpfe fehlt, wenn das Feld die Antwort verliert, oder wenn der Fokus nicht auf „Noch einmal senden" geht (B-531).
  it("hält nach einer gescheiterten Bewertung mit Meldung an", async () => {
    await setLanguage("de");
    review.mockRejectedValueOnce(new Error("offline"));
    renderPractice();
    await answerTyped("one");

    expect(screen.getByRole("alert")).toBeTruthy();
    const nochmal = screen.getByRole("button", { name: de.sohn.practice.resend });
    expect(screen.getByRole("button", { name: de.sohn.practice.skip })).toBeTruthy();
    expect((screen.getByRole("textbox") as HTMLInputElement).value).toBe("one");
    expect(screen.getByText("eins")).toBeTruthy();
    expect(screen.queryByText("zwei")).toBeNull();
    await erwarteFokus(() => nochmal);
  });

  // B-532, AK 4 (B-333, Nachschau zu B-330): nur `plan_inactive` beendet die Runde, jeder andere Server-Fehler hält an wie
  // ein Netzfehler. Ein 403 mit anderem Code, damit beide naheliegenden Verkürzungen fallen: `e instanceof ApiError` und
  // `e.status === 403` statt des Codes – beide beendeten hier die Runde, dann fehlten Meldung und Knöpfe.
  it("hält nach einem anderen Server-Fehler an, auch bei 403", async () => {
    await setLanguage("de");
    review.mockRejectedValueOnce(new ApiError(403, "Forbidden.", "trace-6", "forbidden"));
    renderPractice();
    await answerTyped("one");

    expect(screen.getByRole("button", { name: de.sohn.practice.resend })).toBeTruthy();
    expect(screen.queryByText(de.sohn.problem.plan_inactive)).toBeNull();
    expect(screen.queryByText("zwei")).toBeNull();
  });

  // B-532, AK 2. Rot, wenn „Noch einmal senden" eine leere oder andere Nutzlast schickt, oder wenn nach dem Gelingen kein
  // Blatt folgt (dann bliebe die Meldung stehen oder die Karte rückte still weiter).
  it("schickt mit Noch einmal senden dieselbe Antwort und zeigt dann das Blatt", async () => {
    await setLanguage("de");
    review.mockRejectedValueOnce(new Error("offline")).mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    await answerTyped("one");

    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.resend }));
    await act(async () => {});

    expect(review).toHaveBeenCalledTimes(2);
    expect(review.mock.calls[1][3]).toEqual({ itemIndex: 0, givenAnswer: "one" });
    expect(praiseSheet().textContent).toContain("+10 🪙");
    expect(screen.queryByRole("alert")).toBeNull();
  });

  // B-532, AK 3. Rot, wenn „Überspringen" fehlt oder nicht weiterschaltet; und – B-531 – wenn der Fokus danach nicht im
  // Feld der nächsten Karte steht (der Knopf verschwindet mit der Meldung).
  it("schaltet mit Überspringen zur nächsten Karte", async () => {
    await setLanguage("de");
    review.mockRejectedValueOnce(new Error("offline"));
    renderPractice();
    await answerTyped("one");

    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.skip }));

    expect(await screen.findByText("zwei")).toBeTruthy();
    expect(screen.queryByRole("alert")).toBeNull();
    expect((screen.getByRole("textbox") as HTMLInputElement).value).toBe("");
    await erwarteFokus(() => screen.getByRole("textbox"));
  });

  // B-532, AK 5 (B-284). Rot, wenn „Noch einmal senden" an der Sperre von `useAction` vorbei sendet: dann gingen bei zwei
  // Klicks im selben Tick zwei Bewertungen raus. Beide Klicks in EINEM `act`, sonst fängt `disabled` den zweiten (B-325).
  it("schickt bei zweimal Noch einmal senden nur eine Bewertung", async () => {
    await setLanguage("de");
    let answer!: (o: ReviewOutcome | null) => void;
    review.mockRejectedValueOnce(new Error("offline")).mockReturnValueOnce(new Promise((r) => { answer = r; }));
    renderPractice();
    await answerTyped("one");

    const nochmal = screen.getByRole("button", { name: de.sohn.practice.resend });
    await act(async () => { fireEvent.click(nochmal); fireEvent.click(nochmal); });
    expect(review).toHaveBeenCalledTimes(2);
    await act(async () => { answer(outcome(true, null)); });

    expect(review).toHaveBeenCalledTimes(2);
    expect(praiseSheet()).toBeTruthy();
  });

  // B-532, Entscheidung 2: auch ein „Gewusst!" bewegt den Kasten. Rot, wenn der Halt nur für getippte Antworten gilt oder
  // die Urteils-Knöpfe neben der Meldung stehen bleiben (dann urteilte das Kind ein zweites Mal statt neu zu senden).
  it("hält auch eine Selbsteinschätzung an, deren Bewertung scheitert", async () => {
    await setLanguage("de");
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "eins", reveal: "one" } as PracticeCard, card(1, "zwei"),
    ]));
    review.mockRejectedValueOnce(new Error("offline"));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.knewIt }));
    await act(async () => {});

    expect(screen.getByRole("button", { name: de.sohn.practice.resend })).toBeTruthy();
    expect(screen.queryByRole("button", { name: de.sohn.practice.knewIt })).toBeNull();
    expect(screen.queryByText("zwei")).toBeNull();
  });

  // Review B-532. Rot, wenn die Meldung die Antwortfläche an eine andere Stelle im Baum setzt: React baute sie neu auf,
  // und die gewählte Option verlöre ihre Markierung – das Kind sähe nicht mehr, was es geschickt hat.
  it("behält die gewählte Option markiert, während die Meldung steht", async () => {
    await setLanguage("de");
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "la gare", reveal: null, choices: ["der Bahnhof", "die Brücke"] },
      { itemIndex: 1, prompt: "le pont", reveal: null, choices: ["der Bahnhof", "die Brücke"] },
    ] as PracticeCard[]));
    review.mockRejectedValueOnce(new Error("offline"));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: "der Bahnhof" }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.check }));
    await act(async () => {});

    expect(screen.getByRole("alert")).toBeTruthy();
    expect(screen.getByRole("button", { name: "der Bahnhof" }).getAttribute("aria-pressed")).toBe("true");
  });

  // Review B-532. Rot, wenn das Feld neben der Meldung beschreibbar bleibt: „Noch einmal senden" schickt die alte Antwort,
  // das Feld zeigte dann eine andere als die, die gesendet wird.
  it("macht das Feld nur lesbar, während die Meldung steht", async () => {
    await setLanguage("de");
    review.mockRejectedValueOnce(new Error("offline"));
    renderPractice();
    await answerTyped("one");

    expect((screen.getByRole("textbox") as HTMLInputElement).readOnly).toBe(true);
  });

  // B-532, Entscheidung 2: jede Bewertung, auch die einer Kennenlernkarte. Rot, wenn der Halt nur für getippte Antworten
  // gilt (dann rückt die Kennenlernkarte still weiter und „zwei" steht da).
  it("hält auch eine Kennenlernkarte an, deren Bewertung scheitert", async () => {
    await setLanguage("de");
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "la ville", reveal: "die Stadt", displayOnly: true } as PracticeCard, card(1, "zwei"),
    ]));
    review.mockRejectedValueOnce(new Error("offline"));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});

    expect(screen.getByRole("button", { name: de.sohn.practice.resend })).toBeTruthy();
    expect(screen.queryByText("zwei")).toBeNull();
  });

  // B-330: anders als ein Netzfehler endet ein Plan, der mitten in der Runde nicht mehr dran ist, die Runde – sonst blättert
  // das Kind weiter, ohne dass etwas zählt. Rot, wenn der Fang den Code wieder verschluckt oder danach doch weiterschaltet
  // (dann steht „zwei" statt der Meldung da). Welcher Formatierer den Satz liefert, trägt `arcadeSpielweg.test.tsx`.
  it("beendet die Runde mit dem Satz der Arcade, wenn der Plan nicht mehr dran ist", async () => {
    await setLanguage("de");
    review.mockRejectedValueOnce(new ApiError(403, "This study plan is not currently active. Ask your parent.", "trace-5", "plan_inactive"));
    render(
      <MemoryRouter initialEntries={["/sohn/practice/5"]}>
        <Routes><Route path="/sohn/practice/:positionId" element={<SohnPractice />} /></Routes>
      </MemoryRouter>,
    );

    const input = await screen.findByRole("textbox");
    fireEvent.change(input, { target: { value: "one" } });
    fireEvent.submit(input.closest("form")!);

    const meldung = await screen.findByText(de.sohn.problem.plan_inactive);
    expect(screen.queryByText("zwei")).toBeNull();
    // B-541 AK 9: das Feld ist mit der Karte verschwunden – der Fokus steht auf der Meldung. Rot, wenn der
    // `landingRef`-Zweig weiter nur nach dem Laden greift (dann liegt er auf `body`).
    await erwarteFokus(() => meldung);
  });
});

/** B-326: wie in der Klausur – ein Plan, den es nicht mehr gibt, führt zur Basis. */
describe("SohnPractice mit einem Plan, den es nicht mehr gibt", () => {
  function renderWithHome() {
    return render(
      <MemoryRouter initialEntries={["/sohn/practice/5"]}>
        <Routes>
          <Route path="/sohn/practice/:positionId" element={<SohnPractice />} />
          <Route path="/sohn" element={<p>BASIS</p>} />
        </Routes>
      </MemoryRouter>,
    );
  }

  // Rot, wenn der Start-Fehler wieder als Meldung steht.
  it("führt zur Basis statt die Serverzeile zu zeigen", async () => {
    startSession.mockRejectedValue(new ApiError(404, "Study plan not found.", "trace-9", "not_found"));
    renderWithHome();

    expect(await screen.findByText("BASIS")).toBeTruthy();
    // Absichtserklärung, kein eigener Beleg: ist die Basis da, ist der Bildschirm schon weg – rot macht ihn nur, was die
    // Zeile davor schon rot macht.
    expect(screen.queryByText(/Study plan not found/)).toBeNull();
  });

  // Rot, wenn jeder Start-Fehler zur Basis führt.
  it("zeigt einen anderen Start-Fehler weiter an", async () => {
    startSession.mockRejectedValue(new ApiError(500, "Server kaputt.", "trace-8"));
    renderWithHome();

    expect(await screen.findByText("Server kaputt. (Ref: trace-8)")).toBeTruthy();
  });
});

/** B-286: nach dem Kartenwechsel behält das Textfeld den Fokus; die neue Aufgabe kommt über die Live-Region. */
describe("SohnPractice, Ansage der neuen Aufgabe", () => {
  // Ein Screenreader sagt nur an, was in eine SCHON VORHANDENE Region hineinwächst (B-134) – darum zählt, dass es vom Laden
  // bis zur zweiten Karte derselbe Knoten ist, nicht nur, dass der Text irgendwo steht. Rot, wenn die Region in der Karte
  // sitzt oder einen `key` trägt (neuer Knoten), wenn sie fehlt, oder wenn sie dem Wechsel nicht folgt („eins").
  it("sagt jede Aufgabe in derselben Region an, ab der ersten", async () => {
    review.mockResolvedValueOnce(null);
    render(
      <MemoryRouter initialEntries={["/sohn/practice/5"]}>
        <Routes><Route path="/sohn/practice/:positionId" element={<SohnPractice />} /></Routes>
      </MemoryRouter>,
    );
    const region = taskRegion();
    expect(region.textContent).toBe("");

    const input = await screen.findByRole("textbox");
    expect(taskRegion()).toBe(region);
    expect(region.textContent).toBe("Neue Aufgabe: eins");
    fireEvent.change(input, { target: { value: "one" } });
    fireEvent.submit(input.closest("form")!);

    expect(await screen.findByText("Neue Aufgabe: zwei")).toBe(region);
  });
});

/** Die Ansage-Region der Aufgabe (das `sr-only`-Absatz-Element), nicht der Toast. */
function taskRegion(): HTMLElement {
  const region = screen.getAllByRole("status").find((el) => el.tagName === "P" && el.classList.contains("sr-only"));
  if (!region) throw new Error("keine Ansage-Region");
  return region;
}

/** B-439: das rote Blatt (B-420, B-526) – Zusicherungen auf seinen Inhalt, nicht auf irgendeinen Text der Seite. */
function mistakeCard(): HTMLElement {
  const held = document.querySelector<HTMLElement>(".lektion-blatt.falsch");
  if (!held) throw new Error("kein rotes Blatt");
  return held;
}

/** B-526: das grüne Blatt nach einer vom Server geprüften, richtigen Antwort. */
function praiseSheet(): HTMLElement {
  const sheet = document.querySelector<HTMLElement>(".lektion-blatt.richtig");
  if (!sheet) throw new Error("kein grünes Blatt");
  return sheet;
}

/** „Weiter" auf dem Blatt. */
function weiter() {
  fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));
}

/** Die Toast-/Live-Region (das `div`), nicht die Ansage-Region der Aufgabe. */
function toastRegion(): HTMLElement {
  const region = screen.getAllByRole("status").find((el) => el.tagName === "DIV" && el.classList.contains("live-region"));
  if (!region) throw new Error("keine Live-Region");
  return region;
}

function renderPractice({ strict = false }: { strict?: boolean } = {}) {
  const baum = (
    <MemoryRouter initialEntries={["/sohn/practice/5"]}>
      <Routes><Route path="/sohn/practice/:positionId" element={<SohnPractice />} /></Routes>
    </MemoryRouter>
  );
  return render(strict ? <StrictMode>{baum}</StrictMode> : baum);
}

function outcome(wasCorrect: boolean, expected: string | null): ReviewOutcome {
  return { wasCorrect, expected, awarded: wasCorrect ? 10 : 0, box: 1, dueOn: null, combo: 0, comboBonus: 0, speedBonus: 0, next: null, done: false } as ReviewOutcome;
}

async function answerTyped(text: string) {
  const input = await screen.findByRole("textbox");
  fireEvent.change(input, { target: { value: text } });
  fireEvent.submit(input.closest("form")!);
  await act(async () => {});
}

/** B-526: die Auswahl wertet erst mit „Prüfen“, und das Eingabefeld überlebt den Kartenwechsel. */
describe("SohnPractice, Antwortfläche im Raster", () => {
  beforeEach(async () => { await setLanguage("de"); });

  // AK 3 im Üben. Rot, wenn ein Tipp auf eine Option wieder sofort wertet, oder wenn „Prüfen“ nicht die markierte
  // Option schickt.
  it("wertet eine Auswahl erst mit Prüfen", async () => {
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "la gare", reveal: null, choices: ["der Bahnhof", "die Brücke"] },
      { itemIndex: 1, prompt: "le pont", reveal: null, choices: ["der Bahnhof", "die Brücke"] },
    ] as PracticeCard[]));
    review.mockResolvedValueOnce(outcome(true, null));
    renderPractice();

    fireEvent.click(await screen.findByRole("button", { name: "der Bahnhof" }));
    await act(async () => {});
    expect(review).not.toHaveBeenCalled();
    expect(screen.getByRole("heading", { name: "Wähle die richtige Antwort" })).toBeTruthy();

    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.check }));
    await act(async () => {});
    expect(review).toHaveBeenCalledTimes(1);
    expect(review.mock.calls[0][3]).toEqual({ itemIndex: 0, givenAnswer: "der Bahnhof" });
    weiter();

    // Die nächste Karte trägt dieselben Optionen – keine davon darf noch markiert sein, und „Prüfen“ ist wieder gesperrt.
    expect(await screen.findByText("le pont")).toBeTruthy();
    expect(screen.getByRole("button", { name: "der Bahnhof" }).getAttribute("aria-pressed")).toBe("false");
    expect((screen.getByRole("button", { name: de.sohn.practice.check }) as HTMLButtonElement).disabled).toBe(true);
  });

});

/** B-420: eine falsch getippte Antwort hält die Karte an, bis das Kind „Weiter" drückt. */
describe("SohnPractice, falsche Antwort", () => {
  beforeEach(async () => { await setLanguage("de"); });

  // AK 1. Rot, wenn der wrong-Zweig wieder weiterschaltet (dann steht „zwei" da) oder die Lösung/eigene Antwort fehlt.
  it("hält die Karte mit eigener Antwort und Lösung an, bis Weiter gedrückt wird", async () => {
    review.mockResolvedValueOnce(outcome(false, "die Straße"));
    renderPractice();
    await answerTyped("die Strasse");

    expect(screen.getByText("eins")).toBeTruthy();
    expect(screen.queryByText("zwei")).toBeNull();
    // B-439: die Lösung steht IN der Karte neben der eigenen Antwort – nicht nur in der Ansage-Region, die hier sr-only ist.
    const held = mistakeCard();
    expect(within(held).getByText("Lösung: die Straße")).toBeTruthy();
    // Lesbar, nicht durchgestrichen – „falsch“ sagt schon das rote Blatt.
    expect(within(held).getByText("Deine Antwort: die Strasse").tagName).not.toBe("S");
    expect(toastRegion().classList.contains("sr-only")).toBe(true);
    // Der Fokus steht auf „Weiter" – Enter trägt das Kind weiter, ohne erst zu zielen.
    const weiter = screen.getByRole("button", { name: de.sohn.practice.next });
    await erwarteFokus(() => weiter);

    fireEvent.click(weiter);
    expect(await screen.findByText("zwei")).toBeTruthy();
    expect(screen.queryByText("Deine Antwort: die Strasse")).toBeNull();
    // Zurück ins Antwortfeld der nächsten Karte – sonst müsste das Kind erst hineinklicken (Review-Fund).
    await erwarteFokus(() => screen.getByRole("textbox"));
  });

  // B-526, Entscheidung 3 (kehrt AK 2 von B-420 um). Rot, wenn ein Treffer wieder von selbst weiterspringt (dann steht
  // „zwei" da) – die Rückmeldung säße dann wieder an zwei Stellen und die Münzen wären nach einer Sekunde weg.
  it("hält auch nach einer richtigen Antwort mit dem Blatt an, bis Weiter gedrückt wird", async () => {
    review.mockResolvedValueOnce(outcome(true, "die Stadt"));
    renderPractice();
    await answerTyped("die Stadt");

    expect(screen.getByText("eins")).toBeTruthy();
    expect(screen.queryByText("zwei")).toBeNull();
    expect(praiseSheet().textContent).toContain("+10 🪙");
    // Die Ansage läuft über die Region, die schon dastand – das Blatt selbst ist keine (B-134).
    expect(toastRegion().classList.contains("sr-only")).toBe(true);
    expect(toastRegion().textContent).toBe("Richtig. +10 🪙");
    const knopf = screen.getByRole("button", { name: de.sohn.practice.next });
    await erwarteFokus(() => knopf);

    fireEvent.click(knopf);
    expect(await screen.findByText("zwei")).toBeTruthy();
    expect(document.querySelector(".lektion-blatt")).toBeNull();
    // Zurück ins Antwortfeld der nächsten Karte – sonst müsste das Kind nach jeder Karte erst hineintippen.
    await erwarteFokus(() => screen.getByRole("textbox"));
  });

  // Entscheidung 8. Rot, wenn der Tipp-Knopf unter dem Blatt weiter bedienbar ist – ein Tipp gehört vor die Antwort.
  it("nimmt den Tipp-Knopf weg, solange das Blatt steht", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }, card(1, "zwei")]));
    review.mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    expect(await screen.findByRole("button", { name: de.sohn.practice.hint })).toBeTruthy();
    await answerTyped("one");

    expect(praiseSheet()).toBeTruthy();
    expect(screen.queryByRole("button", { name: de.sohn.practice.hint })).toBeNull();
  });

  // B-223 AK 8: der Knopf holt den Tipp beim Server, zeigt ihn und darunter, was er kostet. Rot, wenn der Knopf ohne
  // Abruf aus der Karte liest (dann fehlt der Aufruf und der Text), oder die Kostenzeile fehlt.
  it("holt den Tipp beim Server und sagt, was er kostet", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true, hint: "aus der Karte" } as PracticeCard]));
    hint.mockResolvedValue({ hint: "beginnt mit o" });
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.hint }));

    expect(await screen.findByText(/beginnt mit o/, { selector: ".sub" })).toBeTruthy();
    expect(screen.getByText(de.sohn.practice.hintCost)).toBeTruthy();
    expect(hint).toHaveBeenCalledWith(3, expect.anything(), 11, 0);
    expect(screen.queryByText(/aus der Karte/)).toBeNull();
    expect(screen.queryByRole("button", { name: de.sohn.practice.hint })).toBeNull();
  });

  // B-223 (Review, 🟡): der Tipp gehört zu seiner Karte. Rot, wenn `next()` ihn nicht räumt – dann stünde der Tipp von
  // Karte A samt Kostenzeile unter Karte B, die nie abgerufen wurde.
  it("räumt den Tipp beim Wechsel zur nächsten Karte", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }, { ...card(1, "zwei"), hasHint: true }]));
    hint.mockResolvedValue({ hint: "beginnt mit o" });
    review.mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.hint }));
    expect(await screen.findByText(/beginnt mit o/, { selector: ".sub" })).toBeTruthy();
    await answerTyped("one");
    weiter();

    expect(await screen.findByText("zwei")).toBeTruthy();
    expect(screen.queryByText(/beginnt mit o/)).toBeNull();
    // B-1600: die Kosten beschreiben den neuen Knopf (verborgen) – geprüft wird die sichtbare Tippzeile.
    expect(screen.queryByText(de.sohn.practice.hintCost, { selector: "div.sub" })).toBeNull();
    expect(screen.getByRole("button", { name: de.sohn.practice.hint })).toBeTruthy();
  });

  // B-223 AK 8, Fehlschlag: eine Meldung statt eines leeren Tipps, und der Knopf bleibt für einen zweiten Versuch. Rot,
  // wenn ein abgelehnter Abruf eine leere Tippzeile samt Kostenhinweis zeigt.
  it("zeigt bei einem Fehlschlag eine Meldung statt eines leeren Tipps", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    hint.mockRejectedValue(new ApiError(404, "This card has no hint.", undefined, "not_found"));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.hint }));

    await waitFor(() => expect(toastRegion().textContent).toBe(de.sohn.practice.hintFailed));
    // B-1600: die Kosten beschreiben den Knopf (verborgen) – geprüft wird, dass keine sichtbare Tippzeile entstand.
    expect(screen.queryByText(de.sohn.practice.hintCost, { selector: "div.sub" })).toBeNull();
    expect(screen.getByRole("button", { name: de.sohn.practice.hint })).toBeTruthy();
  });

  // B-223 AK 1 im Client: eine Karte ohne Tipp hat keinen Knopf. Rot, wenn der Knopf an etwas anderem als `hasHint` hängt.
  it("zeigt ohne hasHint keinen Tipp-Knopf", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: false }]));
    renderPractice();
    await screen.findByText("eins");
    expect(screen.queryByRole("button", { name: de.sohn.practice.hint })).toBeNull();
  });

  // B-1000: the server drops only the separator hint from a set card; a real hint stays. Red when the practice
  // round hides every hint on `setAnswer` cards again.
  it("zeigt einen echten Hinweis auch auf einer Mengen-Karte", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "$x^2 - 6x + 8 = 0$"), hasHint: true, setAnswer: true }]));
    hint.mockResolvedValue({ hint: "Erst ausklammern" });
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.hint }));

    expect(await screen.findByText(/Erst ausklammern/, { selector: ".sub" })).toBeTruthy();
  });

  // B-638 AK 2: die aufgedeckte Seite einer Anzeigekarte setzt eine Formel. Rot, wenn `→ card.reveal` roh rendert.
  it("setzt eine Formel auf der aufgedeckten Seite", async () => {
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "Satz des Pythagoras", reveal: "$a^2 + b^2 = c^2$", displayOnly: true } as PracticeCard,
    ]));
    renderPractice();
    await waitFor(() => expect(document.querySelector(".rev .katex")).toBeTruthy());
  });

  // B-638 AK 7 (Review): die Meldung nach einer falschen Antwort ist auch Ansage – eine Formel-Lösung heißt dort „Formel“.
  // Rot, wenn der Toast `feedback.expected` roh trägt.
  it("sagt eine Formel-Lösung als „Formel“ an", async () => {
    cards.mockImplementation(() => Promise.resolve([card(0, "Löse die Gleichung")]));
    review.mockResolvedValueOnce(outcome(false, "$x = 2$"));
    renderPractice();
    await answerTyped("x = 3");
    expect(toastRegion().textContent).toContain("Formel");
    expect(toastRegion().textContent).not.toContain("$");
  });

  // B-638 AK 2: ein Hinweis setzt eine Formel. Rot, wenn die Hinweiszeile den abgerufenen Tipp roh rendert.
  it("setzt eine Formel im Hinweis", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    hint.mockResolvedValue({ hint: "Denk an $p = -6$" });
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.hint }));
    const zeile = (await screen.findByText(/Denk an/, { selector: ".sub" })).closest(".sub")!;
    await waitFor(() => expect(zeile.querySelector(".katex")).toBeTruthy());
  });

  // B-223 (Review): der Tipp erscheint, während der Fokus schon im Antwortfeld steht. Rot, wenn er nur sichtbar ist und
  // keine Region ihn samt Kosten ansagt – oder wenn sie die Formel als LaTeX vorliest.
  it("sagt den abgerufenen Tipp samt Kosten an", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    hint.mockResolvedValue({ hint: "Denk an $p = -6$" });
    renderPractice();
    const ansage = await screen.findByTestId("tipp-ansage");
    expect(ansage.getAttribute("role")).toBe("status");
    expect(ansage.textContent).toBe("");
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.hint }));
    await waitFor(() => expect(ansage.textContent).toContain(de.sohn.practice.hintCost));
    expect(ansage.textContent).toContain("Denk an");
    expect(ansage.textContent).not.toContain("$");
  });

  // B-223 (Review): ein Doppeltipp auf den Tipp-Knopf holt ihn einmal. Rot, wenn `holeTipp` an der Sperre von
  // `useAction` vorbeiläuft.
  it("holt den Tipp bei einem Doppeltipp nur einmal", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    hint.mockResolvedValue({ hint: "Denk an eins" });
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.hint });
    await act(async () => { fireEvent.click(knopf); fireEvent.click(knopf); });
    await screen.findByText(/Denk an eins/, { selector: ".sub" });
    expect(hint).toHaveBeenCalledTimes(1);
  });

  // Review B-526. Rot, wenn ein Doppeltipp auf „Weiter" die nächste Karte trifft: die Kennenlern-Karte wäre gebucht
  // (ein zweites `review`), ohne dass das Kind sie gesehen hat. Nach der Ruhezeit nimmt derselbe Knopf wieder an –
  // rot auch, wenn die Sperre nie endet.
  it("lässt einen Doppeltipp auf Weiter nicht auf die nächste Karte durchschlagen", async () => {
    cards.mockImplementation(() => Promise.resolve([
      card(0, "eins"), { itemIndex: 1, prompt: "la ville", reveal: "die Stadt", displayOnly: true } as PracticeCard, card(2, "drei"),
    ]));
    review.mockResolvedValue(outcome(true, null));
    renderPractice();
    await answerTyped("one");
    expect(review).toHaveBeenCalledTimes(1);

    weiter();
    // Derselbe Platz, derselbe Name: der zweite Tipp landet auf dem „Weiter" der Kennenlern-Karte.
    weiter();
    await act(async () => {});
    expect(review).toHaveBeenCalledTimes(1);
    expect(screen.getByText("la ville")).toBeTruthy();

    await act(async () => { await new Promise((r) => setTimeout(r, NACH_BLATT_MS + 30)); });
    weiter();
    await act(async () => {});
    expect(review).toHaveBeenCalledTimes(2);
    expect(await screen.findByText("drei")).toBeTruthy();
  });

  // Rot, wenn das Blatt Münzen zeigt, die es nicht gab: eine nicht wertbare Karte (nicht fällig, heute schon gewertet)
  // darf keinen Gewinn vortäuschen.
  it("zeigt auf dem Blatt keine Münzen, wenn die Antwort richtig, aber nichts wert war", async () => {
    review.mockResolvedValueOnce({ ...outcome(true, null), awarded: 2 });
    renderPractice();
    await answerTyped("die Stadt");

    expect(praiseSheet().textContent).not.toContain("🪙");
    expect(toastRegion().textContent).toBe("Richtig.");
  });

  // B-422, AK 4. Rot, wenn das Blatt das Kennzeichen `misspelled` ignoriert (dann stünde „Fast!" da) oder die Lösung
  // dabei verliert; die Wertung bleibt falsch (rotes Blatt).
  it("zeigt auf dem Blatt Falsch geschrieben samt Lösung, wenn der Server es meldet", async () => {
    review.mockResolvedValueOnce({ ...outcome(false, "clinic"), misspelled: true });
    renderPractice();
    await answerTyped("clinik");

    const held = mistakeCard();
    expect(within(held).getByText(de.sohn.test.misspelled)).toBeTruthy();
    // Die eigene Antwort fällt weg; die Lösung markiert den verschriebenen Buchstaben.
    expect(held.querySelector(".rev")!.textContent).toBe("Lösung: clinic");
    expect(held.querySelector("mark")!.textContent).toBe("c");
    expect(within(held).queryByText(/Deine Antwort/)).toBeNull();
    expect(within(held).queryByText(de.sohn.lektion.almost)).toBeNull();
    expect(toastRegion().textContent).toBe("Falsch geschrieben. Lösung: clinic");
  });

  // B-624 AK 1, die Verdrahtung: das Kennzeichen des Servers erreicht Blatt und Ansage. Rot, wenn SohnPractice `akzent`
  // nicht ins Blatt reicht (dann stünde das rote „Falsch geschrieben“ da) oder die Ansage den Akzent nicht nennt.
  it("zeigt beim Akzentfehler das halbe Blatt und sagt den Akzent an", async () => {
    review.mockResolvedValueOnce({ ...outcome(false, "école"), misspelled: true, accentSlip: true });
    renderPractice();
    await answerTyped("ecole");

    const blatt = document.querySelector<HTMLElement>(".lektion-blatt.halb");
    expect(blatt).not.toBeNull();
    expect(blatt!.textContent).toContain(de.sohn.lektion.accentSlip);
    expect(document.querySelector(".lektion-blatt.falsch")).toBeNull();
    expect(toastRegion().textContent).toBe(`${de.sohn.lektion.accentSlip} école`);
  });

  // B-422, AK 4, zweiter Teil. Rot, wenn das Etikett auch ohne Kennzeichen erscheint.
  // B-529 AK 5: die Erklärung der Bewertung landet auf dem Blatt. Rot, wenn SohnPractice `explanation` nicht ins Blatt
  // reicht – bei falsch wie bei richtig.
  it("reicht die Erklärung des Servers ins Blatt", async () => {
    cards.mockImplementation(() => Promise.resolve([card(0, "eins"), card(1, "zwei")]));
    review.mockResolvedValueOnce({ ...outcome(false, "au"), explanation: "à + le wird zu au" })
      .mockResolvedValueOnce({ ...outcome(true, "des"), explanation: "de + les wird zu des" });
    renderPractice();
    await answerTyped("à le");
    expect(document.querySelector(".lektion-blatt")!.textContent).toContain("💡 Zum Merken: à + le wird zu au");

    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));
    await screen.findByText("zwei");
    await answerTyped("des");
    expect(document.querySelector(".lektion-blatt")!.textContent).toContain("💡 Zum Merken: de + les wird zu des");
  });

  // B-530 AK 7: „Weiter" auf dem Blatt meldet die nächste Karte als sichtbar – genau einmal, und nennt sie (Code-Review:
  // der Server stempelt nur seine aktuelle Karte). Die Indizes sind absichtlich nicht 0, 1, 2. Rot, wenn `next()` den
  // Aufruf nicht macht, ihn doppelt schickt, keine Karte nennt oder die Position in der Runde statt des `itemIndex`.
  it("meldet mit Weiter die nächste Karte genau einmal als sichtbar", async () => {
    cards.mockImplementation(() => Promise.resolve([card(7, "eins"), card(4, "zwei"), card(9, "drei")]));
    review.mockResolvedValueOnce(outcome(false, "one"));
    renderPractice();
    await answerTyped("falsch");
    expect(cardShown).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));

    expect(await screen.findByText("zwei")).toBeTruthy();
    expect(cardShown).toHaveBeenCalledTimes(1);
    expect(cardShown).toHaveBeenCalledWith(3, 5, 11, 4);
  });

  // B-530 AK 7: die Meldung ist fire-and-forget. Rot, wenn `next()` auf sie wartet (dann stünde „zwei" erst nach der
  // Antwort da – hier nie) oder ihr Fehlschlag die Runde anhält.
  it("schaltet weiter, ohne auf die Meldung zu warten, auch wenn sie scheitert", async () => {
    let fail!: (e: unknown) => void;
    cardShown.mockReturnValueOnce(new Promise((_, rej) => { fail = rej; }));
    review.mockResolvedValueOnce(outcome(false, "one"));
    renderPractice();
    await answerTyped("falsch");

    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));
    expect(await screen.findByText("zwei")).toBeTruthy();
    await act(async () => { fail(new Error("offline")); });

    expect(screen.getByText("zwei")).toBeTruthy();
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("bleibt ohne Kennzeichen bei der gewohnten Absage", async () => {
    review.mockResolvedValueOnce({ ...outcome(false, "clinic"), misspelled: false });
    renderPractice();
    await answerTyped("hospital");

    const held = mistakeCard();
    expect(within(held).getByText(de.sohn.lektion.almost)).toBeTruthy();
    expect(within(held).queryByText(de.sohn.test.misspelled)).toBeNull();
    expect(within(held).getByText("Lösung: clinic")).toBeTruthy();
  });

  // AK 3. Rot, wenn der Halt an einer gelieferten Lösung hängt statt an der falschen Antwort.
  it("hält in einer Menge ohne Lösung mit der Absage an", async () => {
    review.mockResolvedValueOnce(outcome(false, null));
    renderPractice();
    await answerTyped("Hamburg");

    expect(screen.getByText("eins")).toBeTruthy();
    expect(within(mistakeCard()).getByText(de.sohn.practice.wrong)).toBeTruthy();
    expect(toastRegion().classList.contains("sr-only")).toBe(true);
    expect(screen.getByRole("button", { name: de.sohn.practice.next })).toBeTruthy();
  });

  // AK 4. Rot, wenn „Weiter" auf der letzten Karte nicht ins Rundenende führt.
  it("führt nach der letzten Karte über Weiter ins Rundenende", async () => {
    cards.mockImplementation(() => Promise.resolve([card(0, "eins")]));
    review.mockResolvedValueOnce(outcome(false, "die Stadt"));
    renderPractice();
    await answerTyped("falsch");
    expect(screen.queryByText(de.sohn.practice.roundDone)).toBeNull();

    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));
    const heading = await screen.findByText(de.sohn.practice.roundDone);
    // B-439: der Fokus geht an das Rundenende, nicht auf `body` – „Weiter" ist mit der Karte verschwunden.
    await erwarteFokus(() => heading);
  });

  // B-439. Rot, wenn „Weiter" auf dem Blatt der letzten Karte den Fokus nicht an die Überschrift des Rundenendes gibt –
  // das Blatt verschwindet samt seinem fokussierten Knopf.
  it("fokussiert das Rundenende auch nach einem Treffer auf der letzten Karte", async () => {
    cards.mockImplementation(() => Promise.resolve([card(0, "eins")]));
    review.mockResolvedValueOnce(outcome(true, "one"));
    renderPractice();
    await answerTyped("one");
    weiter();

    const heading = await screen.findByText(de.sohn.practice.roundDone);
    await erwarteFokus(() => heading);
  });

  // Rot, wenn auch „Nochmal" der Selbsteinschätzung anhält – dort stand die Lösung schon auf der Rückseite.
  it("hält bei der Selbsteinschätzung nicht an", async () => {
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "eins", reveal: "one" } as PracticeCard,
      { itemIndex: 1, prompt: "zwei", reveal: "two" } as PracticeCard,
    ]));
    review.mockResolvedValueOnce(outcome(false, "one"));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.again }));

    expect(await screen.findByText("zwei")).toBeTruthy();
  });
});

/**
 * B-531: verschwindet das fokussierte Element durch eine Handlung des Kindes, geht der Fokus an das erste Bedienbare der
 * Antwortzone – sonst fällt er auf `body`, und wer an der Tastatur oder mit Screenreader übt, verliert die Stelle.
 */
describe("SohnPractice, Fokus beim Kartenwechsel", () => {
  beforeEach(async () => { await setLanguage("de"); });

  function selbst(itemIndex: number, prompt: string): PracticeCard {
    return { itemIndex, prompt, reveal: "x" } as PracticeCard;
  }

  // AK 1. Rot, wenn der Effekt den Wechsel `front → back` ignoriert (Aufdecken ersetzt den fokussierten Knopf), oder wenn
  // er auf „Gewusst!" statt auf den ersten Knopf zielt (Entscheidung 1: Enter darf nicht der bequeme Weg zum Lob sein).
  it("setzt den Fokus nach Aufdecken auf Nochmal", async () => {
    cards.mockImplementation(() => Promise.resolve([selbst(0, "eins"), selbst(1, "zwei")]));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    await act(async () => {});

    await erwarteFokus(() => screen.getByRole("button", { name: de.sohn.practice.again }));
  });

  // AK 2. Rot, wenn der Zweig `back → front` fehlt: das Urteil nimmt seinen Knopf mit, die nächste Karte bekäme keinen Fokus.
  it("setzt den Fokus nach Gewusst in die nächste Karte", async () => {
    cards.mockImplementation(() => Promise.resolve([selbst(0, "eins"), card(1, "zwei")]));
    review.mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.knewIt }));

    expect(await screen.findByText("zwei")).toBeTruthy();
    await erwarteFokus(() => screen.getByRole("textbox"));
  });

  // AK 3. Rot, wenn der Effekt wieder nur an `phase` hängt: „Weiter" der Kennenlernkarte bleibt bei `front`, nur `idx` wechselt.
  it("setzt den Fokus nach Weiter auf einer Kennenlernkarte in das Feld der nächsten", async () => {
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "la ville", reveal: "die Stadt", displayOnly: true } as PracticeCard, card(1, "zwei"),
    ]));
    review.mockResolvedValueOnce(outcome(false, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));

    expect(await screen.findByText("zwei")).toBeTruthy();
    await erwarteFokus(() => screen.getByRole("textbox"));
  });

  // AK 4 (B-443). Rot, wenn der Kartenwechsel-Zweig auch den ersten Aufbau trifft: dann spränge beim Öffnen der Seite
  // ungefragt die Tastatur auf.
  it("setzt beim ersten Laden keinen Fokus in die Karte", async () => {
    renderPractice();
    await screen.findByRole("textbox");
    await act(async () => {});

    // Bewusst ohne `waitFor` (B-603): Die Zeile belegt eine Abwesenheit (kein ungefragter Fokus, B-443) – `waitFor` bestünde
    // sie im ersten Versuch und könnte nie rot werden. Der Takt davor gibt dem Effekt Zeit zu feuern.
    expect(document.activeElement).toBe(document.body);
  });
});

/** B-419: eine Runde, die neue Wörter gezeigt hat, sagt das am Ende und bietet die Abfrage an. */
describe("SohnPractice, Rundenende nach dem Kennenlernen", () => {
  beforeEach(async () => { await setLanguage("de"); });

  function shown(itemIndex: number, prompt: string, introduction: boolean): PracticeCard {
    return { itemIndex, prompt, reveal: "x", displayOnly: true, introduction } as PracticeCard;
  }

  // AK 5. Rot, wenn das Ende die Einführung nicht zählt oder „Jetzt abfragen" keine neue Runde startet.
  it("nennt die neuen Wörter und startet mit Jetzt abfragen eine neue Runde", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", true), shown(1, "la rue", true)]));
    review.mockResolvedValue(outcome(false, null));
    const clock = vi.spyOn(Date, "now").mockReturnValue(1_000_000);
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});
    // B-1154: das Rundenende schließt die Sitzung selbst – fünf Sekunden nach dem Start der Kennenlern-Runde.
    clock.mockReturnValue(1_005_000);
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});

    expect(await screen.findByText("2 neue Wörter kennengelernt")).toBeTruthy();
    expect(startSession).toHaveBeenCalledTimes(1);
    startSession.mockResolvedValueOnce({ id: 12, testable: true });
    clock.mockReturnValue(1_009_000); // der Klick kommt später – die Rest-Sekunden gelten fürs Rundenende
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.quizNow }));

    expect(await screen.findByText("eins")).toBeTruthy(); // die Abfrage-Runde (Standard-Karten des Mocks)
    expect(startSession).toHaveBeenCalledTimes(2);
    // Die Kennenlern-Sitzung ist geschlossen, genau einmal, und nur sie (Review-Fund: ohne `round` in den
    // Abhängigkeiten des Heartbeat-Effekts bliebe sie offen).
    await act(async () => {});
    expect(endSession.mock.calls).toEqual([[3, 5, 11]]);
    // Mit ihren Rest-Sekunden: ein Zurücksetzen der Uhr schon beim Klick schickte 0 (Review-Fund).
    expect(heartbeat).toHaveBeenCalledWith(3, 5, 11, 5, true);
    clock.mockRestore();
  });

  // B-443. Rot, wenn der Fokus nach „Jetzt abfragen" auf `body` fällt: der Knopf verschwindet mit dem Rundenende.
  it("setzt den Fokus nach Jetzt abfragen in die erste Karte", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", true)]));
    review.mockResolvedValue(outcome(false, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});
    startSession.mockResolvedValueOnce({ id: 12, testable: true });

    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.quizNow }));
    await screen.findByText("eins");
    await act(async () => {});

    // Das Antwortfeld der neuen Karte, nicht irgendein Knopf (B-515).
    await erwarteFokus(() => screen.getByRole("textbox"));
  });

  // B-515. Rot, wenn eine leere neue Runde den Fokus auf `body` fallen lässt („Jetzt abfragen" ist weg, keine Karte da).
  it("setzt den Fokus nach Jetzt abfragen auf die Überschrift, wenn nichts fällig ist", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", true)]))
      .mockImplementationOnce(() => Promise.resolve([]));
    review.mockResolvedValue(outcome(false, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});
    startSession.mockResolvedValueOnce({ id: 12, testable: true });

    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.quizNow }));
    const title = await screen.findByText(de.sohn.practice.nothingDue);
    await act(async () => {});

    await erwarteFokus(() => title);
  });

  // B-443 (Review). Rot, wenn nur Karten mit Eingabefeld den Fokus bekommen: welche Stufe die neue Runde bringt, entscheidet
  // der Server, und eine Kennenlern- oder Umdreh-Karte hat keins.
  it("setzt den Fokus nach Jetzt abfragen auch auf eine Karte ohne Eingabefeld", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", true)]))
      .mockImplementationOnce(() => Promise.resolve([shown(0, "la rue", false)]));
    review.mockResolvedValue(outcome(false, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});
    startSession.mockResolvedValueOnce({ id: 12, testable: true });

    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.quizNow }));
    await screen.findByText("la rue");
    await act(async () => {});

    await erwarteFokus(() => screen.getByRole("button", { name: de.sohn.practice.next }));
  });

  // B-518. Rot, wenn eine gescheiterte neue Runde den Fokus auf `body` fallen lässt: die Meldung (role="alert") bekommt ihn.
  it("setzt den Fokus nach Jetzt abfragen auf die Meldung, wenn die Runde scheitert", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", true)]));
    review.mockResolvedValue(outcome(false, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});
    startSession.mockRejectedValueOnce(new Error("Verbindung weg"));

    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.quizNow }));
    const meldung = await screen.findByRole("alert");
    await act(async () => {});

    await erwarteFokus(() => meldung);
  });

  // AK 5, zweiter Teil. Rot, wenn das Ende an `displayOnly` statt an `introduction` hängt.
  it("behält nach einer Kennenlern-Stufe des Tages den heutigen Bildschirm", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", false)]));
    review.mockResolvedValue(outcome(false, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));

    expect(await screen.findByText(de.sohn.practice.roundDone)).toBeTruthy();
    expect(screen.queryByRole("button", { name: de.sohn.practice.quizNow })).toBeNull();
    // B-1154: die Beute des Servers steht (hier 10 Münzen), keine Genauigkeit: nichts wurde vom Server geprüft.
    expect(await screen.findByText("+10")).toBeTruthy();
    expect(screen.queryByLabelText(/Genauigkeit/)).toBeNull();
  });

  // Review-Fund: eine Runde mischt neue und schon bekannte Karten – was die abgefragten verdient haben, bleibt stehen.
  it("zeigt in einer gemischten Runde neben den neuen Wörtern auch die verdienten Münzen", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", true), card(1, "la rue")]));
    review.mockResolvedValueOnce(outcome(false, null)).mockResolvedValueOnce(outcome(true, "die Straße"));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    await answerTyped("die Straße");
    weiter();

    expect(await screen.findByText("1 neues Wort kennengelernt")).toBeTruthy();
    expect(await screen.findByText("+10")).toBeTruthy();
    // Die Kennenlern-Karte zählt nicht in die Genauigkeit – eine geprüfte Antwort, eine richtige.
    expect(screen.getByLabelText("Genauigkeit 100 %")).toBeTruthy();
  });

  // B-526, Entscheidung 9. Rot, wenn die Genauigkeit falsche Antworten nicht zählt (dann stünde 100 %) oder ein selbst
  // vergebenes „Gewusst!" mitzählt (dann stünden 67 %): geprüft sind hier zwei getippte Antworten, eine davon richtig.
  it("rechnet die Genauigkeit nur aus Antworten, die der Server geprüft hat", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([
      card(0, "la rue"), card(1, "le pont"), { itemIndex: 2, prompt: "la gare", reveal: "der Bahnhof" } as PracticeCard,
    ]));
    review.mockResolvedValueOnce(outcome(true, null)).mockResolvedValueOnce(outcome(false, "die Brücke"))
      .mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    await answerTyped("die Straße");
    weiter();
    await answerTyped("der Fluss");
    weiter();
    // Die Ruhezeit nach dem Blatt abwarten – sonst schluckte sie das „Aufdecken" (siehe den Doppeltipp-Fall).
    await act(async () => { await new Promise((r) => setTimeout(r, NACH_BLATT_MS + 30)); });
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.knewIt }));

    expect(await screen.findByText(de.sohn.practice.roundDone)).toBeTruthy();
    expect(screen.getByLabelText("Genauigkeit 50 %")).toBeTruthy();
  });

  // Rot, wenn eine Runde nur aus Selbsteinschätzung eine Genauigkeit zeigte – sie wäre selbst vergeben.
  it("zeigt nach einer Runde nur aus Selbsteinschätzung keine Genauigkeit", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([{ itemIndex: 0, prompt: "la gare", reveal: "der Bahnhof" } as PracticeCard]));
    review.mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.knewIt }));

    expect(await screen.findByText(de.sohn.practice.roundDone)).toBeTruthy();
    expect(await screen.findByText("+10")).toBeTruthy();
    expect(screen.queryByLabelText(/Genauigkeit/)).toBeNull();
  });

  // B-1154, Entscheidung 2/3: rot, wenn das Rundenende die Frontend-Summe der Antworten (+10) statt der Beute aus `end` zeigt
  // – nur der Server kennt Zielbonus und Truhe – oder `end` nicht selbst aufruft.
  it("zeigt am Rundenende die Beute aus end, mit Zielbonus und verdienter Truhe", async () => {
    endSession.mockResolvedValue({ id: 11, loot: { ...LOOT_10, coins: 30, chestEarned: true, streakAfter: 1,
      lines: [{ kind: "Base", currency: "Coins", amount: 10 }, { kind: "Goal", currency: "Coins", amount: 20 }] } });
    cards.mockImplementationOnce(() => Promise.resolve([{ itemIndex: 0, prompt: "la gare", reveal: "der Bahnhof" } as PracticeCard]));
    review.mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.knewIt }));

    expect(await screen.findByText("+30")).toBeTruthy();
    expect(screen.queryByText("+10")).toBeNull();
    expect(screen.getByText("Zielbonus").textContent).toBe("Zielbonus +20 🪙");
    expect(screen.getByText("🎁 Truhe verdient!")).toBeTruthy();
    expect(endSession.mock.calls).toEqual([[3, 5, 11]]);
  });

  // B-1154, Entscheidung 3: rot ohne das Ref-Gate `beendet` – der doppelte Effektlauf unter StrictMode schickte `end`
  // zweimal, und das Aufräumen beim Verlassen schlösse die Sitzung ein drittes Mal.
  it("schließt die Sitzung am Rundenende genau einmal, auch unter StrictMode und beim Verlassen", async () => {
    cards.mockImplementationOnce(() => Promise.resolve([{ itemIndex: 0, prompt: "la gare", reveal: "der Bahnhof" } as PracticeCard]));
    review.mockResolvedValueOnce(outcome(true, null));
    const { unmount } = renderPractice({ strict: true });
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.knewIt }));
    expect(await screen.findByText("+10")).toBeTruthy();
    unmount();
    await act(async () => {});

    expect(endSession.mock.calls).toEqual([[3, 5, 11]]);
  });

  // B-1154 (Review-Fund 5): rot, wenn ein gescheitertes `end` `beendet` stehen lässt – das Aufräumen überspränge die Sitzung,
  // und niemand schlösse sie (erwartet 2 Aufrufe, gemessen 1).
  it("schließt die Sitzung beim Verlassen nach, wenn end am Rundenende scheiterte", async () => {
    endSession.mockRejectedValueOnce(new Error("Netz weg"));
    cards.mockImplementationOnce(() => Promise.resolve([{ itemIndex: 0, prompt: "la gare", reveal: "der Bahnhof" } as PracticeCard]));
    review.mockResolvedValueOnce(outcome(true, null));
    const { unmount } = renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.knewIt }));
    expect(await screen.findByText(de.sohn.beute.failed)).toBeTruthy();
    unmount();
    await act(async () => {});

    expect(endSession.mock.calls).toEqual([[3, 5, 11], [3, 5, 11]]);
  });

  // B-1154 (Review-Fund 4): rot, wenn die späte Antwort der alten Runde im Bild der neuen landet (`+99` statt Ladehinweis).
  it("zeigt die späte end-Antwort der alten Runde nicht im Bild der neuen", async () => {
    let spaet: (v: unknown) => void = () => {};
    endSession.mockReturnValueOnce(new Promise((res) => { spaet = res; }));
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la ville", true)]));
    review.mockResolvedValue(outcome(false, null));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    startSession.mockResolvedValueOnce({ id: 12, testable: true });
    cards.mockImplementationOnce(() => Promise.resolve([shown(0, "la rue", false)]));
    endSession.mockReturnValueOnce(new Promise(() => {})); // die neue Runde bleibt offen
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.quizNow }));
    await screen.findByText("la rue");
    // Die späte Antwort kommt mitten in der neuen Runde – vor deren Rundenende, das `beendet` erst dann überschreibt.
    await act(async () => { spaet({ id: 11, loot: { ...LOOT_10, coins: 99 } }); });
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.next }));
    expect(await screen.findByText(de.sohn.practice.roundDone)).toBeTruthy();

    expect(screen.queryByText("+99")).toBeNull();
  });
});

/**
 * B-522: der Übungsbildschirm kennt die Restversuche des Tests (`testAttemptsLeft`) und weiß, ob das Kind vom verpatzten
 * Test kommt. Er bietet keinen Test an, den der Server heute ablehnen würde, und feiert nach einer Niederlage nicht.
 */
describe("SohnPractice nach dem Test", () => {
  beforeEach(async () => { await setLanguage("de"); });

  function renderFrom(state?: { nachTest: boolean }) {
    return render(
      <MemoryRouter initialEntries={[{ pathname: "/sohn/practice/5", state }]}>
        <Routes><Route path="/sohn/practice/:positionId" element={<SohnPractice />} /></Routes>
      </MemoryRouter>,
    );
  }

  // AK 4. Rot, wenn der Knopf nur an `testable` hängt oder der Leerbildschirm die aufgebrauchten Versuche verschweigt.
  it("bietet bei aufgebrauchten Versuchen keinen Test an und sagt, wann es weitergeht", async () => {
    startSession.mockResolvedValue({ id: 11, testable: true, testAttemptsLeft: 0 });
    cards.mockImplementation(() => Promise.resolve([]));
    renderFrom({ nachTest: true });

    expect(await screen.findByText(de.sohn.practice.nothingDueAfterTest)).toBeTruthy();
    expect(screen.getByText(de.sohn.practice.attemptsUsedUp)).toBeTruthy();
    expect(screen.queryByRole("button", { name: de.sohn.practice.toTest })).toBeNull();
  });

  // AK 4 von der Startseite: dieselbe Lage ohne Herkunft. Rot, wenn der Titel nur am Navigation-State hinge.
  it("feiert auch von der Startseite nicht, wenn die Versuche aufgebraucht sind", async () => {
    startSession.mockResolvedValue({ id: 11, testable: true, testAttemptsLeft: 0 });
    cards.mockImplementation(() => Promise.resolve([]));
    renderFrom();

    expect(await screen.findByText(de.sohn.practice.nothingDueAfterTest)).toBeTruthy();
    expect(screen.queryByText(de.sohn.practice.nothingDue)).toBeNull();
  });

  // AK 5. Rot, wenn das Rundenende nur `testable` prüft.
  it("zeigt am Rundenende kein Weiter zum Test, wenn keine Versuche übrig sind", async () => {
    startSession.mockResolvedValue({ id: 11, testable: true, testAttemptsLeft: 0 });
    cards.mockImplementation(() => Promise.resolve([card(0, "eins")]));
    review.mockResolvedValueOnce(outcome(true, "eins"));
    renderFrom();
    await answerTyped("eins");
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));

    expect(await screen.findByText(de.sohn.practice.roundDone)).toBeTruthy();
    expect(screen.queryByRole("button", { name: de.sohn.practice.onToTest })).toBeNull();
  });

  // Gegenprobe zu AK 5 – sonst bliebe der Fall oben auch grün, wenn der Knopf nie erschiene. Rot, wenn das Gate auch bei
  // übrigen Versuchen sperrt.
  it("zeigt am Rundenende Weiter zum Test, solange Versuche übrig sind", async () => {
    startSession.mockResolvedValue({ id: 11, testable: true, testAttemptsLeft: 1 });
    cards.mockImplementation(() => Promise.resolve([card(0, "eins")]));
    review.mockResolvedValueOnce(outcome(true, "eins"));
    renderFrom();
    await answerTyped("eins");
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));

    expect(await screen.findByRole("button", { name: de.sohn.practice.onToTest })).toBeTruthy();
  });

  // AK 6. Rot, wenn der Titel den State nicht liest (dann stünde wieder „Nichts fällig 🎉“) oder der Knopf fehlt.
  it("feiert nach dem Test nicht, bietet ihn aber an, solange Versuche übrig sind", async () => {
    startSession.mockResolvedValue({ id: 11, testable: true, testAttemptsLeft: 1 });
    cards.mockImplementation(() => Promise.resolve([]));
    renderFrom({ nachTest: true });

    expect(await screen.findByText(de.sohn.practice.nothingDueAfterTest)).toBeTruthy();
    expect(screen.queryByText(de.sohn.practice.nothingDue)).toBeNull();
    expect(screen.getByRole("button", { name: de.sohn.practice.toTest })).toBeTruthy();
  });

  // Code-Review B-522: der State wird nach dem Lesen aus dem Verlaufseintrag entfernt, die Seite behält ihn aber. Rot,
  // wenn der Eintrag `nachTest` behält (ein späteres „Zurück" unterdrückte die Feier wieder) oder wenn das Entfernen
  // die Seite den gelesenen Wert vergessen lässt (dann stünde „Nichts fällig 🎉" da).
  it("räumt nachTest nach dem Lesen aus dem Verlauf, ohne die Seite umzustimmen", async () => {
    startSession.mockResolvedValue({ id: 11, testable: true, testAttemptsLeft: 1 });
    cards.mockImplementation(() => Promise.resolve([]));
    function Ortsstand() {
      return <output data-testid="ortsstand">{JSON.stringify(useLocation().state ?? null)}</output>;
    }
    render(
      <MemoryRouter initialEntries={[{ pathname: "/sohn/practice/5", state: { nachTest: true } }]}>
        <Routes><Route path="/sohn/practice/:positionId" element={<SohnPractice />} /></Routes>
        <Ortsstand />
      </MemoryRouter>,
    );

    expect(await screen.findByText(de.sohn.practice.nothingDueAfterTest)).toBeTruthy();
    expect(screen.getByTestId("ortsstand").textContent).toBe("null");
    expect(screen.queryByText(de.sohn.practice.nothingDue)).toBeNull();
  });

  // AK 7. Rot, wenn der neue Titel auch ohne Herkunft und mit übrigen Versuchen erscheint.
  it("bleibt von der Startseite mit übrigen Versuchen beim gewohnten Nichts fällig", async () => {
    startSession.mockResolvedValue({ id: 11, testable: true, testAttemptsLeft: 2 });
    cards.mockImplementation(() => Promise.resolve([]));
    renderFrom();

    expect(await screen.findByText(de.sohn.practice.nothingDue)).toBeTruthy();
    expect(screen.getByRole("button", { name: de.sohn.practice.toTest })).toBeTruthy();
  });

  // B-660, AK 1: der Leerzustand führt weiter – mit offener Sperre ins Bonus-Training mit DIESER Übung. Rot, wenn der
  // Leerzustand den Block nicht trägt (dann steht dort wie vorher nur „Nichts fällig“).
  it("bietet im Leerzustand das Bonus-Training mit dieser Übung an", async () => {
    cards.mockImplementation(() => Promise.resolve([]));
    overview.mockResolvedValue({ currentStreak: 0, today: { positions: [{ positionId: 5, exerciseId: 42 }] } });
    extraTraining.mockResolvedValue({ unlocked: true, outstanding: [], rewardCadence: "Daily",
      exercises: [{ exerciseId: 42, nextRunPercent: 50, done: false, repeatable: true }] });
    renderFrom();

    const link = await screen.findByRole("link", { name: de.sohn.practice.againPlay });
    expect(link.getAttribute("href")).toBe("/sohn/bonus/42");
    expect(screen.getByText(de.sohn.practice.nothingDue)).toBeTruthy();
  });
});

/** B-1561: jede geprüfte Karte lässt sich aufgeben – die Auflösung ist die letzte Hilfe. */
describe("SohnPractice, Aufgeben mit Auflösung", () => {
  beforeEach(async () => { await setLanguage("de"); });

  // Rot, wenn der Knopf das Getippte als Antwort schickte (der Server wertete es) oder `gaveUp` vergäße (ein leerer
  // Fehlversuch ohne Wiederholung), und wenn die Runde die wiederkehrende Karte nicht anhängte.
  it("schickt das Aufgeben, zeigt Lösung und Regel und hängt die Karte an", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), canGiveUp: true }]));
    review.mockResolvedValueOnce({ ...outcome(false, "one"), explanation: "Zahlwort", repeatsAtEnd: true });
    renderPractice();
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "on" } });
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.giveUp })); });

    expect(review).toHaveBeenCalledWith(expect.anything(), expect.anything(), expect.anything(),
      { itemIndex: 0, givenAnswer: null, gaveUp: true });
    const blatt = document.querySelector(".lektion-blatt")!;
    expect(blatt.textContent).toContain("one");
    expect(blatt.textContent).toContain("Zahlwort");
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next })); });
    expect(screen.getByText("noch 1 Karte")).toBeTruthy();
  });

  // Rot, wenn der Knopf an jeder getippten Karte hinge: der Server läse das Flag dort nicht, und der Knopf täte nichts.
  it("zeigt den Knopf nur, wo der Server das Aufgeben anbietet", async () => {
    cards.mockImplementation(() => Promise.resolve([card(0, "eins")]));
    renderPractice();
    await screen.findByRole("textbox");

    expect(screen.queryByRole("button", { name: de.sohn.practice.giveUp })).toBeNull();
  });

  // Erst die Hilfe davor: rot, wenn die Auflösung schon neben einem noch verdeckten Tipp stünde.
  it("bietet das Aufgeben bei einer Karte mit Tipp erst nach dem Tipp an", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true, canGiveUp: true }]));
    hint.mockResolvedValue({ hint: "beginnt mit o" });
    renderPractice();
    const tipp = await screen.findByRole("button", { name: de.sohn.practice.hint });
    expect(screen.queryByRole("button", { name: de.sohn.practice.giveUp })).toBeNull();

    fireEvent.click(tipp);

    expect(await screen.findByRole("button", { name: de.sohn.practice.giveUp })).toBeTruthy();
  });

  // Die Leiter Tipp → leichter → Auflösung: „leichter“ leert den Tipp-Text der alten Form, der Tipp ist aber genommen (der
  // Server stempelt je Karte und Tag). Rot, wenn das Aufgeben wieder am sichtbaren Tipp-Text hinge – dann verlangte die
  // Karte nach „leichter“ einen zweiten Tipp.
  it("bietet das Aufgeben nach Tipp und „leichter“ an, ohne einen zweiten Tipp", async () => {
    const frisch = { ...card(0, "eins"), hasHint: true, canGiveUp: false, canEase: true };
    cards.mockImplementation(() => Promise.resolve([frisch]));
    hint.mockResolvedValue({ hint: "beginnt mit o" });
    easier.mockResolvedValue({ ...frisch, canGiveUp: true, canEase: false, eased: true });
    renderPractice();

    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.hint }));
    await waitFor(() => expect(hint).toHaveBeenCalledTimes(1));
    expect(screen.queryByRole("button", { name: de.sohn.practice.giveUp })).toBeNull();

    await act(async () => { fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.easier })); });

    expect(await screen.findByRole("button", { name: de.sohn.practice.giveUp })).toBeTruthy();
    expect(hint).toHaveBeenCalledTimes(1);
  });
});

/** B-1561, Etappe 2: ein Treffer auf einer leichter geschalteten Karte zahlt die halben Münzen – das Blatt sagt, warum. */
describe("SohnPractice, mit Hilfe gelöst", () => {
  beforeEach(async () => { await setLanguage("de"); });

  // Rot, wenn die Zeile fehlte (ein Treffer ohne Münzen und ohne Grund) oder an jedem Treffer stünde.
  it("sagt nur nach einer leichter geschalteten Karte, dass es ohne Hilfe Münzen gibt", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), eased: true }, card(1, "zwei")]));
    review.mockResolvedValueOnce({ ...outcome(true, null), awarded: 2 }).mockResolvedValueOnce(outcome(true, null));
    renderPractice();
    await answerTyped("one");
    expect(screen.getByText(de.sohn.lektion.withHelp)).toBeTruthy();

    await act(async () => { fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next })); });
    await answerTyped("two");

    expect(document.querySelector(".lektion-blatt")).toBeTruthy();
    expect(screen.queryByText(de.sohn.lektion.withHelp)).toBeNull();
  });
});

describe("SohnPractice, Rechenweg Schritt für Schritt", () => {
  beforeEach(async () => { await setLanguage("de"); });

  // Rot, wenn der Knopf die Stufe wechselte (`easier` statt `step`), die Schritte nicht zeigte oder das Getippte verwürfe:
  // ein Schritt lässt die Form der Karte, wie sie ist.
  it("holt einen Schritt, zeigt ihn über dem Feld und lässt das Getippte stehen", async () => {
    const aufgabe = { ...card(0, "2 · 3²"), canShowStep: true, canGiveUp: true };
    cards.mockImplementation(() => Promise.resolve([aufgabe]));
    step.mockResolvedValueOnce({ ...aufgabe, canShowStep: false, eased: true, shownSteps: ["Erst die Potenz"] });
    renderPractice();
    fireEvent.change(await screen.findByRole("textbox"), { target: { value: "1" } });
    // Erst die Hilfe davor: solange ein Schritt offen ist, steht die Auflösung nicht daneben.
    expect(screen.queryByRole("button", { name: de.sohn.practice.giveUp })).toBeNull();

    await act(async () => { fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.nextStep })); });

    expect(step).toHaveBeenCalledWith(3, 5, 11, 0);
    expect(screen.getByText("Erst die Potenz")).toBeTruthy();
    expect((screen.getByRole("textbox") as HTMLInputElement).value).toBe("1");
    expect(screen.queryByRole("button", { name: de.sohn.practice.nextStep })).toBeNull();
    expect(screen.getByRole("button", { name: de.sohn.practice.giveUp })).toBeTruthy();
  });
});

/** B-598: eine aufgegebene Lernkarte kommt einmal ans Ende der Runde. */
describe("SohnPractice, Lernkarte am Rundenende", () => {
  beforeEach(async () => { await setLanguage("de"); });

  // Rot, wenn die Runde `repeatsAtEnd` überginge: der Server hat die Karte an seine Folge gehängt, die Runde hier hätte
  // sie nicht – sie endete nach einer Karte, und die Folgen liefen auseinander.
  it("hängt die Karte an, wenn der Server sie wiederholt", async () => {
    cards.mockImplementation(() => Promise.resolve([{
      itemIndex: 0, stage: 8, type: "Vocabulary", prompt: "gehen", reveal: "walk", learnCard: true, introduction: true,
    } as PracticeCard]));
    review.mockResolvedValueOnce({ ...outcome(false, "walk"), repeatsAtEnd: true });
    renderPractice();

    fireEvent.click(await screen.findByRole("button", { name: de.sohn.lernkarte.uncover }));
    fireEvent.change(screen.getByLabelText(de.sohn.lernkarte.copy), { target: { value: "walk" } });
    fireEvent.click(screen.getByRole("button", { name: de.sohn.lernkarte.ok }));
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: de.sohn.lernkarte.giveUp })); });

    expect(review).toHaveBeenCalledWith(expect.anything(), expect.anything(), expect.anything(),
      { itemIndex: 0, givenAnswer: null, gaveUp: true });
    expect(screen.getByText(de.sohn.lektion.learnAgain)).toBeTruthy();
    await act(async () => { fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next })); });

    expect(screen.getByText("noch 1 Karte")).toBeTruthy();
    expect(screen.getByRole("button", { name: de.sohn.lernkarte.uncover })).toBeTruthy();
  });
});

/*
 * B-686 (Entscheidung 1): der Buchbezug (B-588) stand auf dem weggefallenen Blatt vor dem Start und steht jetzt im Kopf
 * der Runde – gelesen aus der Plan-Übersicht, nur mit Seite.
 */
describe("SohnPractice, Buchbezug im Kopf", () => {
  beforeEach(async () => { await setLanguage("de"); });
  const mitPosition = (bookPages: string | null) => overview.mockResolvedValue({
    currentStreak: 0,
    today: { positions: [{ positionId: 5, seriesName: "Access 3", seriesUnitLabel: "Unit 2", bookPages }] },
  });

  // Rot, wenn die Runde den Buchbezug nicht zeigt (er wäre mit dem Blatt verschwunden) oder die Pille anders gebaut wird.
  it("zeigt Reihe, Unit und Seite der Position", async () => {
    mitPosition("42");
    renderPractice();
    expect((await screen.findByText("Access 3 · Unit 2 · S. 42")).classList).toContain("pfad-buchbezug");
  });

  // Rot, wenn die Pille auch ohne Seite erscheint – als halbe „Reihe · Unit“ (B-588 AK 8). Erst nach der Antwort der
  // Übersicht geprüft, sonst stünde die Abwesenheit schon vor dem Lesen fest.
  it("zeigt ohne Seite keine Pille", async () => {
    mitPosition(null);
    renderPractice();
    await screen.findByText("noch 3 Karten");
    await act(async () => { await overview.mock.results[0]?.value; });
    expect(overview).toHaveBeenCalledWith(3);
    expect(document.querySelector(".pfad-buchbezug")).toBeNull();
  });
});

/*
 * B-841 (B-704 AK 5): das Stufenband „Stufe n von m“ im Kopf der Runde, nur an einer gestuften Position.
 */
describe("SohnPractice, Stufenband im Kopf", () => {
  beforeEach(async () => { await setLanguage("de"); });
  const mitBuild = (build: unknown) => overview.mockResolvedValue({
    currentStreak: 0,
    today: { positions: [{ positionId: 5, seriesName: "Access 3", seriesUnitLabel: "Unit 2", bookPages: "42", build }] },
  });

  // Rot, wenn die Runde die Stufe der gestuften Position nicht zeigt.
  it("zeigt die Stufe einer gestuften Position", async () => {
    mitBuild({ level: 1, of: 3, playedExerciseId: 8, playedTitle: "Wörter erkennen", targetExerciseId: 5, targetTitle: "Tiere" });
    renderPractice();
    expect((await screen.findByText("Stufe 1 von 3")).classList).toContain("pfad-stufe");
  });

  // Rot, wenn das Band auch ohne Aufbau-Weg gezeichnet wird. Der Buchbezug derselben Antwort beweist, dass sie gelesen ist.
  it("zeigt ohne Aufbau-Weg kein Band", async () => {
    mitBuild(null);
    renderPractice();
    await screen.findByText("Access 3 · Unit 2 · S. 42");
    expect(document.querySelector(".pfad-stufe")).toBeNull();
  });
});

/*
 * B-1567: die Runde sagt „noch N Karten“ statt „Karte x / y“ – y wächst, wenn ein Wort ans Ende zurückkommt – und einmal je
 * Runde, warum das so ist.
 */
describe("SohnPractice, Zähler und Wiederholung", () => {
  beforeEach(async () => { await setLanguage("de"); });

  const zaehler = () => screen.getByText(/^noch \d+ Karten?$/).textContent;
  const hinweis = () => screen.getByTestId("wiederholung-hinweis").textContent;
  const weiter = async () => {
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});
  };

  // AK 1 und AK 3. Rot, wenn der Zähler wieder „Karte x / y“ zeigt, nicht mit jeder Antwort sinkt, die aktuelle Karte nicht
  // mitzählt (dann „noch 2“ am Start) oder an der letzten Karte die Einzahl verfehlt.
  it("zählt die Karten, die noch kommen, und sinkt mit jeder Antwort", async () => {
    review.mockResolvedValue(outcome(true, "x"));
    renderPractice();
    await screen.findByRole("textbox");
    expect(zaehler()).toBe("noch 3 Karten");

    await answerTyped("x");
    await weiter();
    expect(zaehler()).toBe("noch 2 Karten");

    await answerTyped("x");
    await weiter();
    expect(zaehler()).toBe("noch 1 Karte");
  });

  // AK 2 und AK 3. Eine Karte kommt ans Ende zurück: „noch N“ sinkt bei dieser Antwort nicht (die Runde ist eine Karte
  // länger, wie `Total` des Servers), und der Hinweis erscheint. Rot, wenn der Hinweis fehlt, schon vor der ersten
  // Wiederholung dasteht, oder wenn die zurückkommende Karte nicht mitgezählt wird (dann „noch 2“).
  it("nennt einmal je Runde, dass Karten zurückkommen", async () => {
    review.mockResolvedValueOnce(outcome(true, "x"))
      .mockResolvedValueOnce({ ...outcome(false, "y"), repeatsAtEnd: true } as ReviewOutcome)
      .mockResolvedValueOnce({ ...outcome(false, "z"), repeatsAtEnd: true } as ReviewOutcome);
    renderPractice();
    await screen.findByRole("textbox");

    await answerTyped("x");
    expect(hinweis()).toBe("");
    await weiter();

    await answerTyped("falsch");
    expect(hinweis()).toBe(de.sohn.practice.repeatsHint);
    await weiter();
    expect(zaehler()).toBe("noch 2 Karten");

    await answerTyped("falsch");
    await weiter();
    expect(zaehler()).toBe("noch 2 Karten");
    // Absichtserklärung, kein Beleg: die Region ist ein einziges Element mit bedingtem Text, zweimal kann der Satz dort
    // nicht stehen. „Einmal je Runde“ trägt der Schalter `wiederholt`; das Zurücksetzen belegt `lernkarte-leichter.spec.ts`.
    expect(screen.getAllByText(de.sohn.practice.repeatsHint)).toHaveLength(1);
  });

  // AK 2. Der Hinweis hängt an `repeatsAtEnd`, nicht an „falsch“: eine falsche Antwort, deren Karte nicht zurückkommt
  // (Selbsteinschätzung, Nacharbeit), darf nichts von einer Wiederholung behaupten. Rot, wenn der Hinweis an jeder falschen
  // Antwort hängt (Review 2026-12-09).
  it("schweigt bei einer falschen Antwort, deren Karte nicht zurückkommt", async () => {
    review.mockResolvedValue(outcome(false, "y"));
    renderPractice();
    await screen.findByRole("textbox");

    await answerTyped("falsch");
    expect(hinweis()).toBe("");
    await weiter();
    expect(zaehler()).toBe("noch 2 Karten");
    expect(hinweis()).toBe("");
  });
});

/*
 * B-1600: der Tipp-Knopf nennt seine Kosten, bevor das Kind ihn drückt, und ein gescheiterter Abruf lässt den Fokus nicht ins
 * Leere fallen.
 */
describe("SohnPractice, Tipp-Knopf (B-1600)", () => {
  beforeEach(async () => { await setLanguage("de"); });

  const beschreibung = (knopf: HTMLElement) =>
    (knopf.getAttribute("aria-describedby") ?? "").split(" ").map((id) => document.getElementById(id)?.textContent ?? "").join(" ");

  // AK 1. Rot, wenn der Knopf ohne Beschreibung steht – dann hört das Kind die Kosten erst, nachdem es bezahlt hat.
  it("beschreibt den Knopf mit den Kosten", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.hint });
    expect(beschreibung(knopf)).toBe(de.sohn.practice.hintCost);
  });

  // AK 2. Rot, wenn die Beschreibung in der Ansicht als Kind den Zusatz verliert – dort kostet der Tipp nichts.
  it("nennt in der Ansicht als Kind, dass nichts zählt", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    render(
      <AnsichtAlsKindProvider value={true}>
        <MemoryRouter initialEntries={["/sohn/practice/5"]}>
          <Routes><Route path="/sohn/practice/:positionId" element={<SohnPractice />} /></Routes>
        </MemoryRouter>
      </AnsichtAlsKindProvider>,
    );
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.hint });
    expect(beschreibung(knopf)).toBe(`${de.sohn.practice.hintCost} (${de.sohn.ansicht.notCounted})`);
  });

  // AK 3. Rot, wenn der Fokus nach einem Fehlschlag auf <body> liegt (der Knopf war während des Abrufs gesperrt).
  it("gibt dem Knopf nach einem Fehlschlag den Fokus zurück", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    let scheitern: (e: unknown) => void = () => {};
    hint.mockReturnValue(new Promise((_, reject) => { scheitern = reject; }));
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.hint });
    knopf.focus();
    fireEvent.click(knopf);
    // Der Browser nimmt einem gesperrten Knopf den Fokus (er fällt auf <body>); happy-dom tut das nicht – also hier von Hand.
    // (blur() lässt ihn in happy-dom auf dem gesperrten Knopf; ein entferntes Feld gibt ihn an <body> ab.)
    const weg = document.createElement("input");
    document.body.appendChild(weg);
    weg.focus();
    weg.remove();
    expect(document.activeElement).toBe(document.body);
    await act(async () => { scheitern(new ApiError(404, "This card has no hint.", undefined, "not_found")); });

    await waitFor(() => expect(toastRegion().textContent).toBe(de.sohn.practice.hintFailed));
    await waitFor(() => expect(document.activeElement).toBe(screen.getByRole("button", { name: de.sohn.practice.hint })));
  });

  // Gegenfall zu AK 3. Rot, wenn die Rückgabe den Fokus auch dann zieht, wenn das Kind inzwischen woanders steht.
  it("lässt den Fokus stehen, wenn er während des Abrufs woanders hin ging", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), hasHint: true }]));
    let scheitern: (e: unknown) => void = () => {};
    hint.mockReturnValue(new Promise((_, reject) => { scheitern = reject; }));
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.hint });
    knopf.focus();
    fireEvent.click(knopf);
    const anderswo = document.createElement("input");
    document.body.appendChild(anderswo);
    // RTL räumt nur seine eigenen Container ab – das Feld geht auch dann, wenn die Zusicherung fällt.
    onTestFinished(() => anderswo.remove());
    anderswo.focus();
    await act(async () => { scheitern(new ApiError(404, "This card has no hint.", undefined, "not_found")); });

    await waitFor(() => expect(toastRegion().textContent).toBe(de.sohn.practice.hintFailed));
    expect(document.activeElement).toBe(anderswo);
  });
});

/*
 * B-1720: jeder Knopf der Runde, der während einer Aktion gesperrt ist und nach ihrem Fehlschlag stehen bleibt, bekommt den
 * Fokus zurück – nicht nur „Tipp“ (B-1600).
 */
describe("SohnPractice, Fokus nach einem Fehlschlag (B-1720)", () => {
  beforeEach(async () => { await setLanguage("de"); });

  const abgelehnt = () => new ApiError(409, "This card cannot be made easier.", undefined, "cannot_ease");

  /** Klickt den Knopf, lässt den Fokus wie im Browser auf <body> fallen und lässt den Aufruf dann scheitern. */
  async function scheitertNachKlick(knopf: HTMLElement, mock: ReturnType<typeof vi.fn>) {
    let scheitern: (e: unknown) => void = () => {};
    mock.mockReturnValue(new Promise((_, reject) => { scheitern = reject; }));
    knopf.focus();
    fireEvent.click(knopf);
    // happy-dom nimmt einem gesperrten Knopf den Fokus nicht (siehe B-1600 AK 3) – ein entferntes Feld gibt ihn an <body>.
    const weg = document.createElement("input");
    document.body.appendChild(weg);
    weg.focus();
    weg.remove();
    expect(document.activeElement).toBe(document.body);
    await act(async () => { scheitern(abgelehnt()); });
    await waitFor(() => expect(toastRegion().textContent).not.toBe(""));
  }

  // AK 1. Rot, wenn der Fehlschlag von „Mach's mir leichter“ den Fokus auf <body> lässt.
  it("gibt „Mach's mir leichter“ den Fokus zurück", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), canEase: true }]));
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.easier });
    await scheitertNachKlick(knopf, easier);
    await erwarteFokus(() => screen.getByRole("button", { name: de.sohn.practice.easier }));
  });

  // AK 2. Rot, wenn der Fokus auf <body> bleibt oder auf dem Nachbarknopf landet (beide Knöpfe stehen nebeneinander).
  it("gibt „Zeig mir einen Schritt“ den Fokus zurück", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "2 · 3²"), canEase: true, canShowStep: true }]));
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.nextStep });
    await scheitertNachKlick(knopf, step);
    await erwarteFokus(() => screen.getByRole("button", { name: de.sohn.practice.nextStep }));
  });

  // AK 3. Rot, wenn die Lernkarte ihren Knopf nicht durchreicht und der Fokus auf <body> bleibt.
  it("gibt „Mach's mir leichter“ der Lernkarte den Fokus zurück", async () => {
    cards.mockImplementation(() => Promise.resolve([{
      itemIndex: 0, stage: 8, type: "Vocabulary", prompt: "gehen", reveal: "walk", learnCard: true, introduction: true,
      canEase: true,
    } as PracticeCard]));
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.lernkarte.uncover }));
    fireEvent.change(screen.getByLabelText(de.sohn.lernkarte.copy), { target: { value: "walk" } });
    fireEvent.click(screen.getByRole("button", { name: de.sohn.lernkarte.ok }));
    const knopf = screen.getByRole("button", { name: de.sohn.lernkarte.easier });
    await scheitertNachKlick(knopf, easier);
    await erwarteFokus(() => screen.getByRole("button", { name: de.sohn.lernkarte.easier }));
  });

  // AK 4. Rot, wenn der Fehlschlag des Bildwechsels den Fokus auf <body> lässt.
  it("gibt „anderes Bild“ den Fokus zurück", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), imageUrl: "/bild.png", imageAlt: "" }]));
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.otherImage });
    await scheitertNachKlick(knopf, reshuffleCardImage);
    await erwarteFokus(() => screen.getByRole("button", { name: de.sohn.practice.otherImage }));
  });

  // AK 5, Gegenfall. Rot, wenn die Rückgabe den Fokus auch von einem Feld wegzieht, in das das Kind inzwischen ging.
  it("lässt den Fokus stehen, wenn er während des Leichterschaltens woanders hin ging", async () => {
    cards.mockImplementation(() => Promise.resolve([{ ...card(0, "eins"), canEase: true }]));
    let scheitern: (e: unknown) => void = () => {};
    easier.mockReturnValue(new Promise((_, reject) => { scheitern = reject; }));
    renderPractice();
    const knopf = await screen.findByRole("button", { name: de.sohn.practice.easier });
    knopf.focus();
    fireEvent.click(knopf);
    const anderswo = document.createElement("input");
    document.body.appendChild(anderswo);
    // RTL räumt nur seine eigenen Container ab – das Feld geht auch dann, wenn die Zusicherung fällt.
    onTestFinished(() => anderswo.remove());
    anderswo.focus();
    await act(async () => { scheitern(abgelehnt()); });

    await waitFor(() => expect(toastRegion().textContent).not.toBe(""));
    expect(document.activeElement).toBe(anderswo);
  });
});

/*
 * B-1570 Punkt 3: die erste zurückkommende Karte füllt die Ansage des Blatts UND den Hinweis im selben Render – zwei
 * `polite`-Regionen zugleich, von denen Screenreader gelegentlich eine verlieren. Mit Blatt sagt der Toast den Hinweis mit,
 * und die Hinweis-Region schweigt; ohne Blatt sagt sie ihn allein.
 */
describe("SohnPractice, eine Ansage für den Wiederholungs-Hinweis (B-1570)", () => {
  beforeEach(async () => { await setLanguage("de"); });
  const hinweisRegion = () => screen.getByTestId("wiederholung-hinweis");

  // AK 2. Rot, wenn beide Regionen ansagen oder der Toast den Hinweis nicht trägt.
  it("hängt den Hinweis an die Ansage des Blatts und lässt die Hinweis-Region schweigen", async () => {
    review.mockResolvedValueOnce({ ...outcome(false, "y"), repeatsAtEnd: true } as ReviewOutcome);
    renderPractice();
    await answerTyped("falsch");

    expect(toastRegion().textContent).toContain(de.sohn.practice.repeatsHint);
    expect(hinweisRegion().getAttribute("aria-live")).toBe("off");
    // Sichtbar bleibt der Hinweis, wie er war.
    expect(hinweisRegion().textContent).toBe(de.sohn.practice.repeatsHint);
  });

  // Entscheidung 2 (einmal je Runde, B-1567). Rot, wenn jede weitere zurückkommende Karte den Hinweis erneut ansagt.
  it("hängt den Hinweis nur beim ersten Mal an", async () => {
    review.mockResolvedValueOnce({ ...outcome(false, "y"), repeatsAtEnd: true } as ReviewOutcome)
      .mockResolvedValueOnce({ ...outcome(false, "z"), repeatsAtEnd: true } as ReviewOutcome);
    renderPractice();
    await answerTyped("falsch");
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.next }));
    await act(async () => {});
    await answerTyped("falsch");

    expect(toastRegion().textContent).toContain("z");
    expect(toastRegion().textContent).not.toContain(de.sohn.practice.repeatsHint);
  });

  // AK 3. Rot, wenn der Hinweis ohne Blatt stumm bleibt (Selbsteinschätzung „Nochmal“: keine Ansage des Blatts).
  it("lässt die Hinweis-Region ohne Blatt selbst ansagen", async () => {
    cards.mockImplementation(() => Promise.resolve([
      { itemIndex: 0, prompt: "eins", reveal: "one" } as PracticeCard, card(1, "zwei"),
    ]));
    review.mockResolvedValueOnce({ ...outcome(false, null), repeatsAtEnd: true } as ReviewOutcome);
    renderPractice();
    fireEvent.click(await screen.findByRole("button", { name: de.sohn.practice.flip }));
    fireEvent.click(screen.getByRole("button", { name: de.sohn.practice.again }));
    await act(async () => {});

    expect(hinweisRegion().textContent).toBe(de.sohn.practice.repeatsHint);
    expect(hinweisRegion().getAttribute("aria-live")).not.toBe("off");
    expect(toastRegion().textContent).not.toContain(de.sohn.practice.repeatsHint);
  });
});

/** B-821: das freie Üben nach der erledigten Aufgabe. */
describe("SohnPractice, freies Üben", () => {
  function renderFrei(path: string) {
    return render(
      <MemoryRouter initialEntries={[path]}>
        <Routes>
          <Route path="/sohn/practice/:positionId" element={<SohnPractice />} />
        </Routes>
      </MemoryRouter>,
    );
  }

  // Rot, wenn `?frei=1` den Start nicht als freies Üben schickt: dann bezahlte/wertete der Server wie in der Lernrunde.
  it("startet mit ?frei=1 den Modus Frei", async () => {
    renderFrei("/sohn/practice/5?frei=1");
    await screen.findByText("eins");
    expect(startSession).toHaveBeenCalledWith(expect.anything(), 5, true);
  });

  // Rot, wenn die Lernrunde den Modus Frei bekäme.
  it("startet ohne ?frei die Lernrunde", async () => {
    renderFrei("/sohn/practice/5");
    await screen.findByText("eins");
    expect(startSession).toHaveBeenCalledWith(expect.anything(), 5, false);
  });

  // Rot, wenn die Ablehnung (Übung ohne Anzeigeform) als rohe Serverzeile oder gar nicht erscheint.
  it("sagt bei 409, dass es dazu kein freies Üben gibt", async () => {
    startSession.mockRejectedValue(new ApiError(409, "This exercise has no free practice.", "t-1", "free_practice_unavailable"));
    renderFrei("/sohn/practice/5?frei=1");
    expect(await screen.findByText(de.sohn.practice.freeUnavailable)).toBeTruthy();
  });

  // Rot, wenn der Leerzustand den Knopf nicht anbietet – dann bleibt „nichts fällig" eine Sackgasse.
  it("bietet im Leerzustand den Knopf zum freien Üben", async () => {
    cards.mockImplementation(() => Promise.resolve([]));
    renderFrei("/sohn/practice/5");
    expect(await screen.findByRole("button", { name: de.sohn.practice.freePlay })).toBeTruthy();
  });
});
