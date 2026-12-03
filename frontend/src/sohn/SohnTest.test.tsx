import { StrictMode } from "react";
import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { Link, MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "../lib/api";
import { setLanguage } from "../lib/i18n";
import { ArcadeScope } from "../lib/chromeText";
import type { TestItem } from "../lib/types";

/**
 * B-320: scheitert das Beantworten einer Klausurfrage, sieht das Kind die Meldung. Vorher las der Bildschirm sie aus
 * `action.message` des Renders, in dem der Klick entstand – beim ersten Fehlschlag `null`, also nichts.
 */
const startTest = vi.fn();
const nextTest = vi.fn();
const answerTest = vi.fn();
const submitTest = vi.fn();
const celebrate = vi.fn();
const setStreak = vi.fn();
const refreshWallet = vi.fn();
const overview = vi.fn();

// Ein echter Skin: der Ergebnis-Bildschirm zeichnet das Maskottchen (der Neustart-Fall erreicht ihn).
const { SKINS } = await import("../lib/skins");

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
  useSohn: () => ({ planId: 3, refreshWallet: () => refreshWallet(), setStreak: (...a: unknown[]) => setStreak(...a), skin: SKINS[0], celebrate: (...a: unknown[]) => celebrate(...a) }),
}));
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      startTest: (...a: unknown[]) => startTest(...a),
      nextTest: (...a: unknown[]) => nextTest(...a),
      answerTest: (...a: unknown[]) => answerTest(...a),
      submitTest: (...a: unknown[]) => submitTest(...a),
      overview: (...a: unknown[]) => overview(...a),
    },
  };
});

const { SohnTest } = await import("./SohnTest");

const item: TestItem = { itemIndex: 0, prompt: "the horse", stage: 3, reveal: null, choices: ["das Pferd", "das Schaf"] };

beforeEach(() => {
  startTest.mockReset().mockResolvedValue({ attemptId: 9, stage: 3, totalItems: 2 });
  nextTest.mockReset().mockResolvedValue({ item, done: false, cursor: 0, total: 2 });
  answerTest.mockReset();
  overview.mockReset().mockResolvedValue({ currentStreak: 4, today: { positions: [] } });
});

function renderTest() {
  return render(
    <MemoryRouter initialEntries={["/sohn/test/5"]}>
      <Routes><Route path="/sohn/test/:positionId" element={<SohnTest />} /></Routes>
    </MemoryRouter>,
  );
}

/** B-526: eine Auswahl wird nur markiert; gewertet wird mit dem Hauptknopf. */
async function antworte() {
  fireEvent.click(await screen.findByRole("button", { name: "das Pferd" }));
  fireEvent.click(screen.getByRole("button", { name: /^(Weiter|Next) →$/ }));
}

