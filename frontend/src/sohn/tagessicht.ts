import type { PositionStatus, QueueEntry } from "../lib/types";
import { hatPflicht, istTagespflicht } from "./pfad";

/*
 * Die Kind-Tagessicht auf der Startseite (B-606): die Pflichten aller aktiven Pläne aus `student/children/{id}/today`,
 * nach Fach gegliedert. Der Server liefert die Positionen Plan für Plan in seiner Reihenfolge; hier wird nur gruppiert,
 * nicht neu gerechnet – ob die Pflicht erfüllt und die Truhe offen ist, sagt der Server.
 */

/** Die Positionen eines Fachs, in der Reihenfolge des Servers. */
export interface FachGruppe {
  /** Fachname, wie der Server ihn meldet; leer, wenn die Übung keinem Fach zugeordnet ist. */
  fach: string;
  positions: PositionStatus[];
}

/**
 * Gruppiert die Positionen nach Fach (`subjectName`). Die Fächer stehen in der Reihenfolge ihres ersten Auftretens,
 * die Positionen darin in der Reihenfolge des Servers – zwei Pläne desselben Fachs landen in einer Gruppe, jede Position
 * behält ihre `planId` und führt damit in den Weg ihres eigenen Plans.
 */
export function nachFach(positions: readonly PositionStatus[]): FachGruppe[] {
  const gruppen = new Map<string, FachGruppe>();
  for (const pos of positions) {
    const fach = pos.subjectName ?? "";
    let gruppe = gruppen.get(fach);
    if (!gruppe) gruppen.set(fach, gruppe = { fach, positions: [] });
    gruppe.positions.push(pos);
  }
  return [...gruppen.values()];
}

/** Stand eines Fachs für seinen Reiter: Tages- und Wochenziele, die offenen Ziel-Münzen und ob die Pflicht geschafft ist. */
export interface FachStand {
  heute: { met: number; total: number };
  woche: { met: number; total: number };
  /** Münzen, die die noch offenen Ziele bringen (`pointsGoalMet`) – was der Reiter verspricht, zahlt der Server beim Erfüllen. */
  offeneMuenzen: number;
  /** Alle Ziele dieses Fachs mit Takt sind erfüllt (ohne Ziele: `false` – es gibt nichts zu feiern). */
  geschafft: boolean;
  /** Positionen mit Takt, in der Reihenfolge des Servers – der Pflicht-Pfad. */
  pflicht: PositionStatus[];
  /** Positionen ohne Takt – die Zusatzübungen. */
  zusatz: PositionStatus[];
}

/**
 * Der Stand eines Fachs für den aufklappbaren Reiter der Startseite: dieselbe Regel wie der Server für „Ziele heute“
 * (`istTagespflicht` spiegelt `PositionProgressService.IsDailyDuty`, die Nacharbeit zählt zu heute), nur auf ein Fach
 * beschränkt. Die letzte Kopie der Regel im Client – je Fach liefert der Server noch keine Zahlen (in B-1636 bewusst
 * zurückgestellt); ändert sich die Regel dort, muss sie hier mit. Ob ein Ziel erfüllt ist, sagt `goalMet` vom Server.
 */
export function fachStand(positions: readonly PositionStatus[]): FachStand {
  const pflicht = positions.filter(hatPflicht);
  const zaehle = (ziele: PositionStatus[]) => ({ met: ziele.filter((p) => p.goalMet).length, total: ziele.length });
  return {
    heute: zaehle(pflicht.filter((p) => istTagespflicht(p.cadence))),
    woche: zaehle(pflicht.filter((p) => p.cadence === "Weekly")),
    offeneMuenzen: pflicht.filter((p) => !p.goalMet).reduce((s, p) => s + p.pointsGoalMet, 0),
    geschafft: pflicht.length > 0 && pflicht.every((p) => p.goalMet),
    pflicht,
    zusatz: positions.filter((p) => !hatPflicht(p)),
  };
}

/*
 * Die Warteschlange (B-220): was heute, diese Woche und schon überfällig ist, aus `student/children/{id}/queue`. Gruppe,
 * Reihenfolge und Preis stehen fest, wenn sie ankommen – hier wird nur gefiltert und beschriftet, nicht sortiert.
 */

/** Die Eintragsarten, die die Startseite kennt. Der Vertrag hält `kind` offen: eine neue Art kommt ohne Vertragsbruch. */
export const QUEUE_ARTEN = ["duty", "cards", "mission", "objective", "bonus", "prep"] as const;
export type QueueArt = (typeof QUEUE_ARTEN)[number];

const istBekannt = (kind: string): kind is QueueArt => (QUEUE_ARTEN as readonly string[]).includes(kind);

/** Nur die Einträge bekannter Art, in der Reihenfolge des Servers – eine unbekannte Art wird still übersprungen. */
export function bekannteEintraege(entries: readonly QueueEntry[]): QueueEntry[] {
  return entries.filter((e) => istBekannt(e.kind));
}

export type QueueGruppe = "heute" | "woche" | "ueberfaellig" | "lust";

/** Was die Zeile über die Frist sagt; `null`, wenn die Gruppe schon alles sagt (überfällige Karten). */
export type QueueFrist =
  | { art: "heute" } | { art: "sonntag" } | { art: "datum"; datum: string }
  | { art: "erledigt" } | { art: "ohne" } | { art: "warFaellig"; datum: string };

/**
 * Die Frist eines Eintrags aus seinem `dueBy` und dem Tag des Servers (`day`): heute; eine Wochenpflicht „bis Sonntag“ (ihr
 * `dueBy` ist der Sonntag der Woche, Entscheidung 2); sonst bis zu einem Datum. Ohne Datum heißt eine Pflicht „bis erledigt“
 * (Nacharbeit), alles andere „ohne Frist“. Den Wochentag rechnet der Client nicht selbst aus – das Datum formatiert
 * `arcadeDatum` (B-447). Unter „überfällig“ nennt ein Ziel den Tag,
 * an dem es fällig war; überfällige Karten brauchen keine Frist mehr.
 */
export function queueFrist(e: QueueEntry, day: string, gruppe: QueueGruppe): QueueFrist | null {
  if (gruppe === "lust") return null;
  if (gruppe === "ueberfaellig") return e.kind === "objective" && e.dueBy ? { art: "warFaellig", datum: e.dueBy } : null;
  if (!e.dueBy) return e.kind === "duty" ? { art: "erledigt" } : { art: "ohne" };
  if (e.dueBy === day) return { art: "heute" };
  return e.kind === "duty" && e.cadence === "Weekly" ? { art: "sonntag" } : { art: "datum", datum: e.dueBy };
}
