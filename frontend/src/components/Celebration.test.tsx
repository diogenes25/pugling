import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../lib/feedback", () => ({ playCelebration: vi.fn() }));

import { useCelebration } from "./Celebration";

/**
 * B-221, Review: Badge-Galerie und Stufen-Leiter merken ein Erreichtes als gesehen, bevor sie feiern. Ersetzte die
 * zweite Feier die erste, wäre die erste für immer verloren – darum warten Meilenstein-Feiern aufeinander.
 */
describe("useCelebration, Meilensteine warten aufeinander", () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  // Rot, wenn die zweite große Feier die erste ersetzt (Titel „Stufe“ sofort statt „Abzeichen“), oder wenn die
  // wartende nach dem Ende der ersten nicht nachkommt.
  it("spielt eine zweite große Feier nach der ersten, statt sie zu verdrängen", () => {
    const { result } = renderHook(() => useCelebration());

    act(() => {
      result.current.celebrate("big", "🏅", "Abzeichen");
      result.current.celebrate("big", "🪜", "Stufe");
    });
    expect(result.current.celebration?.title).toBe("Abzeichen");

    act(() => vi.advanceTimersByTime(2500));
    expect(result.current.celebration?.title).toBe("Stufe");

    act(() => vi.advanceTimersByTime(2500));
    expect(result.current.celebration).toBeNull();
  });

  // Rot, wenn auch eine kleine Rückmeldung (eine Antwort im Üben) sich hinten anstellte: sie käme Sekunden zu spät.
  it("lässt eine kleine Rückmeldung weiter sofort erscheinen", () => {
    const { result } = renderHook(() => useCelebration());

    act(() => {
      result.current.celebrate("big", "🏅", "Abzeichen");
      result.current.celebrate("small", "✅", "Richtig");
    });
    expect(result.current.celebration?.title).toBe("Richtig");
  });
});

/**
 * B-1773: eine kleine Feier (oder `encourage`) läuft sofort, verdrängt aber keinen Meilenstein – der unterbrochene kommt
 * vorn wieder in die Reihe und läuft danach noch einmal ganz (Entscheidung 1); ein später eintreffender Meilenstein stellt
 * sich hinter ihn (Entscheidung 2).
 */
describe("useCelebration, eine kleine Feier verdrängt keinen Meilenstein (B-1773)", () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  // AK 1. Rot, wenn die kleine Feier den Meilenstein ersetzt, ohne ihn wieder einzureihen (nach ihr bliebe die Ebene leer).
  it("spielt den unterbrochenen Meilenstein nach der kleinen Feier noch einmal", () => {
    const { result } = renderHook(() => useCelebration());

    act(() => result.current.celebrate("big", "🏅", "Abzeichen"));
    act(() => vi.advanceTimersByTime(1000));
    act(() => result.current.celebrate("small", "✅", "Richtig"));
    expect(result.current.celebration?.title).toBe("Richtig");

    act(() => vi.advanceTimersByTime(900));
    expect(result.current.celebration?.title).toBe("Abzeichen");

    act(() => vi.advanceTimersByTime(2500));
    expect(result.current.celebration).toBeNull();
  });

  // AK 2. Rot, wenn nur `celebrate` den Meilenstein wieder einreiht, `encourage` (falsche Antwort) aber nicht.
  it("spielt den unterbrochenen Meilenstein auch nach einer Aufmunterung noch einmal", () => {
    const { result } = renderHook(() => useCelebration());

    act(() => result.current.celebrate("medium", "🎯", "Mission"));
    act(() => result.current.encourage("Fast"));
    expect(result.current.celebration?.tier).toBe("encourage");

    act(() => vi.advanceTimersByTime(2000));
    expect(result.current.celebration?.title).toBe("Mission");

    act(() => vi.advanceTimersByTime(1800));
    expect(result.current.celebration).toBeNull();
  });

  // AK 3. Rot, wenn Meilenstein B während der kleinen Feier sofort erscheint (er verdrängte dann die kleine Feier und liefe
  // vor A) oder sich vor A stellt.
  it("hält die Reihenfolge klein → A → B, wenn B während der kleinen Feier eintrifft", () => {
    const { result } = renderHook(() => useCelebration());

    act(() => result.current.celebrate("big", "🏅", "A"));
    act(() => result.current.celebrate("small", "✅", "Richtig"));
    act(() => result.current.celebrate("big", "🪜", "B"));
    expect(result.current.celebration?.title).toBe("Richtig");

    act(() => vi.advanceTimersByTime(900));
    expect(result.current.celebration?.title).toBe("A");

    act(() => vi.advanceTimersByTime(2500));
    expect(result.current.celebration?.title).toBe("B");

    act(() => vi.advanceTimersByTime(2500));
    expect(result.current.celebration).toBeNull();
  });

  // AK 4. Rot, wenn eine kleine Feier ohne laufenden Meilenstein etwas einreiht (nach ihr erschiene eine Feier aus dem Nichts).
  it("lässt die Ebene nach einer kleinen Feier ohne Meilenstein leer", () => {
    const { result } = renderHook(() => useCelebration());

    act(() => result.current.celebrate("small", "✅", "Richtig"));
    act(() => result.current.celebrate("small", "✅", "Nochmal"));
    expect(result.current.celebration?.title).toBe("Nochmal");

    act(() => vi.advanceTimersByTime(900));
    expect(result.current.celebration).toBeNull();
  });
});
