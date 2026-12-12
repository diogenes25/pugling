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

/** Bis B-1740 bewusst offen: die Arcade braucht eine übersetzte Fassung. Schlüssel `Datei: Abfrage`. */
const ARCADE_BIS_B1740 = new Set<string>([
  "./sohn/MyObjectives.tsx: objectives",
  "./sohn/SohnBonus.tsx: overview",
  "./sohn/SohnKonto.tsx: history",
  "./sohn/SohnProgress.tsx: plans",
  "./sohn/SohnProgress.tsx: overview",
  "./sohn/SohnWoerter.tsx: words",
]);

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
  ];
}

describe("Ein gescheitertes Lesen bietet einen erneuten Versuch (B-183, B-369)", () => {
  it("kein Lesefehler steht als nacktes Banner oder hinter dem Platzhalter", () => {
    expect(Object.keys(QUELLEN).length).toBeGreaterThan(50);
    expect(Object.entries(QUELLEN).flatMap(([d, t]) => funde(d, t))).toEqual([]);
  });

  // Jede Ausnahme muss noch treffen – sonst ist sie erledigt und gehört aus der Liste (Ratsche).
  it("jede Arcade-Ausnahme trifft noch eine Stelle", () => {
    const offen = [...ARCADE_BIS_B1740].filter((schluessel) => {
      const [datei, name] = schluessel.split(": ");
      const text = QUELLEN[datei] ?? "";
      return ![NACKTES_BANNER, PLATZHALTER_VOR_AUSFALL, FRUEHES_BANNER].some((m) => [...text.matchAll(m)].some((t) => t[1] === name));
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