describe("SohnTest, Stufe je Frage (B-476)", () => {
  afterEach(async () => { await setLanguage("de"); });

  // Der Test heißt „Tippen“, diese Frage kommt aber als Auswahl. Rot, wenn die Anweisung der Stufe des Versuchs folgt
  // statt den Feldern der Karte (seit B-526 trägt die Arbeitsanweisung, was vorher die Stufen-Pille sagte).
  it("benennt die Stufe der Frage, nicht die des Versuchs", async () => {
    await setLanguage("de");
    startTest.mockResolvedValue({ attemptId: 9, stage: 4, totalItems: 2 });
    nextTest.mockResolvedValue({ item: { ...item, stage: 6 }, done: false, cursor: 0, total: 2 });
    renderTest();

    expect(await screen.findByRole("heading", { name: "Test · Wähle die richtige Antwort" })).toBeTruthy();
  });

  // B-526, Entscheidung 1: derselbe Aufbau wie beim Üben, aber als Klausur erkennbar. Rot, wenn der Test seine eigene
  // Kopffarbe verlöre (`.lektion.test`) oder den Tempo-Schalter des Übens zeigte.
  it("trägt die Kopffarbe des Tests und keinen Tempo-Schalter", async () => {
    await setLanguage("de");
    renderTest();

    await screen.findByRole("heading", { name: /^Test · / });
    expect(document.querySelector(".lektion.test")).not.toBeNull();
    expect(screen.queryByRole("button", { name: /Tempo/ })).toBeNull();
  });

  // Review B-526. Rot, wenn die Antwortfläche je Frage neu eingehängt wird (ein `key` von außen): das Feld wäre ein neuer
  // Knoten, der Fokus fiele auf `body`, und am Handy klappte die Tastatur nach jeder Frage zu. Im Test gibt es kein
  // Blatt dazwischen – hier muss derselbe Knoten überleben.
  it("lässt den Fokus beim Wechsel der Frage im Eingabefeld und zeigt kein Blatt", async () => {
    await setLanguage("de");
    const frei = { itemIndex: 0, prompt: "the horse", stage: 4, reveal: null };
    answerTest.mockResolvedValueOnce({ done: false });
    nextTest.mockResolvedValueOnce({ item: frei, done: false, cursor: 0, total: 2 })
      .mockResolvedValueOnce({ item: { ...frei, itemIndex: 1, prompt: "the sheep" }, done: false, cursor: 1, total: 2 });
    renderTest();

    const feld = await screen.findByRole("textbox");
    feld.focus();
    fireEvent.change(feld, { target: { value: "das Pferd" } });
    fireEvent.submit(feld.closest("form")!);

    expect(await screen.findByText("the sheep")).toBeTruthy();
    expect(screen.getByRole("textbox")).toBe(feld);
    await erwarteFokus(() => feld);
    // Entscheidung 1: der Test meldet nichts zurück.
    expect(document.querySelector(".lektion-blatt")).toBeNull();
  });

  // B-544 AK 3: der Test misst, er zeigt keinen Tipp – auch nicht, wenn ein älterer Server noch einen mitschickte.
  // Rot, wenn die Zeile `hinweis={item.hint && typed && …💡…}` in SohnTest zurückkehrt.
  it("zeigt auf einer getippten Stufe keinen Tipp", async () => {
    await setLanguage("de");
    const mitTipp = { itemIndex: 0, prompt: "the horse", stage: 4, reveal: null, hint: "beginnt mit P" } as TestItem;
    nextTest.mockResolvedValue({ item: mitTipp, done: false, cursor: 0, total: 2 });
    renderTest();

    await screen.findByRole("textbox");
    expect(screen.queryByText(/beginnt mit P/)).toBeNull();
    expect(screen.queryByText(/💡/)).toBeNull();
  });

  // B-35 / Review B-526: beim Aufdecken dreht sich die Karte – und die Lösung erscheint IN ihr. Rot, wenn die Lösung
  // wieder unten bei den Knöpfen stünde (die Karte drehte sich dann leer) oder schon vor dem Aufdecken irgendwo.
  it("zeigt die Lösung einer Selbsteinschätzung erst nach dem Aufdecken, und zwar in der Karte", async () => {
    await setLanguage("de");
    nextTest.mockResolvedValue({ item: { itemIndex: 0, prompt: "the horse", stage: 2, reveal: "das Pferd" }, done: false, cursor: 0, total: 2 });
    renderTest();

    const aufdecken = await screen.findByRole("button", { name: "Aufdecken 🔄" });
    expect(screen.queryByText(/das Pferd/)).toBeNull();
    fireEvent.click(aufdecken);
    const karte = document.querySelector(".fcard.flipped")!;
    expect(karte.textContent).toContain("→ das Pferd");
    expect(document.querySelector(".lektion-fuss")!.textContent).not.toContain("das Pferd");
  });

  // B-638 AK 2: die aufgedeckte Lösung setzt eine Formel. Rot, wenn `→ reveal` roh rendert.
  it("setzt eine Formel in der aufgedeckten Lösung", async () => {
    await setLanguage("de");
    nextTest.mockResolvedValue({ item: { itemIndex: 0, prompt: "Löse $x^2 = 4$", stage: 2, reveal: "$x = \\pm 2$" }, done: false, cursor: 0, total: 2 });
    renderTest();
    fireEvent.click(await screen.findByRole("button", { name: "Aufdecken 🔄" }));
    await waitFor(() => expect(document.querySelector(".fcard.flipped .rev .katex")).toBeTruthy());
  });

  // B-638 AK 2: die Auflösung einer Menge (ein Auftrag, viele Lösungen) setzt eine Formel. Rot, wenn die Zeile
  // `o.expected` roh rendert.
  it("setzt eine Formel in der Auflösung einer Menge", async () => {
    await setLanguage("de");
    nextTest.mockReset().mockResolvedValueOnce({ item: null, done: true, cursor: 0, total: 0 });
    const zeile = (itemIndex: number, expected: string) => ({ itemIndex, prompt: "Nenne die Lösungen", expected, givenAnswer: null,
      wasCorrect: false, gapIndex: null });
    submitTest.mockResolvedValueOnce({ passed: false, scorePercent: 0, passPercent: 80, correctItems: 0, totalItems: 2, stage: 3,
      items: [zeile(0, "$x = 2$"), zeile(1, "$x = 4$")], attemptsRemaining: 1 });
    renderTest();
    await waitFor(() => expect(document.querySelectorAll(".test-prompt .katex")).toHaveLength(2));
  });
});

/** Liest den Navigation-State, mit dem der Test ins Üben schickt. */
function UebenZiel() {
  const state = useLocation().state as { nachTest?: boolean } | null;
  return <p>Üben, nachTest={String(state?.nachTest === true)}</p>;
}

