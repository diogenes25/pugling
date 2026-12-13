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
  const tag = WOCHENTAG[kalendertag(scheduledDate).getDay()];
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

/** Kalendertag „2026-11-28" als lokales Datum – nicht als UTC-Mitternacht, sonst kippt der Wochentag westlich von UTC. */
export function kalendertag(iso: string): Date {
  const [y, m, d] = iso.split("-").map(Number);
  return new Date(y, m - 1, d);
}

/** Ausgang des letzten Pflichttags (B-748): Symbol, Ton und Wort – die Farbe ist nie die einzige Auskunft. */
export const TAGESAUSGANG: Record<ChildGlance["lastDutyDay"]["outcome"], { symbol: string; ton: "gruen" | "rot" | "neutral"; text: string }> = {
  Done: { symbol: "✓", ton: "gruen", text: "Tagesmission geschafft" },
  Missed: { symbol: "✗", ton: "rot", text: "Tagesmission verpasst" },
  Pause: { symbol: "–", ton: "neutral", text: "Pause, keine Pflicht" },
};

/**
 * Der letzte Pflichttag vor heute (B-748 Entscheidung 1): „Gestern (Sa 28.11.): Tagesmission geschafft“ oder, wenn ein
 * freier Sonntag dazwischen liegt, „Sa 28.11.: Tagesmission verpasst“. Pause und fehlender Plan lesen sich neutral, nie als
 * verpasst. `heute` ist das Datum der Glance-Antwort, nicht die Uhr des Geräts.
 */
export function letzterTagText(tag: ChildGlance["lastDutyDay"], heute: string): string {
  const datum = kalendertag(tag.date);
  const kurz = `${WOCHENTAG[datum.getDay()]} ${String(datum.getDate()).padStart(2, "0")}.${String(datum.getMonth() + 1).padStart(2, "0")}.`;
  const gestern = Math.round((kalendertag(heute).getTime() - datum.getTime()) / 86_400_000) === 1;
  return `${gestern ? `Gestern (${kurz})` : kurz}: ${TAGESAUSGANG[tag.outcome].text}`;
}

/**
 * Lernstand auf der Karte (B-748 Entscheidung 6): die Notenstufe des maßgeblichen Fachs, ohne Stufe ehrlich „noch keine“.
 * Hat die nächste Arbeit eine erwartete Note, ist sie genau diese Stufe (Entscheidung 3) – dann steht die Chance hier mit
 * ihrem Wort, statt dieselbe Zahl eine Zeile tiefer ein zweites Mal zu nennen: „Notenstufe Englisch: 5 · nächste Arbeit
 * gefährdet“. Die Zeile selbst ist die Quelle.
 */
export function lernstandText(level: ChildGlance["level"], test: ChildGlance["nextClassTest"]): string {
  if (!level) return "Notenstufe: noch keine Einschätzung";
  const stand = `Notenstufe ${level.subjectName}: ${level.level}`;
  return test?.outlook ? `${stand} · nächste Arbeit ${AUSSICHT[test.outlook].wort}` : stand;
}

/** Die Ampel der erwarteten Note (B-748 Entscheidung 3) – Form und Wort neben der Farbe. */
export const AUSSICHT: Record<NonNullable<NonNullable<ChildGlance["nextClassTest"]>["outlook"]>, { symbol: string; ton: "gruen" | "gelb" | "rot"; wort: string }> = {
  Good: { symbol: "●", ton: "gruen", wort: "gut" },
  Shaky: { symbol: "▲", ton: "gelb", wort: "wackelig" },
  AtRisk: { symbol: "■", ton: "rot", wort: "gefährdet" },
};

/**
 * Der Zusatz „noch keine Einschätzung“ an der Arbeitszeile (B-748 AK 5, B-1851): nur, wenn die Notenstufen-Zeile eine Stufe zeigt,
 * die Arbeit aber keine Einschätzung hat. Das ist eine Arbeit ohne Fach (`subjectId` leer), deren Stufe aus einem anderen Fach kommt.
 * Ohne Stufe sagt die Notenstufen-Zeile „noch keine Einschätzung“ schon, ein zweites Mal wäre Lärm. Keine Prozentzahl: kein
 * Modell dahinter ist geeicht.
 */
export function chanceText(test: NonNullable<ChildGlance["nextClassTest"]>, level: ChildGlance["level"]): string | null {
  return level != null && (test.expectedGrade == null || test.outlook == null) ? "noch keine Einschätzung" : null;
}

/**
 * Was heute noch droht (B-592): „offen · heute droht −5 Münzen · bis Sonntag −4“, oder `null`, wenn nichts droht. Die Woche
 * nennt der Server erst ab Freitag; eine 0 dort ist keine Drohung.
 */
export function drohtText(duty: ChildGlance["duty"]): string | null {
  const woche = duty.penaltyCoinsThisWeek ?? 0;
  if (duty.penaltyCoinsToday <= 0 && woche <= 0) return null;
  const teile = ["offen"];
  if (duty.penaltyCoinsToday > 0) teile.push(`heute droht −${duty.penaltyCoinsToday} Münzen`);
  if (woche > 0) teile.push(duty.penaltyCoinsToday > 0 ? `bis Sonntag −${woche}` : `bis Sonntag droht −${woche} Münzen`);
  return teile.join(" · ");
}
