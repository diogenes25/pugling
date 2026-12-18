import { act, render, screen } from "@testing-library/react";
import { StrictMode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { TagesLob, readPraisedDay } from "./TagesLob";

/** B-5206: das Tageslob. Je Fall steht, welche Änderung ihn rot macht. */
describe("TagesLob", () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn ein erfüllter Tag nicht gefeiert oder die Marke nicht geschrieben wird (dann klatscht es bei jedem Öffnen).
  it("feiert einen erfüllten Tag einmal und merkt ihn sich", async () => {
    vi.spyOn(api, "myDayPraise").mockResolvedValue({ day: "2026-12-17", allMet: true });
    const { unmount } = render(<StrictMode><TagesLob childId={3} /></StrictMode>);
    await act(async () => {});
    expect(screen.getByText(/Learning Dad klatscht/)).toBeTruthy();
    expect(readPraisedDay(3)).toBe("2026-12-17");
    unmount();
    render(<TagesLob childId={3} />);
    await act(async () => {});
    expect(screen.queryByText(/Learning Dad klatscht/)).toBeNull();
  });

  // Rot, wenn ein verfehlter Tag oder ein 204 (kein Pflichttag) klatscht.
  it("klatscht weder bei verfehltem Tag noch ohne Pflichttag", async () => {
    const lesen = vi.spyOn(api, "myDayPraise").mockResolvedValue({ day: "2026-12-17", allMet: false });
    render(<TagesLob childId={3} />);
    await act(async () => {});
    expect(screen.queryByText(/Learning Dad klatscht/)).toBeNull();
    lesen.mockResolvedValue(undefined);
    render(<TagesLob childId={4} />);
    await act(async () => {});
    expect(screen.queryByText(/Learning Dad klatscht/)).toBeNull();
    expect(readPraisedDay(3)).toBeNull();
  });

  // Rot, wenn ein neuer Tag nach dem gefeierten nicht wieder feiert.
  it("feiert den nächsten erfüllten Tag wieder", async () => {
    localStorage.setItem("pugling.dayPraise.3", "2026-12-16");
    vi.spyOn(api, "myDayPraise").mockResolvedValue({ day: "2026-12-17", allMet: true });
    render(<TagesLob childId={3} />);
    await act(async () => {});
    expect(screen.getByText(/Learning Dad klatscht/)).toBeTruthy();
  });

  // Rot, wenn ein Ladefehler eine Karte oder einen Fehler zeigt.
  it("zeigt bei Ladefehler nichts", async () => {
    vi.spyOn(api, "myDayPraise").mockRejectedValue(new Error("x"));
    render(<TagesLob childId={3} />);
    await act(async () => {});
    expect(screen.queryByText(/Learning Dad klatscht/)).toBeNull();
  });
});
