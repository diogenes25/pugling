import { describe, expect, it } from "vitest";

/**
 * B-183, Wächter: ein gescheitertes **Lesen** bietet einen erneuten Versuch. Ein Banner, das nur `x.error` zeigt, lässt den
 * Nutzer mit F5 stehen – und F5 verliert jede Eingabe daneben. Die Hausregel ist `ListenAusfall` (B-188): Satzanfang, Fehler,
 * „Erneut laden" an `x.reload`; mit Platzhalter davor die Senke `LadenOderAusfall` (B-369). `useAction`-Fehler heißen
 * `message` und fallen nicht darunter.
 *
 * Ein halber Parser mit drei Mustern:
 * - **Nacktes Banner** `{x.error && <… banner err>}` samt den Varianten `{!x.loading && x.error && …}`, `{x.error != null && …}`,
 *   `<span …>` und `className="err banner"` (B-369, Entscheidung 2).
 * - **Platzhalter vor dem Ausfall** (B-369): `x.loading … className="loading"` und bis zu drei Zeilen danach `x.error` – die
 *   Ternär-Form `x.loading && x.data === null ? „Lade…" : x.error ? …` wie das Paar früher Rückgaben. Dort tauschte „Erneut
 *   laden" den Kasten gegen „Lade…", der Fokus fiele unter dem Finger weg (B-216) – auch mit `ListenAusfall` dahinter.
 * - **Frühe Rückgabe mit Banner** `return <div className="banner err">{x.error…`.
 * - **Kasten vor dem Platzhalter** (B-1744): `<ListenAusfall fehler={x.error} …/>` und darunter `{x.loading … className="loading"` –
 *   während „Erneut laden" stünde „Lade…" neben dem Kasten, nach gescheiterter erster Ladung oft auch der leere Inhalt.
 * - **Frühe Rückgabe über `inhaltBereit(x)`** (B-1745): scheitert ein Nachladen über geladenen Daten, kehrt die Fläche beim
 *   Klick auf „Erneut laden" zurück und nimmt den Kasten samt Fokus mit. Die frühe Rückgabe nimmt `useInhaltBereit`.
 *
 * Fehler unter einem **nackten Namen** (`error`, auch für Anmeldefehler benutzt) sieht er bewusst nicht (B-369, Entscheidung 2).
 * Die Arcade trägt ihre Stellen bis [B-1740](../../docs/backlog/B-1740-lesefehler-arcade-uebersetzt.md) als Ausnahme: dort
 * gehört eine übersetzte Fassung hin, `ListenAusfall` ist fest deutsch.
 */
const QUELLEN = import.meta.glob(["./**/*.tsx", "!./**/*.test.tsx"], {
  query: "?raw", import: "default", eager: true,
}) as Record<string, string>;

