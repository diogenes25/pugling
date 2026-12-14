import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import "../lib/i18n";

const push = vi.hoisted(() => ({ pushState: vi.fn(), enablePush: vi.fn(), disablePush: vi.fn() }));
const api = vi.hoisted(() => ({ pushSettings: vi.fn(), setPushDigest: vi.fn() }));
vi.mock("../lib/push", () => push);
vi.mock("../lib/api", () => ({ api, errorMessage: (e: unknown) => (e instanceof Error ? e.message : String(e)) }));

import { PushSchalter } from "./PushSchalter";

afterEach(() => vi.clearAllMocks());

describe("PushSchalter", () => {
  it("schaltet ein und zeigt danach den Zustand „an“", async () => {
    push.pushState.mockResolvedValueOnce("off").mockResolvedValue("on");
    push.enablePush.mockResolvedValue(undefined);
    render(<PushSchalter />);
    fireEvent.click(await screen.findByRole("button", { name: /Erinnerung einschalten/ }));
    expect(await screen.findByText(/Erinnerung ist an/)).toBeTruthy();
    expect(push.enablePush).toHaveBeenCalledTimes(1);
  });

  it("erklärt eine Ablehnung, statt still zu bleiben, und liest den Zustand neu", async () => {
    push.pushState.mockResolvedValueOnce("off").mockResolvedValue("denied");
    push.enablePush.mockRejectedValue(new Error("push_denied"));
    render(<PushSchalter />);
    fireEvent.click(await screen.findByRole("button", { name: /Erinnerung einschalten/ }));
    // Der Satz steht zweimal da (Banner der Aktion und der Zustand „denied“) – beides ist gewollt.
    await waitFor(() => expect(screen.getAllByText(/blockiert Benachrichtigungen/).length).toBeGreaterThan(0));
    expect(screen.queryByRole("button", { name: /Erinnerung einschalten/ })).toBeNull();
  });

  it("zeigt auf einem Gerät ohne Push nur den Satz, keinen Knopf", async () => {
    push.pushState.mockResolvedValue("unsupported");
    render(<PushSchalter />);
    expect(await screen.findByText(/geht das nicht/)).toBeTruthy();
    expect(screen.queryByRole("button")).toBeNull();
  });

  it("zeigt den Sammelzeilen-Schalter nur dem Vater und speichert ihn", async () => {
    push.pushState.mockResolvedValue("off");
    api.pushSettings.mockResolvedValue({ digestEnabled: false });
    api.setPushDigest.mockResolvedValue(undefined);
    const { unmount } = render(<PushSchalter />);
    await screen.findByText(/Erinnerung$/);
    expect(screen.queryByRole("checkbox")).toBeNull();
    unmount();

    render(<PushSchalter digest />);
    const box = await screen.findByRole("checkbox");
    expect((box as HTMLInputElement).checked).toBe(false);
    fireEvent.click(box);
    await waitFor(() => expect(api.setPushDigest).toHaveBeenCalledWith(true));
    await waitFor(() => expect((screen.getByRole("checkbox") as HTMLInputElement).checked).toBe(true));
  });

  it("zeigt den Sammelzeilen-Schalter nicht, wenn der Server-Wert nicht gelesen werden konnte", async () => {
    push.pushState.mockResolvedValue("off");
    api.pushSettings.mockRejectedValue(new Error("offline"));
    render(<PushSchalter digest />);
    await screen.findByText(/Erinnerung$/);
    // A checkbox showing "off" here could be clicked and silently overwrite an unseen server value.
    expect(screen.queryByRole("checkbox")).toBeNull();
  });
});
