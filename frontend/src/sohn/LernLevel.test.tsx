import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import type { LearnLevel } from "../lib/types";
import { LevelChip, levelSeenKey, levelUpDecision, readSeenLevel, writeSeenLevel } from "./LernLevel";

/*
 * B-1156: der Level-Chip der Kopfzeile und die Regel, wann ein Level gefeiert wird. Der Weg durch die App (Runde → Balken
 * wächst → Feier) liegt in der E2E-Spec `lern-level.spec.ts`.
 */
const stand = (level: number, xpIntoLevel: number, xpForNextLevel: number): LearnLevel => ({
  childId: 7, xp: 0, level, xpIntoLevel, xpForNextLevel, correctAnswers: 0, goalsMet: 0, testsPassed: 0,
});

afterEach(() => localStorage.removeItem(levelSeenKey(7)));

describe("Level-Chip (B-1156, AK 3)", () => {
  // Rot, wenn der Chip das Level oder den Fortschritt im Level nicht nennt oder den Balken falsch füllt (50 von 200 = 25 %).
  it("nennt Level und Fortschritt und füllt den Balken anteilig", () => {
    render(<LevelChip level={stand(2, 50, 200)} />);
    const chip = screen.getByRole("img", { name: "Lern-Level 2, 50 von 200 XP bis zum nächsten" });
    expect(chip.textContent).toContain("2");
    expect(screen.getByTestId("level-fill").style.width).toBe("25%");
  });

  // Rot, wenn vor dem Laden ein Schein-Level (etwa „1“) dasteht, das beim Laden „aufsteigt“.
  it("zeigt vor dem Laden kein Level", () => {
    render(<LevelChip level={null} />);
    const chip = screen.getByRole("img", { name: "Lern-Level wird geladen" });
    expect(chip.textContent).not.toMatch(/\d/);
    expect(screen.getByTestId("level-fill").style.width).toBe("0%");
  });
});

describe("Level-Up-Feier einmal je Level und Gerät (B-1156, AK 4)", () => {
  // Rot, wenn das erste Laden auf einem Gerät das längst erreichte Level feiert.
  it("merkt beim ersten Laden still", () => {
    expect(levelUpDecision(null, 4)).toEqual({ celebrate: false, seen: 4 });
  });

  // Rot, wenn ein höheres Level nicht gefeiert wird.
  it("feiert ein neues Level", () => {
    expect(levelUpDecision(2, 3)).toEqual({ celebrate: true, seen: 3 });
  });

  // Rot, wenn dasselbe Level bei jedem Laden erneut feiert.
  it("feiert dasselbe Level nicht noch einmal", () => {
    expect(levelUpDecision(3, 3)).toEqual({ celebrate: false, seen: 3 });
  });

  // Rot, wenn ein älterer Stand (zweites Gerät, verzögerte Antwort) die Marke senkt – dann feierte das Level erneut.
  it("senkt die Marke nicht", () => {
    expect(levelUpDecision(5, 3)).toEqual({ celebrate: false, seen: 5 });
  });

  // Rot, wenn die Marke nicht je Kind im localStorage liegt oder ein Unsinnswert als Marke gilt.
  it("liest und schreibt die Marke je Kind", () => {
    expect(readSeenLevel(7)).toBeNull();
    writeSeenLevel(7, 3);
    expect(localStorage.getItem("pugling.learnLevel.7")).toBe("3");
    expect(readSeenLevel(7)).toBe(3);
    localStorage.setItem(levelSeenKey(7), "kaputt");
    expect(readSeenLevel(7)).toBeNull();
  });
});