const NACKTES_BANNER =
  /\{\s*(?:![\w$.]+\.loading\s*&&\s*)?([A-Za-z_$][\w$.]*)\.error\s*(?:!=\s*null\s*)?&&\s*\(?\s*<(?:div|p|span)\b[^>]*\b(?:banner err|err banner)\b/g;
const PLATZHALTER_VOR_AUSFALL = /([A-Za-z_$][\w$.]*)\.loading\b[^\n]*className="loading"[^\n]*\n?(?:[^\n]*\n){0,2}?[^\n]*?\b\1\.error\b/g;
const FRUEHES_BANNER = /return\s*\(?\s*<(?:div|p|span)\b[^>]*\b(?:banner err|err banner)\b[^>]*>\s*\{\s*([A-Za-z_$][\w$.]*)\.error\b/g;
// B-1744: umgekehrte Reihenfolge – erst der Kasten, in den acht Zeilen danach `{x.loading … className="loading"` derselben Abfrage.
const AUSFALL_VOR_PLATZHALTER =
  /fehler=\{([A-Za-z_$][\w$.]*)\.error\}[^\n]*\n(?:[^\n]*\n){0,8}?[^\n]*?\{\s*\1\.loading\b[^\n]*\n?[^\n]*?className="loading"/g;
// B-1745: eine frühe Rückgabe über die Funktion verliert den Kasten samt Gedächtnis, sobald über geladenen Daten nachgeladen wird.
// Dieselbe Falle über eine Variable (`const bereit = inhaltBereit(x); if (!bereit) return …`): außerhalb des JSX ist die
// Funktion nur in einer Entscheidung der Seite sinnvoll, und die braucht das Gedächtnis des Hooks.
const FRUEHE_RUECKGABE_OHNE_GEDAECHTNIS =
  /(?:\bif\s*\(\s*!|(?:const|let)\s+[\w$]+\s*=\s*)inhaltBereit\(\s*([A-Za-z_$][\w$.]*)\s*\)/g;
const MUSTER = [NACKTES_BANNER, PLATZHALTER_VOR_AUSFALL, FRUEHES_BANNER, AUSFALL_VOR_PLATZHALTER, FRUEHE_RUECKGABE_OHNE_GEDAECHTNIS];

/** Bis B-1740 bewusst offen: die Arcade braucht eine übersetzte Fassung. Schlüssel `Datei: Abfrage`. */
const ARCADE_BIS_B1740 = new Set<string>([
  "./sohn/MyObjectives.tsx: objectives",
  "./sohn/SohnBonus.tsx: overview",
  "./sohn/SohnKonto.tsx: history",
  "./sohn/SohnProgress.tsx: plans",
  "./sohn/SohnProgress.tsx: overview",
  "./sohn/SohnWoerter.tsx: words",
]);

/** B-1800: Stand der stummen Abfragen im Vater-Web (Ratsche, sinkt nur). Gemessen 2026-12-14 nach Teil 1: 43 → 40. */
const STUMME_ABFRAGEN_STAND = 40;

function stummeAbfragen(quellen: [string, string][]): string[] {
  return quellen.flatMap(([datei, text]) =>
    [...text.matchAll(/const\s+([A-Za-z_$][\w$]*)\s*=\s*useAsync\b/g)]
      .filter((m) => !new RegExp(`\\b${m[1]}\\.error\\b|abfrage=\\{${m[1]}\\}`).test(text))
      .map((m) => `${datei}: ${m[1]}`));
}

/** Die Funde einer Quelle: Zeile, Abfrage und Form (auch vom Selbsttest unten benutzt). */
function funde(datei: string, text: string): string[] {
  const zeile = (index: number) => text.slice(0, index).split("\n").length;
  const treffer = (muster: RegExp, form: string) => [...text.matchAll(muster)]
    .filter((m) => !ARCADE_BIS_B1740.has(`${datei}: ${m[1]}`))
    .map((m) => `${datei}:${zeile(m.index)}: ${m[1]} – ${form}`);
  return [
    ...treffer(NACKTES_BANNER, "nacktes Banner ohne erneuten Versuch, ListenAusfall nehmen"),
    ...treffer(PLATZHALTER_VOR_AUSFALL, "Platzhalter vor dem Ausfall, LadenOderAusfall nehmen"),
    ...treffer(FRUEHES_BANNER, "frühe Rückgabe mit nacktem Banner, LadenOderAusfall nehmen"),
    ...treffer(AUSFALL_VOR_PLATZHALTER, "Platzhalter neben dem Ausfall, LadenOderAusfall nehmen"),
    ...treffer(FRUEHE_RUECKGABE_OHNE_GEDAECHTNIS, "frühe Rückgabe über inhaltBereit, useInhaltBereit nehmen"),
  ];
}

describe("Ein gescheitertes Lesen bietet einen erneuten Versuch (B-183, B-369)", () => {
  it("kein Lesefehler steht als nacktes Banner oder hinter dem Platzhalter", () => {
    expect(Object.keys(QUELLEN).length).toBeGreaterThan(50);
    expect(Object.entries(QUELLEN).flatMap(([d, t]) => funde(d, t))).toEqual([]);
  });

  /**
   * B-1800, Ratsche: Abfragen des Vater-Webs, deren Ausfall nirgends gelesen wird (weder `x.error` noch `abfrage={x}`) – scheitert das
   * Laden, steht eine leere Liste ohne Kasten. Der Stand darf nur sinken; wer eine Stelle versorgt, senkt die Zahl mit.
   */
  it("stumme Abfragen im Vater-Web: der Stand sinkt nur (B-1800)", () => {
    expect(stummeAbfragen(Object.entries(QUELLEN).filter(([d]) => d.startsWith("./vater/")))).toHaveLength(STUMME_ABFRAGEN_STAND);
  });

  it("der Zähler erkennt eine stumme und eine versorgte Abfrage", () => {
    const stumm = stummeAbfragen([["./vater/X.tsx", "const a = useAsync(() => f(), []);\nreturn <p>{a.data}</p>;"]]);
    const mit = stummeAbfragen([["./vater/X.tsx", "const a = useAsync(() => f(), []);\n<LadenOderAusfall abfrage={a} was=\"x\" />"]]);
    expect([stumm.length, mit.length]).toEqual([1, 0]);
  });

  // Jede Ausnahme muss noch treffen – sonst ist sie erledigt und gehört aus der Liste (Ratsche).
  it("jede Arcade-Ausnahme trifft noch eine Stelle", () => {
    const offen = [...ARCADE_BIS_B1740].filter((schluessel) => {
      const [datei, name] = schluessel.split(": ");
      const text = QUELLEN[datei] ?? "";
      return !MUSTER.some((m) => [...text.matchAll(m)].some((t) => t[1] === name));
    });
    expect(offen).toEqual([]);
  });

  // Selbsttest: jeder Fall nennt eine Form; rot wird er, wenn die Regex diese Form nicht mehr (bzw. fälschlich) erkennt.
  it.each([
    ["einfach", `{links.error && <div className="banner err">{links.error}</div>}`, 1],
    ["mit Zusatz-Attributen", `{known.error && <div className="banner err" style={{ marginBottom: 6 }}>{known.error}</div>}`, 1],
    ["mit Pfad", `{state.list.error && <p className="muted banner err">x</p>}`, 1],
    ["in Klammern", `{list.error && (<div className="banner err">x</div>)}`, 1],
    ["nach !loading", `{!list.loading && list.error && <div className="banner err">x</div>}`, 1],
    ["mit != null", `{list.error != null && <div className="banner err">x</div>}`, 1],
    ["als span", `{list.error && <span className="banner err">x</span>}`, 1],
    ["err banner", `{list.error && <div className="err banner">x</div>}`, 1],
    ["Ternär-Form, einzeilig",
      `{list.loading && list.data === null ? <div className="loading">Lade…</div> : list.error ? <div className="banner err">{list.error}</div> : (`, 1],
    ["Ternär-Form, zweizeilig",
      `{list.loading && list.data === null ? <div className="loading">Lade…</div>\n        : list.error ? <ListenAusfall was="x" />`, 1],
    ["Ternär-Form mit eigener Datenvariable",
      `{abruf.loading && data === null ? <div className="loading">Rufe ab…</div>\n        : abruf.error ? <ListenAusfall was="x" />`, 1],
    ["frühe Rückgaben, Platzhalter zuerst",
      `if (items.loading) return <div className="loading">Lade…</div>;\n  if (items.error) return <ListenAusfall was="x" />;`, 1],
    ["frühe Rückgabe mit Banner", `if (child.error) return <div className="banner err">{child.error}</div>;`, 1],
    ["frühe Rückgabe mit Ersatztext", `if (plan.error || !plan.data) return <div className="banner err">{plan.error ?? "weg"}</div>;`, 1],
    // B-1744: Kasten zuerst, Platzhalter derselben Abfrage danach.
    ["Kasten über Ternär-Platzhalter",
      `<ListenAusfall was="x" fehler={list.error} laedt={list.loading} onRetry={list.reload} />\n      {list.loading && list.data === null ? <div className="loading">Lade…</div> : (`, 1],
    ["Kasten über &&-Platzhalter, mit Kommentarzeilen dazwischen",
      `<ListenAusfall was="x" fehler={a.error} laedt={a.loading}\n  onRetry={a.reload} />\n  {/* eins */}\n  {/* zwei */}\n  {/* drei */}\n  {a.loading && a.data === null && <div className="loading">Lade…</div>}`, 1],
    ["Kasten über zweizeiligem Ternär-Platzhalter (VaterKatalog)",
      `<ListenAusfall was="x" fehler={subjects.error} laedt={subjects.loading} onRetry={subjects.reload} />\n  {/*\n    Kommentar\n  */}\n  {subjects.loading && subjects.data === null\n    ? <div className="loading">Lade…</div>\n    : <CatalogAdmin />}`, 1],
    ["Kasten über Platzhalter einer anderen Abfrage",
      `<ListenAusfall was="x" fehler={a.error} laedt={a.loading} onRetry={a.reload} />\n  {b.loading && b.data === null ? <div className="loading">Lade…</div> : null}`, 0],
    ["die Senke selbst (frühe Rückgabe ohne JSX-Klammer)",
      `return <ListenAusfall was={was} fehler={abfrage.error} laedt={abfrage.loading} onRetry={abfrage.reload} />;\n  }\n  if (abfrage.loading && abfrage.data === null) return <div className="loading">{platzhalter}</div>;`, 0],
    // B-1745: die frühe Rückgabe über die Funktion verliert den Kasten beim Nachladen.
    ["frühe Rückgabe über inhaltBereit", `if (!inhaltBereit(plan)) return <LadenOderAusfall abfrage={plan} was="x" />;`, 1],
    ["frühe Rückgabe über inhaltBereit mit Block", `if (!inhaltBereit(items)) {\n    return <LadenOderAusfall abfrage={items} was="x" />;`, 1],
    ["frühe Rückgabe über eine Variable", `const bereit = inhaltBereit(plan);\n  if (!bereit) return <LadenOderAusfall abfrage={plan} was="x" />;`, 1],
    ["inline-Ternär über inhaltBereit", `{!inhaltBereit(list) ? null : list.data.length === 0 ? (`, 0],
    ["frühe Rückgabe über den Hook", `const bereit = useInhaltBereit(plan, id);\n  if (!bereit) return <LadenOderAusfall abfrage={plan} was="x" />;`, 0],
    ["Aktions-Meldung ist kein Lesefehler", `{action.message && <div className="banner err">x</div>}`, 0],
    // Absichtserklärung, kein Mutanten-Fall: die Bausteine selbst sind das Erwünschte und dürfen nie gemeldet werden.
    ["ListenAusfall", `<ListenAusfall was="Die Fächer" fehler={subjects.error} laedt={subjects.loading} onRetry={subjects.reload} />`, 0],
    ["LadenOderAusfall", `<LadenOderAusfall abfrage={list} was="x" />\n      {inhaltBereit(list) && (`, 0],
    ["anderes Banner", `{list.error && <div className="banner ok">x</div>}`, 0],
    ["Platzhalter einer anderen Abfrage", `{a.loading && a.data === null ? <div className="loading">Lade…</div>\n : b.error ? x : y}`, 0],
  ])("%s", (_name, quelle, erwartet) => {
    expect(funde("x.tsx", quelle)).toHaveLength(erwartet as number);
  });
});
