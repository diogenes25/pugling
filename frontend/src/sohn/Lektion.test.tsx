import { act, fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { DEFAULT_SKIN } from "../lib/skins";
import { aufgabenform } from "./aufgabenform";
import { Antwortflaeche, Aufgabe, LektionsRahmen, Rechenweg, RueckmeldungsBlatt, type LektionsKarte, type Rueckmeldung } from "./Lektion";

/*
 * B-526 – der gemeinsame Aufbau von Üben und Test. Je Fall steht dabei, welche Änderung ihn rot macht.
 */

const karte = (over: Partial<LektionsKarte>): LektionsKarte => ({
  itemIndex: 0, type: "Vocabulary", prompt: "la gare", gapIndex: null, passage: null, audioUrl: null, decoding: null,
  anyOrder: false, cueBox: null, choices: null, letterTiles: null, answerLength: null, answerPattern: null, ...over,
});

/** Die Antwortfläche mit dem Zustand, den sonst der Bildschirm hält. */
function Flaeche({ k, onAbschicken, gesperrt = false, kartenId = 0 }: {
  k: LektionsKarte; onAbschicken: (wert: string) => void; gesperrt?: boolean; kartenId?: number;
}) {
  const [wert, setWert] = useState("");
  return (
    <Antwortflaeche
      karte={k} kartenId={kartenId} wert={wert} onWert={setWert} gesperrt={gesperrt} knopf="Prüfen"
      feldName="Deine Antwort" platzhalter="Antwort…" onAbschicken={() => onAbschicken(wert)}
    />
  );
}

describe("Antwortfläche, Auswahl in zwei Schritten", () => {
  it("wertet beim Antippen noch nichts und sperrt den Hauptknopf ohne Markierung", () => {
    // Rot, wenn ein Tipp auf eine Option wieder sofort abschickt (der Stand vor B-526) – ein Vertipper wäre im Test
    // endgültig – oder wenn „Prüfen“ ohne Wahl drückbar wäre.
    const abschicken = vi.fn();
    render(<Flaeche k={karte({ choices: ["der Bahnhof", "die Brücke"] })} onAbschicken={abschicken} />);
    const pruefen = screen.getByRole("button", { name: "Prüfen" }) as HTMLButtonElement;
    expect(pruefen.disabled).toBe(true);

    fireEvent.click(screen.getByRole("button", { name: "der Bahnhof" }));
    expect(abschicken).not.toHaveBeenCalled();
    expect(pruefen.disabled).toBe(false);
    expect(screen.getByRole("button", { name: "der Bahnhof" }).getAttribute("aria-pressed")).toBe("true");
  });

  it("lässt die Wahl ändern und schickt mit dem Hauptknopf die zuletzt markierte Option", () => {
    // Rot, wenn die erste Markierung kleben bliebe oder der Hauptknopf nicht die sichtbare Wahl schickte.
    const abschicken = vi.fn();
    render(<Flaeche k={karte({ choices: ["der Bahnhof", "die Brücke"] })} onAbschicken={abschicken} />);
    fireEvent.click(screen.getByRole("button", { name: "der Bahnhof" }));
    fireEvent.click(screen.getByRole("button", { name: "die Brücke" }));
    expect(screen.getByRole("button", { name: "der Bahnhof" }).getAttribute("aria-pressed")).toBe("false");

    fireEvent.click(screen.getByRole("button", { name: "Prüfen" }));
    expect(abschicken).toHaveBeenCalledTimes(1);
    expect(abschicken).toHaveBeenCalledWith("die Brücke");
  });

  it("nimmt die Markierung beim zweiten Tipp zurück und sperrt den Hauptknopf wieder", () => {
    // Rot, wenn „abwählen“ den Wert stehen ließe – „Prüfen“ schickte dann eine Antwort, die niemand mehr sieht.
    render(<Flaeche k={karte({ choices: ["der Bahnhof", "die Brücke"] })} onAbschicken={() => {}} />);
    const option = screen.getByRole("button", { name: "der Bahnhof" });
    fireEvent.click(option);
    fireEvent.click(option);
    expect(option.getAttribute("aria-pressed")).toBe("false");
    expect((screen.getByRole("button", { name: "Prüfen" }) as HTMLButtonElement).disabled).toBe(true);
  });

  it("markiert bei doppelt eingetragener Option nur den angetippten Platz", () => {
    // Rot, wenn die Markierung am Text hinge: der Autor darf dieselbe Option zweimal eintragen, beide leuchteten.
    render(<Flaeche k={karte({ choices: ["Leeds", "Leeds", "York"] })} onAbschicken={() => {}} />);
    const beide = screen.getAllByRole("button", { name: "Leeds" });
    fireEvent.click(beide[1]);
    expect(beide.map((b) => b.getAttribute("aria-pressed"))).toEqual(["false", "true"]);
  });

  it("nimmt während einer laufenden Bewertung nichts an", () => {
    // Rot, wenn `gesperrt` nur den Hauptknopf träfe: die Wahl ließe sich unter der laufenden Wertung umstellen.
    render(<Flaeche k={karte({ choices: ["der Bahnhof", "die Brücke"] })} onAbschicken={() => {}} gesperrt />);
    for (const name of ["der Bahnhof", "die Brücke", "Prüfen"])
      expect((screen.getByRole("button", { name }) as HTMLButtonElement).disabled, name).toBe(true);
  });

  it("färbt keine Option nach richtig oder falsch", () => {
    // Die Fläche bekommt die Lösung gar nicht gereicht – im Test darf hier nie etwas darüber stehen. Rot, sobald
    // eine Option eine andere Klasse trägt als „gewählt“ (Absichtserklärung: heute gibt es keinen Weg dahin).
    render(<Flaeche k={karte({ choices: ["der Bahnhof", "die Brücke"] })} onAbschicken={() => {}} />);
    fireEvent.click(screen.getByRole("button", { name: "der Bahnhof" }));
    expect(screen.getByRole("button", { name: "der Bahnhof" }).className).toBe("btn ghost lektion-option gewaehlt");
    expect(screen.getByRole("button", { name: "die Brücke" }).className).toBe("btn ghost lektion-option");
  });
});

describe("Antwortfläche beim Kartenwechsel", () => {
  it("nimmt die Markierung nicht auf die nächste Karte mit", () => {
    // Rot, wenn `kartenId` die Markierung nicht zurücksetzt: dieselben Optionen (eine Wortbank über mehrere Lücken)
    // stünden auf der nächsten Karte schon markiert da.
    const k = karte({ choices: ["der Bahnhof", "die Brücke"] });
    const { rerender } = render(<Flaeche k={k} kartenId={1} onAbschicken={() => {}} />);
    fireEvent.click(screen.getByRole("button", { name: "der Bahnhof" }));
    expect(screen.getByRole("button", { name: "der Bahnhof" }).getAttribute("aria-pressed")).toBe("true");

    rerender(<Flaeche k={k} kartenId={2} onAbschicken={() => {}} />);
    expect(screen.getByRole("button", { name: "der Bahnhof" }).getAttribute("aria-pressed")).toBe("false");
  });

  it("behält das Eingabefeld und seinen Fokus", () => {
    // Rot, wenn die Fläche je Karte neu eingehängt wird (ein `key` von außen): das Feld wäre ein neuer Knoten, der
    // Fokus fiele auf `body`, und am Handy klappte nach jeder Antwort die Tastatur zu (Review B-526).
    const { rerender } = render(<Flaeche k={karte({ itemIndex: 0 })} kartenId={1} onAbschicken={() => {}} />);
    const feld = screen.getByRole("textbox", { name: "Deine Antwort" });
    feld.focus();

    rerender(<Flaeche k={karte({ itemIndex: 1, prompt: "la rue" })} kartenId={2} onAbschicken={() => {}} />);
    expect(screen.getByRole("textbox", { name: "Deine Antwort" })).toBe(feld);
    expect(document.activeElement).toBe(feld);
  });
});

describe("Antwortfläche, getippt", () => {
  it("schickt den Freitext mit Enter genau wie mit dem Hauptknopf, aber nichts Leeres", () => {
    // Rot, wenn Enter im Feld nichts täte (am Handy die „Los“-Taste der Tastatur) oder Leerzeichen als Antwort gälten.
    const abschicken = vi.fn();
    render(<Flaeche k={karte({})} onAbschicken={abschicken} />);
    const feld = screen.getByRole("textbox", { name: "Deine Antwort" });
    fireEvent.change(feld, { target: { value: "   " } });
    fireEvent.submit(feld.closest("form")!);
    expect(abschicken).not.toHaveBeenCalled();

    fireEvent.change(feld, { target: { value: "der Bahnhof" } });
    act(() => { fireEvent.submit(feld.closest("form")!); });
    expect(abschicken).toHaveBeenCalledWith("der Bahnhof");
  });
});

describe("Aufgabe", () => {
  const zeige = (k: LektionsKarte, extra: object = {}) =>
    render(<Aufgabe karte={k} form={aufgabenform({ reveal: null, ...k, ...extra }, false)} skin={DEFAULT_SKIN} />);

  it("steht als Wort in der Sprechblase am Maskottchen", () => {
    // Rot, wenn die Vokabelkarte ihr Maskottchen verlöre.
    const { container } = zeige(karte({}));
    expect(container.querySelector(".lektion-frage .fcard.blase")).not.toBeNull();
    expect(container.querySelector(".lektion-begleiter")).not.toBeNull();
  });

  it("steht mit Wortkasten als volle Karte ohne Maskottchen", () => {
    // Rot, wenn der Schul-Vokabeltest (B-524) in die schmale Blase gezwängt würde.
    const { container } = zeige(karte({ cueBox: ["Klinik", "Patient"] }));
    expect(container.querySelector(".fcard")).not.toBeNull();
    expect(container.querySelector(".fcard.blase")).toBeNull();
    expect(container.querySelector(".lektion-begleiter")).toBeNull();
  });
});

describe("Rahmen", () => {
  it("nennt am ✕, was es tut, und zeigt Zähler und Anweisung", () => {
    // Rot, wenn das ✕ namenlos wäre – dem Zeichen sieht man nicht an, ob es die Runde beendet oder nur verlässt.
    const schliessen = vi.fn();
    render(
      <LektionsRahmen schliessenName="Später weiter" onSchliessen={schliessen} zaehler="Frage 2 / 4" anteil={0.25}
        anweisung="Test · Schreibe die Antwort">
        <p>Inhalt</p>
      </LektionsRahmen>,
    );
    fireEvent.click(screen.getByRole("button", { name: "Später weiter" }));
    expect(schliessen).toHaveBeenCalledTimes(1);
    expect(screen.getByText("Frage 2 / 4")).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Test · Schreibe die Antwort" })).toBeTruthy();
  });
});

describe("Blatt", () => {
  const r = (over: Partial<Rueckmeldung>): Rueckmeldung => ({
    richtig: true, gegeben: "der Bahnhof", loesung: null, muenzen: 2, comboBonus: 0, tempoBonus: 0, faelligAm: null, lob: 0, ...over,
  });
  const zeige = (rueck: Rueckmeldung, onWeiter = () => {}) =>
    render(<RueckmeldungsBlatt r={rueck} onWeiter={onWeiter} />).container.querySelector(".lektion-blatt")!;

  it("zeigt bei richtig Münzen, Boni und die nächste Fälligkeit", () => {
    // Rot, wenn ein Bonus oder die Fälligkeit im Blatt fehlte – beides stand vorher im Toast bzw. unter der Karte.
    const blatt = zeige(r({ muenzen: 3, comboBonus: 1, tempoBonus: 3, faelligAm: "2026-11-16" }));
    expect(blatt.className).toContain("richtig");
    expect(blatt.textContent).toContain("+3 🪙");
    expect(blatt.textContent).toContain("Combo +1 🪙 · Tempo +3 🪙");
    // Jahresunabhängig (B-1417): „16.11.“ im laufenden Lernjahr, sonst „16.11.2026“ – beide beginnen so; das Jahr-Verhalten
    // selbst prüft datum.test.ts.
    expect(blatt.textContent).toContain("Nächste Fälligkeit: 16.11.");
  });

  it("zeigt ein kleines „+2“ nicht je Antwort, ein „+3“ schon (B-1032)", () => {
    // Rot, wenn die Schwelle fehlt (dann stünde „+2 🪙“ da) oder zu hoch liegt (dann fehlte „+3 🪙“).
    expect(zeige(r({ muenzen: 2 })).textContent).not.toContain("🪙");
    expect(zeige(r({ muenzen: 3 })).textContent).toContain("+3 🪙");
  });

  it("zeigt bei richtig UND falsch den Sprung des Wissensgrads, ohne Sprung keine Zeile (B-1158)", () => {
    // Rot, wenn der Sprung nur bei richtig stünde (ein Fehler zeigt den Rückgang genauso), wenn er in beiden Fällen fehlte,
    // oder wenn ohne Sprung eine leere Zeile „Wissen % → %“ dastünde.
    const richtig = zeige(r({ wissen: { von: 40, nach: 100 } }));
    expect(richtig.textContent).toContain("Dein Wissen wächst: 40 % → 100 %");
    const falsch = zeige(r({ richtig: false, loesung: "die Straße", wissen: { von: 100, nach: 50 } }));
    expect(falsch.textContent).toContain("Das Wort wackelt: 100 % → 50 %");
    expect(zeige(r({ wissen: null })).querySelector(".wissen-sprung")).toBeNull();
  });

  it("zeigt bei falsch die eigene Antwort lesbar und die Lösung, aber keine Münzen", () => {
    // Rot, wenn die eigene Antwort oder die Lösung fehlte – das ist die Lehre der Karte (B-420).
    // `muenzen: 2` mit Absicht: nur so trägt die Zusicherung „keine Münzen“ etwas – sie fällt, wenn ein falsches Blatt
    // einen Betrag zeigte, den der Server (aus welchem Grund auch immer) mitlieferte.
    const blatt = zeige(r({ richtig: false, gegeben: "die Strasse", loesung: "die Straße", muenzen: 2 }));
    expect(blatt.className).toContain("falsch");
    // Rot, wenn die Antwort wieder durchgestrichen dastünde – das machte sie schwer lesbar.
    expect(blatt.querySelector("s")).toBeNull();
    expect(blatt.textContent).toContain("Deine Antwort: die Strasse");
    expect(blatt.textContent).toContain("Lösung: die Straße");
    expect(blatt.textContent).not.toContain("🪙");
  });

  // Bei einem Schreibfehler sagt das rote Blatt schon „falsch geschrieben“; die eigene Antwort fällt weg, die Lösung
  // markiert die Stelle. Rot, wenn die Antwortzeile stehen bliebe oder der falsche Buchstabe nicht markiert wäre.
  it("lässt bei einem Schreibfehler die eigene Antwort weg und markiert die Stelle in der Lösung", () => {
    const blatt = zeige(r({ richtig: false, gegeben: "vet", loesung: "wet", falschGeschrieben: true }));
    expect(blatt.textContent).toContain("Falsch geschrieben");
    expect(blatt.textContent).not.toContain("Deine Antwort");
    expect(blatt.textContent).toContain("Lösung: wet");
    expect([...blatt.querySelectorAll("mark")].map((m) => m.textContent)).toEqual(["w"]);
  });

  // B-624 AK 1 (Blatt): „Fast! Achte auf den Akzent: école“, weder grün noch rot, die Akzentstelle markiert. Rot, wenn das Blatt beim Akzentfehler „falsch“ bliebe, den Titel nicht zeigte oder die Stelle nicht markierte.
  it("zeigt beim Akzentfehler das halbe Blatt mit markierter Stelle", () => {
    // Der Server meldet bei „ecole“ auch `misspelled` – der Titel muss trotzdem der Akzent-Titel sein.
    expect(zeige(r({ richtig: false, gegeben: "ecole", loesung: "école", akzent: true, falschGeschrieben: true }))
      .textContent).toContain("Fast! Achte auf den Akzent:");
    // Ohne `falschGeschrieben`, damit die Markierung am Akzent-Kennzeichen hängt und nicht am Schreibfehler.
    const blatt = zeige(r({ richtig: false, gegeben: "ecole", loesung: "école", akzent: true, muenzen: 2 }));
    expect(blatt.className).toContain("halb");
    expect(blatt.className).not.toContain("falsch");
    expect(blatt.textContent).toContain("Fast! Achte auf den Akzent:");
    expect(blatt.textContent).toContain("Lösung: école");
    expect([...blatt.querySelectorAll("mark")].map((m) => m.textContent)).toEqual(["é"]);
    expect(blatt.textContent).not.toContain("Deine Antwort");
  });

  // Rot, wenn ein nicht als Schreibfehler gemeldetes falsches Wort Markierungen bekäme – dort wären sie Rauschen.
  it("markiert nichts, wenn die Antwort ein anderes Wort ist", () => {
    const blatt = zeige(r({ richtig: false, gegeben: "vet", loesung: "wet" }));
    expect(blatt.querySelector("mark")).toBeNull();
    expect(blatt.textContent).toContain("Deine Antwort: vet");
  });

  it("sagt ohne Lösung vom Server nur ab", () => {
    // Rot, wenn das Blatt eine Lösung erfände: in einer Menge wäre sie willkürlich und verriete einen offenen Eintrag.
    const blatt = zeige(r({ richtig: false, gegeben: "Hamburg", loesung: null, muenzen: 0 }));
    expect(blatt.textContent).toContain("Leider nicht.");
    expect(blatt.textContent).not.toContain("Lösung");
  });

  // B-529 AK 5 (Blatt): die Regel steht nach der Antwort da – bei falsch und bei richtig. Rot, wenn das Blatt die
  // Erklärung nicht zeigt oder nur bei einem der beiden Urteile.
  it("zeigt die Erklärung bei falsch und bei richtig", () => {
    expect(zeige(r({ richtig: false, gegeben: "à le", loesung: "au", erklaerung: "à + le wird zu au" })).textContent)
      .toContain("💡 Zum Merken: à + le wird zu au");
    expect(zeige(r({ erklaerung: "de + les wird zu des" })).textContent).toContain("💡 Zum Merken: de + les wird zu des");
  });

  // B-529 AK 5: ohne Erklärung keine leere Zeile. Rot, wenn die Zeile auch ohne Inhalt gerendert würde.
  it("zeigt ohne Erklärung keine Regelzeile", () => {
    const blatt = zeige(r({ richtig: false, gegeben: "x", loesung: "y", erklaerung: null }));
    expect(blatt.querySelector(".lektion-erklaerung")).toBeNull();
    expect(blatt.textContent).not.toContain("💡");
  });

  // B-598: eine aufgegebene Lernkarte hat keine eigene Antwort, und sie kommt am Rundenende wieder. Rot, wenn eine leere
  // Antwort durchgestrichen dastünde oder der Hinweis auf die Wiederholung fehlte bzw. ohne sie erschiene.
  it("nennt bei einer aufgegebenen Lernkarte keine Antwort und sagt, dass sie wiederkommt", () => {
    const blatt = zeige(r({ richtig: false, gegeben: "", loesung: "walk", nochmal: true }));
    expect(blatt.querySelector("s")).toBeNull();
    expect(blatt.textContent).toContain("Lösung: walk");
    expect(blatt.textContent).toContain("Das Wort kommt am Ende der Runde noch einmal.");
    expect(zeige(r({ richtig: false, gegeben: "x", loesung: "y" })).textContent).not.toContain("noch einmal");
  });

  it("ist selbst keine Live-Region und führt mit Weiter weiter", () => {
    // Rot, wenn das Blatt `role="status"` trüge: es entsteht zusammen mit seinem Text und bliebe stumm (B-134) –
    // angesagt wird über die Region des Bildschirms.
    const weiter = vi.fn();
    const blatt = zeige(r({}), weiter);
    expect(blatt.getAttribute("role")).toBeNull();
    expect(blatt.querySelector("[role=status], [aria-live]")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Weiter →" }));
    expect(weiter).toHaveBeenCalledTimes(1);
  });
});

/*
 * B-252 – Vorlesen ohne Aufnahme. Die Sprachausgabe gibt es in happy-dom nicht; `speechSynthesis` und
 * `SpeechSynthesisUtterance` werden je Fall gesetzt.
 */
describe("Aufgabe – Vorlesen (B-252)", () => {
  // Nach jedem Fall, auch einem roten: sonst sickerte die gefälschte Sprachausgabe in die nächsten Fälle.
  afterEach(() => vi.unstubAllGlobals());
  class Aeusserung { lang = ""; voice: unknown = null; constructor(public text: string) {} }
  const stimmen = (...langs: string[]) => {
    const speak = vi.fn();
    vi.stubGlobal("SpeechSynthesisUtterance", Aeusserung);
    vi.stubGlobal("speechSynthesis", {
      getVoices: () => langs.map((lang) => ({ lang, name: lang })),
      speak, cancel: vi.fn(), addEventListener: vi.fn(), removeEventListener: vi.fn(),
    });
    return speak;
  };
  const zeige = (k: LektionsKarte) =>
    render(<Aufgabe karte={k} form={aufgabenform({ reveal: null, ...k }, false)} skin={DEFAULT_SKIN} />);

  // AK 5 und 7. Rot, wenn der Knopf fehlt, wenn er etwas anderes als den Prompt spricht (etwa die Lösung) oder ohne
  // Sprache, oder wenn sein Name nicht sichtbar ist.
  it("liest auf Antippen den Prompt in der Sprache des Servers vor", () => {
    const speak = stimmen("de-DE", "fr-FR");
    zeige(karte({ prompt: "la gare", speechLang: "fr" }));
    expect(speak).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole("button", { name: "🗣️ Vorlesen" }));
    expect(speak).toHaveBeenCalledTimes(1);
    const gesagt = speak.mock.calls[0][0] as Aeusserung;
    expect([gesagt.text, gesagt.lang]).toEqual(["la gare", "fr"]);
    expect((gesagt.voice as { lang: string }).lang).toBe("fr-FR");
  });

  // Review-Fund. Rot, wenn der Knopf nicht auf `voiceschanged` hört: Chrome liefert beim ersten `getVoices()` oft eine
  // leere Liste, und ohne das Nachladen bliebe der Knopf dort für immer weg.
  it("erscheint, sobald die Stimmen nachgeladen sind", async () => {
    let voices: { lang: string; name: string }[] = [];
    let changed: (() => void) | undefined;
    vi.stubGlobal("SpeechSynthesisUtterance", Aeusserung);
    vi.stubGlobal("speechSynthesis", {
      getVoices: () => voices, speak: vi.fn(), cancel: vi.fn(),
      addEventListener: (_: string, f: () => void) => { changed = f; }, removeEventListener: vi.fn(),
    });
    zeige(karte({ prompt: "la gare", speechLang: "fr" }));
    expect(screen.queryByRole("button", { name: /Vorlesen/ })).toBeNull();

    voices = [{ lang: "fr-FR", name: "Amélie" }];
    await act(async () => { changed?.(); });
    expect(screen.getByRole("button", { name: "🗣️ Vorlesen" })).toBeTruthy();
  });

  // AK 6. Rot, wenn der Knopf ohne passende Stimme, ohne Sprachausgabe oder ohne `speechLang` erscheint, oder wenn
  // beim Erscheinen schon gesprochen wird.
  it("zeigt keinen Knopf ohne passende Stimme, ohne Sprachausgabe oder ohne Freigabe des Servers", () => {
    const speak = stimmen("de-DE");
    const { unmount } = zeige(karte({ prompt: "la gare", speechLang: "fr" }));
    expect(screen.queryByRole("button", { name: /Vorlesen/ })).toBeNull();
    unmount();

    stimmen("fr-FR");
    const zweite = zeige(karte({ prompt: "der Bahnhof", speechLang: null }));
    expect(screen.queryByRole("button", { name: /Vorlesen/ })).toBeNull();
    zweite.unmount();

    expect(speak).not.toHaveBeenCalled();

    vi.unstubAllGlobals();
    vi.stubGlobal("speechSynthesis", undefined);
    zeige(karte({ prompt: "la gare", speechLang: "fr" }));
    expect(screen.queryByRole("button", { name: /Vorlesen/ })).toBeNull();
  });
});

/*
 * B-597 – das Diktat ohne Aufnahme. Der Server schickt das deutsche Wort als Prompt (für Geräte ohne Stimme) und das
 * Fremdwort zum Vorlesen; ob diktiert wird, entscheidet die Stimme des Geräts (`form.diktat`).
 */
describe("Aufgabe – Diktat (B-597)", () => {
  afterEach(() => vi.unstubAllGlobals());
  class Aeusserung { lang = ""; voice: unknown = null; constructor(public text: string) {} }
  const diktatKarte = karte({ prompt: "still", dictationSpokenAnswer: "silent", dictationLang: "en" });

  // Rot, wenn das deutsche Wort beim Diktat stehen bliebe (eine Übersetzung mit Hörhilfe), wenn der Knopf etwas anderes
  // als das Fremdwort spräche, oder wenn er nicht in der Sprache des Servers spräche.
  it("zeigt keinen Text und liest auf Antippen das Fremdwort vor", () => {
    const speak = vi.fn();
    vi.stubGlobal("SpeechSynthesisUtterance", Aeusserung);
    vi.stubGlobal("speechSynthesis", {
      getVoices: () => [{ lang: "en-GB", name: "Daniel" }], speak, cancel: vi.fn(),
      addEventListener: vi.fn(), removeEventListener: vi.fn(),
    });
    render(<Aufgabe karte={diktatKarte} form={aufgabenform({ reveal: null, ...diktatKarte }, true)} skin={DEFAULT_SKIN} />);

    expect(screen.queryByText("still")).toBeNull();
    expect(screen.queryByText("silent")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "🔊 Wort anhören" }));
    const gesagt = speak.mock.calls[0][0] as Aeusserung;
    expect([gesagt.text, gesagt.lang]).toEqual(["silent", "en"]);
  });

  // Rot, wenn die Karte ohne Stimme leer bliebe (weder Wort noch Knopf) oder dann das Fremdwort zeigte.
  it("fällt ohne Stimme auf Freitext mit dem deutschen Wort zurück", () => {
    vi.stubGlobal("speechSynthesis", undefined);
    render(<Aufgabe karte={diktatKarte} form={aufgabenform({ reveal: null, ...diktatKarte }, false)} skin={DEFAULT_SKIN} />);

    expect(screen.getByText("still")).toBeTruthy();
    expect(screen.queryByText("silent")).toBeNull();
    expect(screen.queryByRole("button", { name: "🔊 Wort anhören" })).toBeNull();
  });
});

