import { useId, useState } from "react";
import { FormelVorschau, vorschauFuer } from "../components/FormelVorschau";
import { InfoHint } from "../components/InfoHint";
import { RepeatedTextFields, nonEmpty } from "../components/RepeatedTextFields";
import { RepeatedPairFields, nonEmptyPairs, type Pair } from "../components/RepeatedPairFields";
import type { HelpTopic } from "../lib/fieldHelp";
import { LANGUAGES } from "../lib/languages";
import { DEFAULT_GAP_LANGS, GapDecodingEditor, gapDecodingSentence, gapSolutions, type GapLangs, type GapPair } from "./GapDecodingEditor";
import { normalizeAnswer } from "../lib/answerNormalize";
import type { ArithmeticOperation, ExerciseTypeKey, QuadraticPattern } from "../lib/types";

/*
 * Die typ-spezifische Inhalts-Maschinerie einer Übung – geteilt zwischen Anlegen (VaterExercises) und
 * Bearbeiten (ExerciseEditModal). Sie liegt hier, weil beide Richtungen zueinander passen müssen:
 * `buildTypeConfig` schreibt die Config, `configToEditorState` liest sie zurück. Divergierten die zwei,
 * würde Bearbeiten Inhalte still verlieren.
 *
 * Anzeigename und Routen-Segment stehen NICHT hier, sondern im Typ-Manifest des Servers
 * (`lib/exerciseTypes.ts`) – sie sind seine Sache, nicht die des Editors.
 *
 * Zwei Typen fehlen bewusst in `CONTENT_EDITABLE`: Vokabeln (Wortpaare sind eine eigene Item-Ebene mit
 * stabilen Ids) und Birkenbihl (Sätze/Wörter tragen identitätsstiftende Ids).
 */

// eslint-disable-next-line @typescript-eslint/no-explicit-any
export type Row = Record<string, any>;

/*
 * B-74: `Row`/`Row[]` stay the public signature of every function below (and of `ConfigEditor`/
 * `RowField`/`RowRepeatedField`) - a full discriminated union would need `type`/`rows`/`extra` bundled
 * into one state object in the two callers (`VaterExerciseCreate.tsx`, `ExerciseEditModal.tsx`), which
 * today hold them as three separate `useState`s. Without that bundling a union is structurally
 * compatible with `Record<string, any>` and therefore wouldn't catch anything at the caller.
 *
 * What IS won here: inside `emptyRow`/`emptyExtra` each literal is checked with `satisfies` against the
 * real shape, and inside `buildTypeConfig`/`configToEditorState` each `case` casts once to the matching
 * interface below - from that point on, `tsc` catches a renamed or mistyped field in that branch. Not
 * every type needs its own `…Extra` interface: several fall through to `default: return {}` and stay
 * untyped, since there's nothing there to check against.
 */
interface VocabularyRow { front: string; back: string; hint: string }
/** `articleRequired` (B-421): die Übung trainiert den Artikel – ohne den Haken zählt „Stadt" für „die Stadt". */
interface VocabularyExtra { direction: string; sourceLang: string; targetLang: string; articleRequired: boolean }

/** B-1551: `steps` ist der Rechenweg der Aufgabe; leer = keiner (das Kind bekommt sie dann sofort getippt). */
interface ArithmeticRow { prompt: string; answer: string; tolerance: string; steps: string }
/** B-710: nur die Koeffizienten von a·x² + b·x + c = 0 und die Toleranz – die Lösungsmenge rechnet der Server. */
interface QuadraticEquationRow { a: string; b: string; c: string; tolerance: string }
/** B-5103: die Muster, für die der Server täglich frische Gleichungen zieht – neben (oder statt) fester Gleichungen. */
interface QuadraticEquationExtra { patterns: QuadraticPattern[] }
interface ArithmeticDrillExtra {
  operations: ArithmeticOperation[]; minOperand: string; maxOperand: string; problemCount: string;
  allowNegativeResults: boolean; divisionMustBeWhole: boolean; seed: string;
}

/** `decoding` (B-650): die Wort-für-Wort-Zeile des Satzes der Lücke; `null` heißt „keine“. */
interface ClozeRow {
  index: number; answer: string; alternatives: string[]; vocabKey: string | null; form: string; distractors: string[]; prompt: string;
  decoding: GapPair[] | null;
}
interface ClozeExtra { text: string; wordBank: string[]; cueDistractors: string[] }

interface MatchingRow { left: string; right: string }
interface MatchingExtra { instruction: string }

interface ListRow { value: string; alternatives: string[] }
interface ListExtra { instruction: string; ordered: boolean }

/** Shared by Reading and Listening - both ask a comprehension question the same way. */
interface QuestionRow { prompt: string; answer: string; choices: string[] }
interface ReadingExtra { text: string }
interface ListeningExtra { audioUrl: string; transcript: string }

interface EssayRow { criterion: string; maxScore: string }
interface EssayExtra { prompt: string; minWords: string; maxWords: string }

interface GrammarRow { prompt: string; answer: string; ruleHint: string }
interface GrammarExtra { instruction: string }

interface TranslationRow {
  source: string; target: string; alternatives: string[]; vocabularyId: number | null; explanation: string;
  /** Only present once loaded back from a saved config - see `configToEditorState`. */
  origSource?: string; origTarget?: string;
  /** The language pair the binding was loaded under (B-396) - a pair change unbinds like a text change. */
  origSourceLang?: string; origTargetLang?: string;
}
interface TranslationExtra { sourceLang: string; targetLang: string }

interface BirkenbihlRow { text: string; naturalTranslation: string; decoding: Pair[] }
interface BirkenbihlExtra { learningLang: string; nativeLang: string }

/** Reihenfolge im Typ-Pulldown: erst die alltäglichen, dann die selteneren. */
export const AUTHORABLE_TYPES: ExerciseTypeKey[] = [
  "Vocabulary", "Cloze", "Matching", "List", "Grammar", "Translation",
  "Reading", "Listening", "Essay", "Arithmetic", "ArithmeticDrill", "QuadraticEquation", "Birkenbihl",
];

/** Hat diese UI einen Editor für den Typ? `Exercise.type` ist zur Laufzeit ein beliebiger `string`. */
export function isKnownType(type: string): type is ExerciseTypeKey {
  return (AUTHORABLE_TYPES as string[]).includes(type);
}

/**
 * Typen, deren Inhalt diese UI **verlustfrei** hin- und zurückschreiben kann.
 *
 * `Vocabulary` fehlt, weil seine Wortpaare als eigene `ExerciseItem`-Ebene mit stabilen Ids liegen (der
 * Lernstand des Kindes hängt daran) – die werden einzeln gepflegt. `Birkenbihl` fehlt, weil `sentenceId`,
 * `wordId` und `vocabularyId` den Austausch-Endpunkt und die Store-Bindung adressieren: der Zeilen-Editor
 * kennt nur den Text „Wort:wörtlich" und könnte diese Ids nach einer Änderung keinem Wort mehr zuordnen.
 */
const CONTENT_EDITABLE: ExerciseTypeKey[] = [
  "Cloze", "Matching", "List", "Grammar", "Translation",
  "Reading", "Listening", "Essay", "Arithmetic", "ArithmeticDrill", "QuadraticEquation",
];
export const isContentEditable = (type: ExerciseTypeKey): boolean => CONTENT_EDITABLE.includes(type);

/** Typen ohne Zeilenliste: ihr Inhalt sind reine Einstellungen. */
const ROWLESS: ExerciseTypeKey[] = ["ArithmeticDrill"];

/**
 * Typen mit einer „Standard-Abfrageform“ im Creator-Formular (B-599): Vokabeln und Lückentext. Die Stufen selbst kommen
 * aus dem Server-Manifest (`types.stages`), nicht aus einer Liste hier – die frühere Handkopie für Vokabeln lief dem
 * Server zweimal davon (Review B-05).
 */
export const hasDefaultStage = (type: string): boolean => type === "Vocabulary" || type === "Cloze";

/**
 * Auswahl der Standard-Abfrageform: „Standard“ (leer = die Vorgabe des Typs) und die Stufen des Manifests. Leer bleibt die
 * Liste, solange das Manifest lädt oder sein Abruf scheiterte – dann steht nur „Standard“ da, keine geratene Stufe. Ein
 * gespeicherter Wert, den die Liste (noch) nicht kennt, bleibt als „Stufe n“ sichtbar: sonst zeigte das Feld „Standard“,
 * während die Übung etwas anderes gespeichert hat.
 */
