import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import "../lib/i18n";
import { LernzeitKarte } from "./LernzeitKarte";

describe("Karte „Lernzeit heute“ (B-781)", () => {
  it("nennt Minuten und Tempo aus den Serverzahlen", () => {
    // Rot, wenn die Karte Sekunden statt Minuten zeigt oder das Tempo nicht aus Antworten je Minute rechnet.
    render(<LernzeitKarte sekunden={180} richtig={9} />);
    expect(screen.getByText("3 min")).toBeTruthy();
    expect(screen.getByText("3 richtig je Minute")).toBeTruthy();
  });

  it("sagt ohne Zeit „noch keine Antwort“ statt 0 min und zeigt kein Tempo", () => {
    // Rot, wenn „0 min“ erscheint (wirkt wie ein Vorwurf) oder ein Tempo aus null Sekunden.
    render(<LernzeitKarte sekunden={0} richtig={0} />);
    expect(screen.getByText("noch keine Antwort")).toBeTruthy();
    expect(screen.queryByText(/richtig je Minute/)).toBeNull();
  });

  it("zählt unter einer Minute als 1 min und nennt noch kein Tempo", () => {
    // Rot, wenn die Karte für 20 s „noch keine Antwort“ sagt (Umbau auf `lernMinuten(...) > 0` kippt es nicht, `sekunden > 0` zu `>= 60` schon)
    // oder ein Tempo aus 20 s ausweist.
    render(<LernzeitKarte sekunden={20} richtig={5} />);
    expect(screen.getByText("1 min")).toBeTruthy();
    expect(screen.queryByText(/richtig je Minute/)).toBeNull();
  });
});
