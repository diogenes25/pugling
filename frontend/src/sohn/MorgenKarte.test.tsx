import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it } from "vitest";
import "../lib/i18n";
import type { DayPreview } from "../lib/types";
import { HeuteAufwaermenAnzeige, MorgenAnzeige } from "./MorgenKarte";

/** B-1447: die Karte „Morgen in der Schule“ auf der Startseite des Kindes. */
const lesson = (over: Partial<DayPreview["lessons"][number]>): DayPreview["lessons"][number] => ({
  subjectId: 1, subjectName: "Englisch", timeOfDay: null, topic: null, topicSource: "None", unitId: null, unitLabel: null,
  unitTopics: [], ...over,
} as DayPreview["lessons"][number]);

describe("MorgenAnzeige", () => {
  // Rot, wenn das Thema fehlt oder ein Fach ohne Thema einen leeren Platz statt des Hinweises zeigt.
  it("zeigt je Fach das Thema oder den Hinweis", () => {
    render(<MemoryRouter><MorgenAnzeige vorschau={{ day: "2026-12-04", lessons: [
      lesson({ subjectId: 1, subjectName: "Englisch", topic: "Simple past", topicSource: "School" }),
      lesson({ subjectId: 2, subjectName: "Mathe" }),
    ] }} /></MemoryRouter>);

    const karte = screen.getByRole("region", { name: "Morgen in der Schule" });
    expect(karte.textContent).toContain("Simple past");
    expect(karte.textContent).toContain("kein Thema bekannt");
    // Kein Knopf: ein Vorschlag, keine Pflicht (Entscheidung 2).
    expect(screen.queryByRole("button")).toBeNull();
  });

  // B-2302: rot, wenn die Vorab-Übung fehlt oder bei einem Fach ohne `prep` ein Aufwärm-Satz erscheint.
  it("nennt die Vorab-Übung nur, wo der Server eine trägt", () => {
    render(<MemoryRouter><MorgenAnzeige vorschau={{ day: "2026-12-04", lessons: [
      lesson({ subjectId: 1, subjectName: "Englisch", prep: { exerciseId: 7, exerciseTitle: "Unit 3 Vokabeln", homeworkId: 9 } }),
      lesson({ subjectId: 2, subjectName: "Mathe" }),
    ] }} /></MemoryRouter>);
    expect(screen.getAllByText(/Zum Aufwärmen/)).toHaveLength(1);
    expect(screen.getByText("Zum Aufwärmen: Unit 3 Vokabeln")).toBeTruthy();
    // B-3200: der Link führt in den Aufwärmlauf der Übung – ohne ihn wäre die Übung wieder nur lesbar. Genau einer: Mathe trägt keinen.
    const links = screen.getAllByRole("link", { name: "Aufwärmen" });
    expect(links).toHaveLength(1);
    expect(links[0].getAttribute("href")).toBe("/sohn/warmup/7");
  });

  // Rot, wenn ohne Stunden morgen eine leere Karte stehen bleibt.
  it("bleibt ohne Stunden weg", () => {
    const { container } = render(<MemoryRouter><MorgenAnzeige vorschau={{ day: "2026-12-04", lessons: [] }} /></MemoryRouter>);
    expect(container.textContent).toBe("");
  });
});

describe("HeuteAufwaermenAnzeige", () => {
  // B-2301: rot, wenn ein Fach ohne Vorab-Übung auftaucht (Mathe) oder der Link nicht in den Aufwärmlauf der Übung führt.
  it("zeigt nur Fächer mit Vorab-Übung und führt in den Aufwärmlauf", () => {
    render(<MemoryRouter><HeuteAufwaermenAnzeige vorschau={{ day: "2026-12-04", lessons: [
      lesson({ subjectId: 1, subjectName: "Englisch", prep: { exerciseId: 7, exerciseTitle: "Unit 3 Vokabeln", homeworkId: 9 } }),
      lesson({ subjectId: 2, subjectName: "Mathe" }),
    ] }} /></MemoryRouter>);
    const karte = screen.getByRole("region", { name: "Heute zum Aufwärmen" });
    expect(karte.textContent).toContain("Unit 3 Vokabeln");
    expect(karte.textContent).not.toContain("Mathe");
    expect(screen.getByRole("link", { name: "Aufwärmen" }).getAttribute("href")).toBe("/sohn/warmup/7");
  });

  // B-2301: rot, wenn die Karte ohne eine einzige Vorab-Übung trotzdem eine leere Überschrift zeigt.
  it("bleibt weg, wenn keine Stunde eine Vorab-Übung trägt", () => {
    const { container } = render(<MemoryRouter><HeuteAufwaermenAnzeige vorschau={{ day: "2026-12-04", lessons: [lesson({})] }} /></MemoryRouter>);
    expect(container.innerHTML).toBe("");
  });
});