export function DefaultStageSelect({ id, stages, value, onChange }: {
  id?: string;
  stages: readonly { value: number; label: string }[];
  value: number | "";
  onChange: (stage: number | "") => void;
}) {
  return (
    <select id={id} aria-label={id ? undefined : "Standard-Abfrageform"} value={value}
      onChange={(e) => onChange(e.target.value === "" ? "" : Number(e.target.value))}>
      <option value="">Standard (Vorgabe des Typs)</option>
      {value !== "" && !stages.some((s) => s.value === value) && <option value={value}>Stufe {value}</option>}
      {stages.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
    </select>
  );
}

/** Reihenfolge = Reihenfolge der Karten beim Kind (und des Leitner-Stands je Muster); der Server sortiert gleich. */
export const QUADRATIC_PATTERNS: { value: QuadraticPattern; label: string; example: string }[] = [
  { value: "PureSquare", label: "Reinquadratisch", example: "x² = e" },
  { value: "MissingAbsolute", label: "Ohne absolutes Glied", example: "x² − d·x = 0" },
  { value: "Vieta", label: "Ganzzahlig (Vieta)", example: "x² + p·x + q = 0" },
  { value: "PqFormula", label: "pq-Formel mit Halben", example: "x² + 1,5x − 1 = 0" },
  { value: "NoSolution", label: "Keine Lösung", example: "x² + 4 = 0" },
];

/** Die unberührte Anfangszeile des Editors – neben gewählten Mustern ist sie keine Gleichung, sondern leer. */
const isPristineEquation = (r: QuadraticEquationRow) =>
  decimalText(r.a) === "1" && decimalText(r.b) === "" && decimalText(r.c) === "";

export const ARITHMETIC_OPERATIONS: { value: ArithmeticOperation; label: string }[] = [
  { value: "Addition", label: "+ Addition" },
  { value: "Subtraction", label: "− Subtraktion" },
  { value: "Multiplication", label: "× Multiplikation" },
  { value: "Division", label: "÷ Division" },
];

/**
 * Eine geladene Liste als Zeilen-Wert. Der Editor führt sie seit B-69 als **Liste**, nicht mehr als
 * kommagetrennten Text – ein Wert, der selbst ein Komma enthält, wurde sonst beim Senden zerrissen.
 */
const strList = (l: unknown): string[] => (Array.isArray(l) ? l.map((x) => String(x ?? "")) : []);

/** Wie der Server vergleicht – seit B-598 in `lib/`, weil die Lernkarte der Arcade dieselbe Regel braucht. */
export { normalizeAnswer };

/**
 * Auswahl gefüllt, aber die Lösung steht nicht darin. Seit B-490 hängt der Server die Antwort dann als letzten Knopf
 * an – lösbar bleibt die Frage, aber die Stelle ist immer dieselbe und die Schreibweise die der Antwort, nicht die einer
 * ähnlichen Möglichkeit („York" neben der Antwort „in York" wird falsch gewertet). Darum bleibt der Hinweis; eine Sperre
 * ist er nicht: eine halbfertige Übung darf man speichern (die Auswahl selbst ist optional).
 */
export const choicesMissAnswer = (r: Row): boolean => {
  const choices = strList(r.choices).map(normalizeAnswer).filter((c) => c !== "");
  const answer = normalizeAnswer(String(r.answer ?? ""));
  return choices.length > 0 && answer !== "" && !choices.includes(answer);
};

const numOr = (v: unknown, fallback: number): number => (v === "" || v == null ? fallback : Number(v));
const numOrNull = (v: unknown): number | null => (v === "" || v == null ? null : Number(v));

/** Ein Dezimalkomma liest der Editor wie einen Punkt (B-639 gilt auch für den Vater): „0,5" ist 0.5, nicht NaN. */
export const decimalText = (v: unknown): string => String(v ?? "").trim().replace(",", ".");

/**
 * Die Gleichung, wie sie der Vater gerade eingibt – nur als Lesehilfe neben den Feldern. Die Karte des Kindes baut der
 * Server (`QuadraticEquationSolver.Prompt`); hier steht dieselbe Normalform ohne LaTeX.
 */
export function equationPreview(r: QuadraticEquationRow): string {
  const term = (value: number, variable: string, first: boolean): string => {
    if (!value) return "";
    const sign = value < 0 ? (first ? "−" : " − ") : first ? "" : " + ";
    const magnitude = Math.abs(value);
    const digits = magnitude === 1 && variable ? "" : String(magnitude).replace(".", ",");
    return sign + digits + variable;
  };
  const [a, b, c] = [r.a, r.b, r.c].map((v) => Number(decimalText(v)) || 0);
  const left = term(a, "x²", true) + term(b, "x", !a) + term(c, "", !a && !b);
  return `${left || "0"} = 0`;
}

/** Leere Anfangszeile je Typ (die Felder, die der jeweilige Editor bearbeitet). */
export function emptyRow(type: ExerciseTypeKey): Row {
  switch (type) {
    case "Vocabulary": return { front: "", back: "", hint: "" } satisfies VocabularyRow;
    case "Arithmetic": return { prompt: "", answer: "", tolerance: "0", steps: "" } satisfies ArithmeticRow;
    case "ArithmeticDrill": return {};
    case "QuadraticEquation": return { a: "1", b: "", c: "", tolerance: "0.01" } satisfies QuadraticEquationRow;
    case "Cloze": return { index: 1, answer: "", alternatives: [], vocabKey: null, form: "", distractors: [], prompt: "", decoding: null } satisfies ClozeRow;
    case "Matching": return { left: "", right: "" } satisfies MatchingRow;
    case "List": return { value: "", alternatives: [] } satisfies ListRow;
    case "Birkenbihl": return { text: "", decoding: [], naturalTranslation: "" } satisfies BirkenbihlRow;
    case "Reading":
    case "Listening": return { prompt: "", choices: [], answer: "" } satisfies QuestionRow;
    case "Essay": return { criterion: "", maxScore: "5" } satisfies EssayRow;
    case "Grammar": return { prompt: "", answer: "", ruleHint: "" } satisfies GrammarRow;
    case "Translation": return { source: "", target: "", alternatives: [], vocabularyId: null, explanation: "" } satisfies TranslationRow;
  }
}

/** Anfangs-Extrafelder je Typ (Richtung, Trägertext, Regeln …). */
export function emptyExtra(type: ExerciseTypeKey): Row {
  switch (type) {
    case "Vocabulary": return { direction: "front-to-back", sourceLang: "en", targetLang: "de", articleRequired: false } satisfies VocabularyExtra;
    // Partial on purpose: `instruction` has no meaningful initial value, it arrives once the Vater types it.
    case "List": return { ordered: false } satisfies Partial<ListExtra>;
    case "QuadraticEquation": return { patterns: [] } satisfies QuadraticEquationExtra;
    case "Translation": return { sourceLang: "en", targetLang: "de" } satisfies TranslationExtra;
    // Vorbelegt wie Übersetzung: eine neue Birkenbihl-Übung trägt von Anfang an zwei gültige Codes (B-17).
    case "Birkenbihl": return { learningLang: "en", nativeLang: "de" } satisfies BirkenbihlExtra;
    case "Essay": return { prompt: "", minWords: "", maxWords: "" } satisfies EssayExtra;
    case "Listening": return { audioUrl: "", transcript: "" } satisfies ListeningExtra;
    case "ArithmeticDrill": return {
      operations: ["Addition"], minOperand: "1", maxOperand: "10", problemCount: "10",
      allowNegativeResults: false, divisionMustBeWhole: true, seed: "",
    } satisfies ArithmeticDrillExtra;
    default: return {};
  }
}

/** Zeigt dieser Typ überhaupt eine Zeilenliste? */
export const hasRows = (type: ExerciseTypeKey): boolean => !ROWLESS.includes(type);

/**
 * Baut die typ-spezifische Config aus Zeilen/Extrafeldern (Form entspricht den Backend-*Config-Klassen).
 *
 * Bei Vokabeln kommt `base` zum Tragen: beim **Bearbeiten** wird die geladene Config übernommen und nur die
 * Einstellung geändert. Entscheidend ist, dass dabei **keine** `items`/`refs` mitgehen – ein reiner
 * Einstellungs-PUT lässt die per `/items` gepflegte Wortmenge (und damit den Lernstand) unangetastet.
 */
export function buildTypeConfig(
  type: ExerciseTypeKey, rows: Row[], extra: Row,
  opts: { vocabRefs?: { vocabularyId: number }[]; base?: Record<string, unknown> } = {},
): unknown {
  switch (type) {
    case "Vocabulary": {
      const cfg = extra as VocabularyExtra;
      const direction = cfg.direction || "front-to-back";
      // Das Sprachpaar gehört in die Config, nicht nur in die Auswahl-Oberfläche: der Server braucht es,
      // um später inline ergänzte Wörter im Store anzulegen (und es hält fremdsprachige Treffer heraus).
      const langs = { sourceLang: cfg.sourceLang || null, targetLang: cfg.targetLang || null };
      return opts.vocabRefs
        ? { ...langs, direction, articleRequired: cfg.articleRequired === true, refs: opts.vocabRefs.map((r) => ({ vocabularyId: r.vocabularyId })) }
        : { ...(opts.base ?? {}), direction, items: [], refs: null };
    }
    case "Arithmetic": {
      const items = rows as ArithmeticRow[];
      return { problems: items.map((r) => ({
        prompt: r.prompt, answer: Number(r.answer), tolerance: Number(r.tolerance) || 0,
        // Leer heißt „kein Rechenweg“ – als `null`, damit eine Zeile aus Leerzeichen keine leere Einführungskarte verspricht.
        steps: r.steps?.trim() ? r.steps : null,
      })) };
    }
    case "QuadraticEquation": {
      const patterns = (extra as Partial<QuadraticEquationExtra>).patterns ?? [];
      // Mit Mustern ist die unberührte Anfangszeile keine Gleichung (B-5103), sonst gäbe es ein ungewolltes x² = 0.
      const items = (rows as QuadraticEquationRow[]).filter((r) => patterns.length === 0 || !isPristineEquation(r));
      // Leere Felder sind 0 (ein fehlendes Glied der Gleichung); die Toleranz fällt leer auf die Vorgabe 0,01 zurück.
      return { equations: items.map((r) => ({
        a: numOr(decimalText(r.a), 0), b: numOr(decimalText(r.b), 0), c: numOr(decimalText(r.c), 0),
        tolerance: numOr(decimalText(r.tolerance), 0.01),
      })), ...(patterns.length > 0 ? { patterns } : {}) };
    }
    case "ArithmeticDrill": {
      const cfg = extra as ArithmeticDrillExtra;
      // Gespeichert werden nur die REGELN; die Aufgaben erzeugt der Server je Durchlauf.
      return {
        operations: cfg.operations ?? ["Addition"],
        minOperand: numOr(cfg.minOperand, 1),
        maxOperand: numOr(cfg.maxOperand, 10),
        problemCount: numOr(cfg.problemCount, 10),
        allowNegativeResults: !!cfg.allowNegativeResults,
        divisionMustBeWhole: !!cfg.divisionMustBeWhole,
        // Fester Seed = reproduzierbare Aufgaben; leer = echter Zufall je Durchlauf.
        seed: numOrNull(cfg.seed),
      };
    }
    case "Cloze": {
      const items = rows as ClozeRow[];
      const cfg = extra as ClozeExtra;
      return { text: cfg.text ?? "", wordBank: nonEmpty(strList(cfg.wordBank)),
        cueDistractors: nonEmpty(strList(cfg.cueDistractors)),
        // `vocabKey` unverändert durchreichen: ist er gesetzt, kommt die Lösung aus dem Vokabel-Store und
        // folgt dessen Pflege. Ein Weglassen machte aus der Store-Lücke stillschweigend eine Inline-Lücke.
        gaps: items.map((r) => ({ index: Number(r.index), answer: r.answer,
          alternatives: nonEmpty(strList(r.alternatives)), vocabKey: r.vocabKey ?? null,
          // B-524: die Satzform („patients“) schlägt die Grundform des Speichers; leer heißt „keine“.
          form: r.form?.trim() ? r.form.trim() : null,
          // B-599: eigene falsche Vorschläge der Lücke für die Auswahl je Lücke; leer heißt „die anderen Lücken“.
          distractors: nonEmpty(strList(r.distractors)),
          // B-633: die deutsche Vorgabe der Lücke (der Satz oder das Wort aus dem Test); leer heißt „keine“.
          prompt: r.prompt?.trim() ? r.prompt.trim() : null,
          // B-650: die Wort-für-Wort-Zeile; Ids und Links setzt der Server, eine leere Liste ist „keine“.
          decoding: r.decoding?.length
            ? r.decoding.map((p) => ({ wordId: 0, learningWord: p.learningWord, gloss: p.gloss ?? null, vocabularyId: p.vocabularyId ?? null }))
            : null })) };
    }
    case "Matching": {
      const items = rows as MatchingRow[];
      const cfg = extra as MatchingExtra;
      return { instruction: cfg.instruction?.trim() || null, pairs: items.map((r) => ({ left: r.left, right: r.right })) };
    }
    case "List": {
      const items = rows as ListRow[];
      const cfg = extra as ListExtra;
      return { instruction: cfg.instruction?.trim() || null, ordered: !!cfg.ordered,
        items: items.map((r) => ({ value: r.value, alternatives: nonEmpty(strList(r.alternatives)) })) };
    }
    case "Reading": {
      const cfg = extra as ReadingExtra;
      return { text: cfg.text ?? "", questions: (rows as QuestionRow[]).map(toQuestion) };
    }
    case "Listening": {
      const cfg = extra as ListeningExtra;
      return {
        audioUrl: cfg.audioUrl ?? "",
        transcript: cfg.transcript?.trim() || null,
        questions: (rows as QuestionRow[]).map(toQuestion),
      };
    }
    case "Essay": {
      const items = rows as EssayRow[];
      const cfg = extra as EssayExtra;
      return {
        prompt: cfg.prompt ?? "",
        minWords: numOrNull(cfg.minWords),
        maxWords: numOrNull(cfg.maxWords),
        // Ohne Kriterien lieber `null` als eine leere Liste – so bleibt „keine Rubrik" erkennbar.
        rubric: items.some((r) => r.criterion?.trim())
          ? items.filter((r) => r.criterion?.trim())
            .map((r) => ({ criterion: r.criterion.trim(), maxScore: numOr(r.maxScore, 1) }))
          : null,
      };
    }
    case "Grammar": {
      const items = rows as GrammarRow[];
      const cfg = extra as GrammarExtra;
      return {
        instruction: cfg.instruction?.trim() || null,
        tasks: items.map((r) => ({ prompt: r.prompt, answer: r.answer, ruleHint: r.ruleHint?.trim() || null })),
      };
    }
    case "Translation": {
      const items = rows as TranslationRow[];
      const cfg = extra as TranslationExtra;
      return {
        sourceLang: cfg.sourceLang || "", targetLang: cfg.targetLang || "",
        items: items.map((r) => ({
          source: r.source, target: r.target, alternatives: nonEmpty(strList(r.alternatives)),
          explanation: r.explanation?.trim() || null,
          /*
           * Die Store-Bindung nur behalten, solange Text UND Sprachpaar unverändert sind. Wurde eins davon
           * bearbeitet, meint das Paar ein anderes Wort – dann muss der Server neu auflösen (er legt es an
           * bzw. findet es), sonst zeigte die Übung auf die Vokabel des alten Wortlauts bzw. Sprachpaars (B-396).
           */
          vocabularyId: r.source === r.origSource && r.target === r.origTarget
            && (cfg.sourceLang || "") === r.origSourceLang && (cfg.targetLang || "") === r.origTargetLang
            ? r.vocabularyId ?? null : null,
        })),
      };
    }
    case "Birkenbihl": {
      const items = rows as BirkenbihlRow[];
      const cfg = extra as BirkenbihlExtra;
      // Feldnamen müssen zu BirkenbihlSentence/WordPair passen (learningSentence, decoding[{learningWord, gloss}]);
      // sentenceId/wordId lässt der Server beim Speichern vergeben (NormalizeConfig).
      return { learningLang: cfg.learningLang ?? "", nativeLang: cfg.nativeLang ?? "",
        sentences: items.map((r) => ({ learningSentence: r.text, naturalTranslation: r.naturalTranslation,
          // Dekodierung als eigene Paar-Zeilen (Wort, Glosse) eingegeben - kein Trennzeichen-Split mehr,
          // ein Komma oder Doppelpunkt in Wort/Glosse zerriss den Eintrag vorher lautlos (B-72).
          decoding: nonEmptyPairs(r.decoding ?? []) })) };
    }
  }
}

/** Verständnisfrage: leere Auswahl heißt Freitext-Antwort, gefüllte heißt Multiple-Choice. */
const toQuestion = (r: QuestionRow) => ({
  prompt: r.prompt, answer: r.answer, choices: nonEmpty(strList(r.choices)) ?? null,
});

const fromQuestion = (q: Row): QuestionRow => ({
  prompt: q.prompt ?? "", answer: q.answer ?? "", choices: strList(q.choices),
});

/**
 * Die Rückrichtung: eine geladene Config in den Editor-Zustand übersetzen. Die Gegenprobe zu
 * {@link buildTypeConfig} – jedes Feld, das dort geschrieben wird, muss hier zurückgelesen werden.
 *
 * Nur für Typen aus {@link isKnownType} aufrufen; für alles andere gibt es einen leeren Zustand statt
 * `undefined` (der Typ kommt als `string` von der API, das Compiler-Versprechen der Union gilt hier nicht).
 */
export function configToEditorState(type: ExerciseTypeKey, config: unknown): { rows: Row[]; extra: Row } {
  if (!isKnownType(type)) return { rows: [], extra: {} };
  const c = (config ?? {}) as Record<string, Row[] | Row | string | boolean | undefined>;
  const list = (v: unknown): Row[] => (Array.isArray(v) ? (v as Row[]) : []);
  const str = (v: unknown): string => (typeof v === "string" ? v : "");
  const num = (v: unknown): string => (v == null ? "" : String(v));
  const fallback = (rows: Row[], extra: Row) => ({ rows: rows.length > 0 ? rows : [emptyRow(type)], extra });

  switch (type) {
    case "Vocabulary":
      // Die Wortpaare liegen in der Item-Tabelle, nicht hier – der Editor zeigt nur die Einstellungen.
      return { rows: [], extra: {
        direction: str(c.direction) || "front-to-back",
        sourceLang: str(c.sourceLang), targetLang: str(c.targetLang),
        // Gelesen, nicht gesetzt: ein gespeicherter Haken käme sonst als „aus" zurück (B-441).
        articleRequired: c.articleRequired === true,
      } satisfies VocabularyExtra };
    case "Arithmetic":
      return fallback(
        list(c.problems).map((p): ArithmeticRow => ({
          prompt: p.prompt ?? "", answer: num(p.answer), tolerance: num(p.tolerance ?? 0), steps: str(p.steps),
        })),
        {});
    case "QuadraticEquation": {
      const rows = list(c.equations).map((e): QuadraticEquationRow => ({
        a: num(e.a), b: num(e.b), c: num(e.c), tolerance: num(e.tolerance ?? 0.01),
      }));
      const extra = { patterns: list(c.patterns) as unknown as QuadraticPattern[] } satisfies QuadraticEquationExtra;
      // Eine reine Muster-Übung lädt ohne Zeile: eine unberührte Anfangszeile käme nach dem Abwählen aller Muster als
      // ungewolltes x² = 0 zurück (Review B-5103).
      return extra.patterns.length > 0 ? { rows, extra } : fallback(rows, extra);
    }
    case "ArithmeticDrill":
      return { rows: [], extra: {
        operations: (list(c.operations) as unknown as ArithmeticOperation[]).length > 0
          ? (c.operations as unknown as ArithmeticOperation[]) : ["Addition"],
        minOperand: num(c.minOperand ?? 1), maxOperand: num(c.maxOperand ?? 10),
        problemCount: num(c.problemCount ?? 10),
        allowNegativeResults: !!c.allowNegativeResults,
        divisionMustBeWhole: c.divisionMustBeWhole !== false,
        seed: num(c.seed),
      } satisfies ArithmeticDrillExtra };
    case "Cloze":
      return fallback(
        // `vocabKey` wird nicht bearbeitet, aber mitgeführt (siehe buildTypeConfig).
        list(c.gaps).map((g): ClozeRow => ({ index: g.index ?? 1, answer: g.answer ?? "",
          alternatives: strList(g.alternatives), vocabKey: g.vocabKey ?? null, form: g.form ?? "",
          distractors: strList(g.distractors), prompt: g.prompt ?? "",
          decoding: Array.isArray(g.decoding) && g.decoding.length
            ? g.decoding.map((p: Row): GapPair => ({ learningWord: str(p.learningWord), gloss: p.gloss ?? null, vocabularyId: p.vocabularyId ?? null }))
            : null })),
        { text: str(c.text), wordBank: strList(c.wordBank), cueDistractors: strList(c.cueDistractors) } satisfies ClozeExtra);
    case "Matching":
      return fallback(
        list(c.pairs).map((p): MatchingRow => ({ left: p.left ?? "", right: p.right ?? "" })),
        { instruction: str(c.instruction) } satisfies MatchingExtra);
    case "List":
      return fallback(
        list(c.items).map((i): ListRow => ({ value: i.value ?? "", alternatives: strList(i.alternatives) })),
        { instruction: str(c.instruction), ordered: !!c.ordered } satisfies ListExtra);
    case "Reading":
      return fallback(list(c.questions).map(fromQuestion), { text: str(c.text) } satisfies ReadingExtra);
    case "Listening":
      return fallback(list(c.questions).map(fromQuestion),
        { audioUrl: str(c.audioUrl), transcript: str(c.transcript) } satisfies ListeningExtra);
    case "Essay":
      return fallback(
        list(c.rubric).map((r): EssayRow => ({ criterion: r.criterion ?? "", maxScore: num(r.maxScore ?? 5) })),
        { prompt: str(c.prompt), minWords: num(c.minWords), maxWords: num(c.maxWords) } satisfies EssayExtra);
    case "Grammar":
      return fallback(
        list(c.tasks).map((t): GrammarRow => ({ prompt: t.prompt ?? "", answer: t.answer ?? "", ruleHint: t.ruleHint ?? "" })),
        { instruction: str(c.instruction) } satisfies GrammarExtra);
    case "Translation":
      return fallback(
        // origSource/origTarget und das Sprachpaar merken sich den geladenen Stand: nur solange er steht,
        // darf die Store-Bindung (vocabularyId) mitwandern.
        list(c.items).map((i): TranslationRow => ({
          source: i.source ?? "", target: i.target ?? "", alternatives: strList(i.alternatives),
          vocabularyId: i.vocabularyId ?? null, explanation: i.explanation ?? "", origSource: i.source ?? "", origTarget: i.target ?? "",
          origSourceLang: str(c.sourceLang) || "en", origTargetLang: str(c.targetLang) || "de",
        })),
        { sourceLang: str(c.sourceLang) || "en", targetLang: str(c.targetLang) || "de" } satisfies TranslationExtra);
    case "Birkenbihl":
      return fallback(
        list(c.sentences).map((s): BirkenbihlRow => ({
          text: s.learningSentence ?? "",
          naturalTranslation: s.naturalTranslation ?? "",
          decoding: list(s.decoding).map((w) => ({ word: w.learningWord ?? "", gloss: w.gloss ?? "" })),
        })),
        { learningLang: str(c.learningLang), nativeLang: str(c.nativeLang) } satisfies BirkenbihlExtra);
  }
}

interface EditorProps {
  type: ExerciseTypeKey;
  rows: Row[];
  extra: Row;
  setExtra: (updater: (e: Row) => Row) => void;
  patchRow: (i: number, patch: Row) => void;
  addRow: () => void;
  removeRow: (i: number) => void;
}

/** Beschriftung des „+ Zeile"-Knopfs – „+ Zeile" sagt bei einer Verständnisfrage zu wenig. */
const ROW_LABEL: Partial<Record<ExerciseTypeKey, string>> = {
  Reading: "+ Frage", Listening: "+ Frage", Essay: "+ Kriterium",
  Grammar: "+ Aufgabe", Translation: "+ Satz", Cloze: "+ Lücke",
  Matching: "+ Paar", List: "+ Eintrag", Arithmetic: "+ Aufgabe", Birkenbihl: "+ Satz",
  QuadraticEquation: "+ Gleichung",
};

/**
 * Auswahl aus `LANGUAGES`. Steht ein Code im Bestand, den die Liste nicht kennt (von Hand angelegte Alt-Übung),
 * zeigt die Auswahl „– bitte wählen –" statt still die erste Sprache: sonst sähe der Vater „Deutsch" und
 * speicherte den alten Wert.
 */
function LanguageSelect({ id, label, value, onChange }: {
  id: string; label: string; value: string | undefined; onChange: (code: string) => void;
}) {
  const known = LANGUAGES.some((l) => l.code === value);
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <select id={id} value={known ? value : ""} onChange={(e) => onChange(e.target.value)}>
        {!known && <option value="" disabled>– bitte wählen –</option>}
        {LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.flag} {l.label}</option>)}
      </select>
    </div>
  );
}

