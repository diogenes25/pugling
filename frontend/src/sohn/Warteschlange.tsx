import { useId, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { PositionStatus, QueueEntry, QueueResponse } from "../lib/types";
import { useSohn } from "./SohnApp";
import { hauptweg, spielPfad } from "./pfad";
import { arcadeDatum } from "../lib/datum";
import { bekannteEintraege, queueFrist, type QueueArt, type QueueFrist, type QueueGruppe } from "./tagessicht";

const ICON: Record<QueueArt, string> = { duty: "🎯", cards: "🃏", mission: "🚀", objective: "🏁", bonus: "🎁", prep: "🔥" };

/**
 * Die Warteschlange der Startseite (B-220): was heute, diese Woche und schon überfällig ist, je Gruppe in der Reihenfolge des
 * Servers – der höchste Preis des Nichtstuns zuerst. Sie ergänzt die Fach-Pfade (Entscheidung 4): dort steht das Fach, hier
 * die Fälligkeit. Pflicht und Karten führen wie ein Knoten in den Weg ihrer Position; Missionen und Ziele sind nur Text.
 */
export function Warteschlange({ queue, positions }: { queue: QueueResponse; positions: readonly PositionStatus[] }) {
  const { t } = useTranslation();
  const titelId = useId();
  // B-1637: überfällige Karten kosten nie etwas (der Server hält jede Pflicht mit offenem Ziel unter „Heute“ oder „Diese Woche“) –
  // sie stehen darum in ihrer eigenen Gruppe, und „Überfällig“ bleibt dem, was wirklich überfällig ist (ein Ziel nach seinem Tag).
  const ueberfaellige = bekannteEintraege(queue.overdue);
  const karten = ueberfaellige.filter((e) => e.kind === "cards");
  const rest = ueberfaellige.filter((e) => e.kind !== "cards");
  const gruppen: { key: QueueGruppe; titel: string; eintraege: QueueEntry[] }[] = [
    { key: "heute", titel: t("queue.groupToday"), eintraege: bekannteEintraege(queue.today) },
    { key: "woche", titel: t("queue.groupWeek"), eintraege: bekannteEintraege(queue.thisWeek) },
    { key: "ueberfaellig", titel: t("queue.groupOverdue"), eintraege: rest },
    { key: "lust", titel: t("queue.groupVoluntary"), eintraege: karten },
  ];
  const leer = gruppen.every((g) => g.eintraege.length === 0);
  const [offen, umschalten] = useOffeneGruppen(queue.childId, ueberfaelligStand(queue.day, rest));

  // B-1418: zugeklappt nennt jede Gruppe nur ihre Anzahl – auf echten Daten war die Liste drei Bildschirme lang und schob
  // den Pfad aus dem Blick. Zugeklappt rendert die Liste nicht (wie ein Fach-Reiter): keine Tab-Stopps, kein Vorlesetext.
  return (
    <section className="card queue" aria-labelledby={titelId}>
      <h2 id={titelId} className="queue-titel">{t("queue.title")}</h2>
      {leer && <p className="sub">{t("queue.empty")}</p>}
      {gruppen.filter((g) => g.eintraege.length > 0).map((g) => {
        const listeId = `${titelId}-${g.key}`;
        return (
          <div key={g.key} className={`queue-gruppe ${g.key}${offen[g.key] ? " offen" : ""}`}>
            <h3 className="queue-gruppe-titel">
              <button type="button" className="queue-gruppe-kopf" aria-expanded={offen[g.key]} aria-controls={listeId}
                onClick={() => umschalten(g.key)}>
                <span>{g.titel}</span>
                {/* Sichtbar die nackte Zahl; vorgelesen „14 Einträge“ – „Heute 14“ allein sagt nicht, wovon. */}
                <span className="queue-anzahl" aria-hidden="true">{g.eintraege.length}</span>
                <span className="sr-only">{t("queue.groupCount", { count: g.eintraege.length })}</span>
                <span className="fach-pfeil" aria-hidden="true">▾</span>
              </button>
            </h3>
            <ul id={listeId} className="queue-liste" hidden={!offen[g.key]}>
              {offen[g.key] && g.eintraege.map((e, i) => (
                <li key={`${e.kind}-${e.positionId ?? e.missionId ?? e.objectiveId ?? e.exerciseId ?? i}`}>
                  <Eintrag eintrag={e} gruppe={g.key} day={queue.day}
                    pos={e.positionId != null ? positions.find((p) => p.positionId === e.positionId) : undefined} />
                </li>
              ))}
            </ul>
          </div>
        );
      })}
    </section>
  );
}

/** Wo der Klapp-Zustand liegt – je Gerät und Kind (zwei Kinder auf einem Tablet klappen nicht gegenseitig). */
export const OFFEN_KEY = (childId: number) => `pugling.queue.offen.${childId}`;

type Offen = Record<QueueGruppe, boolean>;

/** Was im Speicher steht: die umgeschalteten Gruppen, dazu der Stand von „Überfällig“, für den das Kind sie umschaltete. */
type Gemerkt = Partial<Offen> & { ueberfaelligStand?: string };

/**
 * Was gerade überfällig ist, als eine Zeichenkette (leer = nichts überfällig). Tag und Anzahl gehören dazu (B-1419): die
 * häufigste überfällige Zeile – Leitner-Karten einer Position – kommt immer wieder unter demselben Schlüssel, ohne sie würde
 * ein einmal getipptes „zu“ morgen mehr Karten oder dieselbe Position nächste Woche wieder verdecken.
 */
export function ueberfaelligStand(day: string, eintraege: readonly QueueEntry[]): string {
  if (eintraege.length === 0) return "";
  const zeilen = eintraege.map((e) => `${e.kind}:${e.positionId ?? e.missionId ?? e.objectiveId ?? e.title}:${e.count}`);
  return `${day}|${zeilen.sort().join("|")}`;
}

/** Der Speicher, auf die bekannten Schlüssel und echte Wahrheitswerte gelesen – alles andere gilt als „nicht gemerkt“. */
export function leseGemerkt(roh: unknown): Gemerkt {
  if (!roh || typeof roh !== "object" || Array.isArray(roh)) return {};
  const r = roh as Record<string, unknown>;
  const bool = (v: unknown) => (typeof v === "boolean" ? v : undefined);
  return {
    heute: bool(r.heute), woche: bool(r.woche), ueberfaellig: bool(r.ueberfaellig), lust: bool(r.lust),
    ueberfaelligStand: typeof r.ueberfaelligStand === "string" ? r.ueberfaelligStand : undefined,
  };
}

/**
 * Welche Gruppen aufgeklappt sind (B-1418, Entscheidung 1): gemerkt wird nur, was das Kind selbst umgeschaltet hat; sonst
 * gilt der Standard – zugeklappt, „Überfällig“ aber offen, sobald es etwas Überfälliges gibt. `localStorage` kann im
 * privaten Modus werfen: dann gilt nur der Standard.
 *
 * Ein „zu“ auf „Überfällig“ gilt nur für genau den Stand (Tag, Einträge, Anzahlen), bei dem es getippt wurde. Jeder andere
 * Stand – ein neuer Tag, mehr Karten, aber auch weniger – öffnet die Gruppe wieder: Aufklappen ist die sichere Richtung, ein
 * veraltetes „zu“ würde Überfälliges verstecken.
 */
function useOffeneGruppen(childId: number, stand: string): [Offen, (g: QueueGruppe) => void] {
  const [gemerkt, setGemerkt] = useState<Gemerkt>(() => {
    try {
      return leseGemerkt(JSON.parse(localStorage.getItem(OFFEN_KEY(childId)) ?? "{}"));
    } catch {
      return {};
    }
  });
  const offen: Offen = {
    heute: gemerkt.heute ?? false,
    woche: gemerkt.woche ?? false,
    lust: gemerkt.lust ?? false,
    ueberfaellig: gemerkt.ueberfaellig !== undefined && gemerkt.ueberfaelligStand === stand ? gemerkt.ueberfaellig : stand !== "",
  };
  function umschalten(g: QueueGruppe) {
    const neu: Gemerkt = { ...gemerkt, [g]: !offen[g], ...(g === "ueberfaellig" ? { ueberfaelligStand: stand } : {}) };
    setGemerkt(neu);
    try {
      localStorage.setItem(OFFEN_KEY(childId), JSON.stringify(neu));
    } catch {
      // Privater Modus: der Zustand gilt dann nur bis zum Neuladen.
    }
  }
  return [offen, umschalten];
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
  // B-1205: die Bonusrunde trägt den Grund des Planers; eine Pflicht und alles andere kennen keinen.
  const details = [e.subjectName || null, menge, e.cardsOverdue ? t("queue.cardsLate") : null, frist, e.reason || null,
    e.kind === "prep" ? t("queue.prepHint") : null]
    .filter(Boolean).join(" · ");
  // Kür sieht nicht aus wie Pflicht (Entscheidung 6): ohne Preis steht „freiwillig“ daneben – an allem ohne Pflicht und an
  // jeder Kartenzeile, denn die gibt es nur, wo keine Pflicht mehr offen ist (B-1414).
  const preis = e.penaltyCoins > 0 ? t("pfad.penalty", { count: e.penaltyCoins }) : null;
  const freiwillig = !preis && (!e.duty || e.kind === "cards") ? t("queue.voluntary") : null;
  const inhalt = (
    <>
      <span className="queue-icon" aria-hidden="true">{ICON[e.kind as QueueArt]}</span>
      {/* B-1418: der Preis unter dem Titel statt daneben – daneben brach ein Titel bei 375 px drei- bis vierfach um. */}
      <span className="queue-text">
        <b>{e.title}</b>
        {details && <span className="sub">{details}</span>}
        {preis
          ? <span className="pill red queue-preis">{preis}</span>
          : freiwillig && <span className="pill cyan queue-preis">{freiwillig}</span>}
      </span>
    </>
  );

  // B-2301: das Aufwärmen führt in den zustandslosen Lauf ohne Münzen – kein Knoten, keine Pflicht.
  if (e.kind === "prep" && e.exerciseId != null) {
    return (
      <Link to={`/sohn/warm-up/${e.exerciseId}`} className="queue-eintrag"
        aria-label={[e.title, details, freiwillig].filter(Boolean).join(", ")}>
        {inhalt}
      </Link>
    );
  }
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