describe("SohnTest, Weg ins Üben (B-522)", () => {
  // AK 6, Hälfte des Tests: „▶ Üben" nach einem verpatzten Test nimmt die Herkunft mit, damit das Üben nicht feiert.
  // Rot, wenn `onPractice` ohne State navigiert.
  it("gibt dem Üben mit, dass das Kind vom Test kommt", async () => {
    await setLanguage("de");
    nextTest.mockReset().mockResolvedValueOnce({ item: null, done: true, cursor: 0, total: 0 });
    submitTest.mockResolvedValueOnce({ passed: false, scorePercent: 0, passPercent: 80, correctItems: 0, totalItems: 0, stage: 3, items: [], attemptsRemaining: 0 });
    render(
      <MemoryRouter initialEntries={["/sohn/test/5"]}>
        <Routes>
          <Route path="/sohn/test/:positionId" element={<SohnTest />} />
          <Route path="/sohn/practice/:positionId" element={<UebenZiel />} />
        </Routes>
      </MemoryRouter>,
    );

    fireEvent.click(await screen.findByRole("button", { name: "▶ Üben" }));

    expect(await screen.findByText("Üben, nachTest=true")).toBeTruthy();
  });
});

describe("SohnTest, Fehler beim Beantworten", () => {
  afterEach(async () => { await setLanguage("de"); });

  // Rot, wenn der Fehler wieder aus `action.message` des Klick-Renders gelesen wird: beim ersten Fehlschlag ist der
  // `null`, und der Bildschirm bleibt bei der Frage stehen.
  it("zeigt den ersten Fehlschlag", async () => {
    answerTest.mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-1"));
    renderTest();

    await antworte();

    expect(await screen.findByText("Server kaputt. (Ref: trace-1)")).toBeTruthy();
    // Gegenstück zum Fall darunter: ein vorübergehender Fehler lässt sich fortsetzen.
    expect(screen.getByRole("button", { name: "Weiter versuchen" })).toBeTruthy();
  });

  // B-330: ist der Plan nicht mehr dran, holt „Weiter versuchen“ nur dieselbe 403 – der Knopf wäre eine Falle. Rot, wenn er
  // auch hier steht.
  // Derselbe Fall beim Neustart aus dem Ergebnis: dort steht noch die Id des abgegebenen Versuchs. Rot, wenn `start()` sie
  // stehen lässt – dann böte „Weiter versuchen“ den alten Versuch an und holte nur wieder die 403 (Delta-Review B-330).
  it("bietet nach einem Neustart, den der Plan nicht mehr erlaubt, kein Weiter an", async () => {
    await setLanguage("de");
    nextTest.mockReset().mockResolvedValueOnce({ item: null, done: true, cursor: 0, total: 0 });
    submitTest.mockResolvedValueOnce({ passed: false, scorePercent: 0, passPercent: 80, correctItems: 0, totalItems: 0, stage: 3, items: [], attemptsRemaining: 1 });
    renderTest();

    const retry = await screen.findByRole("button", { name: "Nochmal versuchen" });
    startTest.mockRejectedValueOnce(new ApiError(403, "This study plan is not currently active. Ask your parent.", "trace-7", "plan_inactive"));
    fireEvent.click(retry);

    expect(await screen.findByText("Dieser Lernplan ist gerade nicht dran. Frag deine Eltern, welcher Plan jetzt gilt.")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Weiter versuchen" })).toBeNull();
  });

  // Und nach einem Fortsetzen: erst ein vorübergehender Fehler, dann ist der Plan nicht mehr dran. Rot, wenn `resume()` den
  // Code nicht merkt – dann stünde der Knopf weiter da.
  it("nimmt das Weiter weg, wenn das Fortsetzen auf einen Plan trifft, der nicht mehr dran ist", async () => {
    await setLanguage("de");
    answerTest.mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-1"));
    renderTest();
    await antworte();
    const resume = await screen.findByRole("button", { name: "Weiter versuchen" });

    nextTest.mockRejectedValueOnce(new ApiError(403, "This study plan is not currently active. Ask your parent.", "trace-8", "plan_inactive"));
    fireEvent.click(resume);

    expect(await screen.findByText("Dieser Lernplan ist gerade nicht dran. Frag deine Eltern, welcher Plan jetzt gilt.")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Weiter versuchen" })).toBeNull();
  });

  // B-335: der Start gelingt (die Versuchs-Id steht), aber schon die erste Frage trifft auf einen Plan, der nicht mehr dran
  // ist. Rot, wenn `start()` den Code nicht merkt – dann böte „Weiter versuchen“ den Versuch an und holte nur dieselbe 403.
  it("bietet kein Weiter an, wenn schon die erste Frage auf einen Plan trifft, der nicht mehr dran ist", async () => {
    await setLanguage("de");
    nextTest.mockReset().mockRejectedValueOnce(new ApiError(403, "This study plan is not currently active. Ask your parent.", "trace-9", "plan_inactive"));
    renderTest();

    expect(await screen.findByText("Dieser Lernplan ist gerade nicht dran. Frag deine Eltern, welcher Plan jetzt gilt.")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Weiter versuchen" })).toBeNull();
  });

  // Gegenstück zu B-335: ein vorübergehender Fehler an derselben Stelle lässt sich fortsetzen – der Versuch läuft ja schon.
  // Rot, wenn `start()` jeden Fehler als „Plan steht“ wertet.
  it("bietet Weiter an, wenn die erste Frage vorübergehend scheitert", async () => {
    await setLanguage("de");
    nextTest.mockReset().mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-10"))
      .mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 });
    renderTest();

    fireEvent.click(await screen.findByRole("button", { name: "Weiter versuchen" }));

    expect(await screen.findByRole("button", { name: "das Pferd" })).toBeTruthy();
  });

  it("bietet bei einem Plan, der nicht mehr dran ist, kein Weiter an", async () => {
    await setLanguage("de");
    answerTest.mockRejectedValueOnce(new ApiError(403, "This study plan is not currently active. Ask your parent.", "trace-6", "plan_inactive"));
    renderTest();

    await antworte();

    expect(await screen.findByText("Dieser Lernplan ist gerade nicht dran. Frag deine Eltern, welcher Plan jetzt gilt.")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Weiter versuchen" })).toBeNull();
  });

  // Rot, wenn der Fang den deutschen `errorMessage` statt des Arcade-Formatierers nimmt: dann stünde der deutsche Satz in
  // der englischen Arcade. Der Fall oben sieht das nicht – für einen Fehler ohne Code sagen beide dasselbe.
  it("meldet in der englischen Arcade den englischen Satz", async () => {
    await setLanguage("en");
    answerTest.mockRejectedValueOnce(new ApiError(429, "No attempts left.", "trace-2", "test_attempts_exhausted"));
    renderTest();

    await antworte();

    expect(await screen.findByText("You've used up your tries for today. You can have another go tomorrow.")).toBeTruthy();
  });

  // Rot, wenn das Ergebnis der Antwort nicht mehr den Zähler der Aufgabe weiterrückt – Kontrolle, dass der Erfolgsweg
  // durch den Umbau des Fehlerwegs nicht mitgerissen wird (die Antwort lief vorher wie nachher in `action.run`).
  it("rückt nach einer angenommenen Antwort zur nächsten Frage", async () => {
    answerTest.mockResolvedValueOnce({ done: false });
    nextTest.mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 })
      .mockResolvedValueOnce({ item: { ...item, itemIndex: 1, prompt: "the sheep" }, done: false, cursor: 1, total: 2 });
    renderTest();

    await antworte();

    expect(await screen.findByText("the sheep")).toBeTruthy();
  });

  // B-286: die Frage wechselt, der Fokus folgt ihr nicht – die neue Aufgabe kommt über die Live-Region, und zwar über
  // DIESELBE (B-134), auch nachdem ein Fehler die Karte kurz ersetzt hat. Rot, wenn die Region in der Karte sitzt (dann
  // entstünde sie nach „Weiter versuchen" neu, zusammen mit ihrem Text, und bliebe stumm), wenn sie fehlt, oder wenn
  // sie im Fehlerbild die alte Frage stehen lässt.
  it("sagt die fortgesetzte Frage in derselben Region an", async () => {
    await setLanguage("de");
    answerTest.mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-1"));
    // Wie der Server antwortet: die Antwort kam nicht an, der Cursor steht noch auf „the horse“ – dieselbe Frage kommt
    // wieder. Sie wird erneut angesagt, weil die Region dazwischen leer war (sie ist ja wieder dran).
    nextTest.mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 })
      .mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 });
    renderTest();
    await antworte();
    const resume = await screen.findByRole("button", { name: "Weiter versuchen" });
    const region = taskRegion();
    expect(region.textContent).toBe("");

    fireEvent.click(resume);
    // B-339: Bis die nächste Frage da ist, wird nichts angesagt, und die alte Karte ist nicht mehr anklickbar. Rot, wenn
    // `resume` die alte Frage beim Nachladen stehen lässt. (Hier scheiterte die Antwort; den häufigeren Fall – Antwort
    // angenommen, nur die nächste Frage scheitert – fährt der Fall darunter.)
    expect(region.textContent).toBe("");
    expect(screen.queryByRole("button", { name: "das Pferd" })).toBeNull();

    expect(await screen.findByText("Neue Aufgabe: the horse")).toBe(region);
  });

  // B-339, der Fall, für den „Weiter versuchen" vor allem da ist: die Antwort ist angenommen, nur das Holen der nächsten
  // Frage scheitert. Das beantwortete „the horse" darf danach nicht noch einmal als neue Aufgabe kommen. Rot, wenn `resume`
  // die alte Frage beim Nachladen stehen lässt – dieselbe Mutante wie der Fall darüber, keine eigene; dieser hier fährt den
  // Weg, für den die Behebung vor allem da ist.
  it("sagt nach angenommener Antwort und gescheiterter nächster Frage die alte nicht erneut an", async () => {
    await setLanguage("de");
    answerTest.mockResolvedValueOnce({ done: false });
    nextTest.mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 })
      .mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-2"))
      .mockResolvedValueOnce({ item: { ...item, itemIndex: 1, prompt: "the sheep" }, done: false, cursor: 1, total: 2 });
    renderTest();
    await antworte();
    const resume = await screen.findByRole("button", { name: "Weiter versuchen" });
    const region = taskRegion();

    fireEvent.click(resume);
    expect(region.textContent).toBe("");
    expect(screen.queryByRole("button", { name: "das Pferd" })).toBeNull();

    expect(await screen.findByText("Neue Aufgabe: the sheep")).toBe(region);
  });

  // Die englische Arcade sagt englisch an. Hält nur „immer Deutsch“ fern; ob `useChromeT` oder die globale Sprache
  // antwortet, trennt der Fall nicht – in der Arcade ist beides dieselbe.
  it("sagt die Aufgabe in der englischen Arcade englisch an", async () => {
    await setLanguage("en");
    render(
      <ArcadeScope>
        <MemoryRouter initialEntries={["/sohn/test/5"]}>
          <Routes><Route path="/sohn/test/:positionId" element={<SohnTest />} /></Routes>
        </MemoryRouter>
      </ArcadeScope>,
    );

    expect(await screen.findByText("New task: the horse")).toBe(taskRegion());
  });

  // B-325 (AK 3 von B-320). Rot, wenn `answerAndAdvance` die Sperre verliert (`action.run(fn)` → `fn()`) oder die
  // Ref-Prüfung in `useAction.run` fehlt: dann schickt ein Doppelklick zwei Antworten auf dieselbe Cursor-Frage. Die
  // Antwort hängt, bis beide Klicks durch sind.
  it("schickt bei einem Doppelklick eine Antwort und zeigt nichts", async () => {
    let ack!: (v: { done: boolean }) => void;
    answerTest.mockReturnValueOnce(new Promise((r) => { ack = r; }));
    nextTest.mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 })
      .mockResolvedValueOnce({ item: { ...item, itemIndex: 1, prompt: "the sheep" }, done: false, cursor: 1, total: 2 });
    renderTest();

    fireEvent.click(await screen.findByRole("button", { name: "das Pferd" }));
    const button = screen.getByRole("button", { name: "Weiter →" });
    // Beide Klicks in EINEM `act`: dazwischen rendert React nicht, `disabled={action.busy}` steht also noch nicht am Knopf –
    // nur so trifft der zweite Klick die Ref-Sperre selbst (gemessen: mit zwei einzelnen `fireEvent` fing `disabled` ihn ab,
    // und die Mutante „Ref-Prüfung weg“ blieb grün).
    act(() => { fireEvent.click(button); fireEvent.click(button); });
    await act(async () => { ack({ done: false }); });

    expect(await screen.findByText("the sheep")).toBeTruthy();
    expect(answerTest).toHaveBeenCalledTimes(1);
    // Fällt nur als Nebenwirkung der Mutante (die zweite, ungemockte Antwort wirft) – kein eigener Beleg für „zeigt nichts“.
    expect(document.querySelector(".error-box")).toBeNull();
  });
});

