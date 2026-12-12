import { useEffect, useRef } from "react";
import { clozeParts, clozeSentence, showsGaps } from "../lib/cloze";
import { spokenMath } from "../lib/mathText";
import { MathText } from "./MathText";
import { useChromeT } from "../lib/chromeText";

/**
 * Der Aufgabentext eines Lückentexts – mit der **gefragten** Lücke hervorgehoben.
 *
 * Alle Karten eines Lückentexts tragen denselben Text; das ist richtig, es ist ja ein Text. Ohne eine
 * Auszeichnung, welche Lücke gerade dran ist, sind zwei Karten aber zeichengleich, und das Kind muss raten
 * (B-76). Die Nummer kommt darum vom Server (`gapIndex`) und die Darstellung von hier – der Server bliebe
 * sonst in der Pflicht, Text zu setzen, und müsste dabei entweder die Nachbarlücken verraten oder rohe
 * `{{n}}` stehen lassen.
 *
 * Ohne Lücken (jeder andere Übungstyp) bleibt es beim schlichten Text, **einschließlich der Klasse**: Die
 * Zusatzklasse wird nur gesetzt, wenn wirklich ein Platzhalter gerendert wird – sonst überschriebe die
 * Lückentext-Typografie die der Vokabelkarte, und jedes Wort im Sohn-Web würde kleiner.
 *
 * Fehlt der Text ganz, kommt **nichts** – auf der Vokabel-Hörstufe lässt der Server ihn bewusst weg, damit
 * aus „hören und tippen" keine Leseaufgabe wird. Das Bauteil rendert dann keinen leeren Kasten.
 *
 * `className` bleibt beim Aufrufer: Übungsrunde und Klausur setzen den Aufgabentext unterschiedlich groß,
 * und das ist ihre Entscheidung, nicht die dieses Bauteils.
 *
 * `filled` und `onGap` braucht nur der Testmodus des Vaters, der alle Lücken eines Texts in einer Sitzung
 * spielt (B-486): die schon gewählte Antwort steht dann **in** ihrer Lücke statt „…", und ein Tipp auf eine
 * Lücke springt zu ihr. Ohne die beiden bleibt alles wie beim Kind, das je Karte nur eine Lücke sieht.
 *
 * `fitAsked` setzt einen langen Text in einen höhenbegrenzten Kasten und rollt die gefragte Lücke darin ins
 * Bild (B-489): am Handy schob ein Absatz von zehn Zeilen sonst die Antwortknöpfe unter den Rand, und beim
 * Wählen war das „?" nicht mehr zu sehen. Nur für die eine aktive Aufgabe – in einer Ergebnisliste würde
 * jede Zeile die Seite zu sich ziehen.
 *
 * `sentenceOnly` zeigt nur den Satz um die gefragte Lücke (`clozeSentence`, B-1564): ein schwacher Leser suchte
 * sonst je Karte das „?" in einem Absatz von sechzehn Lücken. Den Schalter setzt die Karte des Kindes; Testmodus
 * und Ergebnislisten lassen ihn aus. Fehlt die Lücke oder eine Satzgrenze, ist der Ausschnitt der ganze Text.
 */
