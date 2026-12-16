import { StrictMode } from "react";
import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { SpeakButton } from "../components/SpeakButton";
import { installNativeSpeech, NATIVE_VOICES_EVENT } from "./nativeSpeech";

/** Die Hülle, wie `android/…/Speech.java` sie hereinreicht: Sprachen erst nach dem Start der Sprachausgabe. */
function huelle(languages: string[]) {
  const native = { voices: vi.fn(() => JSON.stringify(languages)), speak: vi.fn(), stop: vi.fn() };
  (window as unknown as { PuglingNative?: unknown }).PuglingNative = native;
  return native;
}

const eigen = ["speechSynthesis", "SpeechSynthesisUtterance", "PuglingNative"] as const;

afterEach(() => {
  for (const name of eigen) delete (window as unknown as Record<string, unknown>)[name];
});

describe("installNativeSpeech", () => {
  it("lässt den Browser ohne Hülle unberührt", () => {
    expect(installNativeSpeech()).toBe(false);
    expect(Object.getOwnPropertyDescriptor(window, "speechSynthesis")).toBeUndefined();
  });

  it("zeigt den Vorlese-Knopf über die Hülle und spricht Text und Sprache der Karte", () => {
    const native = huelle(["de-DE", "fr-FR"]);
    expect(installNativeSpeech()).toBe(true);

    render(<StrictMode><SpeakButton text="la gare" lang="fr" label="Vorlesen" /></StrictMode>);
    fireEvent.click(screen.getByRole("button", { name: "Vorlesen" }));

    expect(native.speak).toHaveBeenCalledWith("la gare", "fr");
    // Ein zweites Antippen beginnt von vorn: vor dem Sprechen wird die laufende Äußerung beendet.
    expect(native.stop.mock.invocationCallOrder[0]).toBeLessThan(native.speak.mock.invocationCallOrder[0]);
  });

  it("zeigt keinen Knopf, wenn das Gerät die Sprache nicht spricht", () => {
    huelle(["de-DE"]);
    installNativeSpeech();
    render(
      <StrictMode>
        <SpeakButton text="der Bahnhof" lang="de" label="Deutsch" />
        <SpeakButton text="la gare" lang="fr" label="Vorlesen" />
      </StrictMode>,
    );
    // Der deutsche Knopf belegt, dass die Hülle spricht – sonst fehlte der französische auch ohne jede Hülle.
    expect(screen.getByRole("button", { name: "Deutsch" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Vorlesen" })).toBeNull();
  });

  it("holt den Knopf nach, sobald die Sprachausgabe des Geräts gestartet ist", () => {
    const native = huelle([]);
    installNativeSpeech();
    render(<StrictMode><SpeakButton text="la gare" lang="fr" label="Vorlesen" /></StrictMode>);
    expect(screen.queryByRole("button", { name: "Vorlesen" })).toBeNull();

    native.voices.mockReturnValue(JSON.stringify(["fr-FR"]));
    act(() => { window.dispatchEvent(new Event(NATIVE_VOICES_EVENT)); });

    expect(screen.getByRole("button", { name: "Vorlesen" })).toBeTruthy();
  });

  it("hält eine unlesbare Antwort der Hülle für „keine Stimme“ statt zu werfen", () => {
    const native = huelle([]);
    native.voices.mockReturnValue("kein JSON");
    installNativeSpeech();
    expect(window.speechSynthesis.getVoices()).toEqual([]);
  });
});