/**
 * B-541: dieselbe Regel wie im Üben (B-531) – nimmt eine Handlung des Kindes den fokussierten Knopf mit, landet der
 * Fokus dort, wo es als Nächstes handelt. Sonst fiele er auf `body`, und wer an der Tastatur oder mit Screenreader
 * prüft, verlöre die Stelle.
 */
describe("SohnTest, Fokus nach jeder Handlung (B-541)", () => {
  beforeEach(async () => { await setLanguage("de"); });
  const selbst = { itemIndex: 0, prompt: "the horse", stage: 2, reveal: "das Pferd" };
  const fertig = { passed: false, scorePercent: 50, passPercent: 80, correctItems: 1, totalItems: 2, stage: 3, items: [], attemptsRemaining: 1 };

  // AK 1. Rot, wenn `onReveal` die Absicht nicht setzt oder der Effekt nicht an `revealed` hängt.
  it("steht nach dem Aufdecken auf „Nicht gewusst“", async () => {
    nextTest.mockResolvedValue({ item: selbst, done: false, cursor: 0, total: 2 });
    renderTest();

    fireEvent.click(await screen.findByRole("button", { name: "Aufdecken 🔄" }));

    await erwarteFokus(() => screen.getByRole("button", { name: "Nicht gewusst" }));
  });

  // AK 2. Rot, wenn der Effekt nicht an der Frage hängt (dann bleibt der Fokus beim verschwundenen „Gewusst“).
  it("steht nach dem Urteil auf „Aufdecken“ der nächsten Frage", async () => {
    answerTest.mockResolvedValueOnce({ done: false });
    nextTest.mockResolvedValueOnce({ item: selbst, done: false, cursor: 0, total: 2 })
      .mockResolvedValueOnce({ item: { ...selbst, itemIndex: 1, prompt: "the sheep", reveal: "das Schaf" }, done: false, cursor: 1, total: 2 });
    renderTest();
    fireEvent.click(await screen.findByRole("button", { name: "Aufdecken 🔄" }));

    fireEvent.click(screen.getByRole("button", { name: "Gewusst" }));
    await screen.findByText("the sheep");
    await act(async () => {});

    await erwarteFokus(() => screen.getByRole("button", { name: "Aufdecken 🔄" }));
  });

  // AK 3. Rot, wenn der Effekt die Absicht verbraucht, obwohl er kein Ziel fand (dann lief er, während `action.busy` die
  // alte Frage sperrte). Dass der Effekt an `action.busy` hängt, trägt dieser Fall NICHT, und kein anderer: die neue
  // Frage kommt im selben Render wie `busy = false` (B-788, Mutante „`action.busy` gestrichen“ blieb 35/35 grün).
  it("steht nach einer Auswahl auf der ersten freigegebenen Option der nächsten Frage", async () => {
    answerTest.mockResolvedValueOnce({ done: false });
    nextTest.mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 })
      .mockResolvedValueOnce({ item: { ...item, itemIndex: 1, prompt: "the sheep", choices: ["das Schaf", "das Rind"] }, done: false, cursor: 1, total: 2 });
    renderTest();

    await antworte();
    await screen.findByText("the sheep");
    await act(async () => {});

    const erste = screen.getByRole("button", { name: "das Schaf" });
    expect((erste as HTMLButtonElement).disabled).toBe(false);
    await erwarteFokus(() => erste);
  });

  // AK 5. Rot, wenn das Ergebnis keinen fokussierbaren Landeplatz bekommt oder der Effekt nicht an `result` hängt.
  it("steht nach der letzten Antwort auf der Überschrift des Ergebnisses", async () => {
    answerTest.mockResolvedValueOnce({ done: true });
    submitTest.mockResolvedValueOnce(fertig);
    renderTest();

    await antworte();
    const titel = await screen.findByText("FAST!");

    await erwarteFokus(() => titel);
  });

  // AK 6. Rot, wenn die Fehlerbox ohne Ref/`tabIndex={-1}` bleibt.
  it("steht nach einer gescheiterten Antwort auf der Fehlermeldung", async () => {
    answerTest.mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-1"));
    renderTest();

    await antworte();
    const meldung = await screen.findByText("Server kaputt. (Ref: trace-1)");

    await erwarteFokus(() => meldung);
  });

  // Review B-541: wie im Üben (`SohnPractice.tsx`) wird die Meldung angesagt, nicht nur fokussiert. Rot, wenn der Fehlerbox
  // `role="alert"` fehlt.
  it("sagt die Fehlermeldung als Alarm an", async () => {
    answerTest.mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-1"));
    renderTest();

    await antworte();

    expect((await screen.findByRole("alert")).textContent).toBe("Server kaputt. (Ref: trace-1)");
  });

  // AK 7. Rot, wenn `resume` die Absicht nicht setzt: die Fehlerbox ist dann längst fokussiert und verbraucht, und der
  // Fokus bliebe nach „Weiter versuchen“ auf `body`.
  it("steht nach „Weiter versuchen“ im ersten Bedienbaren der geholten Frage", async () => {
    answerTest.mockRejectedValueOnce(new ApiError(500, "Server kaputt.", "trace-1"));
    nextTest.mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 })
      .mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 });
    renderTest();
    await antworte();

    fireEvent.click(await screen.findByRole("button", { name: "Weiter versuchen" }));
    const erste = await screen.findByRole("button", { name: "das Pferd" });
    await act(async () => {});

    await erwarteFokus(() => erste);
  });

  // AK 7, zweiter Weg. Rot, wenn „Nochmal versuchen“ die Absicht nicht setzt.
  it("steht nach „Nochmal versuchen“ im ersten Bedienbaren der neuen Frage", async () => {
    nextTest.mockReset().mockResolvedValueOnce({ item: null, done: true, cursor: 0, total: 0 })
      .mockResolvedValueOnce({ item, done: false, cursor: 0, total: 2 });
    submitTest.mockResolvedValueOnce(fertig);
    renderTest();

    fireEvent.click(await screen.findByRole("button", { name: "Nochmal versuchen" }));
    const erste = await screen.findByRole("button", { name: "das Pferd" });
    await act(async () => {});

    await erwarteFokus(() => erste);
  });

  // AK 8 (Absicherung des neuen Zweigs, im Ist-Code ohne Effekt grün): der erste Aufbau fokussiert nichts (B-443) – auch
  // kein Ergebnis, das ohne Handlung erscheint. Rot, wenn der Mount-`start` die Absicht setzt.
  it("fokussiert beim ersten Aufbau nichts", async () => {
    renderTest();

    await screen.findByRole("button", { name: "das Pferd" });
    await act(async () => {});

    // Bewusst ohne `waitFor` (B-603): Die Zeile belegt eine Abwesenheit (kein ungefragter Fokus, B-443) – `waitFor` bestünde
    // sie im ersten Versuch und könnte nie rot werden. Der Takt davor gibt dem Effekt Zeit zu feuern.
    expect(document.activeElement).toBe(document.body);
  });

  // AK 8, zweiter Weg (Review B-541): trifft der erste Aufbau einen fertigen Versuch, erscheint das Ergebnis ohne Handlung –
  // auch seine Überschrift bekommt keinen Fokus. Rot, wenn der Effekt das Ergebnis ohne Absicht fokussiert (`titleRef`).
  it("fokussiert ein Ergebnis nicht, das schon beim ersten Aufbau erscheint", async () => {
    nextTest.mockReset().mockResolvedValueOnce({ item: null, done: true, cursor: 0, total: 0 });
    submitTest.mockResolvedValueOnce(fertig);
    renderTest();

    await screen.findByText("FAST!");
    await act(async () => {});

    // Bewusst ohne `waitFor` (B-603): Die Zeile belegt eine Abwesenheit (kein ungefragter Fokus, B-443) – `waitFor` bestünde
    // sie im ersten Versuch und könnte nie rot werden. Der Takt davor gibt dem Effekt Zeit zu feuern.
    expect(document.activeElement).toBe(document.body);
  });
});