export function ClozePrompt({ text: fullText, gapIndex, className = "word", filled, onGap, fitAsked = false, sentenceOnly = false }: {
  text?: string | null;
  gapIndex?: number | null;
  className?: string;
  filled?: Readonly<Record<number, string | null | undefined>>;
  onGap?: (gap: number) => void;
  fitAsked?: boolean;
  sentenceOnly?: boolean;
}) {
  const t = useChromeT();
  const text = fullText && sentenceOnly ? clozeSentence(fullText, gapIndex) : fullText;
  const boxRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (fitAsked) boxRef.current?.querySelector(".cloze-gap.asked")?.scrollIntoView?.({ block: "nearest" });
  }, [fitAsked, text, gapIndex]);
  if (!text) return null;
  const parts = clozeParts(text);

  // Rückfall auf den unveränderten Text, wenn die gefragte Lücke im Text gar nicht vorkommt. Der Editor
  // verhindert das beim Anlegen (`gapProblem`), umnummerierter Altbestand kann es trotzdem: alle Lücken
  // neutral zu zeichnen wäre schlimmer als die rohe Vorlage – dann rät das Kind ohne jeden Anhalt.
  if (!showsGaps(parts, gapIndex)) return <div className={className}><MathText text={text} /></div>;

  return (
    <div ref={boxRef} className={`${className} cloze-prompt${fitAsked ? " cloze-fit" : ""}`}>
      {parts.map((part, i) => {
        // B-638: jedes Textstück einzeln – eine Lücke mitten in `$…$` lässt zwei unpaarige `$` zurück, die Rohtext bleiben.
        if ("text" in part) return <span key={i}><MathText text={part.text} /></span>;
        const asked = part.gap === gapIndex;
        const label = asked ? t("play.gapAsked") : t("play.gap", { n: part.gap });
        const answer = filled?.[part.gap] || null;
        const cls = `cloze-gap${asked ? " asked" : ""}${answer ? " filled" : ""}`;
        // B-1510: a chosen formula stands set in its gap, like the word-bank button it came from, and is read as
        // "formula" - the same building blocks as the text pieces and the announcer, never raw LaTeX. Both containers
        // (button, role="img") hide their children from assistive technology, so the KaTeX MathML is not browsable here:
        // deliberately, the gap's name says that a formula stands there, the word bank and the result list name which.
        const name = answer ? `${label}: ${spokenMath(answer, t("play.formula"))}` : label;
        const shown = answer ? <MathText text={answer} /> : (asked ? "?" : "…");
        // Antippbar nur, wo ein Ziel existiert: ein <button> ohne Wirkung wäre ein Fokus-Halt ins Leere.
        if (onGap) {
          return (
            <button key={i} type="button" className={cls} aria-current={asked ? "true" : undefined}
              aria-label={name} onClick={() => onGap(part.gap)}>
              {shown}
            </button>
          );
        }
        return (
          // `role="img"` statt eines nackten <span>: Auf `role="generic"` ist ein `aria-label` laut ARIA
          // unzulässig und wird von Screenreadern verworfen – das Zeichen selbst ("?" bzw. "…") lesen die
          // meisten bei Standard-Ausführlichkeit gar nicht vor. Die Rolle macht den Namen zum Inhalt.
          // Sichtbar unterscheidet die Form, nicht nur die Farbe.
          <span key={i} role="img" className={cls} aria-label={name}>
            {shown}
          </span>
        );
      })}
    </div>
  );
}

/**
 * Sagt die aktuelle Aufgabe in einer Live-Region an (B-286). Beim Kartenwechsel behält die Eingabe den Fokus – ein
 * Screenreader läse sonst nur das Feld vor und nie, was gefragt ist. Den Fokus auf die Karte zu ziehen hieße, die
 * Regel aus B-05 (Fokus auf der ersten Kachel) zu brechen; die Region lässt ihn, wo er ist.
 *
 * Die Region steht **immer** im DOM (B-134) und wechselt nur ihren Text. Übung und Klausur hängen sie darum über alle
 * ihre Ansichten (Laden, Fehler, Karte): so wächst auch die erste Aufgabe und die nach einem Fehler fortgesetzte in
 * einen schon vorhandenen Knoten. Zwei Karten mit gleichem Text werden nur einmal angesagt; die Hörstufe ohne Text sagt
 * nichts – ihr Ton spielt an.
 */
export function TaskAnnouncer({ text, gapIndex }: { text?: string | null; gapIndex?: number | null }) {
  const t = useChromeT();
  return <p className="sr-only" role="status" aria-live="polite">{text ? t("play.newTask", { task: spoken(text, gapIndex, t) }) : ""}</p>;
}

/**
 * Der Text, wie die Karte des Kindes ihn zeigt – nur der Satz um die gefragte Lücke (B-1564) –, mit den Lücken als
 * Wörter, dieselbe Rückfall-Regel: ein Satz in der Anzeige und ein Absatz in der Ansage redeten verschieden (B-286).
 * Eine Formel heißt „Formel“, nie LaTeX (B-638): den Inhalt liest die Hilfstechnik aus dem MathML der gesetzten Karte.
 */
function spoken(fullText: string, gapIndex: number | null | undefined, t: ReturnType<typeof useChromeT>): string {
  const formel = t("play.formula");
  const text = clozeSentence(fullText, gapIndex);
  const parts = clozeParts(text);
  if (!showsGaps(parts, gapIndex)) return spokenMath(text, formel);
  return parts.map((p) => ("text" in p ? spokenMath(p.text, formel) : p.gap === gapIndex ? t("play.gapAsked") : t("play.gap", { n: p.gap }))).join("");
}
