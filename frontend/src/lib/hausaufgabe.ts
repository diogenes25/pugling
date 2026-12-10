import type { Homework } from "./types";

/** So lang darf der Ersatz aus dem Text werden – ein Knopfname, kein Absatz. */
const MAX = 40;

/**
 * Wie eine Hausaufgabe in Knopfnamen heißt: ihr Fach, sonst die erste Zeile ihres Texts (B-761). Ein WebUntis-Import ohne
 * passendes Pugling-Fach schreibt dort den Fachnamen der Schule („Mathematik:“, `SchoolHomeworkImportService.Compose`) –
 * sonst hießen alle fachlosen Hausaufgaben eines Tages gleich. `null`, wenn auch der Text nichts hergibt.
 */
export function hausaufgabeName(h: Pick<Homework, "subjectName" | "text">): string | null {
  if (h.subjectName) return h.subjectName;
  const zeile = h.text.split("\n").map((z) => z.trim()).find((z) => z.length > 0)?.replace(/:$/, "").trim();
  if (!zeile) return null;
  return zeile.length > MAX ? `${zeile.slice(0, MAX).trimEnd()}…` : zeile;
}