/** B-326: nach einem Reload mit einer Plan-Id, die es nicht mehr gibt, geht es zur Basis – die korrigiert die Wahl. */
describe("SohnTest mit einem Plan, den es nicht mehr gibt", () => {
  // Rot, wenn der Start-Fehler wieder als Meldung steht: dann liest das Kind „Study plan not found. (Ref: …)“.
  it("führt zur Basis statt die Serverzeile zu zeigen", async () => {
    startTest.mockReset().mockRejectedValue(new ApiError(404, "Study plan not found.", "trace-9", "not_found"));
    render(
      <MemoryRouter initialEntries={["/sohn/test/5"]}>
        <Routes>
          <Route path="/sohn/test/:positionId" element={<SohnTest />} />
          <Route path="/sohn" element={<p>BASIS</p>} />
        </Routes>
      </MemoryRouter>,
    );

    expect(await screen.findByText("BASIS")).toBeTruthy();
    // Absichtserklärung, kein eigener Beleg: ist die Basis da, ist der Bildschirm schon weg – rot macht ihn nur, was die
    // Zeile davor schon rot macht.
    expect(screen.queryByText(/Study plan not found/)).toBeNull();
  });

  // Rot, wenn jeder Start-Fehler zur Basis führt: ein Serverfehler ist keine verschwundene Klausur, das Kind braucht die
  // Meldung (B-320) – nur 404 heißt „gibt es nicht mehr“.
  it("zeigt einen anderen Start-Fehler weiter an", async () => {
    startTest.mockReset().mockRejectedValue(new ApiError(500, "Server kaputt.", "trace-8"));
    renderTest();

    expect(await screen.findByText("Server kaputt. (Ref: trace-8)")).toBeTruthy();
  });
});

