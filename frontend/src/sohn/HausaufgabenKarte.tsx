import { useEffect, useId, useRef, useState } from "react";
import type { TFunction } from "i18next";
import { useTranslation } from "react-i18next";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { useErrorMessage } from "../lib/chromeText";
import { arcadeDatum, heuteImLerntag } from "../lib/datum";
import { hausaufgabeName } from "../lib/hausaufgabe";
import type { Homework } from "../lib/types";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { AnsichtGesperrt, useAnsichtAlsKind } from "./AnsichtAlsKind";

/** So viele Hausaufgaben holt die Karte – genug für eine Schulwoche mit allen Fächern. */
const TAKE = 30;

/** Höchstens so viele Fotos je Abgabe – die Grenze des Servers (B-761 Entscheidung 7). */
export const MAX_FOTOS = 5;

/** Höchstens so groß darf ein Foto sein (`Media:MaxUploadBytes` des Servers): zu große fallen schon vor dem Upload auf. */
export const MAX_FOTO_MB = 10;

/**
 * Die Hausaufgaben auf der Startseite (B-1260, seit B-763 mit Foto): Das Kind macht ein Foto vom Heft und gibt ab – das ist
 * die Abgabe aus B-760, und ohne Foto zählt keine (B-761 Entscheidung 6). Ausnahme: eine Hausaufgabe aus der Schule erledigt
 * ein „Ja, erledigt“ ohne Foto (Entscheidung 9). Ohne Abgabe bis Tagesende kommt der Malus, die
 * Münzen bringt erst Papas Annahme. Die Hausaufgabe ist keine Pflicht des Tages: eine eigene Karte, nicht im Pfad. Ohne
 * offene Aufgabe steht nichts da (kein leerer Kasten); scheitert das Lesen, bleibt die Karte ebenfalls weg – die Tagessicht
 * meldet einen ganz fehlenden Server.
 */
export function HausaufgabenKarte({ childId }: { childId: number }) {
  const liste = useAsync<Homework[]>(() => api.myHomework(TAKE), [childId]);
  const rows = liste.stale ? [] : sichtbar(liste.data ?? [], heuteImLerntag());
  if (rows.length === 0) return null;
  return <HausaufgabenAnzeige rows={rows} onDone={liste.reload} />;
}

/**
 * Was das Kind sieht: alles, was heute oder später fällig ist, dazu jede zurückgegebene Aufgabe – die wartet auf eine
 * neue Abgabe, egal wann sie fällig war. Früheste Fälligkeit zuerst.
 */
export function sichtbar(rows: readonly Homework[], heute: string): Homework[] {
  return rows.filter((h) => h.dueOn >= heute || h.status === "Rework")
    .sort((a, b) => a.dueOn.localeCompare(b.dueOn) || a.id - b.id);
}

/** Die Karte ohne Laden – damit sie ohne gefälschten Server prüfbar ist. */
export function HausaufgabenAnzeige({ rows, onDone, heute = heuteImLerntag() }: {
  rows: readonly Homework[]; onDone: () => void; heute?: string;
}) {
  const { t, i18n } = useTranslation();
  // Die Abgabe meldet die Hausaufgabe beim Vater – in der Ansicht als Kind gesperrt (B-1442).
  const ansicht = useAnsichtAlsKind();
  const offen = rows.some((h) => h.status === "Open" || h.status === "Rework");

  return (
    <section className="card hausaufgaben-karte" aria-label={t("homework.label")}>
      <div className="row">
        <span aria-hidden="true">📚</span>
        <b>{offen ? t("homework.question") : t("homework.label")}</b>
      </div>
      <ul className="list" style={{ marginTop: 8, listStyle: "none", paddingLeft: 0 }}>
        {rows.map((h) => (
          <li key={h.id} className="item">
            <div className="row" style={{ flexWrap: "wrap", gap: 8 }}>
              <span className="pill">{h.subjectName ?? t("homework.noSubject")}</span>
              {/* Fremder Text aus der Schule: als Text gerendert, nie als HTML; eine Zeile je Aufgabe. */}
              <span style={{ whiteSpace: "pre-line", flex: "1 1 200px" }}>{h.text}</span>
              <span className="sub">{fristText(h, t, i18n.language, heute)}</span>
            </div>
            {h.status === "Rework" && h.reworkNote && <p className="sub">{t("homework.rework", { note: h.reworkNote })}</p>}
            <Zustand h={h} gesperrt={ansicht} onDone={onDone} />
          </li>
        ))}
      </ul>
      {offen && <AnsichtGesperrt />}
    </section>
  );
}