/**
 * B-597: Die Richtung steuert nur noch das Erkennen (Kennenlernen, Selbsteinschätzung, Auswahl). Wo das Kind schreibt,
 * schreibt es immer das Fremdwort – der Hinweis steht darum fest am Feld, nicht in einem Popover.
 */
export function RecognitionField({ value, onChange }: { value: string | undefined; onChange: (direction: string) => void }) {
  const hintId = useId();
  const selectId = useId();
  return (
    <div className="field" style={{ maxWidth: 280 }}>
      <label htmlFor={selectId}>Erkennen</label>
      <select id={selectId} aria-describedby={hintId} value={value ?? "front-to-back"}
        onChange={(e) => onChange(e.target.value)}>
        <option value="front-to-back">Fremdwort → Deutsch</option>
        <option value="back-to-front">Deutsch → Fremdwort</option>
        <option value="both">beides</option>
      </select>
      <span id={hintId} className="muted" style={{ fontSize: 13 }}>Geschrieben wird immer das Fremdwort.</span>
    </div>
  );
}

/** Zeilen-Editor für alle Typen außer Vokabeln (die haben ihre eigene Item-Ebene). */
export function ConfigEditor({ type, rows, extra, setExtra, patchRow, addRow, removeRow }: EditorProps) {
  const ex = (patch: Row) => setExtra((e) => ({ ...e, ...patch }));
  // Name der Kästchen-Gruppe „Rechenarten" (B-236).
  const operationsId = useId();
  const patternsId = useId();
  // B-1543: the four free-standing preview lines describe their field, as `RowField` does - a keyboard user hears them.
  const clozeTextId = useId();
  const clozePreviewId = useId();
  const instructionPreviewId = useId();
  const readingPreviewId = useId();
  const essayPreviewId = useId();
  // Once per exercise: a gap editor is rebuilt on every change of its gap number and must not take the choice with it.
  const [gapLangs, setGapLangs] = useState<GapLangs>(DEFAULT_GAP_LANGS);
  return (
    <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
      {/* Extra-Felder je Typ */}
      {type === "Vocabulary" && (
        <RecognitionField value={extra.direction} onChange={(direction) => ex({ direction })} />
      )}
      {type === "Cloze" && (
        <>
          <div className="field"><label htmlFor={clozeTextId}>Text (Lücken als {"{{1}}"}, {"{{2}}"} …)</label>
            <input id={clozeTextId} value={extra.text ?? ""} onChange={(e) => ex({ text: e.target.value })}
              aria-describedby={vorschauFuer(extra.text, clozePreviewId)} placeholder="Je {{1}} du pain à la {{2}}." />
            <FormelVorschau text={extra.text} id={clozePreviewId} luecken /></div>
          <div className="field"><span className="label-row group-label">Wortpool <span className="muted">(optional)</span></span>
            <RepeatedTextFields label="Wort" placeholder="achète"
              values={Array.isArray(extra.wordBank) ? extra.wordBank : []}
              onChange={(v) => ex({ wordBank: v })} /></div>
          {/* B-524: Ablenker im deutschen Wortkasten (Stufe „Wortkasten + Freitext“). Die Bedeutungen der Lücken
              kommen aus dem Vokabel-Store; hier stehen nur die zusätzlichen, die keine Lücke lösen. */}
          <div className="field"><span className="label-row group-label">Ablenker im Wortkasten <span className="muted">(optional)</span>
            <InfoHint topic="cueDistractors" /></span>
            <RepeatedTextFields label="Ablenker" placeholder="rassistisch"
              values={Array.isArray(extra.cueDistractors) ? extra.cueDistractors : []}
              onChange={(v) => ex({ cueDistractors: v })} /></div>
        </>
      )}
      {(type === "Matching" || type === "List" || type === "Grammar") && (
        // Bei der Liste ist die Anweisung Pflicht, und das steht am Feld: sie ist der einzige Text, den die Karte
        // trägt – alle Einträge teilen sich einen Prompt (B-77/E7). Der Server weist es ohnehin ab; ohne das Wort
        // hier liefe der Vater erst nach sechzehn getippten Einträgen in eine englische Serverantwort.
        <div className="field"><label>Anweisung{type === "List" ? "" : " (optional)"}</label>
          <input aria-label="Anweisung" value={extra.instruction ?? ""} onChange={(e) => ex({ instruction: e.target.value })}
            aria-describedby={vorschauFuer(extra.instruction, instructionPreviewId)}
            placeholder={type === "Grammar" ? "Setze ins Passiv." : type === "List" ? "Nenne alle …" : "Ordne zu."} />
          <FormelVorschau text={extra.instruction} id={instructionPreviewId} /></div>
      )}
      {type === "List" && (
        <label className="checkline"><input type="checkbox" checked={!!extra.ordered} onChange={(e) => ex({ ordered: e.target.checked })} /> Reihenfolge zählt</label>
      )}
      {type === "Reading" && (
        <div className="field">
          <label htmlFor="cfg-reading-text">Lesetext</label>
          <textarea id="cfg-reading-text" rows={6} value={extra.text ?? ""} onChange={(e) => ex({ text: e.target.value })}
            aria-describedby={vorschauFuer(extra.text, readingPreviewId)}
            placeholder="Der Text, den das Kind liest. Die Fragen darunter beziehen sich darauf." />
          <FormelVorschau text={extra.text} id={readingPreviewId} />
        </div>
      )}
      {type === "Listening" && (
        <>
          <div className="field">
            <label htmlFor="cfg-audio">Audio-URL</label>
            <input id="cfg-audio" value={extra.audioUrl ?? ""} onChange={(e) => ex({ audioUrl: e.target.value })}
              placeholder="https://… (mp3/ogg)" />
            <span className="sub">Die Datei wird direkt abgespielt – sie muss öffentlich erreichbar sein.</span>
          </div>
          <div className="field">
            <label htmlFor="cfg-transcript">Transkript <span className="muted">(optional)</span></label>
            <textarea id="cfg-transcript" rows={4} value={extra.transcript ?? ""} onChange={(e) => ex({ transcript: e.target.value })}
              placeholder="Wortlaut des Hörtexts – hilft dir beim Prüfen, das Kind sieht ihn nicht." />
          </div>
        </>
      )}
      {type === "Essay" && (
        <>
          <div className="field">
            <label htmlFor="cfg-prompt">Schreibauftrag</label>
            <textarea id="cfg-prompt" rows={4} value={extra.prompt ?? ""} onChange={(e) => ex({ prompt: e.target.value })}
              aria-describedby={vorschauFuer(extra.prompt, essayPreviewId)}
              placeholder="Schreibe einen Brief an deinen Austauschpartner über deine Hobbys." />
            <FormelVorschau text={extra.prompt} id={essayPreviewId} />
          </div>
          <div className="row" style={{ gap: 10, alignItems: "flex-end", flexWrap: "wrap" }}>
            <div className="field" style={{ maxWidth: 150 }}>
              <label htmlFor="cfg-minwords">Mindestens Wörter</label>
              <input id="cfg-minwords" type="number" min={0} placeholder="frei" value={extra.minWords ?? ""}
                onChange={(e) => ex({ minWords: e.target.value })} />
            </div>
            <div className="field" style={{ maxWidth: 150 }}>
              <label htmlFor="cfg-maxwords">Höchstens Wörter</label>
              <input id="cfg-maxwords" type="number" min={0} placeholder="frei" value={extra.maxWords ?? ""}
                onChange={(e) => ex({ maxWords: e.target.value })} />
            </div>
          </div>
          <p className="sub" style={{ margin: 0 }}>
            Ein Aufsatz wird <strong>nicht automatisch bewertet</strong> – er lässt sich darum auch nicht
            durchspielen. Die Kriterien unten sind deine Notizen zum Korrigieren (optional).
          </p>
        </>
      )}
      {type === "Translation" && (
        <div className="row" style={{ gap: 10, alignItems: "flex-end", flexWrap: "wrap" }}>
          <div className="field" style={{ maxWidth: 180 }}>
            <label htmlFor="cfg-tr-src">Ausgangssprache</label>
            <select id="cfg-tr-src" value={extra.sourceLang ?? "en"} onChange={(e) => ex({ sourceLang: e.target.value })}>
              {LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.flag} {l.label}</option>)}
            </select>
          </div>
          <div className="field" style={{ maxWidth: 180 }}>
            <label htmlFor="cfg-tr-tgt">Zielsprache</label>
            <select id="cfg-tr-tgt" value={extra.targetLang ?? "de"} onChange={(e) => ex({ targetLang: e.target.value })}>
              {LANGUAGES.map((l) => <option key={l.code} value={l.code}>{l.flag} {l.label}</option>)}
            </select>
          </div>
          <p className="sub" style={{ flex: 1, minWidth: 240, margin: 0 }}>
            Jedes Satzpaar landet im <strong>Vokabel-Store</strong> und bleibt dort verknüpft – deshalb sind
            die Sprachcodes Pflicht.
          </p>
        </div>
      )}
      {type === "QuadraticEquation" && (
        <div className="field" role="group" aria-labelledby={patternsId}>
          <label id={patternsId}>Muster mit täglich neuen Zahlen</label>
          <div className="row" style={{ gap: 14, flexWrap: "wrap" }}>
            {QUADRATIC_PATTERNS.map((p) => {
              const cur = (extra.patterns as QuadraticPattern[] | undefined) ?? [];
              const on = cur.includes(p.value);
              return (
                <label key={p.value} className="checkline">
                  <input type="checkbox" checked={on}
                    onChange={() => ex({ patterns: on ? cur.filter((x) => x !== p.value) : [...cur, p.value] })} /> {p.label} <span className="sub">({p.example})</span>
                </label>
              );
            })}
          </div>
          <span className="sub">
            Jedes Muster ist eine eigene Karte; der Server zieht dafür jeden Tag neue, glatte Zahlen – gemerkt wird das
            Verfahren, nicht die Aufgabe. Feste Gleichungen darunter bleiben daneben bestehen.
          </span>
        </div>
      )}
      {type === "ArithmeticDrill" && (
        <>
          <div className="field" role="group" aria-labelledby={operationsId}>
            <label id={operationsId}>Rechenarten</label>
            <div className="row" style={{ gap: 14, flexWrap: "wrap" }}>
              {ARITHMETIC_OPERATIONS.map((o) => {
                const on = ((extra.operations as ArithmeticOperation[] | undefined) ?? []).includes(o.value);
                return (
                  <label key={o.value} className="checkline">
                    <input type="checkbox" checked={on} onChange={() => {
                      const cur = (extra.operations as ArithmeticOperation[] | undefined) ?? [];
                      ex({ operations: on ? cur.filter((x) => x !== o.value) : [...cur, o.value] });
                    }} /> {o.label}
                  </label>
                );
              })}
            </div>
            <span className="sub">
              Im Drill-Durchlauf wählt der Server je Aufgabe zufällig eine der Arten. In einem Plan ist jede Art eine eigene
              Karte mit täglich neuen Zahlen – der Lernstand hängt an der Rechenart.
            </span>
          </div>
          <div className="row" style={{ gap: 10, alignItems: "flex-end", flexWrap: "wrap" }}>
            <div className="field" style={{ maxWidth: 130 }}>
              <label htmlFor="cfg-min">Zahlen von</label>
              <input id="cfg-min" type="number" value={extra.minOperand ?? "1"} onChange={(e) => ex({ minOperand: e.target.value })} />
            </div>
            <div className="field" style={{ maxWidth: 130 }}>
              <label htmlFor="cfg-max">bis</label>
              <input id="cfg-max" type="number" value={extra.maxOperand ?? "10"} onChange={(e) => ex({ maxOperand: e.target.value })} />
            </div>
            <div className="field" style={{ maxWidth: 150 }}>
              <label htmlFor="cfg-count">Aufgaben je Durchlauf</label>
              <input id="cfg-count" type="number" min={1} value={extra.problemCount ?? "10"} onChange={(e) => ex({ problemCount: e.target.value })} />
            </div>
            <div className="field" style={{ maxWidth: 150 }}>
              <label htmlFor="cfg-seed">Fester Seed <span className="muted">(optional)</span></label>
              <input id="cfg-seed" type="number" placeholder="Zufall" value={extra.seed ?? ""} onChange={(e) => ex({ seed: e.target.value })} />
            </div>
          </div>
          <div className="row" style={{ gap: 16, flexWrap: "wrap" }}>
            <label className="checkline">
              <input type="checkbox" checked={!!extra.allowNegativeResults}
                onChange={(e) => ex({ allowNegativeResults: e.target.checked })} /> negative Ergebnisse erlauben
            </label>
            <label className="checkline">
              <input type="checkbox" checked={extra.divisionMustBeWhole !== false}
                onChange={(e) => ex({ divisionMustBeWhole: e.target.checked })} /> Division muss aufgehen
            </label>
          </div>
          <p className="sub" style={{ margin: 0 }}>
            Gespeichert werden nur diese <strong>Regeln</strong> – die Aufgaben erzeugt der Server bei jedem
            Durchlauf neu. Ein fester Seed macht sie reproduzierbar (gleiche Aufgaben für Geschwister).
          </p>
        </>
      )}
      {/* Dieselbe geschlossene Sprachliste wie überall sonst (B-17): die Dekodierung vergleicht die Codes exakt
          mit dem Vokabel-Store, ein frei getipptes „Englisch" fände dort nie ein Wort. */}
      {type === "Birkenbihl" && (
        <div className="form-grid">
          <LanguageSelect id="cfg-bb-learn" label="Lernsprache" value={extra.learningLang} onChange={(v) => ex({ learningLang: v })} />
          <LanguageSelect id="cfg-bb-native" label="Muttersprache" value={extra.nativeLang} onChange={(v) => ex({ nativeLang: v })} />
        </div>
      )}

      {/* Zeilen */}
      {hasRows(type) && rows.map((r, i) => (
        <div key={i} className="row" style={{ gap: 6, alignItems: "flex-end", flexWrap: "wrap" }}>
          {type === "Vocabulary" && <>
            <RowField label="Vorderseite" value={r.front} onChange={(v) => patchRow(i, { front: v })} />
            <RowField label="Rückseite" value={r.back} onChange={(v) => patchRow(i, { back: v })} />
            <RowField label="Hinweis" value={r.hint} onChange={(v) => patchRow(i, { hint: v })} optional topic="vocabularyHint" />
          </>}
          {type === "Arithmetic" && <>
            <RowField label="Aufgabe" value={r.prompt} onChange={(v) => patchRow(i, { prompt: v })} placeholder="7 × 6" />
            <RowField label="Lösung" value={r.answer} onChange={(v) => patchRow(i, { answer: v })} type="number" width={90} />
            <RowField label="Toleranz" value={r.tolerance} onChange={(v) => patchRow(i, { tolerance: v })} type="number" width={90} optional />
            {/* B-1551: der Rechenweg – Einführungskarte beim ersten Kontakt und nach einer falschen Antwort, nie im Test. */}
            <RowField label="Rechenweg" value={r.steps} onChange={(v) => patchRow(i, { steps: v })} optional mehrzeilig
              placeholder={"3² = 9\n2 · 9 = 18"} topic={i === 0 ? "arithmeticSteps" : undefined} />
          </>}
          {type === "QuadraticEquation" && <>
            {/* B-710: der Vater tippt nur die Koeffizienten; die Lösungsmenge rechnet der Server. */}
            <RowField label="a (vor x²)" value={r.a} onChange={(v) => patchRow(i, { a: v })} inputMode="decimal" width={90} />
            <RowField label="b (vor x)" value={r.b} onChange={(v) => patchRow(i, { b: v })} inputMode="decimal" width={90} />
            <RowField label="c" value={r.c} onChange={(v) => patchRow(i, { c: v })} inputMode="decimal" width={90} />
            <RowField label="Toleranz" value={r.tolerance} onChange={(v) => patchRow(i, { tolerance: v })} inputMode="decimal" width={90} optional />
            <span className="sub" style={{ alignSelf: "center" }}>{equationPreview(r as QuadraticEquationRow)}</span>
          </>}
          {type === "Cloze" && <>
            <RowField label="Lücke-Nr." value={r.index} onChange={(v) => patchRow(i, { index: v })} type="number" width={80} />
            {/* B-633: die Aufgabe, wie sie im Test stand – steht beim Kind offen über dem Text. */}
            <RowField label="Deutsche Vorgabe" value={r.prompt ?? ""} onChange={(v) => patchRow(i, { prompt: v })}
              placeholder="Richtung Osten" optional topic={i === 0 ? "gapPrompt" : undefined} />
            {/* Mit Speicherverweis kommt die Lösung aus dem Vokabel-Store; dann zählt nur die Satzform, falls der
                Satz eine gebeugte Form verlangt (B-524). Ohne Verweis ist die Lösung selbst schon die Satzform. */}
            {r.vocabKey
              ? <div className="field" style={{ flex: "none", minWidth: 120 }}>
                  <span className="label-row">Aus dem Speicher</span><code>{r.vocabKey}</code>
                </div>
              : <RowField label="Lösung" value={r.answer} onChange={(v) => patchRow(i, { answer: v })} />}
            {/* Die Satzform schlägt jede andere Lösung – darum sichtbar, sobald es einen Speicherverweis gibt ODER
                sie schon gesetzt ist; sonst änderte der Vater die „Lösung“, und die Satzform gewönne still. */}
            {(r.vocabKey || r.form) &&
              <RowField label="Satzform" value={r.form} onChange={(v) => patchRow(i, { form: v })} placeholder="patients"
                optional topic="sentenceForm" />}
            <RowRepeatedField label="Auch richtig" values={r.alternatives} scope={`Zeile ${i + 1}`}
              placeholder="zählt auch als richtig" optional topic={i === 0 ? "alsoCorrect" : undefined}
              onChange={(v) => patchRow(i, { alternatives: v })} />
            {/* B-599: falsche Vorschläge nur für diese Lücke („don't she“ neben „doesn't she“). */}
            <RowRepeatedField label="Falsche Vorschläge" values={r.distractors ?? []} scope={`Zeile ${i + 1}`}
              placeholder="doesn't he" optional topic={i === 0 ? "gapDistractors" : undefined}
              onChange={(v) => patchRow(i, { distractors: v })} />
            {/* B-650: die Birkenbihl-Zeile unter dem Satz; das gesuchte Wort blendet der Server beim Kind aus. */}
            {/* Schlüssel = Lückennummer, nicht Zeilenplatz: der Editor hält eigenen Zustand (den getippten Satz), und nach dem
                Löschen einer Lücke erbte sonst die nächste den Entwurf der gelöschten. */}
            <GapDecodingEditor key={`gap-${r.index}`} value={r.decoding ?? null} vocabKey={r.vocabKey ?? null}
              solutions={gapSolutions(r)} langs={gapLangs} onLangsChange={setGapLangs}
              sentence={gapDecodingSentence(extra.text ?? "", Number(r.index),
                Object.fromEntries(rows.map((g) => [Number(g.index), g.form?.trim() || g.answer || ""])))}
              onChange={(decoding) => patchRow(i, { decoding })} />
          </>}
          {type === "Matching" && <>
            <RowField label="Links" value={r.left} onChange={(v) => patchRow(i, { left: v })} />
            {/* B-604: die Regel hängt einmal an der ersten Zeile, nicht an jeder – ein „ⓘ“ je Paar wäre Lärm. */}
            <RowField label="Rechts" value={r.right} onChange={(v) => patchRow(i, { right: v })} topic={i === 0 ? "answerIsWord" : undefined} />
          </>}
          {type === "List" && <>
            <RowField label="Eintrag" value={r.value} onChange={(v) => patchRow(i, { value: v })} />
            <RowRepeatedField label="Auch richtig" values={r.alternatives} scope={`Zeile ${i + 1}`}
              placeholder="zählt auch als richtig" optional topic={i === 0 ? "alsoCorrect" : undefined}
              onChange={(v) => patchRow(i, { alternatives: v })} />
          </>}
          {(type === "Reading" || type === "Listening") && <>
            <RowField label="Frage" value={r.prompt} onChange={(v) => patchRow(i, { prompt: v })} placeholder="Wohin fährt Tom?" />
            <RowField label="Antwort" value={r.answer} onChange={(v) => patchRow(i, { answer: v })} />
            <RowRepeatedField label="Auswahl" values={r.choices} scope={`Zeile ${i + 1}`}
              placeholder="eine Antwortmöglichkeit" optional topic={i === 0 ? "questionChoices" : undefined}
              onChange={(v) => patchRow(i, { choices: v })} />
            <span className={`live-region${choicesMissAnswer(r) ? " error-box" : ""}`} role="status">
              {choicesMissAnswer(r)
                && "Die Antwort steht nicht in der Auswahl – das Kind bekommt sie als letzten Knopf dazu, hinter den hier eingetragenen."}
            </span>
          </>}
          {type === "Essay" && <>
            <RowField label="Kriterium" value={r.criterion} onChange={(v) => patchRow(i, { criterion: v })} placeholder="Aufbau" formel={false} />
            <RowField label="Punkte" value={r.maxScore} onChange={(v) => patchRow(i, { maxScore: v })} type="number" width={90} />
          </>}
          {type === "Grammar" && <>
            <RowField label="Aufgabe" value={r.prompt} onChange={(v) => patchRow(i, { prompt: v })} placeholder="He ___ (go) to school." />
            <RowField label="Lösung" value={r.answer} onChange={(v) => patchRow(i, { answer: v })} placeholder="goes" />
            <RowField label="Regel-Hinweis" value={r.ruleHint} onChange={(v) => patchRow(i, { ruleHint: v })} optional />
          </>}
          {type === "Translation" && <>
            <RowField label="Satz (Ausgangssprache)" value={r.source} onChange={(v) => patchRow(i, { source: v })} placeholder="Where do you live?" />
            <RowField label="Übersetzung" value={r.target} onChange={(v) => patchRow(i, { target: v })} placeholder="Wo wohnst du?" />
            <RowRepeatedField label="Auch richtig" values={r.alternatives} scope={`Zeile ${i + 1}`}
              placeholder="zählt auch als richtig" optional topic={i === 0 ? "alsoCorrect" : undefined}
              onChange={(v) => patchRow(i, { alternatives: v })} />
            <RowField label="Erklärung" value={r.explanation} onChange={(v) => patchRow(i, { explanation: v })}
              placeholder="erscheint nach der Antwort" optional />
          </>}
          {type === "Birkenbihl" && <>
            <RowField label="Satz (Lernsprache)" value={r.text} onChange={(v) => patchRow(i, { text: v })} formel={false} />
            <RowRepeatedPairField label="Dekodierung" wordLabel="Wort" glossLabel="wörtlich"
              scope={`Satz ${i + 1}`} pairs={r.decoding} onChange={(v) => patchRow(i, { decoding: v })} />
            <RowField label="Natürliche Übersetzung" value={r.naturalTranslation} onChange={(v) => patchRow(i, { naturalTranslation: v })} formel={false} />
          </>}
          <button type="button" className="btn ghost inline-btn" style={{ width: "auto" }} onClick={() => removeRow(i)} aria-label="Zeile entfernen">×</button>
        </div>
      ))}
      {hasRows(type) && (
        <button type="button" className="btn ghost" style={{ width: "auto", alignSelf: "flex-start" }} onClick={addRow}>
          {ROW_LABEL[type] ?? "+ Zeile"}
        </button>
      )}
    </div>
  );
}

