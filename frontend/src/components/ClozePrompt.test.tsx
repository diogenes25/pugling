import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ClozePrompt, TaskAnnouncer } from "./ClozePrompt";
import { clozeParts } from "../lib/cloze";

/**
 * B-76: Zwei Lücken desselben Textes ergaben zwei zeichengleiche Karten. Der Server nennt jetzt die
 * gefragte Lücke, und hier wird geprüft, dass sie auch **sichtbar** anders ist – sonst wäre die
 * Reparatur auf halbem Weg stehen geblieben.
 */
/*
 * B-1564: der Ausschnitt-Modus der Kinder-Karte. Je Fall die Änderung, die ihn rot macht.
 */
describe("ClozePrompt, nur der Satz", () => {
  const text = "Je {{1}} du pain. Tu {{2}} au cinéma. Il {{3}} grand.";

  // Rot, wenn `sentenceOnly` ignoriert wird (ganzer Text) oder am falschen Satz schneidet.
  it("zeigt nur den Satz um die gefragte Lücke", () => {
    const { container } = render(<ClozePrompt text={text} gapIndex={2} sentenceOnly />);
    expect(container.textContent).toBe("Tu ? au cinéma.");
  });

  // Rot, wenn die gelösten Lücken im Ausschnitt verloren gehen (sie stehen dann als „…“).
  it("füllt schon gelöste Lücken desselben Satzes", () => {
    const { container } = render(<ClozePrompt text="Je {{1}} et {{2}} du pain. Il {{3}}." gapIndex={2} filled={{ 1: "mange" }} sentenceOnly />);
    expect(container.textContent).toBe("Je mange et ? du pain.");
  });

  // Rot, wenn der Schalter zum Standard würde: Vater-Testmodus und Ergebnisliste rufen ohne ihn und brauchen den Text.
  it("zeigt ohne den Schalter den ganzen Text wie bisher", () => {
    const { container } = render(<ClozePrompt text={text} gapIndex={2} />);
    expect(container.textContent).toBe("Je … du pain. Tu ? au cinéma. Il … grand.");
  });

  // Rot, wenn der Ausschnitt bei fehlender Lücke etwas anderes als den unveränderten Text zeigte.
  it("bleibt beim ganzen Text, wenn die Lücke fehlt", () => {
    const { container } = render(<ClozePrompt text={text} gapIndex={9} sentenceOnly />);
    expect(container.textContent).toBe(text);
  });
});

