import { useEffect, useId, useRef, useState } from "react";
import { StatusBanner } from "../components/StatusBanner";
import { useErrorMessage } from "../lib/chromeText";
import { useAction } from "../lib/useAction";
import { useTranslation } from "react-i18next";
import { AudioButton } from "../components/AudioButton";
import { SpeakButton } from "../components/SpeakButton";
import { MathText } from "../components/MathText";
import { hasMath } from "../lib/mathText";
import { SonderzeichenLeiste } from "../components/Sonderzeichen";
import { normalizeAnswer } from "../lib/answerNormalize";
import { einsetzen, leistenZeichen, ohneDiakritika } from "../lib/sonderzeichen";
import type { PracticeCard } from "../lib/types";
import { Antwortflaeche } from "./Lektion";
import type { GetippteAntwort } from "../lib/antwortfelder";

/**
 * Was die Lernkarte am Ende an den Server schickt: das Erinnern (B-598, Entscheidung 6). Die Frage „Kanntest du das
 * Wort schon?“ ist gestrichen (B-686) – sie wurde aus Reflex mit „ja“ beantwortet und von nichts gelesen.
 */
export type LernkartenErgebnis =
  /** Die Eingabe aus dem Gedächtnis – in der erleichterten Form bei mehreren Formen je Feld ein Teil (B-625). */
  | GetippteAntwort
  /**
   * Aufgegeben (Entscheidung 8): keine Antwort, aber ausdrücklich gesagt – ohne `wasKnown` wäre eine leere Antwort für
   * den Server sonst „kein Urteil“ (B-433), und das Wort käme nicht wieder.
   */
  | { givenAnswer: null; gaveUp: true };

type Schritt = "aufdecken" | "abschreiben" | "erinnern";

/**
 * Darf „OK“ beim Abschreiben gedrückt werden? Nach den Vergleichsregeln des Servers (Entscheidung 5): „Walk“ und
 * „don’t“ gelten für „walk“ und „don't“ – die Regel liegt in `normalizeAnswer`, die die gemeinsame Fallliste hält.
 *
 * Klammerteile sind wie beim Server (`AnswerVariants.OptionalParts`, B-462) einzeln weglassbar: „folk“ genügt für
 * „folk (pl) (infml)“ – das Kürzel ist Wörterbuch-Angabe, kein Teil des Worts, und der Server wertet „folk“ in
 * im Erinnern ohnehin als richtig.
 *
 * Ein Auslassungszeichen ist wie beim Server (`AnswerVariants.WithoutEllipsis`, B-1544) weglassbar, mit oder ohne das
 * Komma daneben: „non solum, sed etiam“ und „non solum sed etiam“ genügen für „non solum …, sed etiam“.
 */
export function abgeschrieben(eingabe: string, wort: string): boolean {
  if (eingabe.trim() === "") return false;
  const gegeben = normalizeAnswer(eingabe);
  return klammerFormen(wort).flatMap(ohneAuslassung).some((form) => normalizeAnswer(form) === gegeben);
}

const AUSLASSUNG = /\.{3,}|…/;
const AUSLASSUNG_MIT_KOMMA = /\s?(?:,\s?)?(?:\.{3,}|…)(?:\s?,)?\s?/g;

// Die Form selbst, dazu ohne Auslassungszeichen einmal mit, einmal ohne Komma daneben – nur wo das Wort eins trägt,
// sonst bliebe ein Schlusskomma anderer Wörter plötzlich weglassbar.
function ohneAuslassung(form: string): string[] {
  if (!AUSLASSUNG.test(form)) return [form];
  const blank = (s: string) => s.split(/\s+/).filter(Boolean).join(" ").replace(/ ,/g, ",").replace(/[.!?,\s]+$/, "");
  return [form, blank(form.replace(/\.{3,}|…/g, " ")), blank(form.replace(/\s+/g, " ").replace(AUSLASSUNG_MIT_KOMMA, " "))];
}

/**
 * B-661, Entscheidung 2: die Abschrift stimmt bis auf die Zeichen auf und unter den Buchstaben. Das gibt „OK“ NICHT
 * frei – es steuert nur den Hinweis „Fast – achte auf die Akzente“.
 */
export function nurAkzenteFalsch(eingabe: string, wort: string): boolean {
  return !abgeschrieben(eingabe, wort) && abgeschrieben(ohneDiakritika(eingabe), ohneDiakritika(wort));
}

