import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act, render } from "@testing-library/react";
import { CountChip } from "./CountChip";

/** Die sichtbare Zahl des Chips. */
function zahl(container: HTMLElement): number {
  return Number(container.querySelector("b")!.textContent);
}

describe("CountChip", () => {
  beforeEach(() => { vi.useFakeTimers({ toFake: ["requestAnimationFrame", "cancelAnimationFrame", "performance"] }); });
  afterEach(() => { vi.useRealTimers(); vi.unstubAllGlobals(); });

  it("zählt vom alten zum neuen Wert und lässt das Symbol hüpfen", () => {
    const { container, rerender } = render(<CountChip icon="🪙" value={100} />);
    expect(zahl(container)).toBe(100);
    expect(container.querySelector(".huepft")).toBeNull();

    rerender(<CountChip icon="🪙" value={130} />);
    act(() => { vi.advanceTimersByTime(200); });
    // Rot, wenn die Zahl einfach umspringt: mitten im Zählen steht ein Zwischenstand.
    expect(zahl(container)).toBeGreaterThan(100);
    expect(zahl(container)).toBeLessThan(130);
    expect(container.querySelector(".huepft")).not.toBeNull();

    act(() => { vi.advanceTimersByTime(2000); });
    expect(zahl(container)).toBe(130);
  });

  it("zählt auch herunter, wenn etwas ausgegeben wurde", () => {
    const { container, rerender } = render(<CountChip icon="🪙" value={50} />);
    rerender(<CountChip icon="🪙" value={20} />);
    act(() => { vi.advanceTimersByTime(200); });
    expect(zahl(container)).toBeLessThan(50);
    expect(zahl(container)).toBeGreaterThan(20);
    act(() => { vi.advanceTimersByTime(2000); });
    expect(zahl(container)).toBe(20);
  });

  it("feiert den ersten geladenen Wert nicht", () => {
    const { container, rerender } = render(<CountChip icon="🪙" value={0} ready={false} />);
    // Wert und `ready` kommen im selben Bild – so lädt die Arcade den Kontostand.
    rerender(<CountChip icon="🪙" value={742} ready />);
    act(() => { vi.advanceTimersByTime(50); });
    expect(zahl(container)).toBe(742);
    expect(container.querySelector(".huepft")).toBeNull();

    // Erst die nächste Änderung ist eine Belohnung.
    rerender(<CountChip icon="🪙" value={752} ready />);
    act(() => { vi.advanceTimersByTime(100); });
    expect(zahl(container)).toBeLessThan(752);
    expect(container.querySelector(".huepft")).not.toBeNull();
  });

  it("springt bei Bewegung-reduzieren direkt auf den neuen Wert", () => {
    vi.stubGlobal("matchMedia", (query: string) => ({ matches: query.includes("reduce") }));
    const { container, rerender } = render(<CountChip icon="💎" value={3} />);
    rerender(<CountChip icon="💎" value={9} />);
    expect(zahl(container)).toBe(9);
    expect(container.querySelector(".huepft")).toBeNull();
  });

  it("nennt im Vorlesenamen den Endwert, nie einen Zwischenstand", () => {
    const { container, rerender } = render(<CountChip icon="🪙" value={10} label="10 Münzen" />);
    rerender(<CountChip icon="🪙" value={40} label="40 Münzen" />);
    act(() => { vi.advanceTimersByTime(100); });
    expect(zahl(container)).toBeLessThan(40);
    expect(container.querySelector("b")!.getAttribute("aria-label")).toBe("40 Münzen");
  });
});
