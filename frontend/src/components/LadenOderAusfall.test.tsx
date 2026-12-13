import { act, fireEvent, render, screen } from "@testing-library/react";
import { StrictMode } from "react";
import { describe, expect, it, vi } from "vitest";
import { LadenOderAusfall, inhaltBereit, useInhaltBereit, type LeseAbfrage } from "./LadenOderAusfall";

/*
 * B-369 – die Senke für Platzhalter und Ausfall einer Leseabfrage. Die Übergänge von `useAsync` werden als Folge von Zuständen
 * nachgestellt (`rerender`), wie `useAsync` sie liefert: `reload()` setzt `error = null` und `loading = true` im selben Schritt.
 */

const abfrage = (over: Partial<LeseAbfrage>): LeseAbfrage => ({ data: null, loading: false, error: null, reload: () => {}, ...over });

/** Die Stelle, wie die Seiten sie schreiben: Senke, daneben der Inhalt unter `inhaltBereit`. */
function Stelle({ a }: { a: LeseAbfrage }) {
  return (
    <StrictMode>
      <LadenOderAusfall abfrage={a} was="Die Belohnungen" />
      {inhaltBereit(a) && <ul><li>Inhalt</li></ul>}
    </StrictMode>
  );
}

describe("LadenOderAusfall", () => {
  // AK 3. Rot, wenn die erste Ladung keinen Platzhalter zeigt – oder den Inhalt schon daneben.
  it("zeigt bei der ersten Ladung den Platzhalter und noch keinen Inhalt", () => {
    render(<Stelle a={abfrage({ loading: true })} />);
    expect(screen.getByText("Lade…")).toBeTruthy();
    expect(screen.queryByText("Inhalt")).toBeNull();
  });

  // AK 1 – der Kern. Rot, wenn „Lade…" den Kasten bei der Wiederholung verdrängt (der Platzhalter stünde wieder vorn).
  it("lässt den Ausfall stehen, während die Wiederholung lädt – ohne Platzhalter", async () => {
    const reload = vi.fn();
    const { rerender } = render(<Stelle a={abfrage({ error: "Netz weg", reload })} />);
    const knopf = screen.getByRole("button", { name: "Erneut laden" });
    expect(screen.getByRole("alert").textContent).toContain("Die Belohnungen konnten nicht geladen werden: Netz weg");

    fireEvent.click(knopf);
    expect(reload).toHaveBeenCalledTimes(1);
    rerender(<Stelle a={abfrage({ loading: true, reload })} />);
    await act(async () => {});

    expect(screen.getByRole("alert").textContent).toContain("Netz weg");
    expect(screen.getByRole("button", { name: "Lädt…" })).toBeTruthy();
    expect(screen.queryByText("Lade…")).toBeNull();
    expect(screen.queryByText("Inhalt")).toBeNull();
    // Der Fokus liegt beim Kasten (`ListenAusfall`, B-216) – er bleibt, weil der Kasten bleibt.
    expect(document.activeElement).toBe(screen.getByRole("alert"));
  });

  // AK 2, Erfolg. Rot, wenn der Kasten nach geglückter Wiederholung stehen bliebe oder der Inhalt fehlte.
  it("zeigt nach geglückter Wiederholung den Inhalt", async () => {
    const { rerender } = render(<Stelle a={abfrage({ error: "Netz weg" })} />);
    rerender(<Stelle a={abfrage({ loading: true })} />);
    await act(async () => {});
    rerender(<Stelle a={abfrage({ data: [1] })} />);
    await act(async () => {});
    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.getByText("Inhalt")).toBeTruthy();
  });

  // AK 2, erneuter Fehlschlag. Rot, wenn der neue Fehler nicht ankommt oder der Inhalt neben dem Fehler einer ersten Ladung stünde.
  it("zeigt nach erneutem Fehlschlag den neuen Fehler", async () => {
    const { rerender } = render(<Stelle a={abfrage({ error: "Netz weg" })} />);
    rerender(<Stelle a={abfrage({ loading: true })} />);
    await act(async () => {});
    rerender(<Stelle a={abfrage({ error: "Server antwortet nicht" })} />);
    await act(async () => {});
    expect(screen.getByRole("alert").textContent).toContain("Server antwortet nicht");
    expect(screen.getByRole("button", { name: "Erneut laden" })).toBeTruthy();
    expect(screen.queryByText("Inhalt")).toBeNull();
  });

  // Entscheidung 5, Kosten: ein gescheitertes `reload` über geladenen Daten zeigt den Kasten über den alten Zeilen, während
  // die Wiederholung läuft. Rot, wenn die alten Zeilen dabei verschwänden (die Stelle hinge an `loading` statt `data === null`).
  it("lässt geladene Zeilen während einer Wiederholung stehen", async () => {
    const { rerender } = render(<Stelle a={abfrage({ data: [1], error: "Netz weg" })} />);
    expect(screen.queryByText("Inhalt")).toBeNull();
    rerender(<Stelle a={abfrage({ data: [1], loading: true })} />);
    await act(async () => {});
    expect(screen.getByRole("alert")).toBeTruthy();
    expect(screen.getByText("Inhalt")).toBeTruthy();
  });

  // Ohne Fehler und ohne Ladung steht nichts als der Inhalt. Rot, wenn die Senke einen leeren Kasten oder „Lade…" hinterließe.
  it("zeigt bei geladenen Daten nichts außer dem Inhalt", () => {
    const { container } = render(<Stelle a={abfrage({ data: [] })} />);
    expect(container.textContent).toBe("Inhalt");
  });

  // Der eigene Platzhaltertext einer Stelle. Rot, wenn er übergangen wird.
  it("nimmt den Platzhaltertext der Stelle", () => {
    render(<LadenOderAusfall abfrage={abfrage({ loading: true })} was="Die Wörter" platzhalter="Lade Wörter…" />);
    expect(screen.getByText("Lade Wörter…")).toBeTruthy();
  });
});

