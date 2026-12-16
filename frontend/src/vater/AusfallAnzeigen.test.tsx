import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import { AuthProvider } from "../lib/auth";
import { SollStand } from "./VaterAuswertung";
import { SparzielZeile } from "./VaterKind";

/*
 * B-1800, Paket 3: Zusatzzeilen, die bei einem Ausfall früher **verschwanden** (Rückgabe `null`), zeigen jetzt den Kasten –
 * ein Ausfall darf nicht wie „kein Sparziel“ oder „keine Klassenarbeit“ aussehen.
 */
describe("Zusatzzeilen zeigen ihren Ausfall (B-1800)", () => {
  afterEach(() => vi.restoreAllMocks());

  // Rot, wenn die Zeile bei einem Ausfall weiter `null` liefert.
  it("Sparziel: nennt den Ausfall statt zu verschwinden", async () => {
    vi.spyOn(api, "childSavingsGoal").mockRejectedValue(new Error("Server weg"));
    render(<MemoryRouter><AuthProvider><SparzielZeile childId={1} /></AuthProvider></MemoryRouter>);
    expect((await screen.findByRole("alert")).textContent).toContain("Das Sparziel");
  });

  // Rot, wenn „Stand zum Soll“ bei einem Ausfall leer bleibt (sähe aus wie „keine Klassenarbeit“).
  it("Stand zum Soll: nennt den Ausfall statt zu verschwinden", async () => {
    vi.spyOn(api, "upcomingClassTests").mockRejectedValue(new Error("Server weg"));
    render(<MemoryRouter><AuthProvider><SollStand childId={1} faecher={[]} stoff={[]} /></AuthProvider></MemoryRouter>);
    expect((await screen.findByRole("alert")).textContent).toContain("Der Stand zum Soll");
  });
});
