import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ConfigEditor, emptyExtra, emptyRow } from "./exerciseConfig";

/**
 * B-604: der Vater legt Zuordnungen von Hand an – die Regel „Sprachfrage statt Sachfrage" muss ihn am Feld „Rechts"
 * erreichen, nicht nur den KI-Creator und die Lade-Anleitung.
 */
function view(rows: number) {
  render(<ConfigEditor type="Matching" rows={Array.from({ length: rows }, () => emptyRow("Matching"))}
    extra={emptyExtra("Matching")} setExtra={() => {}} patchRow={() => {}} addRow={() => {}} removeRow={() => {}} />);
}

describe("Zuordnung – Hilfe am Feld „Rechts“", () => {
  // Rot, wenn das Feld „Rechts" ohne `topic` gerendert wird.
  it("hängt die Erklärung an die erste Zeile", () => {
    view(1);
    expect(screen.getByRole("button", { name: 'Erklärung zu „Sprachfrage statt Sachfrage"' })).toBeTruthy();
  });

  // Rot, wenn die Erklärung an jeder Zeile hängt (`topic` ohne die Bedingung auf die erste Zeile).
  it("zeigt sie bei drei Paaren genau einmal", () => {
    view(3);
    expect(screen.getAllByRole("button", { name: 'Erklärung zu „Sprachfrage statt Sachfrage"' })).toHaveLength(1);
  });
});