describe("SohnTest im Wartebild", () => {
  // B-350: hängt der Start, steht das Kind im Bild „wird vorbereitet“. Rot, wenn das Bild wieder nur den Kasten zeigt:
  // dann gibt es keinen Knopf, und die Basis ist nur über den Browser erreichbar.
  it("bietet den Weg zur Basis an, solange die Frage noch nicht da ist", async () => {
    startTest.mockReset().mockReturnValue(new Promise(() => {}));
    render(
      <MemoryRouter initialEntries={["/sohn/test/5"]}>
        <Routes>
          <Route path="/sohn/test/:positionId" element={<SohnTest />} />
          <Route path="/sohn" element={<p>BASIS</p>} />
        </Routes>
      </MemoryRouter>,
    );
    expect(screen.getByText("Test wird vorbereitet…")).toBeTruthy();

    fireEvent.click(screen.getByRole("button", { name: "Zum Pfad" }));

    expect(await screen.findByText("BASIS")).toBeTruthy();
  });

  // Review zu B-350: wer das Wartebild verlässt, hat die Klausur verlassen. Antwortet der hängende Start später, darf er
  // das Kind nicht von einer anderen Seite zurückholen (404 → Basis) und nicht dort feiern (fertig → Ergebnis). Rot, wenn
  // der Start nach dem Verlassen weiterwirkt: dann steht wieder BASIS statt SHOP bzw. `celebrate` wurde gerufen.
  // Der fertige Versuch wird trotzdem abgegeben, und die Kopfzeile zeigt danach seine Serie (B-356): rot, wenn `finish`
  // nach dem Verlassen nur eines von Guthaben und Serie auffrischt – oder wenn die Abgabe gar nicht erreicht wird und der Fall leer bleibt.
  it.each([
    ["ein 404", (s: Deferred) => s.reject(new ApiError(404, "Study plan not found.", "t", "not_found")), false],
    ["ein fertiger Versuch", (s: Deferred) => s.resolve({ attemptId: 9, stage: 3, totalItems: 0 }), true],
  ])("lässt das Kind nach dem Verlassen in Ruhe, wenn der Start spät mit %s antwortet", async (_, antwort, abgegeben) => {
    const start = deferred();
    startTest.mockReset().mockReturnValue(start.promise);
    nextTest.mockReset().mockResolvedValue({ item: null, done: true, cursor: 0, total: 0 });
    submitTest.mockReset().mockResolvedValue({ passed: true, scorePercent: 100, passPercent: 80, correctItems: 0, totalItems: 0, stage: 3, items: [], attemptsRemaining: 1 });
    celebrate.mockReset();
    setStreak.mockReset();
    refreshWallet.mockReset();
    render(
      <MemoryRouter initialEntries={["/sohn/test/5"]}>
        <Routes>
          <Route path="/sohn/test/:positionId" element={<SohnTest />} />
          <Route path="/sohn" element={<Link to="/sohn/shop">Laden</Link>} />
          <Route path="/sohn/shop" element={<p>SHOP</p>} />
        </Routes>
      </MemoryRouter>,
    );
    fireEvent.click(screen.getByRole("button", { name: "Zum Pfad" }));
    fireEvent.click(await screen.findByRole("link", { name: "Laden" }));

    await act(async () => { antwort(start); await start.promise.catch(() => {}); await Promise.resolve(); });

    expect(screen.getByText("SHOP")).toBeTruthy();
    expect(celebrate).not.toHaveBeenCalled();
    expect(submitTest).toHaveBeenCalledTimes(abgegeben ? 1 : 0);
    expect(setStreak.mock.calls).toEqual(abgegeben ? [[4]] : []);
    // B-360: die Guthaben-Hälfte derselben Entscheidung – rot, wenn der Verlassen-Zweig die Münzen nicht mehr auffrischt.
    expect(refreshWallet).toHaveBeenCalledTimes(abgegeben ? 1 : 0);
  });
});

