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
});