/**
 * B-421: der Haken „Artikel muss mitgetippt werden" einer Vokabelübung – EIN Baustein für beide Orte, an denen er
 * steht (Anlegen im Wortwähler, Bearbeiten im Beschreibungs-Block des Dialogs), damit Wortlaut und Erklärung nicht
 * auseinanderlaufen. Die Erklärung steht in `fieldHelp.ts`.
 */
export function ArticleRequiredCheck({ checked, onChange }: { checked: boolean; onChange: (value: boolean) => void }) {
  return (
    <span className="label-row">
      <label className="checkline">
        <input type="checkbox" checked={checked} onChange={(e) => onChange(e.target.checked)} /> Artikel muss mitgetippt werden
      </label>
      <InfoHint topic="articleRequired" />
    </span>
  );
}

export function RowField({ label, value, onChange, type = "text", placeholder, optional, width, topic, inputMode, formel = true,
  mehrzeilig = false }: {
  label: string; value: unknown; onChange: (v: string) => void;
  type?: string; placeholder?: string; optional?: boolean; width?: number; topic?: HelpTopic;
  /** Tastatur am Handy; `decimal` statt `type="number"`, damit ein Dezimalkomma nicht verschluckt wird. */
  inputMode?: "decimal";
  /**
   * Zeigt eine Formel-Vorschau (B-1461). `false` für Felder, die das Kind nie über `MathText` sieht – die Notizen des
   * Vaters zum Korrigieren, die Birkenbihl-Sätze –, sonst verspräche „so sieht es das Kind“ etwas Falsches.
   */
  formel?: boolean;
  /** Mehrere Zeilen (B-1551, Rechenweg): ein Textfeld statt einer Eingabezeile; jede Zeile ist ein Schritt. */
  mehrzeilig?: boolean;
}) {
  const uid = useId();
  const vid = useId();
  const vorschau = formel ? vorschauFuer(value, vid) : undefined;
  return (
    <>
      <div className="field" style={{ flex: width ? "none" : 1, minWidth: width ?? 120, width,
        ...(mehrzeilig ? { flexBasis: "100%" } : {}) }}>
        <span className="label-row">
          <label htmlFor={uid}>{label}{optional && <span className="muted"> (optional)</span>}</label>
          {topic && <InfoHint topic={topic} />}
        </span>
        {mehrzeilig
          ? <textarea id={uid} rows={3} value={String(value ?? "")} placeholder={placeholder}
              aria-describedby={vorschau} onChange={(e) => onChange(e.target.value)} />
          : <input id={uid} type={type} inputMode={inputMode} value={String(value ?? "")} placeholder={placeholder}
              aria-describedby={vorschau} onChange={(e) => onChange(e.target.value)} />}
      </div>
      {/* B-1461: jedes Inhaltsfeld einer Zeile – Aufgabe, Lösung, Hinweis – zeigt seine Formel, wie das Kind sie sieht. Die
          Vorschau steht neben dem Feld, nicht darin: die Zeile richtet unten aus, und eine Vorschau im Feld schöbe dessen
          Eingabefeld über die der Nachbarn. CSS `.zeilen-vorschau` stellt sie als volle Zeile ans Ende der Editor-Zeile;
          darum nennt sie ihr Feld. */}
      {vorschau && <FormelVorschau text={value} feld={label} id={vorschau} zeilenweise={mehrzeilig} />}
    </>
  );
}

