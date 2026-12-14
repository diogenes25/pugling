import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import i18n, { setLanguage } from "../lib/i18n";
import type { LeseAbfrage } from "../components/LadenOderAusfall";
import { SohnLadenOderAusfall } from "./SohnAusfall";

/* B-1740 – der übersetzte Ausfall der Arcade: Weg zurück, Text über `t()`, der Ausfall überlebt den Start der Wiederholung. */

const abfrage = (over: Partial<LeseAbfrage>): LeseAbfrage => ({ data: null, loading: false, error: null, reload: () => {}, ...over });

describe("SohnLadenOderAusfall", () => {
  // Rot, wenn der Knopf nicht an `reload` hängt (das Kind bliebe mit dem Neustart der App stehen).
  it("zeigt den Fehler mit „Nochmal versuchen“ und ruft reload", () => {
    const reload = vi.fn();
    render(<SohnLadenOderAusfall abfrage={abfrage({ error: "Netz weg", reload })} platzhalter="Lade Wörter…" />);
    expect(screen.getByRole("alert").textContent).toContain("Das ließ sich nicht laden: Netz weg");
    fireEvent.click(screen.getByRole("button", { name: "Nochmal versuchen" }));
    expect(reload).toHaveBeenCalledTimes(1);
  });

  // Rot, wenn „Lade…“ den Kasten bei der Wiederholung verdrängt oder der Knopf nicht sperrt (Doppelklick).
  it("lässt den Fehler während der Wiederholung stehen, mit gesperrtem Knopf", () => {
    const { rerender } = render(<SohnLadenOderAusfall abfrage={abfrage({ error: "Netz weg" })} platzhalter="Lade Wörter…" />);
    rerender(<SohnLadenOderAusfall abfrage={abfrage({ loading: true })} platzhalter="Lade Wörter…" />);
    expect(screen.getByRole("alert").textContent).toContain("Netz weg");
    expect((screen.getByRole("button", { name: "Lädt…" }) as HTMLButtonElement).disabled).toBe(true);
    expect(screen.queryByText("Lade Wörter…")).toBeNull();
  });

  it("zeigt bei der ersten Ladung den Platzhalter und sonst nichts", () => {
    const { container, rerender } = render(<SohnLadenOderAusfall abfrage={abfrage({ loading: true })} platzhalter="Lade Wörter…" />);
    expect(screen.getByText("Lade Wörter…")).toBeTruthy();
    rerender(<SohnLadenOderAusfall abfrage={abfrage({ data: [1] })} platzhalter="Lade Wörter…" />);
    expect(container.textContent).toBe("");
  });

  // Rot, wenn der Text nicht über `t()` läuft: ein englisches Kind läse sonst deutsche Fehlermeldung.
  it("spricht die Sprache des Kindes", async () => {
    await setLanguage("en");
    try {
      render(<SohnLadenOderAusfall abfrage={abfrage({ error: "Netz weg" })} platzhalter="Loading…" />);
      expect(screen.getByRole("alert").textContent).toContain("That could not be loaded: Netz weg");
      expect(screen.getByRole("button", { name: "Try again" })).toBeTruthy();
    } finally {
      await setLanguage("de");
      expect(i18n.language).toBe("de");
    }
  });
});
