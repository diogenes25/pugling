import { useState } from "react";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { FormelVorschau } from "../components/FormelVorschau";
import { ConfigEditor, emptyExtra, emptyRow, type Row } from "./exerciseConfig";
import type { ExerciseTypeKey } from "../lib/types";

/*
 * B-1461 AK 2 – die Vorschauzeile im Editor. Je Fall die Änderung, die ihn rot macht.
 */

const VORSCHAU = "So sieht es das Kind:";

describe("FormelVorschau", () => {
  // Rot, wenn die Zeile bei einer Formel fehlt oder die Formel nicht gesetzt wird.
  it("zeigt bei gepaartem $…$ die gesetzte Formel", async () => {
    const { container } = render(<FormelVorschau text="Löse $x^2 - 6x + 8 = 0$" />);
    expect(container.textContent).toContain(VORSCHAU);
    await waitFor(() => expect(container.querySelector(".katex annotation")?.textContent).toBe("x^2 - 6x + 8 = 0"));
  });

  // Rot, wenn die Bedingung `hasMath` verliert und die Zeile unter jedem Feld steht – bei Text ohne `$`, bei einem
  // unpaarigen `$`, bei Preisen (Pandoc-Regel), bei `\$` und bei einem Nicht-Text (Zahlenfeld, leer).
  it.each([["la maison"], ["$5"], ["it costs $5 and $6"], ["\\$x\\$"], [""], [undefined], [3]])(
    "bleibt bei %j leer", (text) => {
      const { container } = render(<FormelVorschau text={text} />);
      expect(container.innerHTML).toBe("");
    });

  // B-1551: der Rechenweg ist eine Liste je Zeile wie beim Kind. Rot, wenn die Vorschau den Text als einen Absatz setzt
  // (Umbrüche fielen zu Leerzeichen) oder Leerzeilen als Schritt zählt.
  it("setzt zeilenweise jede Zeile als eigenen Schritt", async () => {
    const { container } = render(<FormelVorschau text={"$3^2 = 9$\n\n$2 \\cdot 9 = 18$"} zeilenweise />);
    await waitFor(() => expect(container.querySelectorAll("ol > li .katex annotation")).toHaveLength(2));
    expect([...container.querySelectorAll("ol > li")].map((li) => li.querySelector("annotation")?.textContent))
      .toEqual(["3^2 = 9", "2 \\cdot 9 = 18"]);
  });
});

/** Ein Editor wie auf der Anlegen-Seite: Zeilen und Extra im State, `patchRow` schreibt durch. */
function Editor({ type, row, extra }: { type: ExerciseTypeKey; row?: Row; extra?: Row }) {
  const [rows, setRows] = useState<Row[]>([{ ...emptyRow(type), ...row }]);
  const [ex, setExtra] = useState<Row>({ ...emptyExtra(type), ...extra });
  return (
    <ConfigEditor type={type} rows={rows} extra={ex} setExtra={setExtra}
      patchRow={(i, patch) => setRows((rs) => rs.map((r, n) => (n === i ? { ...r, ...patch } : r)))}
      addRow={() => {}} removeRow={() => {}} />
  );
}

/** Die Quelltexte der gesetzten Vorschauzeilen, sortiert. */
async function vorschauen(erwartet: number): Promise<string[]> {
  await waitFor(() => expect(document.querySelectorAll(".formel-vorschau .katex annotation")).toHaveLength(erwartet));
  return [...document.querySelectorAll(".formel-vorschau .katex annotation")].map((a) => a.textContent ?? "").sort();
}

