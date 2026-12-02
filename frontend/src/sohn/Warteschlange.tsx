import { useId } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { PositionStatus, QueueEntry, QueueResponse } from "../lib/types";
import { useSohn } from "./SohnApp";
import { hauptweg, spielPfad } from "./pfad";
import { arcadeDatum } from "../lib/datum";
import { bekannteEintraege, queueFrist, type QueueArt, type QueueFrist, type QueueGruppe } from "./tagessicht";

const ICON: Record<QueueArt, string> = { duty: "🎯", cards: "🃏", mission: "🚀", objective: "🏁" };

/**
 * Die Warteschlange der Startseite (B-220): was heute, diese Woche und schon überfällig ist, je Gruppe in der Reihenfolge des
 * Servers – der höchste Preis des Nichtstuns zuerst. Sie ergänzt die Fach-Pfade (Entscheidung 4): dort steht das Fach, hier
 * die Fälligkeit. Pflicht und Karten führen wie ein Knoten in den Weg ihrer Position; Missionen und Ziele sind nur Text.
 */
export function Warteschlange({ queue, positions }: { queue: QueueResponse; positions: readonly PositionStatus[] }) {
  const { t } = useTranslation();
  const titelId = useId();
  const gruppen: { key: QueueGruppe; titel: string; eintraege: QueueEntry[] }[] = [
    { key: "heute", titel: t("queue.groupToday"), eintraege: bekannteEintraege(queue.today) },
    { key: "woche", titel: t("queue.groupWeek"), eintraege: bekannteEintraege(queue.thisWeek) },
    { key: "ueberfaellig", titel: t("queue.groupOverdue"), eintraege: bekannteEintraege(queue.overdue) },
  ];
  const leer = gruppen.every((g) => g.eintraege.length === 0);

  return (
    <section className="card queue" aria-labelledby={titelId}>
      <h2 id={titelId} className="queue-titel">{t("queue.title")}</h2>
      {leer && <p className="sub">{t("queue.empty")}</p>}
      {gruppen.filter((g) => g.eintraege.length > 0).map((g) => (
        <div key={g.key} className={`queue-gruppe ${g.key}`}>
          <h3 className="queue-gruppe-titel">{g.titel}</h3>
          <ul className="queue-liste">
            {g.eintraege.map((e, i) => (
              <li key={`${e.kind}-${e.positionId ?? e.missionId ?? e.objectiveId ?? i}`}>
                <Eintrag eintrag={e} gruppe={g.key} day={queue.day}
                  pos={e.positionId != null ? positions.find((p) => p.positionId === e.positionId) : undefined} />
              </li>
            ))}
          </ul>
        </div>
      ))}
    </section>
  );
}

function Eintrag({ eintrag: e, gruppe, day, pos }: {
  eintrag: QueueEntry; gruppe: QueueGruppe; day: string; pos: PositionStatus | undefined;
}) {
  const { t } = useTranslation();
  const { setPlanId } = useSohn();
  const frist = useFristText()(queueFrist(e, day, gruppe));
  // B-1414: eine Pflicht trägt ihre fälligen Karten mit („+ 3 Karten fällig“), eine Kartenzeile steht nur ohne offene Pflicht.
  const menge = e.kind === "cards" ? t("queue.cards", { count: e.count })
    : e.kind === "duty" && e.count > 0 ? t("queue.dutyCards", { count: e.count })
    : e.kind === "mission" && e.count > 0 ? t("queue.missionLeft", { count: e.count }) : null;
  const details = [e.subjectName || null, menge, e.cardsOverdue ? t("queue.cardsLate") : null, frist].filter(Boolean).join(" · ");
  // Kür sieht nicht aus wie Pflicht (Entscheidung 6): ohne Preis steht „freiwillig“ daneben – an allem ohne Pflicht und an
  // jeder Kartenzeile, denn die gibt es nur, wo keine Pflicht mehr offen ist (B-1414).
  const preis = e.penaltyCoins > 0 ? t("pfad.penalty", { count: e.penaltyCoins }) : null;
  const freiwillig = !preis && (!e.duty || e.kind === "cards") ? t("queue.voluntary") : null;
  const inhalt = (
    <>
      <span className="queue-icon" aria-hidden="true">{ICON[e.kind as QueueArt]}</span>
      <span className="queue-text">
        <b>{e.title}</b>
        {details && <span className="sub">{details}</span>}
      </span>
      {preis
        ? <span className="pill red queue-preis">{preis}</span>
        : freiwillig && <span className="pill cyan queue-preis">{freiwillig}</span>}
    </>
  );

  // Wie ein Knoten auf dem Pfad (B-606): erst den Plan der Position merken, dann in ihren Weg.
  if (pos) {
    return (
      // B-1412: der Vorlesename wie am Pfad-Knoten, mit „, “ verbunden und der sichtbaren Beschriftung vorn – aus den
      // Kindern zusammengesetzt klebten Titel und Fach aneinander.
      <Link to={spielPfad(hauptweg(pos), pos.positionId)} className="queue-eintrag"
        aria-label={[e.title, details, preis ?? freiwillig].filter(Boolean).join(", ")}
        onClick={() => { if (pos.planId) setPlanId(pos.planId); }}>
        {inhalt}
      </Link>
    );
  }
  return <div className="queue-eintrag">{inhalt}</div>;
}

function useFristText() {
  const { t, i18n } = useTranslation();
  return (f: QueueFrist | null): string | null => {
    if (!f) return null;
    switch (f.art) {
      case "heute": return t("queue.dueToday");
      case "sonntag": return t("queue.dueSunday");
      case "datum": return t("queue.dueDate", { date: arcadeDatum(f.datum, i18n.language) });
      case "erledigt": return t("queue.untilDone");
      case "ohne": return t("queue.noDeadline");
      case "warFaellig": return t("queue.wasDue", { date: arcadeDatum(f.datum, i18n.language) });
    }
  };
}