describe("SohnTest unter StrictMode", () => {
  // Im Dev hängt StrictMode einmal aus und wieder ein. Rot, wenn das Verlassen-Merkmal beim Wiedereinhängen nicht
  // zurückgesetzt wird: dann gilt die Klausur als verlassen, und der 404 führt nicht mehr zur Basis.
  it("führt nach dem Doppel-Einhängen bei einem 404 weiter zur Basis", async () => {
    startTest.mockReset().mockRejectedValue(new ApiError(404, "Study plan not found.", "trace-9", "not_found"));
    render(
      <StrictMode>
        <MemoryRouter initialEntries={["/sohn/test/5"]}>
          <Routes>
            <Route path="/sohn/test/:positionId" element={<SohnTest />} />
            <Route path="/sohn" element={<p>BASIS</p>} />
          </Routes>
        </MemoryRouter>
      </StrictMode>,
    );

    expect(await screen.findByText("BASIS")).toBeTruthy();
  });
});

type Deferred = { promise: Promise<unknown>; resolve: (v: unknown) => void; reject: (e: unknown) => void };
function deferred(): Deferred {
  let resolve!: (v: unknown) => void, reject!: (e: unknown) => void;
  const promise = new Promise<unknown>((res, rej) => { resolve = res; reject = rej; });
  return { promise, resolve, reject };
}