// Der ganze Eintrag, dazu jede Klammer weggelassen oder ihr Inhalt behalten; ab 16 Formen nur „alle behalten“ und
// „alle weg“ – wie MaxForms am Server.
function klammerFormen(wort: string): string[] {
  const klammer = /\(([^()]*)\)/g;
  const anzahl = wort.match(klammer)?.length ?? 0;
  if (anzahl === 0) return [wort];
  if (2 ** anzahl > 16) return [wort, wort.replace(klammer, "$1"), wort.replace(klammer, " ")];
  return [wort, ...Array.from({ length: 2 ** anzahl }, (_, maske) => {
    let k = 0;
    return wort.replace(klammer, (_t, inhalt: string) => ((maske >> k++) & 1 ? inhalt : " "));
  })];
}

/**
 * Die Lernkarte (B-598): ein neues Wort in drei Schritten. Das deutsche Wort steht schon in der Karte darüber.
 * 1. aufdecken; 2. das Fremdwort sehen, hören und abschreiben – „OK“ erst, wenn es stimmt; 3. das Wort ist weg, aus
 * dem Kopf schreiben oder aufgeben. Gewertet wird erst der letzte Schritt, beim Server. Die Zwischenfrage „Kanntest du
 * das Wort schon?“ ist seit B-686 weg: sie kostete bei jedem Wort einen Klick und trug nichts.
 *
 * Vorgelesen wird nur, solange das Wort zu sehen ist (Entscheidung 10): im letzten Schritt wäre der Ton die Lösung.
 * `gesperrt` gilt, solange die Antwort unterwegs ist – derselbe Wartepunkt wie bei jedem anderen Knopf der Runde.
 *
 * B-643: Im letzten Schritt gibt es „Mach's mir leichter“, solange der Server `canEase` meldet. Er schaltet die Karte eine Stufe
 * tiefer (Kästchen, Buchstabensalat, Auswahl) und schickt sie neu; die Karte bleibt dabei eingehängt und im Erinnern,
 * nur die Antwortfläche folgt der neuen Form (`eased`). „Später nochmal“ (vorher „Weiß ich nicht“) gibt ohne Hilfe auf.
 */
