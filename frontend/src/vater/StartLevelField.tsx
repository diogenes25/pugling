import { useId } from "react";
import { api } from "../lib/api";
import { FieldLabel } from "../components/InfoHint";
import { ListenAusfall } from "../components/ListenAusfall";
import { useAsync } from "../lib/useAsync";
import type { BuildPath, ExerciseDetail, ExerciseSummary, Paged } from "../lib/types";
import { BUILD_LEVELS } from "./BuildPathField";
import { formatDate } from "../lib/datum";

/** Die Stufe der Ziel-Übung selbst (`Exercise.BuildLevelTarget` des Servers). */
export const BUILD_LEVEL_TARGET = 3;

/**
 * Die Start-Stufen, die eine Position auf dieser Übung haben kann (B-841, B-704 Entscheidung 1): leer, wenn die Übung
 * keine Vorstufen hat – dann gibt es kein Feld. Sonst „ohne Aufbau-Weg“ (die Position spielt das Ziel wie bisher), jede
 * Stufe, auf der eine Vorstufe liegt, und die Ziel-Stufe. Der Server nimmt genau diese an (eine Stufe ohne Vorstufe lehnt
 * er mit `validation_error` ab). Eigene Funktion, damit die Regel ohne nachgebautes Formular prüfbar ist.
 */
export function startLevelOptions(unitExercises: readonly ExerciseSummary[], targetId: number) {
  const levels = [...new Set(unitExercises
    .filter((e) => e.buildTargetExerciseId === targetId && e.buildLevel != null && e.buildLevel < BUILD_LEVEL_TARGET)
    .map((e) => e.buildLevel!))].sort((a, b) => a - b);
  if (levels.length === 0) return [];
  // Beschriftet nach dem Platz auf dem Weg, wie Zeile, Report und das Band des Kindes ihn zeigen („Stufe 1 von 2“) – der
  // Wert bleibt die Stufe des Katalogs (1, 2, Ziel 3), die der Server erwartet. Zwei Skalen unter einem Wort lasen sich
  // sonst als Widerspruch: „3 · Ziel-Übung“ im Feld, „Stufe 2 von 2“ in der Zeile.
  const of = levels.length + 1;
  const art = (l: number) => BUILD_LEVELS.find((b) => b.value === l)?.label.replace(/^\d+ · /, "") ?? "";
  return [
    { value: "" as const, label: "ohne Aufbau-Weg (Ziel-Übung direkt)" },
    ...levels.map((l, i) => ({ value: l, label: `Stufe ${i + 1} von ${of} · ${art(l)}` })),
    { value: BUILD_LEVEL_TARGET, label: `Stufe ${of} von ${of} · Ziel-Übung` },
  ];
}

/**
 * Das Feld „Start-Stufe“ im Positionsformular (B-841): erscheint nur, wenn die gewählte Übung Vorstufen hat. Die
 * Vorstufen liegen in derselben Unit (B-700), darum genügt deren Liste.
 */
export function StartLevelField({ exercise, value, onChange, disabled, ohneWeg = true }: {
  exercise: Pick<ExerciseSummary, "id" | "seriesUnitId">;
  value: number | "";
  onChange: (next: number | "") => void;
  disabled: boolean;
  /** Mit „ohne Aufbau-Weg“ als Wahl (neue Position); beim Ändern einer gestuften Position nicht – der Server kennt kein Zurück (B-882). */
  ohneWeg?: boolean;
}) {
  const uid = useId();
  // Eine Unit trägt selten mehr als ein paar Dutzend Übungen; 500 ist die Obergrenze des Servers.
  const unit = useAsync<Paged<ExerciseSummary>>(
    () => api.searchExercises({ seriesUnitId: exercise.seriesUnitId, take: 500 }), [exercise.seriesUnitId]);
  // Die Zeilen müssen zur Unit der gewählten Übung gehören – im Ladefenster eines Wechsels stünden sonst die der vorigen.
  const rows = unit.data?.items.filter((e) => e.seriesUnitId === exercise.seriesUnitId) ?? [];
  const options = startLevelOptions(rows, exercise.id).filter((o) => ohneWeg || o.value !== "");

  if (unit.error) {
    return <ListenAusfall was="Die Vorstufen dieser Übung" fehler={unit.error} laedt={unit.loading} onRetry={unit.reload}
      schluessel={exercise.seriesUnitId} />;
  }
  if (options.length === 0) return null;
  return (
    <div className="field" style={{ maxWidth: 260 }}>
      <FieldLabel htmlFor={`${uid}-start`} topic="startBuildLevel">Start-Stufe</FieldLabel>
      <select id={`${uid}-start`} value={value} disabled={disabled}
        onChange={(e) => onChange(e.target.value === "" ? "" : Number(e.target.value))}>
        {options.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
      </select>
    </div>
  );
}

/**
 * Die Stufe, die beim Speichern einer bestehenden Position mitgeschickt wird (B-3201): nur eine **geänderte** – dieselbe
 * Stufe noch einmal zu senden, ließe einen wartenden Aufstieg sofort gelten (B-882), und das soll nur „Jetzt spielen“ tun.
 */
export function geaenderteStufe(aktuell: number | null | undefined, gewaehlt: number | ""): number | undefined {
  return gewaehlt === "" || gewaehlt === aktuell ? undefined : gewaehlt;
}

/**
 * Das Feld „Stufe“ im Bearbeiten-Formular einer gestuften Position (B-3201): die Zeile kennt die Unit ihrer Übung nicht,
 * darum wird die Übung nachgeladen. Ohne „ohne Aufbau-Weg“ – die Position zurückzustellen kennt der Server nicht.
 */
export function StufeAendernField({ exerciseId, value, onChange, disabled }: {
  exerciseId: number; value: number | ""; onChange: (next: number | "") => void; disabled: boolean;
}) {
  const detail = useAsync<ExerciseDetail>(() => api.getExercise(exerciseId), [exerciseId]);
  if (detail.error) {
    return <ListenAusfall was="Die Stufen dieser Übung" fehler={detail.error} laedt={detail.loading} onRetry={detail.reload}
      schluessel={exerciseId} />;
  }
  // Im Ladefenster eines Wechsels stünde sonst die Unit der vorigen Übung da.
  if (!detail.data || detail.stale || detail.data.id !== exerciseId) return null;
  return <StartLevelField exercise={{ id: exerciseId, seriesUnitId: detail.data.seriesUnitId }} value={value}
    onChange={onChange} disabled={disabled} ohneWeg={false} />;
}

/**
 * Die Stufe einer gestuften Position für den Vater (B-841, B-704 Entscheidung 4): „Stufe 1 von 3 · gerade: Wörter
 * erkennen“, auf der Ziel-Stufe ohne den Zusatz – dort spielt das Kind die Übung der Position selbst.
 */
export function aufbauStufeText(b: BuildPath): string {
  const stufe = `Stufe ${b.level} von ${b.of}`;
  return b.level < b.of ? `${stufe} · gerade: ${b.playedTitle}` : stufe;
}

/** Der wartende Aufstieg einer gestuften Position (B-882): „höhere Stufe ab 16.07.“ – gespielt wird sie ab diesem Lerntag. */
export function aufstiegWartetText(from: string): string {
  return `höhere Stufe ab ${formatDate(from)}`;
}
