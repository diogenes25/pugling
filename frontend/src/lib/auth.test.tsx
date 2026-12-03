import { act, renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { forgetEndedImpersonation, readImpersonation, setToken, writeImpersonation } from "./api";
import { AuthProvider, useAuth } from "./auth";
import type { LoginResponse } from "./types";

/**
 * Die Ansicht als Kind (B-1442) gehört zur Sitzung, die sie gestartet hat. Je Fall steht dabei, welche Änderung ihn rot
 * macht.
 */
const login = (role: string, token: string): LoginResponse =>
  ({ token, role, id: 1, name: "Theo", expiresAt: new Date(Date.now() + 3_600_000).toISOString() }) as LoginResponse;

afterEach(() => {
  writeImpersonation(null);
  forgetEndedImpersonation();
  setToken(null);
  localStorage.clear();
});

describe("Ansicht als Kind endet mit der Sitzung", () => {
  // Rot, wenn `signOut` die Ansicht stehen lässt: die Arcade zeigte nach dem Abmelden weiter „das Kind", und ein Kind,
  // das sich danach im selben Tab anmeldet, spielte unter dem Ansicht-Token.
  it("Abmelden beendet die Ansicht", () => {
    const { result } = renderHook(() => useAuth(), { wrapper: AuthProvider });
    act(() => { result.current.signIn(login("Supervisor", "vater")); });
    act(() => { result.current.startImpersonation(login("Student", "ansicht")); });
    // Der Fall trägt nur, wenn die Ansicht wirklich lief.
    expect(readImpersonation()?.token).toBe("ansicht");

    act(() => { result.current.signOut(); });

    expect(result.current.impersonation).toBeNull();
    expect(readImpersonation()).toBeNull();
  });

  // Rot, wenn `signIn` die Ansicht stehen lässt: die Arcade zieht die Ansicht der Sitzung vor, die eigene Anmeldung des
  // Kindes bliebe wirkungslos.
  it("eine neue Anmeldung beendet die Ansicht", () => {
    const { result } = renderHook(() => useAuth(), { wrapper: AuthProvider });
    act(() => { result.current.signIn(login("Supervisor", "vater")); });
    act(() => { result.current.startImpersonation(login("Student", "ansicht")); });
    expect(readImpersonation()?.token).toBe("ansicht");

    act(() => { result.current.signIn(login("Student", "kind")); });

    expect(result.current.impersonation).toBeNull();
    expect(readImpersonation()).toBeNull();
  });
});