export function Lernkarte({ karte, gesperrt, zuFrueh = () => false, onFertig, onLeichter, onAusweg }: {
  karte: PracticeCard;
  gesperrt: boolean;
  /**
   * Die Sperre der Runde nach einem Blatt (NACH_BLATT_MS): ein gehaltenes Enter darf nicht durch „Aufdecken“ laufen
   * und ein Wort aufdecken, das das Kind nie gesehen hat.
   */
  zuFrueh?: () => boolean;
  onFertig: (ergebnis: LernkartenErgebnis) => void;
  /**
   * B-643: die Karte eine Stufe leichter – der Aufrufer fragt den Server und reicht die neue Karte herein. B-1720: mit dem
   * Knopf, der nach einem Fehlschlag den Fokus zurückbekommt.
   */
  onLeichter?: (knopf: HTMLElement) => void;
  /**
   * B-1544, Entscheidung 3: der Ausweg aus dem Abschreiben. Der Aufrufer schickt den Grund an die Betreuer (oder, in der
   * Ansicht als Kind, nirgends hin); erst wenn das gelingt, geht die Karte zum Erinnern. Fehlt er, gibt es keinen Ausweg.
   */
  onAusweg?: (grund: string) => Promise<unknown>;
}) {
  const { t } = useTranslation();
  const [schritt, setSchritt] = useState<Schritt>("aufdecken");
  const [kopie, setKopie] = useState("");
  const [erinnert, setErinnert] = useState("");
  const [klemmt, setKlemmt] = useState(false);
  const [grund, setGrund] = useState("");
  const ausweg = useAction(useErrorMessage());
  const grundFeld = useRef<HTMLTextAreaElement | null>(null);
  const auswegKnopf = useRef<HTMLButtonElement | null>(null);
  const fokus = useRef<HTMLElement | null>(null);
  const kopieFeld = useRef<HTMLInputElement | null>(null);
  const erinnertFeld = useRef<HTMLInputElement | null>(null);
  const ersterSchritt = useRef(true);
  const wortId = useId();
  const wort = karte.reveal ?? "";
  // B-661, Entscheidung 3: beim Abschreiben steht das Wort da – die Leiste darf seine Zeichen anbieten, und so ist jedes
  // Wort abschreibbar. Aus dem Kopf nur die feste Menge der Sprache: dort verriete die Wort-Ergänzung die Akzente.
  const abschreibZeichen = leistenZeichen(karte.keyboardLang, wort);
  const erinnerZeichen = leistenZeichen(karte.keyboardLang);

  // Jeder weitere Schritt bringt den Fokus mit – sonst stünde er auf einem Knopf, den es nicht mehr gibt (B-231). Den
  // ersten nicht: beim Laden der Seite setzt die Runde bewusst keinen Fokus (B-443), beim Kartenwechsel tut sie es selbst.
  useEffect(() => {
    if (ersterSchritt.current) { ersterSchritt.current = false; return; }
    fokus.current?.focus();
  }, [schritt]);

  // Steht nur im Abschreib-Schritt, also nur, solange das Wort zu sehen ist.
  const vorlesenKnopf = (karte.revealAudioUrl
    ? <AudioButton url={karte.revealAudioUrl} label={t("lernkarte.listen")} autoPlay={false} />
    // B-638: eine Formel liest keine Stimme vor – sie spräche LaTeX.
    : karte.revealSpeechLang && !hasMath(wort) && <SpeakButton text={wort} lang={karte.revealSpeechLang} label={t("lernkarte.listen")} />);

  return (
    <div className="lernkarte">
      {schritt === "aufdecken" && (
        <div className="lektion-fuss">
          <button type="button" className="btn lime" ref={(el) => { fokus.current = el; }} disabled={gesperrt}
            onClick={() => { if (!zuFrueh()) setSchritt("abschreiben"); }}>{t("lernkarte.uncover")}</button>
        </div>
      )}

      {schritt === "abschreiben" && (
        <div className="lernkarte-wort">
          <div className="rev" id={wortId}>→ <MathText text={wort} /></div>
          {vorlesenKnopf}
        </div>
      )}

      {schritt === "abschreiben" && (
        <form className="lektion-fuss" onSubmit={(e) => {
          e.preventDefault();
          if (abgeschrieben(kopie, wort)) setSchritt("erinnern");
        }}>
          <label className="sub" htmlFor="lernkarte-kopie">{t("lernkarte.copy")}</label>
          {/* `readOnly` statt `disabled`, und keine Autokorrektur – wie in der Antwortfläche (Lektion.tsx): ein gesperrtes
              Feld gäbe den Fokus ab und klappte am Handy die Tastatur zu, und iOS „korrigierte“ das Fremdwort. */}
          <input id="lernkarte-kopie" className="lektion-feld" autoComplete="off" autoCapitalize="off" autoCorrect="off"
            spellCheck={false} aria-describedby={wortId} ref={(el) => { fokus.current = el; kopieFeld.current = el; }} value={kopie}
            readOnly={gesperrt} onChange={(e) => setKopie(e.target.value)} />
          <SonderzeichenLeiste zeichen={abschreibZeichen} gesperrt={gesperrt}
            onZeichen={(z) => einsetzen(kopieFeld.current, kopie, z, setKopie)} />
          {/* Die Region steht immer, nur ihr Text wechselt: eine erst eingehängte Live-Region liest mancher Screenreader nicht vor (B-134). */}
          <p className="sub lernkarte-akzent" role="status">{nurAkzenteFalsch(kopie, wort) ? t("lernkarte.accentHint") : ""}</p>
          <button type="submit" className="btn lime" disabled={gesperrt || ausweg.busy || !abgeschrieben(kopie, wort)}>{t("lernkarte.ok")}</button>
        </form>
      )}

      {schritt === "abschreiben" && onAusweg && (
        // Ein Grund ist Pflicht (Entscheidung 3): er geht als Rückmeldung zur Karte an die Betreuer, damit ein Wort, das
        // sich nicht abschreiben lässt, jemand sieht – und ein Überspringen ohne Grund kein bequemer Weg wird.
        <div className="lernkarte-ausweg" onKeyDown={(e) => e.stopPropagation()}>
          {/* Der Knopf bleibt stehen, solange das Feld offen ist (`aria-expanded`), wie bei der Karten-Meldung. */}
          <button type="button" className="btn ghost small" ref={auswegKnopf} disabled={gesperrt || klemmt}
            aria-expanded={klemmt} aria-controls={`${wortId}-ausweg`}
            onClick={() => { setKlemmt(true); requestAnimationFrame(() => grundFeld.current?.focus()); }}>
            {t("lernkarte.stuck")}
          </button>
          {klemmt && (
            <div id={`${wortId}-ausweg`}>
              <label className="sub" htmlFor={`${wortId}-grund`}>{t("lernkarte.stuckWhy")}</label>
              {/* Kein Lernstoff, sondern die Stimme des Kindes: hier darf diktiert und eingefügt werden. */}
              <textarea id={`${wortId}-grund`} ref={grundFeld} data-einfuegen-erlaubt rows={2} maxLength={500}
                value={grund} onChange={(e) => setGrund(e.target.value)} />
              <div className="lektion-fuss">
                <button type="button" className="btn small" disabled={gesperrt || ausweg.busy || !grund.trim()}
                  onClick={async () => {
                    if (!grund.trim()) return;
                    // Nach einem Fehler zurück ins Feld: der Knopf war währenddessen gesperrt und hätte den Fokus verloren.
                    if (await ausweg.run(() => onAusweg(grund.trim()))) setSchritt("erinnern");
                    else grundFeld.current?.focus();
                  }}>
                  {t("lernkarte.stuckSend")}
                </button>
                <button type="button" className="btn ghost small" disabled={ausweg.busy}
                  onClick={() => { setKlemmt(false); requestAnimationFrame(() => auswegKnopf.current?.focus()); }}>
                  {t("feedback.cancel")}
                </button>
              </div>
              <StatusBanner message={ausweg.message} />
            </div>
          )}
        </div>
      )}

      {schritt === "erinnern" && karte.eased && (
        <>
          <p className="sub" style={{ margin: 0 }}>{t("lernkarte.recall")}</p>
          <Antwortflaeche kartenId={`lernkarte-${karte.itemIndex}-${karte.stage}`} karte={karte} wert={erinnert}
            onWert={setErinnert} gesperrt={gesperrt} knopf={t("lernkarte.ok")} feldName={t("lernkarte.recall")}
            platzhalter="" onAbschicken={onFertig} />
          <div className="lektion-fuss">
            {karte.canEase && onLeichter && (
              <button type="button" className="btn ghost" disabled={gesperrt} onClick={(e) => { setErinnert(""); onLeichter(e.currentTarget); }}>
                {t("lernkarte.easier")}
              </button>
            )}
            <button type="button" className="btn ghost" disabled={gesperrt}
              onClick={() => onFertig({ givenAnswer: null, gaveUp: true })}>{t("lernkarte.giveUp")}</button>
          </div>
        </>
      )}

      {schritt === "erinnern" && !karte.eased && (
        <form className="lektion-fuss" onSubmit={(e) => {
          e.preventDefault();
          if (erinnert.trim()) onFertig({ givenAnswer: erinnert });
        }}>
          <label className="sub" htmlFor="lernkarte-erinnern">{t("lernkarte.recall")}</label>
          <input id="lernkarte-erinnern" className="lektion-feld" autoComplete="off" autoCapitalize="off" autoCorrect="off"
            spellCheck={false} ref={(el) => { fokus.current = el; erinnertFeld.current = el; }} value={erinnert}
            readOnly={gesperrt} onChange={(e) => setErinnert(e.target.value)} />
          <SonderzeichenLeiste zeichen={erinnerZeichen} gesperrt={gesperrt}
            onZeichen={(z) => einsetzen(erinnertFeld.current, erinnert, z, setErinnert)} />
          <button type="submit" className="btn lime" disabled={gesperrt || !erinnert.trim()}>{t("lernkarte.ok")}</button>
          {karte.canEase && onLeichter && (
            <button type="button" className="btn ghost" disabled={gesperrt} onClick={(e) => { setErinnert(""); onLeichter(e.currentTarget); }}>
              {t("lernkarte.easier")}
            </button>
          )}
          <button type="button" className="btn ghost" disabled={gesperrt}
            onClick={() => onFertig({ givenAnswer: null, gaveUp: true })}>{t("lernkarte.giveUp")}</button>
        </form>
      )}
    </div>
  );
}
