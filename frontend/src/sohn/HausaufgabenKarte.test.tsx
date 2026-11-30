import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";
import { AuthProvider } from "../lib/auth";
import type { Homework } from "../lib/types";

const submit = vi.fn<(id: number) => Promise<Homework>>();
vi.mock("../lib/api", async (importOriginal) => {
  const original = await importOriginal<typeof import("../lib/api")>();
  return { ...original, api: { ...original.api, submitMyHomework: (id: number) => submit(id) } };
});

const { HausaufgabenAnzeige, sichtbar } = await import("./HausaufgabenKarte");

const hw = (over: Partial<Homework>): Homework => ({
  id: 1, childId: 4, subjectId: 3, subjectName: "Englisch", text: "S. 12 Nr. 3 – fällig 03.12.", dueOn: "2026-12-02",
  createdAt: "2026-12-02T13:00:00Z", status: "Open", reworkNote: null, reviewedAt: null, rewardCoins: 20, penaltyCoins: 2,
  penaltyCharged: false, submissions: [], ...over,
});

afterEach(() => submit.mockReset());

/*
 * B-1260 – die Hausaufgaben-Karte der Startseite: das „Ja“ des Kindes. Je Fall steht, welche Änderung ihn rot macht.
 */
describe("Hausaufgaben-Karte", () => {
  it("zeigt Heutiges und Künftiges, Zurückgegebenes auch danach – früheste zuerst", () => {
    // Rot, wenn eine vergangene offene Aufgabe stehen bleibt, eine zurückgegebene verschwindet oder die Reihenfolge kippt.
    const rows = [hw({ id: 1, dueOn: "2026-12-03" }), hw({ id: 2, dueOn: "2026-12-01" }),
      hw({ id: 3, dueOn: "2026-11-30", status: "Rework" }), hw({ id: 4, dueOn: "2026-12-02" })];
    expect(sichtbar(rows, "2026-12-02").map((h) => h.id)).toEqual([3, 4, 1]);
  });

  it("bietet „Ja, erledigt“ nur für Offenes und schickt die Abgabe der Zeile", async () => {
    // Rot, wenn eine abgegebene oder angenommene Aufgabe noch einen Knopf trägt oder der Knopf eine fremde Id abgibt.
    submit.mockResolvedValue(hw({ id: 7, status: "Submitted" }));
    const onDone = vi.fn();
    render(<AuthProvider><HausaufgabenAnzeige onDone={onDone} rows={[
      hw({ id: 7 }), hw({ id: 8, subjectName: "Latein", status: "Submitted" }), hw({ id: 9, subjectName: null, status: "Accepted" }),
    ]} /></AuthProvider>);

    const karte = screen.getByRole("region", { name: "Hausaufgaben" });
    expect(karte.textContent).toContain("Hast du deine Hausaufgaben gemacht?");
    expect(karte.textContent).toContain("✓ erledigt");
    expect(karte.textContent).toContain("✓ von Papa angenommen");
    expect(karte.textContent).toContain("Sonst −2 Münzen");
    const knoepfe = screen.getAllByRole("button", { name: "Ja, erledigt" });
    expect(knoepfe).toHaveLength(1);

    fireEvent.click(knoepfe[0]);
    await act(async () => {});
    expect(submit).toHaveBeenCalledWith(7);
    expect(onDone).toHaveBeenCalledOnce();
  });
});
