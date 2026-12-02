import { useState } from "react";
import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ConfigEditor, emptyExtra, emptyRow, type Row } from "./exerciseConfig";

/** The Cloze form as the create page holds it: rows and extra in state, `patchRow` writes through. */
function ClozeForm() {
  const [rows, setRows] = useState<Row[]>([{ ...emptyRow("Cloze"), answer: "home" }]);
  const [extra, setExtra] = useState<Row>({ ...emptyExtra("Cloze"), text: "Tom runs {{1}}." });
  return (
    <ConfigEditor type="Cloze" rows={rows} extra={extra} setExtra={setExtra}
      patchRow={(i, patch) => setRows((rs) => rs.map((r, n) => (n === i ? { ...r, ...patch } : r)))}
      addRow={() => {}} removeRow={() => {}} />
  );
}

const lernsprache = () => screen.getByRole("combobox", { name: "Lernsprache" }) as HTMLSelectElement;
const bedeutungIn = () => screen.getByRole("combobox", { name: "Bedeutung in" }) as HTMLSelectElement;

describe("Sprachen der Wort-für-Wort-Zeile einer Lücke", () => {
  // The gap editor is keyed by the gap number, so editing that number rebuilds it. Red if the language choice lives in the
  // rebuilt editor again: then "Französisch" silently springs back to "Englisch" and the next decoding runs in English.
  it("behält die gewählten Sprachen, wenn sich die Lücken-Nr. ändert", () => {
    render(<ClozeForm />);
    fireEvent.change(lernsprache(), { target: { value: "fr" } });
    fireEvent.change(bedeutungIn(), { target: { value: "en" } });
    const vorher = lernsprache();

    fireEvent.change(screen.getByLabelText("Lücke-Nr.", { exact: true }), { target: { value: "2" } });

    // The control: the editor really was rebuilt, otherwise this case would hold without the fix.
    expect(lernsprache()).not.toBe(vorher);
    expect(lernsprache().value).toBe("fr");
    expect(bedeutungIn().value).toBe("en");
  });
});
