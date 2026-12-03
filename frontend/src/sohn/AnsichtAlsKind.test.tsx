import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import "../lib/i18n";
import { AnsichtAlsKindProvider, AnsichtBanner, AnsichtGesperrt } from "./AnsichtAlsKind";

describe("Ansicht als Kind in der Arcade (B-1442)", () => {
  // Rot, wenn das Band den Namen oder das „zählt nicht" verliert (AK 1) oder „Beenden" nichts auslöst (AK 9).
  it("das Band nennt das Kind, sagt „zählt nicht“ und führt hinaus", () => {
    const onEnd = vi.fn();
    render(<AnsichtBanner name="Theo" onEnd={onEnd} />);
    expect(screen.getByText(/Ansicht als Theo – zählt nicht/)).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Beenden" }));
    expect(onEnd).toHaveBeenCalledOnce();
  });

  // Rot, wenn der Hinweis auch beim echten Kind erscheint – das Kind läse dann auf jedem Shop-Besuch eine Sperre.
  it("der Sperr-Hinweis steht nur in der Ansicht", () => {
    const { rerender } = render(<AnsichtGesperrt />);
    expect(screen.queryByText("In der Ansicht als Kind nicht verfügbar.")).toBeNull();
    rerender(<AnsichtAlsKindProvider value={true}><AnsichtGesperrt /></AnsichtAlsKindProvider>);
    expect(screen.getByText("In der Ansicht als Kind nicht verfügbar.")).toBeTruthy();
  });
});
