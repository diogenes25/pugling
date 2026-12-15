import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import type { LootSummary, TodayResponse } from "../lib/types";
import { BeuteBild, TagesBeute, beuteAusLoot } from "./BeuteBild";

const LEER: LootSummary = { coins: 0, gems: 0, lines: [], chestEarned: false, goalsToChest: 0, streakBefore: 0, streakAfter: 0, coinsToday: 0, chests: [] };
const VOLL: LootSummary = {
  coins: 30, gems: 7, chestEarned: true, goalsToChest: 0, streakBefore: 4, streakAfter: 5, coinsToday: 30, chests: [],
  lines: [
    { kind: "Base", currency: "Coins", amount: 10 },
    { kind: "Mission", currency: "Gems", amount: 7 },
    { kind: "Goal", currency: "Coins", amount: 20 },
  ],
};

/** B-1154: das Beute-Bild. Je Fall steht, welche Änderung ihn rot macht. */
describe("BeuteBild", () => {
  afterEach(() => vi.restoreAllMocks());

  // B-1032. Rot, wenn die Tagessumme fehlt (Runde 10 von 178), oder wenn sie auch dann erscheint, wenn die Runde den ganzen Tag
  // ausmacht (30 von 30 – dann wiederholte die Zeile nur die Kachel).
  it("nennt die Münzen des Tages, sobald sie mehr sind als die der Runde", () => {
    const { unmount } = render(<BeuteBild beute={beuteAusLoot({ ...VOLL, coins: 10, coinsToday: 178 })} onChest={() => {}} />);
    expect(screen.getByText("Heute insgesamt +178 🪙")).toBeTruthy();
    unmount();
    render(<BeuteBild beute={beuteAusLoot({ ...VOLL, coins: 30, coinsToday: 30 })} onChest={() => {}} />);
    expect(screen.queryByText(/Heute insgesamt/)).toBeNull();
  });

  // AK 4/5: rot, wenn Münzen, Gems, eine Zeile nach Art, die Truhe oder die gewachsene Serie fehlen oder der Truhen-Knopf
  // nicht zur Startseite führt (Ankündigung statt Öffnen).
  it("zeigt Münzen, Gems, die Arten, die verdiente Truhe und die Serie", () => {
    const zurTruhe = vi.fn();
    render(<BeuteBild beute={beuteAusLoot(VOLL)} onChest={zurTruhe} />);

    expect(screen.getByText("+30")).toBeTruthy();
    expect(screen.getByText("+7")).toBeTruthy();
    expect(screen.getByText("Zielbonus").textContent).toBe("Zielbonus +20 🪙");
    expect(screen.getByText("Mission").textContent).toBe("Mission +7 💎");
    expect(screen.getByText("🎁 Truhe verdient!")).toBeTruthy();
    expect(screen.getByText("🔥 Serie: 5 Tage")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Zur Truhe" }));
    expect(zurTruhe).toHaveBeenCalledTimes(1);
  });

  // AK 4 (nie leer): rot, wenn eine Kennenlern-Runde ohne Münzen nichts zeigt – die neuen Wörter, der Weg zur Truhe und die
  // offene Serie (bis gestern) müssen stehen, und keine Münz-Kachel „+0“.
  it("zeigt nach einer Kennenlern-Runde ohne Münzen Wörter, Ziele bis zur Truhe und die offene Serie", () => {
    render(<BeuteBild beute={beuteAusLoot({ ...LEER, goalsToChest: 2, streakBefore: 3 }, 4)} onChest={() => {}} />);

    expect(screen.getByText("4 neue Wörter kennengelernt")).toBeTruthy();
    expect(screen.getByText("Noch 2 Ziele bis zur Truhe")).toBeTruthy();
    expect(screen.getByText(/Serie: 3 Tage – schaff heute/)).toBeTruthy();
    expect(screen.queryByText("+0")).toBeNull();
    expect(screen.queryByText("🎁 Truhe verdient!")).toBeNull();
  });

  // Rot, wenn ein Bild ganz ohne Zahl leer bleibt (Entscheidung 4) statt des Satzes ohne erfundene Zahl.
  it("ist auch ohne jede Zahl nicht leer", () => {
    render(<BeuteBild beute={beuteAusLoot(LEER)} onChest={() => {}} />);
    expect(screen.getByText("Runde geschafft – jede Runde bringt dich weiter.")).toBeTruthy();
  });

  // Entscheidung 1: rot, wenn die Probe (Münzen `null`) eine Münz-Kachel zeigt oder Serie und Truhen-Fortschritt aus dem
  // Tagesstand fehlen; eine schon verdiente Truhe kündigt nichts mehr an.
  it("zeigt bei der Probe keine Münzen, aber Serie und Ziele bis zur Truhe aus dem Tagesstand", async () => {
    const tag = { currentStreak: 2, rewardGoalsNeeded: 3, rewardGoalsMet: 1, dailyBox: { claimedToday: false } } as TodayResponse;
    const today = vi.spyOn(api, "today").mockResolvedValue(tag);
    render(<TagesBeute coins={null} childId={9} onChest={() => {}} />);
    await act(async () => {});

    expect(today).toHaveBeenCalledWith(9);
    expect(screen.getByText("Noch 2 Ziele bis zur Truhe")).toBeTruthy();
    expect(screen.getByText("🔥 Serie: 2 Tage")).toBeTruthy();
    expect(screen.queryByText(/🪙/)).toBeNull();
  });

  // Rot, wenn eine heute schon verdiente Truhe trotzdem „noch N Ziele“ ankündigt, oder die Server-Summe der Mischrunde fehlt.
  it("zeigt die Summe der Mischrunde und keine Ziele, wenn die Truhe heute schon verdient ist", async () => {
    const tag = { currentStreak: 0, rewardGoalsNeeded: 3, rewardGoalsMet: 1, dailyBox: { claimedToday: true } } as TodayResponse;
    vi.spyOn(api, "today").mockResolvedValue(tag);
    render(<TagesBeute coins={12} childId={9} onChest={() => {}} />);
    await act(async () => {});

    expect(screen.getByText("+12")).toBeTruthy();
    expect(screen.queryByText(/bis zur Truhe/)).toBeNull();
  });
});

/**
 * B-779: die Mini-Kisten stehen im Beute-Bild mit Seltenheit – eine Zeile je Kiste, die Münzen der Kiste nicht noch einmal als
 * Zeile nach Art. Rot, wenn die Liste fehlt, die Seltenheit nicht dasteht, das Gem der epischen Kiste fehlt oder die Kiste
 * zusätzlich als „Bonus“-Zeile erscheint.
 */
describe("Mini-Kisten im Beute-Bild", () => {
  it("nennt jede Kiste mit Münzen und Seltenheit, ohne Doppelzeile", () => {
    const loot: LootSummary = {
      ...VOLL, coins: 40, gems: 1, lines: [
        { kind: "Base", currency: "Coins", amount: 10 },
        { kind: "MiniChest", currency: "Coins", amount: 30 },
        { kind: "MiniChestGems", currency: "Gems", amount: 1 },
      ],
      chests: [{ rarity: "Epic", coins: 30, gems: 1 }, { rarity: "Common", coins: 3, gems: 0 }],
    };
    render(<BeuteBild beute={beuteAusLoot(loot)} onChest={() => {}} />);
    const kisten = screen.getAllByTestId("mini-kiste");
    expect(kisten).toHaveLength(2);
    expect(kisten[0].textContent).toContain("+30 🪙 +1 💎");
    expect(kisten[0].textContent).toContain("episch");
    expect(kisten[1].textContent).toContain("gewöhnlich");
    expect(screen.queryByText("Bonus")).toBeNull();
  });

  it("zeigt ohne Kisten keine Liste", () => {
    render(<BeuteBild beute={beuteAusLoot(VOLL)} onChest={() => {}} />);
    expect(screen.queryByTestId("mini-kiste")).toBeNull();
  });
});
