import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";
import { SohnAlbum } from "./SohnAlbum";
import { AnsichtAlsKindProvider } from "./AnsichtAlsKind";
import { ApiError } from "../lib/api";

vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));
const refreshWallet = vi.fn();
vi.mock("./SohnApp", () => ({ useSohn: () => ({ childId: 7, refreshWallet }) }));
const cardAlbum = vi.fn();
const claim = vi.fn();
vi.mock("../lib/api", async (orig) => ({ ...(await orig<typeof import("../lib/api")>()), api: { cardAlbum: (id: number) => cardAlbum(id), claimCardSetBonus: (c: number, u: number) => claim(c, u) } }));

const renderAlbum = () => render(<MemoryRouter><SohnAlbum /></MemoryRouter>);

describe("SohnAlbum (B-1157)", () => {
  it("zeigt je Unit „N von M“ und die Seltenheit in Worten aus den Server-Zahlen", async () => {
    cardAlbum.mockResolvedValue({
      collected: 2,
      units: [{ unitId: 1, label: "Unité 5", collected: 2, total: 39, complete: false, bonusCoins: 0, bonusClaimed: false, cards: [
        { id: 1, word: "la maison", meaning: "das Haus", rarity: "Common", collectedAt: "2026-12-16T10:00:00Z", mistakes: 0, shiny: false },
        { id: 2, word: "le chat", meaning: "die Katze", rarity: "Epic", collectedAt: "2026-12-16T11:00:00Z", mistakes: 6, shiny: true },
      ] }],
    });
    renderAlbum();
    expect(await screen.findByText("2 von 39")).toBeTruthy();
    expect(cardAlbum).toHaveBeenCalledWith(7);
    expect(screen.getByText("episch")).toBeTruthy();
    expect(screen.getByText("gewöhnlich")).toBeTruthy();
    expect(screen.getByText("2 Karten gesammelt")).toBeTruthy();
    // Glanz steht in Worten, nur an der glänzenden Karte; eine unvollständige Seite bietet keinen Bonus an.
    expect(screen.getAllByText("glänzend")).toHaveLength(1);
    expect(screen.queryByText(/Münzen holen/)).toBeNull();
  });

  it("holt den Satz-Bonus einer kompletten Seite genau über die Seite und zeigt ihn danach als geholt", async () => {
    cardAlbum.mockResolvedValue({
      collected: 5,
      units: [{ unitId: 3, label: "Unité 1", collected: 5, total: 5, complete: true, bonusCoins: 25, bonusClaimed: false, cards: [] }],
    });
    claim.mockResolvedValue({ unitId: 3, coins: 25 });
    renderAlbum();
    fireEvent.click(await screen.findByRole("button", { name: "25 Münzen holen" }));
    expect(await screen.findByText("Bonus geholt")).toBeTruthy();
    expect(claim).toHaveBeenCalledWith(7, 3);
    expect(refreshWallet).toHaveBeenCalled();
    expect(screen.queryByRole("button", { name: /Münzen holen/ })).toBeNull();
  });

  it("sperrt den Knopf in der Ansicht als Kind – der Vater bucht keine Münzen am Kindergerät", async () => {
    cardAlbum.mockResolvedValue({
      collected: 5,
      units: [{ unitId: 3, label: "Unité 1", collected: 5, total: 5, complete: true, bonusCoins: 25, bonusClaimed: false, cards: [] }],
    });
    render(<MemoryRouter><AnsichtAlsKindProvider value={true}><SohnAlbum /></AnsichtAlsKindProvider></MemoryRouter>);
    expect((await screen.findByRole("button", { name: "25 Münzen holen" }) as HTMLButtonElement).disabled).toBe(true);
  });

  it("lädt das Album neu, wenn der Bonus schon geholt war, statt den Knopf stehen zu lassen", async () => {
    const offen = { collected: 5, units: [{ unitId: 3, label: "Unité 1", collected: 5, total: 5, complete: true, bonusCoins: 25, bonusClaimed: false, cards: [] }] };
    cardAlbum.mockReset();
    cardAlbum.mockResolvedValueOnce(offen).mockResolvedValue({ ...offen, units: [{ ...offen.units[0], bonusClaimed: true }] });
    claim.mockRejectedValue(new ApiError(409, "Set bonus already claimed.", undefined, "card_set_claimed"));
    renderAlbum();
    fireEvent.click(await screen.findByRole("button", { name: "25 Münzen holen" }));
    expect(await screen.findByText("Bonus geholt")).toBeTruthy();
    expect(screen.queryByRole("button", { name: /Münzen holen/ })).toBeNull();
  });

  it("zeigt einen schon geholten Bonus ohne Knopf", async () => {
    cardAlbum.mockResolvedValue({
      collected: 5,
      units: [{ unitId: 3, label: "Unité 1", collected: 5, total: 5, complete: true, bonusCoins: 25, bonusClaimed: true, cards: [] }],
    });
    renderAlbum();
    expect(await screen.findByText("Bonus geholt")).toBeTruthy();
    expect(screen.queryByRole("button", { name: /Münzen holen/ })).toBeNull();
  });

  it("nennt ein leeres Album, statt eine leere Seite zu lassen", async () => {
    cardAlbum.mockResolvedValue({ collected: 0, units: [] });
    renderAlbum();
    expect(await screen.findByText(/Noch keine Karte/)).toBeTruthy();
  });
});
