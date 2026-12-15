import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { setLanguage } from "../lib/i18n";
import type { StreakShield } from "../lib/types";

/**
 * B-594 Etappe B: die Karte Streak-Schutz auf der Skin-Seite. Der Server entscheidet, ob gekauft werden darf
 * (`canBuy`); die Oberfläche zeigt nur, fragt vor dem Abbuchen nach und lädt den Gem-Stand neu.
 */
const streakShield = vi.fn();
const purchaseStreakShield = vi.fn();
const refreshWallet = vi.fn();

vi.mock("./SohnApp", () => ({
  useSohn: () => ({ gems: 20, walletReady: true, refreshWallet, skin: { id: "pug" }, setSkin: () => {} }),
}));
vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return {
    ...original,
    api: {
      skins: () => Promise.resolve({ gems: 20, selected: "pug", owned: ["pug"] }),
      streakShield: () => streakShield(),
      purchaseStreakShield: () => purchaseStreakShield(),
    },
  };
});

const { SohnSkins } = await import("./SohnSkins");

const state = (over: Partial<StreakShield>): StreakShield =>
  ({ ready: false, price: 15, canBuy: true, gems: 20, lastCoveredDay: null, ...over } as StreakShield);

beforeEach(async () => {
  await setLanguage("de");
  streakShield.mockReset();
  purchaseStreakShield.mockReset();
  refreshWallet.mockReset();
  window.confirm = vi.fn(() => true);
});
afterEach(() => { cleanup(); vi.restoreAllMocks(); });

describe("SohnSkins, Streak-Schutz (B-594)", () => {
  // Rot, wenn der Knopf die Server-Entscheidung `canBuy` ignoriert (dann ließe er einen zweiten Kauf zu).
  it("sperrt den Kauf, wenn der Server ihn nicht erlaubt", async () => {
    streakShield.mockResolvedValue(state({ canBuy: false }));
    render(<SohnSkins />);
    const buy = await screen.findByRole("button", { name: /Kaufen für/ });
    expect((buy as HTMLButtonElement).disabled).toBe(true);
  });

  // Rot, wenn der Kauf nicht gesendet wird, die Karte danach nicht auf bereit springt oder der Gem-Stand nicht neu geladen wird.
  it("kauft nach Nachfrage, zeigt bereit und lädt den Gem-Stand neu", async () => {
    streakShield.mockResolvedValue(state({}));
    purchaseStreakShield.mockResolvedValue(state({ ready: true, canBuy: false, gems: 5 }));
    render(<SohnSkins />);
    fireEvent.click(await screen.findByRole("button", { name: /Kaufen für/ }));

    expect(await screen.findByText("bereit")).toBeTruthy();
    expect(purchaseStreakShield).toHaveBeenCalledTimes(1);
    await waitFor(() => expect(refreshWallet).toHaveBeenCalled());
  });

  // Rot, wenn die Nachfrage fehlt: ohne sie wären 15 Gems mit einem Tipp weg.
  it("kauft nichts, wenn die Nachfrage verneint wird", async () => {
    streakShield.mockResolvedValue(state({}));
    window.confirm = vi.fn(() => false);
    render(<SohnSkins />);
    fireEvent.click(await screen.findByRole("button", { name: /Kaufen für/ }));

    expect(purchaseStreakShield).not.toHaveBeenCalled();
  });
});
