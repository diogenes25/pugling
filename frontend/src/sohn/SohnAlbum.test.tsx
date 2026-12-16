import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";
import { SohnAlbum } from "./SohnAlbum";

vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));
vi.mock("./SohnApp", () => ({ useSohn: () => ({ childId: 7 }) }));
const cardAlbum = vi.fn();
vi.mock("../lib/api", async (orig) => ({ ...(await orig<typeof import("../lib/api")>()), api: { cardAlbum: (id: number) => cardAlbum(id) } }));

const renderAlbum = () => render(<MemoryRouter><SohnAlbum /></MemoryRouter>);

describe("SohnAlbum (B-1157)", () => {
  it("zeigt je Unit „N von M“ und die Seltenheit in Worten aus den Server-Zahlen", async () => {
    cardAlbum.mockResolvedValue({
      collected: 2,
      units: [{ unitId: 1, label: "Unité 5", collected: 2, total: 39, cards: [
        { id: 1, word: "la maison", meaning: "das Haus", rarity: "Common", collectedAt: "2026-12-16T10:00:00Z", mistakes: 0 },
        { id: 2, word: "le chat", meaning: "die Katze", rarity: "Epic", collectedAt: "2026-12-16T11:00:00Z", mistakes: 6 },
      ] }],
    });
    renderAlbum();
    expect(await screen.findByText("2 von 39")).toBeTruthy();
    expect(cardAlbum).toHaveBeenCalledWith(7);
    expect(screen.getByText("episch")).toBeTruthy();
    expect(screen.getByText("gewöhnlich")).toBeTruthy();
    expect(screen.getByText("2 Karten gesammelt")).toBeTruthy();
  });

  it("nennt ein leeres Album, statt eine leere Seite zu lassen", async () => {
    cardAlbum.mockResolvedValue({ collected: 0, units: [] });
    renderAlbum();
    expect(await screen.findByText(/Noch keine Karte/)).toBeTruthy();
  });
});
