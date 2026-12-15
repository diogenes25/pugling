import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { AuftragsMarke } from "./PlanPositions";

/* B-1762 – das Kennzeichen im Plan des Vaters. */
describe("Auftragsmarke", () => {
  it("kennzeichnet die Position im Plan des Vaters mit Klasse und Frist", () => {
    // Rot, wenn das Kennzeichen die Klasse oder die Frist weglässt.
    render(<AuftragsMarke marke={{ positionId: 11, assignmentId: 9, className: "7b", dueDate: "2026-12-20" }} />);
    expect(screen.getByText(/von der Schule: 7b · bis 20\.12\.2026/)).toBeTruthy();
  });
});