describe("ClozePrompt", () => {
  const text = "A: {{1}}, how are you? B: I'm {{2}}, thank you.";

  it("hebt die gefragte Lücke hervor und lässt die übrigen neutral", () => {
    render(<ClozePrompt text={text} gapIndex={2} />);

    // Genau eine ist die gefragte - sonst hätte das Kind wieder die Wahl. Die Zählung steht vorn:
    // `getByLabelText` würde bei Mehrfachtreffer schon werfen und die Zusicherung damit verdecken.
    expect(screen.queryAllByLabelText("gesuchte Lücke")).toHaveLength(1);
    expect(screen.getByLabelText("gesuchte Lücke").textContent).toBe("?");
    expect(screen.getByLabelText("Lücke 1").textContent).toBe("…");
  });

  it("benennt die Lücken über eine Rolle, die Benennung erlaubt", () => {
    render(<ClozePrompt text={text} gapIndex={1} />);

    // Auf `role="generic"` (ein nacktes <span>) ist `aria-label` unzulässig; die Hilfstechnik verwürfe es,
    // während der Test es über die Namensberechnung trotzdem fände. Darum die Rolle festnageln.
    expect(screen.getAllByRole("img")).toHaveLength(2);
  });

  it("zeigt die rohe Vorlagensyntax nirgends", () => {
    const { container } = render(<ClozePrompt text={text} gapIndex={1} />);

    expect(container.textContent).not.toContain("{{");
    expect(container.textContent).toContain("how are you?");
  });

  it("zeigt ohne Lückennummer schlicht den Text – jeder andere Übungstyp", () => {
    const { container } = render(<ClozePrompt text="to run – laufen" />);

    expect(container.textContent).toBe("to run – laufen");
    expect(screen.queryByLabelText("gesuchte Lücke")).toBeNull();
    // Ohne Lücke darf die Lückentext-Typografie nicht greifen, sonst schrumpft jede Vokabelkarte mit.
    expect(container.querySelector(".cloze-prompt")).toBeNull();
    expect(container.querySelector(".word")).not.toBeNull();
  });

  it("fällt auf den unveränderten Text zurück, wenn der Platzhalter fehlt (Altbestand)", () => {
    // Der Editor verhindert das beim Anlegen; für längst gespeicherte Übungen gilt das nicht.
    const { container } = render(<ClozePrompt text="Ein Satz ganz ohne Lücke." gapIndex={1} />);

    expect(container.textContent).toBe("Ein Satz ganz ohne Lücke.");
  });

  it("fällt auch zurück, wenn die gefragte Lücke im Text nicht vorkommt", () => {
    // Der gefährlichere Altbestands-Fall: Platzhalter da, aber umnummeriert. Alle Lücken neutral zu
    // zeichnen wäre schlimmer als die rohe Vorlage – dann rät das Kind ohne jeden Anhalt.
    const { container } = render(<ClozePrompt text={text} gapIndex={7} />);

    expect(container.textContent).toBe(text);
    expect(screen.queryByLabelText("gesuchte Lücke")).toBeNull();
  });

  it("hebt einen doppelt gesetzten Platzhalter an beiden Stellen hervor", () => {
    // `{{1}}` darf zweimal im Text stehen – `placeholderIndices` dedupliziert bewusst. Beide Stellen
    // meinen dieselbe Lücke, also werden auch beide markiert.
    render(<ClozePrompt text="{{1}} und nochmal {{1}}" gapIndex={1} />);

    expect(screen.getAllByLabelText("gesuchte Lücke")).toHaveLength(2);
  });

  it("rendert nichts, wenn der Server keinen Text schickt", () => {
    // Vokabel-Hörstufe (B-75/E3): dort verschweigt der Server das Wort. Ein leerer Kasten wäre schlimmer
    // als keiner - er sähe aus wie ein Ladefehler.
    const { container } = render(<ClozePrompt text={null} />);

    expect(container.firstChild).toBeNull();
  });

  // B-486, Testmodus des Vaters: rot, wenn die gewählte Antwort nicht in ihrer Lücke erscheint (wieder „…").
  it("zeigt eine gewählte Antwort in ihrer Lücke", () => {
    render(<ClozePrompt text={text} gapIndex={2} filled={{ 1: "Hello" }} />);

    expect(screen.getByLabelText("Lücke 1: Hello").textContent).toBe("Hello");
    expect(screen.getByLabelText("gesuchte Lücke").textContent).toBe("?");
  });

  // B-486: rot, wenn ein Tipp auf die Lücke nicht zu ihr springt (Handler fehlt oder meldet die falsche Nummer).
  it("meldet beim Antippen einer Lücke deren Nummer", () => {
    const hits: number[] = [];
    render(<ClozePrompt text={text} gapIndex={2} onGap={(g) => hits.push(g)} />);

    fireEvent.click(screen.getByRole("button", { name: "Lücke 1" }));
    expect(hits).toEqual([1]);
    // Die gefragte trägt `aria-current`, sonst sagt der Knopf nur „gesuchte Lücke" ohne Zustand.
    expect(screen.getByRole("button", { name: "gesuchte Lücke" }).getAttribute("aria-current")).toBe("true");
  });

  // B-1510, Lücke ohne `onGap` (Kind): rot, wenn die gewählte Formel roh in der Lücke steht oder ihr Name LaTeX trägt.
  it("setzt eine gewählte Formel in ihrer Lücke und nennt sie Formel", async () => {
    const { container } = render(<ClozePrompt text={text} gapIndex={2} filled={{ 1: "$\\frac{1}{2}$" }} />);

    const gap = screen.getByRole("img", { name: "Lücke 1: Formel" });
    await waitFor(() => expect(gap.querySelector(".katex")).not.toBeNull());
    expect(gap.textContent).not.toContain("$");
    expect(container.innerHTML).not.toContain("Lücke 1: $");
  });

  // B-1510, Lücke mit `onGap` (Testmodus des Vaters): dieselben zwei Zusagen am Knopf.
  it("setzt eine gewählte Formel auch im antippbaren Knopf", async () => {
    render(<ClozePrompt text={text} gapIndex={2} filled={{ 1: "$\\frac{1}{2}$" }} onGap={() => {}} />);

    const gap = screen.getByRole("button", { name: "Lücke 1: Formel" });
    await waitFor(() => expect(gap.querySelector(".katex")).not.toBeNull());
    expect(gap.textContent).not.toContain("$");
  });

  // Rot, wenn die Kind-Ansicht (ohne `onGap`) plötzlich Knöpfe bekäme – dort gibt es kein Ziel zum Hinspringen.
  it("bleibt ohne onGap bei Bildern statt Knöpfen", () => {
    render(<ClozePrompt text={text} gapIndex={2} filled={{ 1: "Hello" }} />);

    expect(screen.queryAllByRole("button")).toHaveLength(0);
  });

  // B-489: rot, wenn die aktive Karte den höhenbegrenzten Kasten verliert (Text schiebt die Wortbank unter den Rand)
  // oder wenn die Gefragte nicht ins Bild gerollt wird.
  it("begrenzt mit fitAsked die Höhe und rollt die gefragte Lücke ins Bild", () => {
    const seen: Element[] = [];
    const orig = Element.prototype.scrollIntoView;
    Element.prototype.scrollIntoView = function (this: Element) { seen.push(this); };
    try {
      const { container } = render(<ClozePrompt text={text} gapIndex={2} fitAsked />);
      expect(container.querySelector(".cloze-prompt.cloze-fit")).not.toBeNull();
      expect(seen.map((e) => e.getAttribute("aria-label"))).toEqual(["gesuchte Lücke"]);
    } finally {
      Element.prototype.scrollIntoView = orig;
    }
  });

  // Rot, wenn die Ergebnisliste (ohne fitAsked) begrenzt würde oder rollte – jede Zeile zöge die Seite zu sich.
  it("rollt und begrenzt ohne fitAsked nichts", () => {
    const seen: Element[] = [];
    const orig = Element.prototype.scrollIntoView;
    Element.prototype.scrollIntoView = function (this: Element) { seen.push(this); };
    try {
      const { container } = render(<ClozePrompt text={text} gapIndex={2} />);
      expect(container.querySelector(".cloze-fit")).toBeNull();
      expect(seen).toHaveLength(0);
    } finally {
      Element.prototype.scrollIntoView = orig;
    }
  });

  it("zerlegt den Text in Stücke und Lücken", () => {
    expect(clozeParts("a {{1}} b")).toEqual([{ text: "a " }, { gap: 1 }, { text: " b" }]);
    // Eine Lücke ganz am Anfang erzeugt kein leeres Textstück davor.
    expect(clozeParts("{{3}}!")).toEqual([{ gap: 3 }, { text: "!" }]);
  });
});

