import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import "../lib/i18n";
import { MuenzenHeute } from "./MuenzenHeute";

describe("Karte „Münzen heute“ (B-1032)", () => {
  it("zeigt die Serversumme als eine Zahl", () => {
    // Rot, wenn die Karte die Zahl nicht zeigt oder sie selbst umrechnet (178 → etwas anderes).
    render(<MuenzenHeute muenzen={178} />);
    expect(screen.getByText("+178 🪙")).toBeTruthy();
    expect(screen.getByLabelText("Münzen heute")).toBeTruthy();
  });

  it("schweigt ohne Münzen statt „+0“ zu zeigen", () => {
    // Rot, wenn die Bedingung `muenzen <= 0` entfällt: dann stünde „+0 🪙“ vor der ersten Antwort.
    const { container } = render(<MuenzenHeute muenzen={0} />);
    expect(container.textContent).toBe("");
  });

  it("nennt die Wiedergutmachung als eigene Zeile, auch ohne verdiente Münzen, und rechnet sie nicht in die Summe (B-594)", () => {
    // Rot, wenn die Karte ohne verdiente Münzen verschwindet (dann sähe das Kind die Gutschrift nicht) oder die 2 in „+N 🪙“ landen.
    const { container } = render(<MuenzenHeute muenzen={0} wiedergutgemacht={2} />);
    expect(screen.getByText(/Wiedergutgemacht: \+2 🪙/)).toBeTruthy();
    expect(container.querySelector(".pill")).toBeNull();
  });
});