describe("Antwortfläche, Sonderzeichen-Leiste (B-661)", () => {
  // Entscheidung 1: im Üben wie im Test dieselbe Fläche. Rot, wenn die Leiste trotz `keyboardLang` fehlt, ihr Zeichen
  // nicht im Feld landet oder ein Druck darauf abschickt.
  it("setzt im Freitext ein Zeichen der Sprache ein, ohne abzuschicken", () => {
    const abschicken = vi.fn();
    render(<Flaeche k={karte({ keyboardLang: "fr" })} onAbschicken={abschicken} />);
    const feld = screen.getByLabelText("Deine Antwort") as HTMLInputElement;
    fireEvent.change(feld, { target: { value: "ma" } });
    fireEvent.click(screen.getByRole("button", { name: "ï einsetzen" }));
    expect(feld.value).toBe("maï");
    expect(abschicken).not.toHaveBeenCalled();
  });

  // Rot, wenn eine Sprache ohne Sonderzeichen (oder eine Karte ohne Sprache) doch eine Leiste bekäme.
  it("zeigt ohne Sonderzeichen-Sprache keine Leiste", () => {
    render(<Flaeche k={karte({ keyboardLang: "en" })} onAbschicken={vi.fn()} />);
    expect(screen.queryByRole("group", { name: "Sonderzeichen" })).toBeNull();
  });

  // Rot, wenn die Kästchen die Leiste nicht bekommen oder das Zeichen nicht ins fokussierte Kästchen setzen.
  it("setzt in den Kästchen ins fokussierte Kästchen ein", () => {
    render(<Flaeche k={karte({ keyboardLang: "fr", answerLength: 3 })} onAbschicken={vi.fn()} />);
    fireEvent.focus(screen.getByLabelText("Buchstabe 2 von 3"));
    fireEvent.click(screen.getByRole("button", { name: "ç einsetzen" }));
    expect((screen.getByLabelText("Buchstabe 2 von 3") as HTMLInputElement).value).toBe("ç");
  });
});