/**
 * B-286: Nach dem Kartenwechsel behält die Eingabe den Fokus – ein Screenreader hört die neue Aufgabe nur über diese
 * Region. Sie spricht die Lücken wie `ClozePrompt` sie benennt, nicht als `{{n}}`.
 */
describe("TaskAnnouncer", () => {
  it("sagt die Aufgabe mit benannten Lücken an", () => {
    render(<TaskAnnouncer text="A: {{1}} and {{2}}, how are you?" gapIndex={2} />);

    expect(screen.getByRole("status").textContent).toBe("Neue Aufgabe: A: Lücke 1 and gesuchte Lücke, how are you?");
  });

  // B-1564 AK 5 (nachgezogen nach Freigabe 13: der Fall oben erwartete bis dahin den ganzen Zwei-Satz-Text). Rot, wenn die
  // Ansage wieder den ganzen Absatz liest, während die Karte nur den Satz zeigt.
  it("sagt nur den Satz um die gefragte Lücke an, wie die Karte ihn zeigt", () => {
    render(<TaskAnnouncer text="A: {{1}}, how are you? B: I'm {{2}}." gapIndex={2} />);

    expect(screen.getByRole("status").textContent).toBe("Neue Aufgabe: B: I'm gesuchte Lücke.");
  });

  // Dieselbe Rückfall-Regel wie `ClozePrompt`: fehlt die gefragte Lücke im Text, gilt der unveränderte Text.
  it("fällt wie die Anzeige auf den rohen Text zurück", () => {
    render(<TaskAnnouncer text="Le {{1}} est grand." gapIndex={5} />);

    expect(screen.getByRole("status").textContent).toBe("Neue Aufgabe: Le {{1}} est grand.");
  });

  // B-134: die Region steht auch ohne Aufgabe im DOM (Hörstufe ohne Text), damit die nächste Ansage hineinwachsen kann.
  it("steht ohne Text leer im DOM", () => {
    render(<TaskAnnouncer text={null} gapIndex={null} />);

    expect(screen.getByRole("status").textContent).toBe("");
  });
});