/** Die Stelle mit früher Rückgabe, wie `VaterKind`/`VaterPlanDetail` sie schreiben (B-1745). */
function FruehStelle({ a, schluessel }: { a: LeseAbfrage; schluessel?: unknown }) {
  const bereit = useInhaltBereit(a, schluessel);
  if (!bereit) return <LadenOderAusfall abfrage={a} was="Die Angaben zum Plan" schluessel={schluessel} />;
  return <form aria-label="Plan"><input aria-label="Name" /></form>;
}

const frueh = (a: LeseAbfrage, schluessel?: unknown) => <StrictMode><FruehStelle a={a} schluessel={schluessel} /></StrictMode>;

describe("useInhaltBereit – frühe Rückgabe über geladenen Daten (B-1745)", () => {
  // AK 1 – der Kern. Rot, wenn die Fläche während der Wiederholung zurückkehrt und der Kasten (samt Fokus) verschwindet –
  // so tat es `inhaltBereit` allein: `data` ist da, `error` ist null, `loading` läuft.
  it("lässt den Kasten stehen, während die Wiederholung eines gescheiterten Nachladens läuft", async () => {
    const reload = vi.fn();
    const { rerender } = render(frueh(abfrage({ data: { id: 1 }, reload })));
    expect(screen.getByRole("form", { name: "Plan" })).toBeTruthy();

    rerender(frueh(abfrage({ data: { id: 1 }, error: "Netz weg", reload })));
    await act(async () => {});
    fireEvent.click(screen.getByRole("button", { name: "Erneut laden" }));
    expect(reload).toHaveBeenCalledTimes(1);
    rerender(frueh(abfrage({ data: { id: 1 }, loading: true, reload })));
    await act(async () => {});

    expect(screen.getByRole("alert").textContent).toContain("Die Angaben zum Plan konnten nicht geladen werden: Netz weg");
    expect(screen.getByRole("button", { name: "Lädt…" })).toBeTruthy();
    expect(screen.queryByRole("form", { name: "Plan" })).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole("alert"));
  });

  // AK 2, Erfolg. Rot, wenn der Hook den Fehler über das Ende der Wiederholung hinaus hielte.
  it("bringt die Fläche zurück, sobald die Wiederholung gelingt", async () => {
    const { rerender } = render(frueh(abfrage({ data: { id: 1 }, error: "Netz weg" })));
    await act(async () => {});
    rerender(frueh(abfrage({ data: { id: 1 }, loading: true })));
    await act(async () => {});
    rerender(frueh(abfrage({ data: { id: 2 } })));
    await act(async () => {});
    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.getByRole("form", { name: "Plan" })).toBeTruthy();
  });

  // AK 2, erneuter Fehlschlag. Rot, wenn der neue Fehler nicht ankommt.
  it("zeigt nach erneutem Fehlschlag den neuen Fehler", async () => {
    const { rerender } = render(frueh(abfrage({ data: { id: 1 }, error: "Netz weg" })));
    await act(async () => {});
    rerender(frueh(abfrage({ data: { id: 1 }, loading: true })));
    await act(async () => {});
    rerender(frueh(abfrage({ data: { id: 1 }, error: "Server antwortet nicht" })));
    await act(async () => {});
    expect(screen.getByRole("alert").textContent).toContain("Server antwortet nicht");
    expect(screen.queryByRole("form", { name: "Plan" })).toBeNull();
  });

  // AK 3. Rot, wenn der Hook den Schlüssel nicht vergleicht: unter einem anderen Plan ist der alte Fehler keine Wiederholung
  // (B-227), die Fläche des Laden-Fensters gehört dann den (noch alten) Daten wie vor B-1745.
  it("hält einen Fehler nicht über einen Schlüsselwechsel", async () => {
    const { rerender } = render(frueh(abfrage({ data: { id: 1 }, error: "Netz weg" }), 1));
    await act(async () => {});
    rerender(frueh(abfrage({ data: { id: 1 }, loading: true }), 2));
    await act(async () => {});
    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.getByRole("form", { name: "Plan" })).toBeTruthy();
  });

  // Die erste Ladung bleibt, wie sie war. Rot, wenn der Hook den Platzhalter überginge.
  it("zeigt bei der ersten Ladung den Platzhalter", () => {
    render(frueh(abfrage({ loading: true })));
    expect(screen.getByText("Lade…")).toBeTruthy();
    expect(screen.queryByRole("form", { name: "Plan" })).toBeNull();
  });
});