/**
 * Wie {@link RowField}, aber für eine **Liste** gleichartiger Werte – ein Eingabefeld je Wert.
 *
 * Das abgelöste kommagetrennte Sammelfeld zerriss jeden Wert, der selbst ein Komma enthält (B-69); bei
 * einer Übersetzung („Wo wohnst du, Tom?") ist das der Normalfall, nicht der Rand.
 *
 * Die Überschrift ist ein `span` und **kein** `label` – auch mit Erklärung: Es gibt kein einzelnes Feld,
 * auf das sie zeigen könnte, und ein `<label>` ohne Ziel tut beim Anklicken nichts. Die Namen tragen die
 * Felder selbst, unterschieden über `scope`.
 */
export function RowRepeatedField({ label, values, onChange, scope, placeholder, optional, topic }: {
  label: string; values: unknown; onChange: (v: string[]) => void;
  /** Unterscheidet die Zeilen voneinander, z. B. „Zeile 2" – sonst heißen alle Felder „Auch richtig 1". */
  scope: string;
  placeholder?: string; optional?: boolean;
  /**
   * Feld-Erklärung. Bewusst **nur an der ersten Zeile** setzen: Der Hinweis-Knopf heißt nach dem Feld,
   * und acht Zeilen ergäben acht gleichnamige Knöpfe (Muster wie im Vokabel-Store).
   */
  topic?: HelpTopic;
}) {
  return (
    <div className="field" style={{ flex: 1, minWidth: 160 }}>
      <span className="label-row group-label">
        {label}{optional && <span className="muted"> (optional)</span>}
        {topic && <InfoHint topic={topic} />}
      </span>
      <RepeatedTextFields label={label} scope={scope} placeholder={placeholder}
        values={Array.isArray(values) ? values : []} onChange={onChange} />
    </div>
  );
}

