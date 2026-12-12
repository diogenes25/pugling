import { cleanup, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { de } from "../i18n/de";
import { setLanguage } from "../lib/i18n";
import type { AchievementLadderStatus, MissionStatus } from "../lib/types";

/**
 * B-528: jede offene Mission nennt ihre Frist („noch 4 Tage", „nur noch heute"); die Restzeit rechnet der Server im
 * Lerntag, deutsche Zeit (`daysLeft`, B-730), das Panel formuliert nur. Eine erledigte Mission zeigt weiter die Belohnung, keine Frist.
 */
const missions = vi.fn();
const achievementLadder = vi.fn();
const celebrate = vi.fn();

vi.mock("./SohnApp", () => ({ useSohn: () => ({ childId: 7, celebrate }) }));
vi.mock("../lib/auth", () => ({ useAuth: () => ({ signOut: () => {} }) }));
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return { ...original, api: { missions: () => missions(), achievementLadder: () => achievementLadder() } };
});

const { LadderPanel, MissionsPanel } = await import("./GamificationPanels");

const mission = (over: Partial<MissionStatus>): MissionStatus => ({
  id: 1, title: "Wörter", metric: "NewWords", period: "Weekly", target: 10, current: 3, completed: false, rewardPoints: 5,
  daysLeft: 4, ...over,
} as MissionStatus);

beforeEach(async () => {
  await setLanguage("de");
  missions.mockReset();
  achievementLadder.mockReset();
  celebrate.mockReset();
  localStorage.clear();
});

describe("MissionsPanel, Restzeit (B-528)", () => {
  // AK 4. Rot, wenn die Frist fehlt (dann stünde wieder „Diese Woche") oder die Zahl nicht vom Server käme.
  // `daysLeft` 4 heißt vier Tage nach heute, also fünf mit heute.
  it("zeigt bei einer offenen Wochenmission die Tage bis zum Periodenende", async () => {
    missions.mockResolvedValue([mission({ daysLeft: 4 })]);
    render(<MissionsPanel />);

    expect(await screen.findByText("3/10 · noch 5 Tage inkl. heute")).toBeTruthy();
  });

  // Review zu B-528: am Samstag (`daysLeft` 1) bleiben heute und morgen. Rot, wenn die Zahl wieder ohne heute zählt
  // („noch 1 Tag" – der Sohn läse: nur noch heute).
  it("zählt heute mit", async () => {
    missions.mockResolvedValue([mission({ daysLeft: 1 })]);
    render(<MissionsPanel />);

    expect(await screen.findByText("3/10 · noch 2 Tage inkl. heute")).toBeTruthy();
  });

  // AK 4, letzter Tag. Rot, wenn 0 als „noch 0 Tage" erscheint statt „nur noch heute".
  it("sagt am letzten Tag nur noch heute", async () => {
    missions.mockResolvedValue([mission({ daysLeft: 0 })]);
    render(<MissionsPanel />);

    expect(await screen.findByText(`3/10 · ${de.sohn.missions.lastDay}`)).toBeTruthy();
  });

  // AK 4, erledigt. Rot, wenn die Frist auch bei einer erledigten Mission erscheint.
  it("zeigt bei einer erledigten Mission die Belohnung und keine Frist", async () => {
    missions.mockResolvedValue([mission({ completed: true, current: 10, daysLeft: 4 })]);
    render(<MissionsPanel />);

    expect(await screen.findByText("+5")).toBeTruthy();
    expect(screen.queryByText(/inkl\. heute/)).toBeNull();
  });

  // Einmalige Mission: ohne Frist bleibt der Zeitraum stehen. Rot, wenn `null` als Zahl formatiert würde.
  it("nennt bei einer einmaligen Mission den Zeitraum statt einer Frist", async () => {
    missions.mockResolvedValue([mission({ period: "OneOff", daysLeft: null })]);
    render(<MissionsPanel />);

    expect(await screen.findByText(`3/10 · ${de.sohn.missions.periodOneOff}`)).toBeTruthy();
  });
});

const THRESHOLDS = [5, 10, 25, 50, 100];
const ladder = (metric: AchievementLadderStatus["metric"], current: number, earnedUpTo: number): AchievementLadderStatus => {
  const rungs = THRESHOLDS.map((threshold) => ({ threshold, earned: threshold <= earnedUpTo, earnedAt: null }));
  return {
    metric, current, level: rungs.filter((r) => r.earned).length,
    nextThreshold: rungs.find((r) => !r.earned)?.threshold ?? null, rungs,
  } as AchievementLadderStatus;
};

describe("LadderPanel, feste Stufen-Leiter (B-221)", () => {
  // AK 6, Anzeige. Rot, wenn der Abstand zur nächsten Stufe falsch gerechnet würde (27 → 50 sind 23) oder die Kennzahl
  // als roher Enum-Wert statt übersetzt erschiene.
  it("zeigt je Kennzahl die Stufe und was bis zur nächsten fehlt", async () => {
    achievementLadder.mockResolvedValue([ladder("TowerBestWave", 27, 25), ladder("TestsPassed", 0, 0)]);
    render(<LadderPanel />);

    expect(await screen.findByText(de.sohn.ladder.metric.TowerBestWave)).toBeTruthy();
    expect(screen.getByText("Stufe 3 von 5 · 27/50 · noch 23")).toBeTruthy();
    expect(screen.getByText("Stufe 0 von 5 · 0/5 · noch 5")).toBeTruthy();
  });

  // AK 6, oberste Stufe. Rot, wenn `nextThreshold: null` als Zahl formatiert würde („noch NaN bis").
  it("sagt nach der obersten Stufe, dass alle geschafft sind", async () => {
    achievementLadder.mockResolvedValue([ladder("StreakDays", 3, 100)]);
    render(<LadderPanel />);

    expect(await screen.findByText(`Stufe 5 von 5 · ${de.sohn.ladder.top}`)).toBeTruthy();
  });

  // AK 6, Feier. Erster Abruf: still geseedet (rot, wenn ein Kind mit Vorgeschichte alles nachgefeiert bekäme).
  // Zweiter Abruf mit einer neuen Stufe: genau eine Feier mit Kennzahl und Schwelle. Dritter Abruf, gleicher Stand:
  // keine zweite Feier (rot, wenn das Gesehen-Gedächtnis nicht greift).
  it("feiert eine neu erreichte Stufe genau einmal, beim ersten Laden nicht", async () => {
    achievementLadder.mockResolvedValue([ladder("TowerBestWave", 27, 25)]);
    render(<LadderPanel />);
    await screen.findByText(de.sohn.ladder.metric.TowerBestWave);
    expect(celebrate).not.toHaveBeenCalled();
    cleanup();

    achievementLadder.mockResolvedValue([ladder("TowerBestWave", 51, 50)]);
    render(<LadderPanel />);
    await screen.findByText("Stufe 4 von 5 · 51/100 · noch 49");
    expect(celebrate).toHaveBeenCalledTimes(1);
    expect(celebrate).toHaveBeenCalledWith("big", "🪜", de.sohn.ladder.celebrate, `${de.sohn.ladder.metric.TowerBestWave}: 50`);
    cleanup();

    render(<LadderPanel />);
    await screen.findByText("Stufe 4 von 5 · 51/100 · noch 49");
    expect(celebrate).toHaveBeenCalledTimes(1);
  });
});
