/*
 * Sprachausgabe in der Android-Hülle (B-5211). Der WebView von Android kennt kein `speechSynthesis`; die Hülle reicht
 * stattdessen die Sprachausgabe des Geräts als `window.PuglingNative` herein (android/…/Speech.java). Hier entsteht
 * daraus der Ausschnitt von `speechSynthesis`, den der Vorlese-Knopf braucht – der Knopf selbst weiß von der Hülle nichts.
 */
interface PuglingNative {
  /** JSON-Liste der Sprachkennungen; leer, solange die Sprachausgabe des Geräts noch startet. */
  voices(): string;
  speak(text: string, lang: string): void;
  stop(): void;
}

/** Die Hülle meldet damit, dass die Sprachausgabe bereit ist und `voices()` jetzt etwas liefert. */
export const NATIVE_VOICES_EVENT = "pugling-voices";

function readVoices(native: PuglingNative): SpeechSynthesisVoice[] {
  let tags: unknown;
  try {
    tags = JSON.parse(native.voices());
  } catch {
    return [];
  }
  if (!Array.isArray(tags)) return [];
  return tags
    .filter((tag): tag is string => typeof tag === "string")
    .map((lang) => ({ lang, name: lang, voiceURI: `pugling:${lang}`, default: false, localService: true }));
}

/**
 * Richtet `speechSynthesis` über die Hülle ein. Ohne Hülle (jeder Browser) geschieht nichts, und `false` kommt zurück.
 * Muss vor dem ersten Rendern laufen: der Vorlese-Knopf liest `window.speechSynthesis` beim Einhängen genau einmal.
 */
export function installNativeSpeech(win: Window = window): boolean {
  const native = (win as { PuglingNative?: PuglingNative }).PuglingNative;
  if (!native) return false;

  const listeners = new Set<() => void>();
  win.addEventListener(NATIVE_VOICES_EVENT, () => listeners.forEach((listener) => listener()));

  const synth = {
    getVoices: () => readVoices(native),
    addEventListener: (type: string, listener: () => void) => {
      if (type === "voiceschanged") listeners.add(listener);
    },
    removeEventListener: (type: string, listener: () => void) => {
      if (type === "voiceschanged") listeners.delete(listener);
    },
    cancel: () => native.stop(),
    speak: (utterance: { text: string; lang: string }) => native.speak(utterance.text, utterance.lang)
  };

  class Utterance {
    lang = "";
    voice: SpeechSynthesisVoice | null = null;
    constructor(public text = "") {}
  }

  // `speechSynthesis` ist am Fenster nur lesbar – eine Zuweisung bliebe wirkungslos.
  Object.defineProperty(win, "speechSynthesis", { value: synth, configurable: true });
  Object.defineProperty(win, "SpeechSynthesisUtterance", { value: Utterance, configurable: true, writable: true });
  return true;
}
