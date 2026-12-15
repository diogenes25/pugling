import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { SchulAuftragAnzeige } from "./SchulAuftragKarte";
import type { SchulAuftragKind } from "../lib/types";

const auftrag = (over: Partial<SchulAuftragKind> = {}): SchulAuftragKind => ({
  assignmentId: 9, className: "7b", subjectName: "Mathe", unitLabel: "Unit 7", dueDate: "2026-12-20", status: "open",
  positions: [
    { planId: 1, positionId: 11, exerciseTitle: "Rechnen 1", passed: true },
    { planId: 1, positionId: 12, exerciseTitle: "Rechnen 2", passed: false },
  ], ...over,
});

/* B-1762 – Je Fall steht, was ihn rot macht. */
describe("Von der Schule", () => {
  it("zeigt Klasse, Frist und Stand 1 / 2 in einem eigenen Abschnitt", () => {
    // Rot, wenn die Karte ohne eigene Beschriftung steht (mit den Pflichten vermischt), die Klasse oder der Zähler fehlt.
    render(<SchulAuftragAnzeige rows={[auftrag()]} />);
    expect(screen.getByRole("region", { name: "Von der Schule" })).toBeTruthy();
    expect(screen.getByText("7b")).toBeTruthy();
    expect(screen.getByText(/1 \/ 2/)).toBeTruthy();
    expect(screen.getByText(/Rechnen 2/)).toBeTruthy();
  });

  it("sagt bei verpasster Frist, dass es nichts kostet", () => {
    // Rot, wenn „overdue" wie „offen" aussieht oder eine Drohung statt der Entwarnung zeigt.
    render(<SchulAuftragAnzeige rows={[auftrag({ status: "overdue" })]} />);
    expect(screen.getByText(/kostet nichts/)).toBeTruthy();
  });
});
