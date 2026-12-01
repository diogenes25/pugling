import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../lib/api";
import type { ChildPointsEntry } from "../lib/types";
import { buchungAus, GrantForm, MAX_BUCHUNG } from "./VaterKonto";

/*
 * B-1302: das Konto-Formular bucht „Verschenken" (positiv) oder „Einziehen" (negativ, Grund Pflicht). Das Vorzeichen entsteht
 * in `buchungAus`; gefälscht wird `api.grantPoints`, nicht das `fetch`.
 */
describe("buchungAus", () => {
  it("bucht ein Geschenk positiv und fällt ohne Grund auf den bisherigen Text zurück", () => {
    expect(buchungAus("grant", 20, "  ")).toEqual({ amount: 20, reason: "Geschenk vom Papa" });
  });

  it("bucht einen Einzug negativ und trägt den Grund getrimmt", () => {
    expect(buchungAus("deduct", 50, "  Handy ohne Freigabe ")).toEqual({ amount: -50, reason: "Handy ohne Freigabe" });
  });

  it("verlangt beim Einziehen einen Grund, beim Verschenken nicht", () => {
    expect("problem" in buchungAus("deduct", 5, "   ")).toBe(true);
    expect("problem" in buchungAus("grant", 5, "")).toBe(false);
  });

  it.each([0, -5, 1.5, Number.NaN, MAX_BUCHUNG + 1])("weist den Betrag %s in beiden Arten ab", (betrag) => {
    expect("problem" in buchungAus("grant", betrag, "x")).toBe(true);
    expect("problem" in buchungAus("deduct", betrag, "x")).toBe(true);
  });

  it("nimmt die Obergrenze selbst noch an", () => {
    expect(buchungAus("deduct", MAX_BUCHUNG, "x")).toEqual({ amount: -MAX_BUCHUNG, reason: "x" });
  });
});

describe("GrantForm", () => {
  const gebucht = { id: 1 } as unknown as ChildPointsEntry;
  let grant: ReturnType<typeof vi.spyOn>;

  beforeEach(() => { grant = vi.spyOn(api, "grantPoints").mockResolvedValue(gebucht); });
  afterEach(() => { vi.restoreAllMocks(); vi.unstubAllGlobals(); });

  const zeige = () => render(<GrantForm childId={7} childName="Friedrich" onGranted={() => {}} />);
  const knopf = (name: string) => screen.getByRole("button", { name: new RegExp(`^${name}$`) });

  it("verschenkt standardmäßig positiv, ohne Rückfrage, auch ohne Grund", async () => {
    const frage = vi.fn(() => true);
    vi.stubGlobal("confirm", frage);
    zeige();

    fireEvent.click(knopf("Verschenken"));
    await act(async () => {});

    expect(grant).toHaveBeenCalledWith(7, 20, "Geschenk vom Papa", "Coins");
    expect(frage).not.toHaveBeenCalled();
  });

  it("sperrt Einziehen ohne Grund und bucht mit Grund negativ nach der Rückfrage", async () => {
    const frage = vi.fn(() => true);
    vi.stubGlobal("confirm", frage);
    zeige();
    fireEvent.click(screen.getByLabelText("Einziehen", { exact: true }));

    expect(knopf("Einziehen")).toHaveProperty("disabled", true);
    fireEvent.change(screen.getByLabelText(/Grund/), { target: { value: "Handy ohne Freigabe" } });
    expect(knopf("Einziehen")).toHaveProperty("disabled", false);
    fireEvent.click(knopf("Einziehen"));
    await act(async () => {});

    expect(frage).toHaveBeenCalledOnce();
    expect(frage.mock.calls[0]).toEqual([expect.stringContaining("Friedrich")]);
    expect(grant).toHaveBeenCalledWith(7, -20, "Handy ohne Freigabe", "Coins");
  });

  it("bucht nach einem abgelehnten Einzug nichts und meldet keinen Erfolg", async () => {
    vi.stubGlobal("confirm", () => false);
    zeige();
    fireEvent.click(screen.getByLabelText("Einziehen", { exact: true }));
    fireEvent.change(screen.getByLabelText(/Grund/), { target: { value: "Zu lange gespielt" } });

    fireEvent.click(knopf("Einziehen"));
    await act(async () => {});

    expect(grant).not.toHaveBeenCalled();
    expect(screen.queryByText(/eingezogen/)).toBeNull();
  });

  it("bucht Gems beim Einziehen in der gewählten Währung", async () => {
    vi.stubGlobal("confirm", () => true);
    zeige();
    fireEvent.click(screen.getByLabelText("Einziehen", { exact: true }));
    fireEvent.change(screen.getByLabelText("Währung", { exact: true }), { target: { value: "Gems" } });
    fireEvent.change(screen.getByLabelText(/Grund/), { target: { value: "Grund" } });

    fireEvent.click(knopf("Einziehen"));
    await act(async () => {});

    expect(grant).toHaveBeenCalledWith(7, -20, "Grund", "Gems");
  });
});