/**
 * Wie {@link RowRepeatedField}, aber für Paare (Muster {@link RepeatedPairFields}) - bislang nur für die
 * Birkenbihl-Dekodierung gebraucht (Wort der Lernsprache, wörtliche Glosse).
 */
export function RowRepeatedPairField({ label, wordLabel, glossLabel, pairs, onChange, scope }: {
  /** Überschrift über beiden Feldern (z. B. „Dekodierung"). */
  label: string;
  wordLabel: string;
  glossLabel: string;
  pairs: unknown;
  onChange: (pairs: Pair[]) => void;
  scope: string;
}) {
  return (
    <div className="field" style={{ flex: 1, minWidth: 220 }}>
      <span className="label-row group-label">{label}</span>
      <RepeatedPairFields wordLabel={wordLabel} glossLabel={glossLabel} scope={scope}
        pairs={Array.isArray(pairs) ? pairs : []} onChange={onChange} />
    </div>
  );
}

/**
 * Grobe Pflichtprüfung je Typ: fehlt der Kern-Inhalt? Liefert die Meldung, die dem Vater sagt, was fehlt –
 * `null`, wenn alles Nötige da ist.
 */
export function contentProblem(type: ExerciseTypeKey, rows: Row[], extra: Row, vocabCount: number): string | null {
  const r = rows[0] ?? {};
  switch (type) {
    case "Vocabulary": return vocabCount === 0 ? "Bitte mindestens eine Vokabel wählen." : null;
    case "Arithmetic": return !r.prompt || r.answer === "" ? "Bitte mindestens eine Aufgabe mit Lösung angeben." : null;
    case "QuadraticEquation": {
      const patterns = (extra.patterns as QuadraticPattern[] | undefined) ?? [];
      if (rows.length === 0 && patterns.length === 0) return "Bitte mindestens eine Gleichung oder ein Muster angeben.";
      // Keine Zahl ginge als `null` hinaus und scheiterte am Server ohne lesbare Meldung – darum hier, je Feld.
      const keineZahl = (v: unknown) => decimalText(v) !== "" && !Number.isFinite(Number(decimalText(v)));
      for (const [i, row] of rows.entries()) {
        if (patterns.length > 0 && isPristineEquation(row as QuadraticEquationRow)) continue;
        const feld = (["a", "b", "c", "tolerance"] as const).find((k) => keineZahl(row[k]));
        if (feld) return `Gleichung ${i + 1}: ${feld === "tolerance" ? "die Toleranz" : feld} ist keine Zahl.`;
        if (!Number(decimalText(row.a))) return `Gleichung ${i + 1}: a darf nicht 0 sein – ohne x² ist es keine quadratische Gleichung.`;
        if (Number(decimalText(row.tolerance)) < 0) return `Gleichung ${i + 1}: die Toleranz darf nicht negativ sein.`;
      }
      return null;
    }
    case "ArithmeticDrill": {
      const ops = (extra.operations as string[] | undefined) ?? [];
      if (ops.length === 0) return "Bitte mindestens eine Rechenart wählen.";
      if (Number(extra.minOperand) > Number(extra.maxOperand)) return "Die untere Zahlengrenze darf nicht über der oberen liegen.";
      return Number(extra.problemCount) < 1 ? "Es muss mindestens eine Aufgabe je Durchlauf geben." : null;
    }
    case "Cloze": return !extra.text ? "Bitte den Trägertext angeben." : !r.answer && !r.vocabKey ? "Bitte mindestens eine Lücke mit Lösung angeben." : null;
    case "Matching": return !r.left || !r.right ? "Bitte mindestens ein Paar angeben." : null;
    // Die Anweisung zuerst: sie ist der einzige Text auf der Karte, weil alle Einträge sich einen Prompt teilen
    // (B-77/E7). Der Server weist sie auf POST und PUT ab – hier steht sie deutsch und vor dem Abschicken.
    case "List":
      if (!extra.instruction) return "Bitte die Anweisung angeben – sie ist der einzige Text auf der Karte.";
      return !r.value ? "Bitte mindestens einen Eintrag angeben." : null;
    case "Reading": return !extra.text ? "Bitte den Lesetext angeben." : !r.prompt || !r.answer ? "Bitte mindestens eine Frage mit Antwort angeben." : null;
    case "Listening": return !extra.audioUrl ? "Bitte die Audio-URL angeben." : !r.prompt || !r.answer ? "Bitte mindestens eine Frage mit Antwort angeben." : null;
    case "Essay": return !extra.prompt ? "Bitte den Schreibauftrag angeben." : null;
    case "Grammar": return !r.prompt || !r.answer ? "Bitte mindestens eine Aufgabe mit Lösung angeben." : null;
    case "Translation":
      if (!extra.sourceLang || !extra.targetLang) return "Bitte Ausgangs- und Zielsprache wählen.";
      return !r.source || !r.target ? "Bitte mindestens einen Satz mit Übersetzung angeben." : null;
    // Die Sprachen zuerst (B-17), als Wächter: heute erreicht kein unbekannter Code den Editor (das Anlegen belegt
    // en/de vor, und der Bearbeiten-Dialog hat für Birkenbihl keinen Inhalts-Editor, siehe `CONTENT_EDITABLE`). Kommt
    // er dazu, trägt eine Alt-Übung womöglich „Englisch“ – die Auswahl zeigte „bitte wählen“, gespeichert würde der
    // alte Wert, und eine eigene Glosse legte Store-Einträge unter dem falschen Code an.
    case "Birkenbihl":
      if (![extra.learningLang, extra.nativeLang].every((c) => LANGUAGES.some((l) => l.code === c)))
        return "Bitte Lern- und Muttersprache aus der Liste wählen.";
      return !r.text || !r.naturalTranslation ? "Bitte mindestens einen Satz mit Übersetzung angeben." : null;
  }
}