describe("Vorschauzeile im Übungseditor", () => {
  // `RowField`: rot, wenn ein Zeilenfeld keine Vorschau trägt. Getippt wird, damit die Zeile auch beim Ändern erscheint.
  it("erscheint unter einem Zeilenfeld, sobald dort eine Formel steht", async () => {
    render(<Editor type="Grammar" />);
    expect(document.querySelector(".formel-vorschau")).toBeNull();

    fireEvent.change(screen.getByLabelText("Aufgabe", { exact: true }), { target: { value: "Löse $a_1$" } });

    expect(await vorschauen(1)).toEqual(["a_1"]);
  });

  // Rollengang 2026-12-04: die Zeile richtet ihre Felder unten aus; eine Vorschau IM Feld schob dessen Eingabefeld über
  // die der Nachbarn. Rot, wenn die Vorschau wieder ins Feld wandert oder ihr Feld nicht mehr nennt (sie steht als eigene
  // Zeile am Ende der Editor-Zeile, `.zeilen-vorschau`).
  it("steht neben dem Feld, nicht darin, und nennt es", async () => {
    render(<Editor type="Grammar" row={{ prompt: "Löse $a_1$" }} />);
    await vorschauen(1);
    const feld = screen.getByLabelText("Aufgabe", { exact: true }).closest(".field")!;
    expect(feld.querySelector(".formel-vorschau")).toBeNull();
    const vorschau = document.querySelector(".formel-vorschau")!;
    expect(vorschau.classList.contains("zeilen-vorschau")).toBe(true);
    expect(vorschau.textContent).toContain("Aufgabe – so sieht es das Kind:");
  });

  // `RowField` ohne `$`: rot, wenn die Vorschauzeile unter jedem Feld steht.
  it("fehlt unter Feldern ohne Formel", () => {
    render(<Editor type="Grammar" row={{ prompt: "He ___ (go).", answer: "goes" }} extra={{ instruction: "Setze ein." }} />);
    expect(document.querySelector(".formel-vorschau")).toBeNull();
    expect(document.body.textContent).not.toContain(VORSCHAU);
  });

  // Review 2026-12-04: „so sieht es das Kind“ steht nur, wo das Kind die Formel auch gesetzt sieht. Das Kriterium eines
  // Aufsatzes ist die Korrektur-Notiz des Vaters, die Birkenbihl-Zeile setzt keine Formeln. Rot, wenn eines dieser Felder
  // wieder eine Vorschau zeigt (`formel={false}` fehlt).
  it.each<[string, ExerciseTypeKey, Row]>([
    ["Kriterium", "Essay", { criterion: "Fläche $a^2$" }],
    ["Satz (Lernsprache)", "Birkenbihl", { text: "Die $x$-Achse" }],
    ["Natürliche Übersetzung", "Birkenbihl", { naturalTranslation: "Die $x$-Achse" }],
  ])("fehlt unter dem Feld „%s“, das das Kind nicht als Formel sieht", (_feld, type, row) => {
    render(<Editor type={type} row={row} />);
    expect(document.querySelector(".formel-vorschau")).toBeNull();
  });

  // Review 2026-12-04: wer per Tab durch die Felder geht, hört die Vorschau über `aria-describedby`; ohne Formel zeigt das
  // Feld auf nichts. Rot, wenn das Eingabefeld (Zeilenfeld oder Auswahl) die Vorschau nicht beschreibt oder auf eine
  // nicht vorhandene Id zeigt.
  it("beschreibt das Eingabefeld mit seiner Vorschau, nur solange sie steht", async () => {
    render(<Editor type="Reading" row={{ prompt: "Löse $a_1$", answer: "x", choices: ["$c_1$"] }} />);
    await vorschauen(2);
    for (const name of ["Frage", "Auswahl 1 (Zeile 1)"]) {
      const feld = screen.getByLabelText(name, { exact: true });
      const id = feld.getAttribute("aria-describedby");
      expect(id, name).toBeTruthy();
      expect(document.getElementById(id!)?.classList.contains("formel-vorschau"), name).toBe(true);
    }
    expect(screen.getByLabelText("Antwort", { exact: true }).hasAttribute("aria-describedby")).toBe(false);
  });

  // `RepeatedTextFields`: rot, wenn eine Auswahl mit Formel keine Vorschau trägt.
  it("erscheint unter einer Auswahl", async () => {
    render(<Editor type="Reading" row={{ prompt: "Frage", answer: "x", choices: ["$c_1$", "zwei"] }} />);
    expect(await vorschauen(1)).toEqual(["c_1"]);
  });

  // Die eigenen Felder je Typ: rot, wenn eines von ihnen keine Vorschau trägt.
  it.each<[string, ExerciseTypeKey, Row, string]>([
    ["Lückentext-Feld", "Cloze", { text: "Die Lösung von $x^2 = 9$ ist {{1}}." }, "x^2 = 9"],
    ["Anweisungsfeld", "List", { instruction: "Nenne alle $l_1$" }, "l_1"],
    ["Lesetext-Feld", "Reading", { text: "Gegeben ist $f(x)$." }, "f(x)"],
    ["Schreibauftrag-Feld", "Essay", { prompt: "Erkläre $\\pi$." }, "\\pi"],
  ])("erscheint unter dem %s", async (_feld, type, extra, tex) => {
    render(<Editor type={type} extra={extra} />);
    expect(await vorschauen(1)).toEqual([tex]);
  });

  // B-1551 AK 2: der Rechenweg ist im Editor ein mehrzeiliges Feld, und seine Vorschau setzt jede Zeile als Schritt.
  // Rot, wenn das Feld fehlt (getByLabelText wirft), wenn es ein einzeiliges <input> wird (`mehrzeilig` fehlt) oder
  // wenn die Vorschau die Zeilen zu einem Absatz zusammenzieht (`zeilenweise` wird nicht durchgereicht).
  it("Rechenweg: mehrzeiliges Feld mit Schritt-Vorschau je Zeile", async () => {
    render(<Editor type="Arithmetic" />);
    const feld = screen.getByLabelText(/^Rechenweg/);
    expect(feld.tagName).toBe("TEXTAREA");
    fireEvent.change(feld, { target: { value: "$3^2 = 9$\n$2 \\cdot 9 = 18$" } });
    await waitFor(() => expect(document.querySelectorAll(".formel-vorschau ol > li .katex annotation")).toHaveLength(2));
  });

  // B-1543 Punkt 3: die vier frei stehenden Vorschauzeilen (Lückentext, Anweisung, Lesetext, Schreibauftrag) beschreiben ihr
  // Feld wie `RowField`. Rot je Fall, wenn das Feld kein `aria-describedby` trägt oder die Vorschau die Id nicht.
  it.each<[string | RegExp, ExerciseTypeKey, Row]>([
    [/^Text \(Lücken/, "Cloze", { text: "Löse {{1}} mit $a_1$" }],
    ["Anweisung", "Grammar", { instruction: "Setze $a_1$ ein." }],
    ["Lesetext", "Reading", { text: "Die Fläche $a_1$" }],
    ["Schreibauftrag", "Essay", { prompt: "Erkläre $a_1$." }],
  ])("beschreibt das Feld „%s“ mit seiner frei stehenden Vorschau", async (name, type, extra) => {
    render(<Editor type={type} extra={extra} />);
    await vorschauen(1);
    const id = screen.getByLabelText(name, { exact: true }).getAttribute("aria-describedby");
    expect(id).toBeTruthy();
    expect(document.getElementById(id!)?.classList.contains("formel-vorschau")).toBe(true);
  });

  // B-1543 Punkt 4 am Editor: rot, wenn das Lückentext-Feld seine Vorschau ohne `luecken` zeichnet (rohe `{{n}}`).
  it("zeigt im Lückentext-Feld die Lücken statt der Platzhalter", async () => {
    render(<Editor type="Cloze" extra={{ text: "Löse {{1}} mit $a_1$" }} />);
    await vorschauen(1);
    expect(document.querySelector(".formel-vorschau")!.textContent).not.toContain("{{");
    expect(screen.getByRole("img", { name: "Lücke 1" })).toBeTruthy();
  });

  // B-1543 Punkt 3, ohne Formel: rot, wenn das Feld auf eine Vorschau zeigt, die nicht steht.
  it("zeigt ohne Formel auf keine Vorschau", () => {
    render(<Editor type="Cloze" extra={{ text: "Je {{1}} du pain." }} />);
    expect(screen.getByLabelText(/^Text \(Lücken/).getAttribute("aria-describedby")).toBeNull();
  });
});

describe("Lückentext-Vorschau", () => {
  // B-1543 Punkt 4: rot, wenn die Vorschau den Text unzerlegt setzt (rohe `{{n}}`), eine Lücke ohne Namen zeichnet oder die
  // Formel neben der Lücke nicht mehr setzt.
  it("zeichnet die Lücken wie beim Kind und setzt die Formel daneben", async () => {
    const { container } = render(<FormelVorschau text="Für {{1}} gilt $a^2$ und {{2}}." luecken />);

    expect(container.textContent).not.toContain("{{");
    expect(screen.getByRole("img", { name: "Lücke 1" }).textContent).toBe("…");
    expect(screen.getByRole("img", { name: "Lücke 2" }).classList.contains("cloze-gap")).toBe(true);
    await waitFor(() => expect(container.querySelector(".katex")).not.toBeNull());
  });
});
