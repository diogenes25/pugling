import { act, render, renderHook, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import type { LearnLevel } from "../lib/types";
import { LevelChip, levelSeenKey, levelUpDecision, readSeenLevel, useLernLevel, writeSeenLevel } from "./LernLevel";

/*
 * B-1156: der Level-Chip der Kopfzeile und die Regel, wann ein Level gefeiert wird. Der Weg durch die App (Runde → Balken
 * wächst → Feier) liegt in der E2E-Spec `lern-level.spec.ts`.
 */
const stand = (level: number, xpIntoLevel: number, xpForNextLevel: number): LearnLevel => ({
  childId: 7, xp: 0, level, xpIntoLevel, xpForNextLevel, correctAnswers: 0, goalsMet: 0, testsPassed: 0, carriedXp: 0,
});

afterEach(() => { localStorage.removeItem(levelSeenKey(7)); vi.restoreAllMocks(); });

describe("Level-Chip (B-1156, AK 3)", () => {
  // Rot, wenn der Chip das Level oder den Fortschritt im Level nicht nennt oder den Balken falsch füllt (50 von 200 = 25 %).
  it("nennt Level und Fortschritt und füllt den Balken anteilig", () => {
    render(<LevelChip level={stand(2, 50, 200)} />);
    const chip = screen.getByRole("img", { name: "Lern-Level 2, 50 von 200 XP bis zum nächsten" });
    expect(chip.textContent).toContain("2");
    expect(screen.getByTestId("level-fill").style.width).toBe("25%");
  });

  // Rot, wenn vor dem Laden ein Schein-Level (etwa „1“) dasteht, das beim Laden „aufsteigt“, oder ein 0-%-Füllstand, der beim
  // Laden von null auf den Anteil wächst und nach verdienten XP aussieht (B-1885).
  it("zeigt vor dem Laden kein Level und keinen Füllstand", () => {
    render(<LevelChip level={null} />);
    const chip = screen.getByRole("img", { name: "Lern-Level wird geladen" });
    expect(chip.textContent).not.toMatch(/\d/);
    expect(screen.queryByTestId("level-fill")).toBeNull();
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

describe("useLernLevel (B-1882, B-1883, B-1885)", () => {
  const celebrate = vi.fn();
  const mitStand = (...staende: LearnLevel[]) => {
    const spy = vi.spyOn(api, "learnLevel");
    staende.forEach((l) => spy.mockResolvedValueOnce(l));
    return spy;
  };
  const lade = async (ansicht: boolean) => {
    celebrate.mockClear();
    const r = renderHook(() => useLernLevel(7, ansicht, celebrate));
    await act(async () => { r.result.current.refresh(); });
    return r;
  };

  // Rot, wenn die Ansicht als Kind die Feier verbraucht (Marke geschrieben) oder selbst feiert – das Kind bekäme sie nie.
  it("feiert in der Ansicht als Kind nicht und schreibt die Marke nicht", async () => {
    localStorage.setItem(levelSeenKey(7), "2");
    mitStand(stand(3, 5, 300));
    const r = await lade(true);
    expect(r.result.current.level?.level).toBe(3);
    expect(celebrate).not.toHaveBeenCalled();
    expect(r.result.current.ansage).toBe("");
    expect(readSeenLevel(7)).toBe(2);
  });

  // Rot, wenn der Aufstieg nur gefeiert, aber nicht angesagt wird: die Feier ist aria-hidden und fällt bei „Bewegung
  // reduzieren“ weg.
  it("sagt den Aufstieg an und feiert ihn einmal", async () => {
    localStorage.setItem(levelSeenKey(7), "2");
    mitStand(stand(3, 5, 300), stand(3, 9, 300));
    const r = await lade(false);
    expect(celebrate).toHaveBeenCalledTimes(1);
    expect(r.result.current.ansage).toBe("Lern-Level 3!");
    expect(readSeenLevel(7)).toBe(3);
    await act(async () => { r.result.current.refresh(); });
    expect(celebrate).toHaveBeenCalledTimes(1);
  });

  // Rot, wenn eine spät eintreffende ältere Antwort die jüngere überschreibt (Chip fiele auf den alten Stand zurück).
  it("lässt eine ältere Antwort die jüngere nicht überholen", async () => {
    let alt!: (l: LearnLevel) => void;
    vi.spyOn(api, "learnLevel")
      .mockReturnValueOnce(new Promise<LearnLevel>((res) => { alt = res; }))
      .mockResolvedValueOnce(stand(4, 1, 400));
    const r = renderHook(() => useLernLevel(7, false, celebrate));
    await act(async () => { r.result.current.refresh(); r.result.current.refresh(); });
    expect(r.result.current.level?.level).toBe(4);
    await act(async () => { alt(stand(3, 1, 300)); });
    expect(r.result.current.level?.level).toBe(4);
  });
});
