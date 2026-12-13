import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { setLanguage } from "../lib/i18n";
import { ArcadeScope } from "../lib/chromeText";
import { api } from "../lib/api";
import { DEFAULT_SKIN } from "../lib/skins";
import { aufgabenform } from "./aufgabenform";
import { Aufgabe, type LektionsKarte } from "./Lektion";
import { ErgebnisZeile } from "./ErgebnisZeile";
import { ExercisePreviewModal } from "../vater/ExercisePreviewModal";

/*
 * B-1564 – die Lückentext-Karte des Kindes zeigt nur den Satz um die gefragte Lücke, ein Knopf holt den ganzen Text.
 * Je Fall steht dabei, welche Änderung ihn rot macht.
 */

const TEXT = "Je {{1}} du pain. Tu {{2}} au cinéma. Il {{3}} grand.";

const karte = (over: Partial<LektionsKarte>): LektionsKarte => ({
  itemIndex: 0, type: "Cloze", prompt: TEXT, gapIndex: 2, passage: null, audioUrl: null, decoding: null,
  anyOrder: false, cueBox: null, choices: null, letterTiles: null, answerLength: null, answerPattern: null, ...over,
});

const zeige = (k: LektionsKarte) =>
  <Aufgabe karte={k} form={aufgabenform({ reveal: null, ...k }, false)} skin={DEFAULT_SKIN} />;

const aufgabentext = () => document.querySelector(".cloze-prompt")?.textContent ?? document.querySelector(".fcard .word")?.textContent;
const ganzerText = () => screen.queryByRole("button", { name: "ganzen Text zeigen" });

describe("Lückentext-Karte, nur der Satz", () => {
  // AK 1, Mehr-Satz. Rot, wenn `Aufgabe` den Ausschnitt nicht einschaltet (ganzer Text) oder keinen Knopf trägt.
  it("zeigt den Satz um die gefragte Lücke und einen Knopf zum ganzen Text", () => {
    render(zeige(karte({})));
    expect(aufgabentext()).toBe("Tu ? au cinéma.");
    expect(ganzerText()).not.toBeNull();
  });

  // AK 1, gelöste Lücken. Rot, wenn `solvedGaps` den Ausschnitt nicht erreichen (sie stünden als „…“).
  it("füllt schon gelöste Lücken des Satzes", () => {
    render(zeige(karte({ prompt: "Je {{1}} et {{2}} du pain. Il {{3}}.", solvedGaps: [{ gapIndex: 1, text: "mange" }] })));
    expect(aufgabentext()).toBe("Je mange et ? du pain.");
  });

  // AK 2, auf/zu. Rot, wenn der Knopf nichts einblendet, die gefragte Lücke dabei nicht mehr hervorhebt oder nicht
  // zurückklappt.
  it("blendet den ganzen Text ein und wieder aus", () => {
    render(zeige(karte({})));
    fireEvent.click(ganzerText()!);
    expect(aufgabentext()).toBe("Je … du pain. Tu ? au cinéma. Il … grand.");
    expect(document.querySelector(".cloze-prompt.cloze-fit .cloze-gap.asked")).not.toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "nur den Satz zeigen" }));
    expect(aufgabentext()).toBe("Tu ? au cinéma.");
  });

  // AK 2, nächste Karte (Entscheidung 4). Rot, wenn der aufgeklappte Zustand an der nächsten Karte kleben bleibt.
  it("beginnt die nächste Karte wieder mit dem Satz", () => {
    const { rerender } = render(zeige(karte({})));
    fireEvent.click(ganzerText()!);
    rerender(zeige(karte({ gapIndex: 3 })));
    expect(aufgabentext()).toBe("Il ? grand.");
    expect(ganzerText()).not.toBeNull();
  });

  // Review-Fund 2: „Mach's mir leichter“ ersetzt im Üben dieselbe Karte durch ein neues Objekt mit Auswahl. Rot, wenn der
  // Zustand am Kartenobjekt statt an Aufgabe, Lücke und Text hängt – der eben geholte Zusammenhang klappte zu.
  it("bleibt aufgeklappt, wenn dieselbe Karte leichter geschaltet wird", () => {
    const { rerender } = render(zeige(karte({})));
    fireEvent.click(ganzerText()!);
    rerender(zeige(karte({ choices: ["vas", "va", "allez"] })));
    expect(aufgabentext()).toBe("Je … du pain. Tu ? au cinéma. Il … grand.");
  });

  // Review-Fund 1: eine Vokabelkarte (keine Lücke) mit Leerraum am Ende. Rot, wenn `hasClozeExcerpt` den ungetrimmten
  // Rückfall-Text gegen den getrimmten vergleicht – dann hinge an jeder solchen Karte ein Knopf, der nichts ändert.
  it("hängt einer Vokabelkarte mit Leerraum am Ende keinen Knopf an", () => {
    render(zeige(karte({ type: "Vocabulary", prompt: "la gare. ", gapIndex: null })));
    expect(ganzerText()).toBeNull();
  });

  // Gegenprobe zu oben: derselbe Bildschirm rendert neu, die Karte bleibt. Rot, wenn jeder Render zuklappt.
  it("bleibt aufgeklappt, solange dieselbe Karte steht", () => {
    const k = karte({});
    const { rerender } = render(zeige(k));
    fireEvent.click(ganzerText()!);
    rerender(zeige(k));
    expect(screen.getByRole("button", { name: "nur den Satz zeigen" })).not.toBeNull();
  });

  // AK 3, Ein-Satz (Entscheidung 2). Rot, wenn auch ein Text ohne zweiten Satz einen Knopf bekäme, der nichts ändert.
  it("zeigt einen Ein-Satz-Text ganz und ohne Knopf", () => {
    render(zeige(karte({ prompt: "Je {{1}} et {{2}} du pain.", gapIndex: 2 })));
    expect(aufgabentext()).toBe("Je … et ? du pain.");
    expect(ganzerText()).toBeNull();
  });

  // AK 3, Lücke fehlt. Rot, wenn der Rückfall auf den unveränderten Text fehlte oder doch ein Knopf erschiene.
  it("bleibt beim ganzen Text ohne Knopf, wenn die gefragte Lücke im Text fehlt", () => {
    render(zeige(karte({ gapIndex: 9 })));
    expect(aufgabentext()).toBe(TEXT);
    expect(ganzerText()).toBeNull();
  });

  // AK 3, keine Satzgrenze: ein langer Text ohne Punkt bleibt ganz. Rot, wenn ohne Grenze ein Knopf erschiene.
  it("bleibt beim ganzen Text ohne Knopf, wenn er keine Satzgrenze hat", () => {
    render(zeige(karte({ prompt: "je {{1}} du pain et tu {{2}} au cinéma et il {{3}} grand", gapIndex: 2 })));
    expect(aufgabentext()).toBe("je … du pain et tu ? au cinéma et il … grand");
    expect(ganzerText()).toBeNull();
  });

  // AK 2, Beschriftung in der Lernsprache der Arcade (B-305). Rot, wenn der Knopf fest deutsch spräche.
  it("beschriftet den Knopf in der Sprache der Arcade", async () => {
    await act(async () => { await setLanguage("en"); });
    try {
      render(<ArcadeScope>{zeige(karte({}))}</ArcadeScope>);
      fireEvent.click(screen.getByRole("button", { name: "show the whole text" }));
      expect(screen.getByRole("button", { name: "show only the sentence" })).not.toBeNull();
    } finally {
      await act(async () => { await setLanguage("de"); });
    }
  });
});

