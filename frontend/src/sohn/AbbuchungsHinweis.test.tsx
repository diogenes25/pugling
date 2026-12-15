import { act, fireEvent, render, screen } from "@testing-library/react";
import { StrictMode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import type { PenaltyNotice } from "../lib/types";
import { AbbuchungsHinweis, dadReaktion } from "./AbbuchungsHinweis";

const ZWEI: PenaltyNotice = {
  total: -40, upToEntryId: 17,
  entries: [
    { id: 12, amount: -20, reason: "[Englisch] Tagesziel vom Mi 9.12. gerissen", createdAt: "2026-12-11T13:40:00Z" },
    { id: 17, amount: -20, reason: "[Latein] Tagesziel vom Do 10.12. gerissen", createdAt: "2026-12-11T13:40:00Z" },
  ],
};

/** B-1692: die Abbuchung beim Öffnen. Je Fall steht, welche Änderung ihn rot macht. */
describe("AbbuchungsHinweis", () => {
  afterEach(() => vi.restoreAllMocks());

  // AK 5: rot, wenn die Summe oder die Anzahl fehlt, die Gründe nicht hinter „Wofür?“ stehen oder die Beträge roh erscheinen.
  it("zeigt Summe und Anzahl, die Gründe aufklappbar", async () => {
    vi.spyOn(api, "myPenaltyNotice").mockResolvedValue(ZWEI);
    render(<StrictMode><AbbuchungsHinweis childId={3} /></StrictMode>);
    await act(async () => {});

    expect(screen.getByText("Seit deinem letzten Besuch: 40 Münzen abgezogen")).toBeTruthy();
    const gruende = screen.getByText("[Latein] Tagesziel vom Do 10.12. gerissen");
    expect(gruende.closest("details")).not.toBeNull();
    expect(screen.getByText("Wofür? (2 Aufgaben)").tagName).toBe("SUMMARY");
    // Dieselbe Schreibweise wie im Konto: typografisches Minus und Münzsymbol, nicht „-20“.
    expect(screen.getAllByText("\u221220 🪙")).toHaveLength(2);
  });

  // AK 5: rot, wenn „Verstanden“ eine andere als die neueste gezeigte Id bestätigt oder die Karte danach stehen bleibt.
  it("bestätigt bis zur neuesten gezeigten Id und verschwindet", async () => {
    vi.spyOn(api, "myPenaltyNotice").mockResolvedValue(ZWEI);
    const seen = vi.spyOn(api, "markPenaltyNoticeSeen").mockResolvedValue(undefined);
    render(<AbbuchungsHinweis childId={3} />);
    await act(async () => {});

    fireEvent.click(screen.getByRole("button", { name: "Verstanden" }));
    await act(async () => {});
    expect(seen).toHaveBeenCalledWith(17);
    expect(screen.queryByText(/Seit deinem letzten Besuch/)).toBeNull();
  });

  // AK 5: rot, wenn die Karte auch ohne Abbuchung erscheint (leere Liste) oder nach gescheiterter Bestätigung ohne Meldung verschwindet.
  it("bleibt leer ohne Abbuchung und stehen, wenn die Bestätigung scheitert", async () => {
    const lesen = vi.spyOn(api, "myPenaltyNotice").mockResolvedValue({ total: 0, upToEntryId: null, entries: [] });
    const { unmount } = render(<AbbuchungsHinweis childId={3} />);
    await act(async () => {});
    expect(screen.queryByRole("button", { name: "Verstanden" })).toBeNull();
    unmount();

    lesen.mockResolvedValue(ZWEI);
    vi.spyOn(api, "markPenaltyNoticeSeen").mockRejectedValue(new Error("offline"));
    render(<AbbuchungsHinweis childId={3} />);
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: "Verstanden" }));
    await act(async () => {});
    expect(screen.getByText("Seit deinem letzten Besuch: 40 Münzen abgezogen")).toBeTruthy();
    // Die Karte sagt auch, warum sie stehen blieb – ohne Meldung sähe das wie ein toter Knopf aus.
    expect(screen.getByText(/offline/)).toBeTruthy();
  });

  // B-773: rot, wenn die Stufen vertauscht sind oder die Grenzen (2 und 4) verrutschen.
  it("steigert Learning Dads Reaktion mit der Zahl der verpassten Pflichten", () => {
    expect([1, 2, 3, 4, 9].map(dadReaktion)).toEqual(["become-angry", "become-monster", "become-monster", "starts-fight", "starts-fight"]);
  });

  // B-773: rot, wenn die Karte Dad nicht zeigt oder die Stufe nicht aus der Zahl der Einträge kommt (hier 2 → Monster).
  it("zeigt Dad in der Stufe der Karte, ohne dass er etwas ansagt", async () => {
    vi.spyOn(api, "myPenaltyNotice").mockResolvedValue(ZWEI);
    const { container } = render(<AbbuchungsHinweis childId={3} />);
    await act(async () => {});
    const bild = container.querySelector(".abbuchungs-kopf img") as HTMLImageElement;
    expect(bild.getAttribute("src")).toContain("become_monster");
    expect(bild.getAttribute("alt")).toBe("");
  });

  // B-773: rot, wenn die Stufe fest auf „Monster" verdrahtet ist statt aus der Zahl der Einträge zu kommen (hier 4 → Kampfansage).
  it("zeigt bei vier Abbuchungen die Kampfansage", async () => {
    const vier: PenaltyNotice = { total: -80, upToEntryId: 4, entries: [1, 2, 3, 4].map((id) => ({ id, amount: -20, reason: `Tag ${id}`, createdAt: "2026-12-11T13:40:00Z" })) };
    vi.spyOn(api, "myPenaltyNotice").mockResolvedValue(vier);
    const { container } = render(<AbbuchungsHinweis childId={3} />);
    await act(async () => {});
    expect((container.querySelector(".abbuchungs-kopf img") as HTMLImageElement).getAttribute("src")).toContain("starts_fight");
  });
  // B-773 (Review): bei „Bewegung reduzieren“ steht Dad still. Rot, wenn die Karte die Animation trotzdem lädt (dann endet das
  // Bild nicht auf `_still.png`); der Gegenfall hält fest, dass ohne die Einstellung die Animation läuft – sonst bliebe der erste Fall
  // auch grün, wenn Dad immer stillstünde.
  it("zeigt Dad bei reduzierter Bewegung als Standbild, sonst animiert", async () => {
    vi.spyOn(api, "myPenaltyNotice").mockResolvedValue(ZWEI);
    const quelle = async (reduziert: boolean) => {
      vi.stubGlobal("matchMedia", (query: string) => ({ matches: reduziert && query.includes("reduce"), addEventListener() {}, removeEventListener() {} }));
      const { container, unmount } = render(<AbbuchungsHinweis childId={3} />);
      await act(async () => {});
      const src = (container.querySelector("img[alt='']") as HTMLImageElement).getAttribute("src")!;
      unmount();
      return src;
    };
    expect(await quelle(true)).toContain("_still.png");
    expect(await quelle(false)).not.toContain("_still.png");
    vi.unstubAllGlobals();
  });
});
