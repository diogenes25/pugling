import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { ApiError } from "../lib/api";
import type { WordMastery } from "../lib/types";

/*
 * B-1158 – die Seite „Meine Wörter“ (Entscheidungen 5 und 7). Die Bausteine der Zeile prüft `Wissensgrad.test.tsx`; hier die Seite:
 * Laden, Leerfall, Fehler mit Weg zurück, die Zeile „ersten N von M“ und die Sortierung nach dem Wissensgrad. Je Fall steht dabei,
 * welche Änderung ihn rot macht.
 */
const childWordMastery = vi.fn();

vi.mock("./SohnApp", () => ({ useSohn: () => ({ childId: 7 }) }));
vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return { ...original, api: { childWordMastery: (...a: unknown[]) => childWordMastery(...a) } };
});

const { SohnWoerter } = await import("./SohnWoerter");

const wort = (id: number, knowledgePercent: number): WordMastery => ({
  vocabularyId: id, word: `mot ${id}`, translation: `Wort ${id}`, itemCount: 1, avgMasteryPercent: 100 - knowledgePercent, minBox: 1,
  seenCount: 1, correctCount: 1, correctPercent: 100, vocabulary: `/vocabulary/${id}`, knowledgePercent,
});

const renderSeite = () => render(<MemoryRouter><SohnWoerter /></MemoryRouter>);

beforeEach(() => {
  childWordMastery.mockReset();
});

describe("SohnWoerter", () => {
  it("zeigt die Wörter mit dem schwächsten Wissensgrad zuerst und holt sie für das Kind der Shell", async () => {
    // Rot, wenn die Reihenfolge des Servers (Beherrschung) stehen bliebe – dort käme Wort 1 mit 90 % zuerst – oder wenn eine
    // andere Kind-Id gefragt würde.
    childWordMastery.mockResolvedValue({ items: [wort(1, 90), wort(2, 20), wort(3, 55)], total: 3 });
    renderSeite();

    await screen.findByText("Wort 2");
    const zeilen = Array.from(document.querySelectorAll(".wort-zeile")).map((z) => z.textContent ?? "");
    expect(zeilen.map((z) => /Wort (\d)/.exec(z)?.[1])).toEqual(["2", "3", "1"]);
    expect(childWordMastery).toHaveBeenCalledWith(7, { take: 500 });
  });

  it("verbirgt die Lösung, bis das Kind die Zeile antippt", async () => {
    // Rot, wenn die Seite die Lösung von sich aus zeigte (Entscheidung 7: sonst Nachschlagewerk vor dem Test).
    childWordMastery.mockResolvedValue({ items: [wort(1, 40)], total: 1 });
    renderSeite();

    await screen.findByText("Wort 1");
    expect(screen.queryByText("mot 1")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Lösung zeigen: Wort 1" }));
    expect(screen.getByText("mot 1")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Lösung verbergen: Wort 1" }));
    expect(screen.queryByText("mot 1")).toBeNull();
  });

  it("sagt im Leerfall, was hier erscheint, statt einer leeren Karte", async () => {
    // Rot, wenn die leere Liste eine leere Karte zeigte oder den Hinweis verschluckte.
    childWordMastery.mockResolvedValue({ items: [], total: 0 });
    renderSeite();

    expect(await screen.findByText("Hier erscheinen die Wörter, die du schon geübt hast.")).toBeTruthy();
    expect(document.querySelector(".wort-zeile")).toBeNull();
  });

  it("nennt bei mehr Wörtern, als geladen sind, wie viele gezeigt werden", async () => {
    // Rot, wenn die Zeile fehlt: das Kind hielte die Liste für vollständig, obwohl der Server bei 500 schneidet.
    childWordMastery.mockResolvedValue({ items: [wort(1, 40), wort(2, 50)], total: 600 });
    renderSeite();

    expect(await screen.findByText("Es werden die ersten 2 von 600 Wörtern gezeigt.")).toBeTruthy();
  });

  it("zeigt keine „ersten N von M“-Zeile, wenn alles geladen ist", async () => {
    // Rot, wenn die Zeile immer dastünde.
    childWordMastery.mockResolvedValue({ items: [wort(1, 40)], total: 1 });
    renderSeite();

    await screen.findByText("Wort 1");
    expect(screen.queryByText(/Es werden die ersten/)).toBeNull();
  });

  it("bietet nach einem Ladefehler einen Weg zurück und lädt beim Klick neu", async () => {
    // Rot, wenn der Fehlerkasten ohne Knopf stünde (dem Kind bliebe der Neustart der App) oder der Knopf nicht neu lüde.
    childWordMastery.mockRejectedValueOnce(new ApiError(500, "Server kaputt", "trace-1"))
      .mockResolvedValue({ items: [wort(1, 40)], total: 1 });
    renderSeite();

    const kasten = await screen.findByRole("alert");
    expect(kasten.textContent).toContain("Deine Wörter konnten nicht geladen werden:");
    fireEvent.click(screen.getByRole("button", { name: "Nochmal versuchen" }));

    expect(await screen.findByText("Wort 1")).toBeTruthy();
    expect(childWordMastery).toHaveBeenCalledTimes(2);
  });
});
