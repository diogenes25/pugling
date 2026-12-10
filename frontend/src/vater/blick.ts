import { formatDate } from "../lib/datum";
import type { ChildGlance, GlanceTrack } from "../lib/types";

/*
 * Die drei Zeilen je Kind auf der Vater-Startseite als Text: auf Kurs?, Hausaufgaben?, nächste Klassenarbeit? Reine
 * Funktionen, damit die Wortwahl ohne Rendern prüfbar ist. Die Zahlen kommen fertig vom Server (`children/at-a-glance`).
 */

/** Ampel je Lage: grün auf Kurs, gelb ein Tag verpasst, rot mehr; ohne Pflicht neutral. */
export const AMPEL: Record<GlanceTrack, { symbol: string; ton: "gruen" | "gelb" | "rot" | "neutral" }> = {
  OnTrack: { symbol: "🟢", ton: "gruen" },
  Slipping: { symbol: "🟡", ton: "gelb" },
  Behind: { symbol: "🔴", ton: "rot" },
  NoDuty: { symbol: "⚪", ton: "neutral" },
};

/** Die Ziele eines Tages, aufgeteilt vom Server: `total` ist die Summe, heute und Woche sind ihre Teile. */
export type ZielZahlen = { total: number; dailyTotal: number; dailyMet: number; weeklyTotal: number; weeklyMet: number };

/**
 * Die Ziele des Tages, getrennt nach heute und Woche – mit denselben Zahlen, die der Sohn auf seiner Startseite liest (B-1636).
 * Vorher stand die Summe als „Tagesziel 0 von 15“, der Sohn sah 0/11 heute und 0/4 diese Woche. Ein Teil ohne Ziel fällt weg.
 * Startseite und Kind-Hub (B-1640) lesen beide diese eine Regel.
 */
export function zieleText(z: ZielZahlen): string {
  if (z.total === 0) return "Ziele –";
  const teile: string[] = [];
  if (z.dailyTotal > 0) teile.push(`heute ${z.dailyMet}/${z.dailyTotal}`);
  if (z.weeklyTotal > 0) teile.push(`Woche ${z.weeklyMet}/${z.weeklyTotal}`);
  return `Ziele ${teile.join(" · ")}`;
}

/**
 * Die Kurs-Zeile: „Auf Kurs · 6 von 6 Tagen geschafft", „2 von 6 Tagen verpasst · 75 % der Ziele" oder „Keine Pflicht".
 * Die Pflicht ist alles oder nichts – erst der Anteil der Ziele zeigt, ob eine verpasste Woche knapp war.
 */
export function kursText(duty: ChildGlance["duty"]): string {
  if (duty.track === "NoDuty") return "Keine Pflicht";
  // Ohne abgeschlossenen Pflichttag (Plan erst heute begonnen) gibt es keine Woche zu nennen.
  if (duty.dutyDaysLastWeek === 0) return "Auf Kurs";
  const tage = `von ${duty.dutyDaysLastWeek} ${duty.dutyDaysLastWeek === 1 ? "Tag" : "Tagen"}`;
  if (duty.missedDaysLastWeek === 0) return `Auf Kurs · ${duty.dutyDaysLastWeek} ${tage} geschafft`;
  const kopf = `${duty.missedDaysLastWeek} ${tage} verpasst`;
  if (duty.goalsTotalLastWeek === 0) return kopf;
  // Geschütztes Leerzeichen: „27 %" bricht am Handy sonst zwischen Zahl und Zeichen um.
  return `${kopf} · ${Math.round((100 * duty.goalsMetLastWeek) / duty.goalsTotalLastWeek)}\u00a0% der Ziele`;
}

/** Die Hausaufgaben in einer Zeile; nur was nicht null ist, „nichts offen", wenn gar nichts ansteht. */
export function hausaufgabenText(hw: ChildGlance["homework"]): string {
  const teile: string[] = [];
  if (hw.missed > 0) teile.push(`${hw.missed} versäumt`);
  if (hw.open > 0) teile.push(`${hw.open} offen`);
  if (hw.doneToday > 0) teile.push(`${hw.doneToday} heute erledigt`);
  if (hw.awaitingReview > 0) teile.push(`${hw.awaitingReview} zum Abnehmen`);
  return teile.length === 0 ? "nichts offen" : teile.join(" · ");
}

/** Versäumte Hausaufgaben sind das Warnsignal der Zeile – eine offene von heute ist es noch nicht. */
export const hausaufgabenWarnung = (hw: ChildGlance["homework"]): boolean => hw.missed > 0;

const WOCHENTAG = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"];

/** „heute", „morgen" oder „in 5 Tagen", dazu Wochentag und Datum: „morgen, Do 04.12.2026". */
export function terminText(scheduledDate: string, daysUntil: number): string {
  // Ein DateOnly „2026-12-04" als Kalendertag lesen, nicht als UTC-Mitternacht – sonst kippt der Wochentag westlich von UTC.
  const [y, m, d] = scheduledDate.split("-").map(Number);
  const tag = WOCHENTAG[new Date(y, m - 1, d).getDay()];
  const wann = daysUntil === 0 ? "heute" : daysUntil === 1 ? "morgen" : `in ${daysUntil} Tagen`;
  return `${wann}, ${tag} ${formatDate(scheduledDate)}`;
}

/** Die nächste Klassenarbeit in einer Zeile, oder `null`, wenn keine geplant ist. */
export function klassenarbeitText(test: ChildGlance["nextClassTest"]): string | null {
  if (!test) return null;
  const teile = [test.title, terminText(test.scheduledDate, test.daysUntil)];
  if (test.totalItems != null && test.secureItems != null) teile.push(`${test.secureItems} von ${test.totalItems} Wörtern sicher`);
  return teile.join(" · ");
}