describe("Lückentext in der Nacharbeit", () => {
  // Rot, wenn die Aufgabe `solvedGaps` nicht an den Lückentext gibt: die gelöste erste Lücke stünde als „…“ da, und die
  // Runde, die bei der zweiten weitermacht, sähe aus, als hätte sie die erste übersprungen.
  it("zeigt schon gelöste Lücken mit ihrem Wort, die gefragte bleibt offen", () => {
    const k = karte({ type: "Cloze", prompt: "{{1}} and {{2}}", gapIndex: 2, solvedGaps: [{ gapIndex: 1, text: "eastwards" }] });
    render(<Aufgabe karte={k} form={aufgabenform({ reveal: null, ...k }, false)} skin={DEFAULT_SKIN} />);
    expect(screen.getByRole("img", { name: /eastwards/ }).textContent).toBe("eastwards");
    expect(document.querySelector(".cloze-gap.asked")?.textContent).toBe("?");
  });
});

/*
 * B-712 – die Mengen-Eingabe einer Gleichungs-Karte (`setAnswer`): getrennte Felder und „keine Lösung“ statt eines
 * Textfelds. Je Fall steht die Änderung, die ihn rot macht.
 */
describe("Antwortfläche, Lösungsmenge (B-712)", () => {
  const gleichung = (over: Partial<LektionsKarte> = {}) =>
    karte({ type: "QuadraticEquation", prompt: "$x^2 - 6x + 8 = 0$", setAnswer: true, ...over });
  const feld = (n: number) => screen.getByRole("textbox", { name: `Lösung ${n}` });
  const keine = () => screen.getByRole("button", { name: "keine Lösung" });
  const pruefen = () => screen.getByRole("button", { name: "Prüfen" });

  // AK 1: rot, wenn die Felder auch ohne `setAnswer` erscheinen oder mit ihm das Textfeld bleibt.
  it("zeigt mit setAnswer zwei Felder und den Umschalter, ohne das Textfeld", () => {
    render(<Flaeche k={gleichung()} onAbschicken={() => {}} />);
    expect(feld(1)).toBeTruthy();
    expect(feld(2)).toBeTruthy();
    expect(screen.queryByRole("textbox", { name: "Deine Antwort" })).toBeNull();
    expect(keine().getAttribute("aria-pressed")).toBe("false");
  });

  it("zeigt ohne setAnswer das Textfeld und keine Mengen-Felder", () => {
    render(<Flaeche k={gleichung({ setAnswer: false })} onAbschicken={() => {}} />);
    expect(screen.getByRole("textbox", { name: "Deine Antwort" })).toBeTruthy();
    expect(screen.queryByRole("textbox", { name: "Lösung 1" })).toBeNull();
    expect(screen.queryByRole("button", { name: "keine Lösung" })).toBeNull();
  });

  // AK 2 und 3: rot, wenn die Karte unsortiert sendet oder das Komma umschreibt.
  it("sendet die Felder aufsteigend und Komma wie Punkt unverändert", () => {
    const abschicken = vi.fn();
    const { unmount } = render(<Flaeche k={gleichung()} onAbschicken={abschicken} />);
    fireEvent.change(feld(1), { target: { value: "4" } });
    fireEvent.change(feld(2), { target: { value: "2" } });
    fireEvent.click(pruefen());
    expect(abschicken).toHaveBeenLastCalledWith("2;4");
    unmount();

    render(<Flaeche k={gleichung()} onAbschicken={abschicken} />);
    fireEvent.change(feld(1), { target: { value: "3.5" } });
    fireEvent.change(feld(2), { target: { value: "2,5" } });
    fireEvent.click(pruefen());
    expect(abschicken).toHaveBeenLastCalledWith("2,5;3.5");
  });

  // AK 4: rot, wenn die Felder beim Umschalten ihren Wert behalten, offen bleiben, „0“ gesendet wird oder der zweite
  // Druck nichts aufhebt.
  it("„keine Lösung“ leert und sperrt die Felder, sendet den festen Text und lässt sich aufheben", () => {
    const abschicken = vi.fn();
    render(<Flaeche k={gleichung()} onAbschicken={abschicken} />);
    fireEvent.change(feld(1), { target: { value: "2" } });
    fireEvent.click(keine());
    expect(keine().getAttribute("aria-pressed")).toBe("true");
    expect((feld(1) as HTMLInputElement).value).toBe("");
    expect((feld(1) as HTMLInputElement).readOnly).toBe(true);
    fireEvent.click(pruefen());
    expect(abschicken).toHaveBeenLastCalledWith("keine Lösung");

    fireEvent.click(keine());
    expect(keine().getAttribute("aria-pressed")).toBe("false");
    expect((feld(1) as HTMLInputElement).readOnly).toBe(false);
    expect((pruefen() as HTMLButtonElement).disabled).toBe(true);
  });

  // AK 5: rot, wenn eine leere Menge abgeschickt werden kann (mit dem Knopf oder mit Enter).
  it("sperrt „Prüfen“, solange alles leer ist", () => {
    const abschicken = vi.fn();
    render(<Flaeche k={gleichung()} onAbschicken={abschicken} />);
    expect((pruefen() as HTMLButtonElement).disabled).toBe(true);
    fireEvent.keyDown(feld(2), { key: "Enter" });
    expect(abschicken).not.toHaveBeenCalled();
  });

  // AK 6: rot, wenn die Fläche je Karte neu entsteht (neuer Knoten, Fokus auf `body`) oder die Werte der alten Karte
  // stehen bleiben.
  it("behält beim Kartenwechsel die Felder, leert sie und setzt den Fokus ins erste", () => {
    const { rerender } = render(<Flaeche k={gleichung()} kartenId={1} onAbschicken={() => {}} />);
    const erstes = feld(1);
    fireEvent.change(feld(2), { target: { value: "4" } });
    feld(2).focus();

    rerender(<Flaeche k={gleichung({ itemIndex: 1, prompt: "$x^2 + 1 = 0$" })} kartenId={2} onAbschicken={() => {}} />);
    expect(feld(1)).toBe(erstes);
    expect((feld(2) as HTMLInputElement).value).toBe("");
    expect(document.activeElement).toBe(erstes);
  });

  // AK 7: rot, wenn Enter im letzten Feld nicht abschickt (ein Formular mit zwei Feldern tut das von selbst nicht).
  it("schickt mit Enter im letzten Feld ab", () => {
    const abschicken = vi.fn();
    render(<Flaeche k={gleichung()} onAbschicken={abschicken} />);
    fireEvent.change(feld(1), { target: { value: "2" } });
    fireEvent.change(feld(2), { target: { value: "4" } });
    fireEvent.keyDown(feld(2), { key: "Enter" });
    expect(abschicken).toHaveBeenCalledWith("2;4");
  });

  // AK 8: rot, wenn das Attribut fehlt oder `type="number"` das Komma verschluckte.
  it("Felder tragen inputMode decimal und kein type number", () => {
    render(<Flaeche k={gleichung()} onAbschicken={() => {}} />);
    for (const n of [1, 2]) {
      expect(feld(n).getAttribute("inputmode")).toBe("decimal");
      expect(feld(n).getAttribute("type")).not.toBe("number");
    }
  });

  // Entscheidung 2: „+“ bis vier Felder, dann ist Schluss; das neue Feld bekommt den Fokus. Rot, wenn die Obergrenze
  // fehlt oder der Fokus beim „+“ bleibt (beim vierten Feld verschwindet der Knopf und nähme ihn mit).
  it("legt per „+“ bis zu vier Felder an und fokussiert das neue", () => {
    render(<Flaeche k={gleichung()} onAbschicken={() => {}} />);
    fireEvent.click(screen.getByRole("button", { name: "+ weitere Lösung" }));
    expect(document.activeElement).toBe(feld(3));
    fireEvent.click(screen.getByRole("button", { name: "+ weitere Lösung" }));
    expect(document.activeElement).toBe(feld(4));
    expect(screen.queryByRole("button", { name: "+ weitere Lösung" })).toBeNull();
  });

  // Review: stand der Fokus im dritten Feld, fällt es beim Kartenwechsel weg. Rot, wenn der Fokus dann auf `body` landet
  // statt im ersten Feld (am Handy klappte die Tastatur zu).
  it("setzt den Fokus auch aus einem weggefallenen Feld ins erste", () => {
    const { rerender } = render(<Flaeche k={gleichung()} kartenId={1} onAbschicken={() => {}} />);
    fireEvent.click(screen.getByRole("button", { name: "+ weitere Lösung" }));
    feld(3).focus();
    rerender(<Flaeche k={gleichung({ itemIndex: 1 })} kartenId={2} onAbschicken={() => {}} />);
    expect(screen.queryByRole("textbox", { name: "Lösung 3" })).toBeNull();
    expect(document.activeElement).toBe(feld(1));
  });
});

