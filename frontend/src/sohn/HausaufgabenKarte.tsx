import { useTranslation } from "react-i18next";
import { StatusBanner } from "../components/StatusBanner";
import { api } from "../lib/api";
import { useErrorMessage } from "../lib/chromeText";
import { heuteImLerntag } from "../lib/datum";
import type { Homework } from "../lib/types";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { AnsichtGesperrt, useAnsichtAlsKind } from "./AnsichtAlsKind";

/** So viele Hausaufgaben holt die Karte – genug für eine Schulwoche mit allen Fächern. */
const TAKE = 30;

/**
 * Die Hausaufgaben des Tages auf der Startseite (B-1260): werktags ab 14 Uhr legt der Server aus WebUntis je Fach eine
 * Hausaufgabe an, fällig heute. Das Kind bestätigt sie mit „Ja, erledigt“ – das ist die Abgabe aus B-760; ohne sie bis
 * Tagesende kommt der Malus, die Münzen bringt erst Papas Annahme. Ohne offene Aufgabe steht nichts da (kein leerer
 * Kasten); scheitert das Lesen, bleibt die Karte ebenfalls weg – die Tagessicht meldet einen ganz fehlenden Server.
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
export function HausaufgabenAnzeige({ rows, onDone }: { rows: readonly Homework[]; onDone: () => void }) {
  const { t } = useTranslation();
  const action = useAction(useErrorMessage());
  // „Ja" meldet die Hausaufgabe beim Vater als erledigt – in der Ansicht als Kind gesperrt (B-1442).
  const ansicht = useAnsichtAlsKind();
  const offen = rows.some((h) => h.status === "Open" || h.status === "Rework");

  async function ja(h: Homework) {
    if (await action.run(() => api.submitMyHomework(h.id))) onDone();
  }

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
            </div>
            {h.status === "Rework" && h.reworkNote && <p className="sub">{t("homework.rework", { note: h.reworkNote })}</p>}
            <Zustand h={h} busy={action.busy || ansicht} onYes={() => ja(h)} />
          </li>
        ))}
      </ul>
      {offen && <AnsichtGesperrt />}
      <StatusBanner message={action.message} />
    </section>
  );
}

function Zustand({ h, busy, onYes }: { h: Homework; busy: boolean; onYes: () => void }) {
  const { t } = useTranslation();
  if (h.status === "Accepted") return <p className="sub">{t("homework.accepted")}</p>;
  if (h.status === "Submitted") return <p className="sub">{t("homework.done")}</p>;
  return (
    <div className="row" style={{ gap: 10, marginTop: 6, alignItems: "center" }}>
      <button type="button" className="btn inline-btn" style={{ width: "auto" }} disabled={busy} onClick={onYes}>
        {t("homework.yes")}
      </button>
      {!h.penaltyCharged && h.penaltyCoins > 0 && (
        <span className="sub">{t("homework.penalty", { count: h.penaltyCoins })}</span>
      )}
    </div>
  );
}
