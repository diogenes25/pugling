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