/**
 * Das Schild an der Zeile (B-1547). Eine Schul-Zeile trägt die Schulfrist („fällig 09.12.“) schon in ihrem Text; ihr
 * `dueOn` ist der Tag, an dem das Kind sie abhaken soll – das Schild sagt das, statt ein zweites „fällig“ daneben zu
 * stellen. Eine von Hand angelegte Aufgabe hat nur dieses eine Datum und behält „fällig“.
 */
export function fristText(h: Homework, t: TFunction, sprache: string, heute: string): string {
  if (!h.fromSchool) return t("homework.due", { date: arcadeDatum(h.dueOn, sprache) });
  return h.dueOn <= heute ? t("homework.tickToday") : t("homework.tickUntil", { date: arcadeDatum(h.dueOn, sprache) });
}

/**
 * Wie eine Zeile ihre Knöpfe nennt: Fach (ohne Fach die erste Textzeile) und Frist hängen an jedem Knopfnamen, sonst
 * trügen bei zwei Fächern zwei Knöpfe denselben Namen (B-761). Der sichtbare Text steht vorn, damit Sprachsteuerung ihn trifft.
 */
export function zeilenName(h: Homework, t: TFunction, sprache: string): string {
  return `${hausaufgabeName(h) ?? t("homework.noSubject")}, ${t("homework.due", { date: arcadeDatum(h.dueOn, sprache) })}`;
}

/** Eine Malus-Drohung nur, wenn er noch kommen kann: nicht gebucht, nicht erlassen (Pause, B-763 Entscheidung 5), nicht 0. */
export function drohtMalus(h: Homework): boolean {
  return !h.penaltyCharged && !h.penaltyWaived && h.penaltyCoins > 0;
}

function Zustand({ h, gesperrt, onDone }: { h: Homework; gesperrt: boolean; onDone: () => void }) {
  const { t } = useTranslation();
  if (h.status === "Accepted") return <p className="sub">{t("homework.accepted")}</p>;
  if (h.status === "Submitted") return <p className="sub">{t("homework.done")}</p>;
  if (h.status === "Done") return <p className="sub">{t("homework.doneSchool")}</p>;
  if (h.fromSchool) return <JaErledigt h={h} ansicht={gesperrt} onDone={onDone} />;
  return <FotoAbgabe h={h} ansicht={gesperrt} onDone={onDone} />;
}

/**
 * Hausaufgaben aus der Schule (WebUntis) bestätigt das Kind mit einem Tipp (B-761 Entscheidung 9, B-763 Entscheidung 4):
 * kein Foto, sofort erledigt, ohne Papas Annahme und ohne Münzen. Je Hausaufgabe eine eigene Sperre.
 */
function JaErledigt({ h, ansicht, onDone }: { h: Homework; ansicht: boolean; onDone: () => void }) {
  const { t, i18n } = useTranslation();
  const action = useAction(useErrorMessage());
  const text = action.busy ? t("homework.sending") : t("homework.yes");

  async function ja() {
    if (await action.run(() => api.confirmMyHomework(h.id))) onDone();
  }

  return (
    <div style={{ marginTop: 6 }}>
      <div className="row" style={{ gap: 10, alignItems: "center", flexWrap: "wrap" }}>
        <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={action.busy || ansicht}
          onClick={ja} aria-label={t("homework.forRow", { action: text, name: zeilenName(h, t, i18n.language) })}>
          {text}
        </button>
        {drohtMalus(h) && (
          <span className="sub">{t("homework.penalty", { count: h.penaltyCoins })}</span>
        )}
      </div>
      <StatusBanner message={action.message} />
    </div>
  );
}

/**
 * Foto aufnehmen und abgeben. Die Kamera wird angeboten, nicht erzwungen (`capture` ist nur ein Hinweis, B-763
 * Entscheidung 1); je Hausaufgabe ein eigenes Feld und eine eigene Sperre. Jede Auswahl hängt an die vorige an, denn mit
 * `capture` liefert Android je Aufnahme nur ein Bild (B-1322); ✕ nimmt ein Foto wieder heraus. Lehnt der Server ab (kein
 * Bild, zu viele), steht seine Meldung hier und die Auswahl bleibt, damit das Kind ein Foto tauschen kann.
 */