/** Die Ansage-Region der Aufgabe (das `sr-only`-Absatz-Element). */
function taskRegion(): HTMLElement {
  const region = screen.getAllByRole("status").find((el) => el.tagName === "P" && el.classList.contains("sr-only"));
  if (!region) throw new Error("keine Ansage-Region");
  return region;
}

/*
 * B-686: führt der Knoten direkt in den Test (heute nichts zu üben), steht der Buchbezug (B-588) im Kopf des Tests –
 * sonst sähe ihn das Kind auf diesem Weg nirgends.
 */
describe("SohnTest, Buchbezug im Kopf", () => {
  beforeEach(async () => { await setLanguage("de"); });

  // Rot, wenn der Test den Buchbezug nicht zeigt (er stand vor B-686 auf dem Blatt vor dem Start).
  it("zeigt Reihe, Unit und Seite der Position", async () => {
    overview.mockResolvedValue({
      currentStreak: 4,
      today: { positions: [{ positionId: 5, seriesName: "Access 3", seriesUnitLabel: "Unit 2", bookPages: "42" }] },
    });
    renderTest();
    expect((await screen.findByText("Access 3 · Unit 2 · S. 42")).classList).toContain("pfad-buchbezug");
    expect(overview).toHaveBeenCalledWith(3);
  });
});

/* B-841 (B-704 AK 5): das Stufenband steht auch im Kopf des Tests – nur an einer gestuften Position. */
describe("SohnTest, Stufenband im Kopf", () => {
  beforeEach(async () => { await setLanguage("de"); });
  const mitBuild = (build: unknown) => overview.mockResolvedValue({
    currentStreak: 4,
    today: { positions: [{ positionId: 5, seriesName: "Access 3", seriesUnitLabel: "Unit 2", bookPages: "42", build }] },
  });

  // Rot, wenn der Test die Stufe nicht zeigt.
  it("zeigt die Stufe einer gestuften Position", async () => {
    mitBuild({ level: 1, of: 3, playedExerciseId: 8, playedTitle: "Wörter erkennen", targetExerciseId: 5, targetTitle: "Tiere" });
    renderTest();
    expect((await screen.findByText("Stufe 1 von 3")).classList).toContain("pfad-stufe");
  });

  // Rot, wenn das Band auch ohne Aufbau-Weg erscheint.
  it("zeigt ohne Aufbau-Weg kein Band", async () => {
    mitBuild(null);
    renderTest();
    await screen.findByText("Access 3 · Unit 2 · S. 42");
    expect(document.querySelector(".pfad-stufe")).toBeNull();
  });
});