/*
 * AK 4 – die beiden Stellen, die den Text weiter zeigen wie vor B-1564.
 */
describe("unverändert außerhalb der Kinder-Karte", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn die Ergebniszeile den Knopf der Karte bekäme oder ihren Satz-Ausschnitt verlöre.
  it("Ergebnisliste: der Satz ihrer Lücke, kein Knopf", () => {
    const { container } = render(
      <ErgebnisZeile prompt={TEXT} gapIndex={3} expected="est" givenAnswer="et" wasCorrect={false} zeigeAntwort />);
    expect(container.querySelector(".test-prompt")?.textContent).toBe("Il ? grand.");
    expect(ganzerText()).toBeNull();
  });

  // Rot, wenn der Vater-Testmodus (B-486) nur den Satz der gefragten Lücke zeigte: er spielt alle Lücken in einer Sitzung.
  it("Vater-Testmodus: der ganze Text, kein Knopf", async () => {
    vi.spyOn(api, "previewExercise").mockResolvedValue({
      gradable: true, typed: true, stage: 0, stages: [], type: "Cloze",
      items: [1, 2, 3].map((g, i) => ({ itemIndex: i, prompt: TEXT, gapIndex: g, hint: null })),
    } as never);
    render(<ExercisePreviewModal exerciseId={1} title="Lücken" onClose={() => {}} />);
    await screen.findByRole("button", { name: "gesuchte Lücke" });
    expect(document.querySelector(".test-prompt")?.textContent).toBe("Je ? du pain. Tu … au cinéma. Il … grand.");
    expect(ganzerText()).toBeNull();
  });
});