function FotoAbgabe({ h, ansicht, onDone }: { h: Homework; ansicht: boolean; onDone: () => void }) {
  const { t, i18n } = useTranslation();
  const action = useAction(useErrorMessage());
  const [fotos, setFotos] = useState<File[]>([]);
  const feldId = useId();
  const feld = useRef<HTMLInputElement>(null);
  const fotoListe = useRef<HTMLDivElement>(null);
  // Nach ✕ verschwindet der Knopf mit dem Fokus: der Fokus geht an den Nachbarn an derselben Stelle, nach dem letzten Foto
  // an das Foto-Feld – sonst fiele er an <body> (B-1323).
  const [fokusNach, setFokusNach] = useState<number | null>(null);
  useEffect(() => {
    if (fokusNach === null) return;
    const knoepfe = fotoListe.current?.querySelectorAll<HTMLButtonElement>("button[data-foto]");
    if (knoepfe && knoepfe.length > 0) knoepfe[Math.min(fokusNach, knoepfe.length - 1)].focus();
    else feld.current?.focus();
    setFokusNach(null);
  }, [fokusNach, fotos]);
  const name = zeilenName(h, t, i18n.language);
  const fotoText = fotos.length === 0 ? t("homework.takePhoto") : t("homework.morePhotos");
  const abgebenText = action.busy ? t("homework.sending") : t("homework.submit");
  const zuViele = fotos.length > MAX_FOTOS;
  const zuGrossIst = (f: File) => f.size > MAX_FOTO_MB * 1024 * 1024;
  const zuGross = fotos.some(zuGrossIst);
  const gesperrt = ansicht || fotos.length === 0 || zuViele || zuGross;

  async function abgeben() {
    if (gesperrt) return;
    if (await action.run(() => api.submitMyHomework(h.id, fotos))) {
      setFotos([]);
      onDone();
    }
  }

  return (
    <div style={{ marginTop: 6 }}>
      <div className="row" style={{ gap: 10, alignItems: "center", flexWrap: "wrap" }}>
        {/* Das Label ist der sichtbare Knopf; das Feld selbst bleibt für Tastatur und Vorleser erreichbar. Es steht vor
            dem Label, damit `.foto-feld:focus-visible + label` den Tastaturfokus am Knopf zeigt (index.css). */}
        <input id={feldId} ref={feld} type="file" accept="image/*" capture="environment" multiple className="sr-only foto-feld"
          data-einfuegen-erlaubt disabled={action.busy || ansicht} aria-label={t("homework.forRow", { action: fotoText, name })}
          onChange={(e) => {
            const neu = Array.from(e.target.files ?? []);
            setFotos((alt) => [...alt, ...neu]);
            // Sonst meldet dasselbe Foto ein zweites Mal kein `change`.
            e.target.value = "";
          }} />
        <label htmlFor={feldId} className="btn ghost inline-btn" style={{ width: "auto", cursor: "pointer" }}>
          📷 {fotoText}
        </label>
        <button type="button" className="btn inline-btn" style={{ width: "auto" }}
          disabled={action.busy || gesperrt} onClick={abgeben} aria-label={t("homework.forRow", { action: abgebenText, name })}>
          {abgebenText}
        </button>
        {drohtMalus(h) && (
          <span className="sub">{t("homework.penalty", { count: h.penaltyCoins })}</span>
        )}
      </div>
      {fotos.length > 0 && (
        <div ref={fotoListe} className="row" style={{ gap: 6, marginTop: 6, flexWrap: "wrap", alignItems: "center" }}>
          <span className="sub" aria-live="polite">{t("homework.photos", { count: fotos.length })}</span>
          {/* Das zu große Foto trägt es im Namen – sonst müsste das Kind raten, welches es herausnimmt. */}
          {fotos.map((f, i) => (
            <button key={i} type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy} data-foto
              aria-label={t(zuGrossIst(f) ? "homework.removePhotoTooLarge" : "homework.removePhoto", { n: i + 1 })}
              onClick={() => { setFotos((alt) => alt.filter((_, j) => j !== i)); setFokusNach(i); }}>
              {t(zuGrossIst(f) ? "homework.photoNTooLarge" : "homework.photoN", { n: i + 1 })} ✕
            </button>
          ))}
        </div>
      )}
      {zuViele && <p className="sub" role="alert">{t("homework.tooMany", { max: MAX_FOTOS })}</p>}
      {zuGross && <p className="sub" role="alert">{t("homework.tooLarge", { mb: MAX_FOTO_MB })}</p>}
      <StatusBanner message={action.message} />
    </div>
  );
}