describe("Rechenweg (B-1551)", () => {
  const r = (over: Partial<Rueckmeldung>): Rueckmeldung => ({
    richtig: false, gegeben: "12", loesung: "18", muenzen: 0, comboBonus: 0, tempoBonus: 0, faelligAm: null, lob: 0, ...over,
  });
  const zeige = (rueck: Rueckmeldung) =>
    render(<RueckmeldungsBlatt r={rueck} onWeiter={() => {}} />).container.querySelector(".lektion-blatt")!;

  // AK 4 (Blatt): nach einer falschen Antwort steht der Rechenweg unter der Lösung, ein Schritt je Zeile. Rot, wenn das
  // Blatt ihn nicht zeigt oder die Zeilen zu einem Block zusammenzieht.
  it("zeigt den Rechenweg nach falscher Antwort, Schritt für Schritt", () => {
    const blatt = zeige(r({ rechenweg: "3² = 9\n2 · 9 = 18" }));
    expect(blatt.textContent).toContain("Rechenweg:");
    expect([...blatt.querySelectorAll(".lektion-rechenweg li")].map((li) => li.textContent)).toEqual(["3² = 9", "2 · 9 = 18"]);
  });

  // Der Server schickt ihn bei richtig nicht; schickte er ihn doch, bliebe das Blatt still. Rot, wenn die Bedingung `!richtig` fehlt.
  it("zeigt bei richtig keinen Rechenweg", () => {
    expect(zeige(r({ richtig: true, muenzen: 2, rechenweg: "3² = 9" })).querySelector(".lektion-rechenweg")).toBeNull();
  });

  // Leerzeilen sind keine Schritte, ein Text nur aus Leerzeilen ist gar kein Rechenweg. Rot, wenn leere Punkte erscheinen.
  it("überspringt leere Zeilen und zeigt ohne Schritte nichts", () => {
    const { container } = render(<Rechenweg text={"a = 1\n\n  \nb = 2"} titel="So geht's:" />);
    expect([...container.querySelectorAll("li")].map((li) => li.textContent)).toEqual(["a = 1", "b = 2"]);
    expect(render(<Rechenweg text={" \n "} titel="So geht's:" />).container.querySelector(".lektion-rechenweg")).toBeNull();
  });
});
