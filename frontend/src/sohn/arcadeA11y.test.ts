import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";

/*
 * Wächter für B-1416: zwei A11y-Muster der Arcade, die je einmal am Nachbarn richtig standen und daneben falsch gebaut
 * wurden (Nachtlauf b, 2026-12-02).
 *
 * (1) Vorlesename eines Links (B-1412). Ein `<Link>`, `<NavLink>` oder `<a>` unter `src/sohn/` braucht `aria-label` (bzw.
 *     `aria-labelledby`), sobald sein Inhalt mehr ist als übersetzter Text. Sonst liest der Screenreader die Kinder
 *     aneinandergeklebt vor – die Warteschlange las „Vokabeln Unit 1Englischheute“. Als Text gilt nach Abzug von
 *     JSX-Kommentaren und `aria-hidden="true"`-Elementen nur Klartext und `{…}` mit einem `t(`-Aufruf. Ein beliebiger
 *     Ausdruck (`{inhalt}`) kann JSX sein, das dieser Test nicht sieht – genau so sah der Defekt aus. Vorbild: der
 *     Pfad-Knoten in `SohnHome.tsx` (`aria-label={name}` mit „, “ als Trenner).
 * (2) Sichtbarer Fokus (B-1411). Jeder Selektor mit `:focus-visible` in `index.css` braucht in irgendeiner Regel ein
 *     `outline` – der Hintergrund allein ist kein sichtbarer Fokus (WCAG 2.4.7). Geurteilt wird je Selektor, nicht je
 *     Regel: `a.queue-eintrag:focus-visible` trennt Hintergrund und Rahmen bewusst auf zwei Regeln. Vorbild:
 *     `.pfad-knoten:focus-visible`.
 *
 * Ein halber Parser, der in die sichere Richtung scheitert: ein Link-Tag, das er nicht lesen kann (`<` oder `>` in einem
 * Attribut-Ausdruck, kein schließendes Tag), wird als „nicht lesbar" gemeldet statt übersprungen. Ein Fehlalarm gehört mit
 * Grund in `AUSNAHMEN`, nicht in einen Umbau der Erkennung. Bekannte Fehlalarme: `{t("a")}{" "}{t("b")}`, `aria-hidden`
 * ohne `="true"`, `t()` mit doppelt geschachteltem Objekt, `{c && t(…)}`, `{n > 0 ? t(…) : ""}`, ein Ternär mit `?.` in der
 * Bedingung, jeder Ternär mit mehr als einer Bedingung, und ein `<a>`/`<Link>` in einem Kommentar oder String. Bekannte Lücke beim Fokus: ein `outline` in `@media print`
 * zählt wie jedes andere.
 */

const QUELLEN = import.meta.glob(["./**/*.tsx", "!./**/*.test.tsx"], {
  query: "?raw", import: "default", eager: true,
}) as Record<string, string>;

// Vitest liefert CSS über `?raw` leer aus (CSS-Verarbeitung ist im Test abgeschaltet) – darum von der Platte, wie
// `HausaufgabenKarte.test.tsx`.
const CSS: Record<string, string> = { "src/index.css": readFileSync("src/index.css", "utf-8") };

/** Bewusst namenlose Links bzw. Fokus-Selektoren: Datei, ein Stück der Fundzeile und der Grund. Jeder Eintrag braucht einen Grund. */
const AUSNAHMEN: { datei: string; stueck: string; grund: string }[] = [];

const LINK_TAG = /<(Link|NavLink|a)\b((?:=>|[^<>])*?)(\/?)>/gs;
const LINK_ANFANG = /<(Link|NavLink|a)\b/g;
const HAT_NAMEN = /(?<![\w-])aria-label(ledby)?=/;
/** Ein `t(…)`-Aufruf mit einer Klammerebene im Argument (`t("k", { n: f(x) })` nicht). */
const T_AUFRUF = /\bt\((?:[^()]|\([^()]*\))*\)/g;

function zeileVon(text: string, index: number): number {
  return text.slice(0, index).split("\n").length;
}

/** Inhalt ohne Kommentare und ohne vorlese-unsichtbare Elemente – das, was der Screenreader als Namen zusammensetzt. */
function vorgelesenerInhalt(inhalt: string): string {
  let rest = inhalt.replace(/\{\s*\/\*[\s\S]*?\*\/\s*\}/g, "");
  // Ein `aria-hidden`-Element ohne Verschachtelung desselben Namens: `<span aria-hidden="true">🗺️</span>`, `<svg …/>`.
  rest = rest.replace(/<([A-Za-z][\w.]*)\b(?:=>|[^<>])*?aria-hidden="true"(?:=>|[^<>])*?\/>/gs, "");
  rest = rest.replace(/<([A-Za-z][\w.]*)\b(?:=>|[^<>])*?aria-hidden="true"(?:=>|[^<>])*?>[\s\S]*?<\/\1>/g, "");
  return rest;
}

/**
 * Ist ein `{…}`-Ausdruck übersetzter Text? Jede Ergebnisposition muss ein `t(…)` sein: `{t(…)}` oder ein Ternär
 * `{c ? t(…) : t(…)}`. Nach Abzug der Aufrufe bleibt dann nichts oder eine Bedingung mit leerem `? :`. `{inhalt || t(…)}`,
 * `{x ?? t(…)}` und `{c ? t(…) : inhalt}` lassen einen freien Ausdruck in Ergebnisposition übrig; ebenso ein geschachtelter
 * Ternär (`{x ? y : z ? t(…) : t(…)}`), darum genau ein leeres `? :`.
 */
function uebersetzt(ausdruck: string): boolean {
  if (!/\bt\(/.test(ausdruck)) return false;
  const rest = ausdruck.slice(1, -1).replace(T_AUFRUF, "").trim();
  return rest === "" || /^[^?:]*\?\s*:$/.test(rest);
}

/** Ist der vorgelesene Inhalt reiner (übersetzter) Text? Klartext und übersetzte `{…}` – kein Element, kein freier Ausdruck. */
function nurText(inhalt: string): boolean {
  if (inhalt.includes("<")) return false;
  const ausdruecke = inhalt.match(/\{[^{}]*(?:\{[^{}]*\}[^{}]*)*\}/g) ?? [];
  if (!ausdruecke.every(uebersetzt)) return false;
  const klartext = inhalt.replace(/\{[^{}]*(?:\{[^{}]*\}[^{}]*)*\}/g, "").trim();
  return ausdruecke.length > 0 || klartext.length > 0;
}

/** Links ohne Vorlesenamen in einer Quelle: `datei:zeile` und das öffnende Tag. */
export function findeLinksOhneNamen(datei: string, roh: string): string[] {
  const text = roh.replace(/\r\n/g, "\n");
  const funde: string[] = [];
  const gelesen = new Set<number>();
  for (const m of text.matchAll(LINK_TAG)) {
    const [tag, name, attribute, selbstschliessend] = m;
    gelesen.add(m.index);
    if (HAT_NAMEN.test(attribute)) continue;
    const ort = `${datei}:${zeileVon(text, m.index)}`;
    const kurz = tag.replace(/\s+/g, " ").slice(0, 80);
    if (selbstschliessend) { funde.push(`${ort} <${name}/> ohne Inhalt und ohne aria-label: ${kurz}`); continue; }
    const ende = text.indexOf(`</${name}>`, m.index + tag.length);
    if (ende < 0) { funde.push(`${ort} <${name}> ohne schließendes Tag – nicht lesbar: ${kurz}`); continue; }
    const inhalt = vorgelesenerInhalt(text.slice(m.index + tag.length, ende));
    if (!nurText(inhalt)) {
      funde.push(`${ort} <${name}> mit zusammengesetztem Inhalt ohne aria-label (${inhalt.replace(/\s+/g, " ").trim().slice(0, 40)}): ${kurz}`);
    }
  }
  // Ein Tag, das der Regex nicht als Ganzes trifft (`<` in einem Attribut), würde sonst still übersprungen.
  for (const m of text.matchAll(LINK_ANFANG)) {
    if (!gelesen.has(m.index)) funde.push(`${datei}:${zeileVon(text, m.index)} <${m[1]}> nicht lesbar – Tag von Hand prüfen`);
  }
  return funde;
}

/** Fokus-Selektoren ohne sichtbaren Rahmen in einem Stylesheet: `datei:zeile` und der Selektor. */
export function findeFokusOhneRahmen(datei: string, roh: string): string[] {
  // Kommentare durch gleich viele Zeilenumbrüche ersetzen, damit die Zeilennummern stimmen.
  const text = roh.replace(/\r\n/g, "\n").replace(/\/\*[\s\S]*?\*\//g, (k) => k.replace(/[^\n]/g, ""));
  const mitRahmen = new Set<string>();
  const fokus: { selektor: string; zeile: number }[] = [];
  const funde: string[] = [];
  // Innerste Regeln; der Kopf eines `@media`-Blocks steht vor einer `{` mit weiterer `{` dahinter und wird nicht getroffen.
  for (const m of text.matchAll(/([^{}]+)\{([^{}]*)\}/g)) {
    const kopfStart = m.index + m[1].length - m[1].trimStart().length;
    const selektoren = m[1].split(",").map((s) => s.trim()).filter(Boolean);
    const rumpf = m[2];
    const rahmen = /(^|;|\s)outline(-style)?\s*:/.test(rumpf);
    const aus = /(^|;|\s)outline(-style)?\s*:\s*(none|0(px)?)\s*(!important)?\s*(;|$)/.test(rumpf.trim());
    for (const s of selektoren) {
      // `:focus:not(:focus-visible) { outline: none }` ist das kanonische Muster für Mausfokus, kein Abschalten.
      if (!s.replace(/:not\([^)]*\)/g, "").includes(":focus-visible")) continue;
      if (aus) {
        funde.push(`${datei}:${zeileVon(text, m.index + m[0].indexOf(s))} ${s} schaltet den Fokusrahmen ab (outline: none)`);
        continue;
      }
      if (rahmen) mitRahmen.add(s);
      fokus.push({ selektor: s, zeile: zeileVon(text, kopfStart + m[1].trimStart().indexOf(s)) });
    }
  }
  const gemeldet = new Set<string>();
  for (const { selektor, zeile } of fokus) {
    if (mitRahmen.has(selektor) || gemeldet.has(selektor)) continue;
    gemeldet.add(selektor);
    funde.push(`${datei}:${zeile} ${selektor} hat in keiner Regel ein outline`);
  }
  return funde;
}

const ausgenommen = (f: string) => AUSNAHMEN.some((a) => f.startsWith(`${a.datei}:`) && f.includes(a.stueck));

describe("Arcade-A11y-Wächter (B-1416)", () => {
  it("jeder Arcade-Link mit zusammengesetztem Inhalt trägt einen Vorlesenamen", () => {
    const arcade = Object.entries(QUELLEN);
    expect(arcade.length, "der Glob muss die Arcade-Komponenten finden").toBeGreaterThanOrEqual(30);
    const funde = arcade.flatMap(([datei, quelle]) => findeLinksOhneNamen(datei, quelle)).filter((f) => !ausgenommen(f));
    expect(funde, "aria-label mit „, “ als Trenner setzen – Vorbild Pfad-Knoten in SohnHome.tsx (B-1412)").toEqual([]);
  });

  it("jeder Fokus-Selektor in index.css zeigt einen Rahmen", () => {
    const [[datei, css]] = Object.entries(CSS);
    expect(css.includes(":focus-visible"), "index.css muss gelesen werden").toBe(true);
    const funde = findeFokusOhneRahmen(datei, css).filter((f) => !ausgenommen(f));
    expect(funde, "outline setzen – Vorbild .pfad-knoten:focus-visible (B-1411, WCAG 2.4.7)").toEqual([]);
  });

  // Rot, wenn eine Ausnahme überholt ist: sie deckte sonst einen künftigen echten Fund mit (B-272).
  it("die Ausnahmeliste nennt nur Funde, die es gibt, und jeden mit Grund", () => {
    const alle = [
      ...Object.entries(QUELLEN).flatMap(([d, q]) => findeLinksOhneNamen(d, q)),
      ...Object.entries(CSS).flatMap(([d, q]) => findeFokusOhneRahmen(d, q)),
    ];
    for (const a of AUSNAHMEN) {
      expect(alle.some((f) => f.startsWith(`${a.datei}:`) && f.includes(a.stueck)), `${a.datei}: ${a.stueck} meldet nichts mehr – Eintrag streichen`).toBe(true);
      expect(a.grund.trim().length, `${a.datei} ohne Grund`).toBeGreaterThan(10);
    }
  });

  // Die Erkennung selbst: jeder Fall benennt die Form, die ihn trägt.
  it.each([
    // B-1412, die Form vor f0202743: rot, wenn ein freier Ausdruck als Text gälte.
    ["freier Ausdruck (B-1412)", `<Link to={p} className="queue-eintrag"\n  onClick={() => { if (x) go(); }}>\n  {inhalt}\n</Link>`, 1],
    ["sichtbare Kind-Elemente", `<Link to="/a"><span>{t("a")}</span><span>{fach}</span></Link>`, 1],
    ["selbstschließend ohne Namen", `<a href="/x" />`, 1],
    ["freier Ausdruck neben Übersetzung", `<Link to="/a">{t("a")} {e.title}</Link>`, 1],
    // Rot, wenn Elemente zwischen Übersetzungen als Text gälten – übersetzte Teile ohne Trenner wie bei B-1412.
    ["zwei übersetzte Elemente", `<Link to="/a"><span>{t("a")}</span><span>{t("b")}</span></Link>`, 1],
    // Rot, wenn ein `t(` irgendwo im Ausdruck genügte statt in jeder Ergebnisposition.
    ["freier Ausdruck mit || vor Übersetzung", `<Link to="/a">{inhalt || t("x")}</Link>`, 1],
    ["freier Ausdruck mit ?? vor Übersetzung", `<Link to="/a">{x ?? t("x")}</Link>`, 1],
    ["Ternär mit freiem Else-Zweig", `<Link to="/a">{c ? t("x") : inhalt}</Link>`, 1],
    ["geschachtelter Ternär mit freiem erstem Zweig", `<Link to="/a">{x ? y : z ? t("a") : t("b")}</Link>`, 1],
    // Rot, wenn ein Tag, das der Regex nicht ganz trifft, still übersprungen würde.
    ["< in einem Attribut", `<Link to="/a" className={n < 3 ? "a" : "b"}>{inhalt}</Link>`, 1],
    ["ohne schließendes Tag", `<Link to="/a">{inhalt}`, 1],
    ["data-aria-label ist kein Name", `<Link to="/a" data-aria-label="x">{inhalt}</Link>`, 1],
    // Rot, wenn selbstschließende aria-hidden-Kinder mitgezählt würden.
    ["Symbol als svg aria-hidden", `<Link to="/a"><svg aria-hidden="true" />{t("a")}</Link>`, 0],
    // Rot, wenn aria-label nicht als Name zählte.
    ["mit aria-label", `<Link to={p} aria-label={name}>\n  <span>{a}</span>{b}\n</Link>`, 0],
    ["mit aria-labelledby", `<a href="/x" aria-labelledby="k"><b>x</b> y</a>`, 0],
    // Rot, wenn `t(` nicht als Text gälte – dann wären neun heutige Links Fehlalarme.
    ["nur Übersetzung", `<Link to="/sohn" className="btn ghost" style={{ textDecoration: "none" }}>{t("progress.toHome")}</Link>`, 0],
    ["Ternär aus Übersetzungen mit Kommentar",
      `<Link to={u} className="btn">\n  {/* warum */}\n  {open != null ? t("bonus.resume") : t("practice.againPlay")}\n</Link>`, 0],
    // Rot, wenn aria-hidden-Kinder mitgezählt würden – die NavLinks der Arcade-Leiste.
    ["Symbol aria-hidden plus Übersetzung", `<NavLink to="/sohn" end><span className="ic" aria-hidden="true">🗺️</span>{t("nav.home")}</NavLink>`, 0],
    ["Klartext", `<a href="/x">Weiter</a>`, 0],
    ["leerer Inhalt", `<Link to="/x">  </Link>`, 1],
    ["Präfix LinkButton ist kein Link", `<LinkButton to="/x">{inhalt}</LinkButton>`, 0],
  ])("Link: %s", (_, quelle, erwartet) => {
    expect(findeLinksOhneNamen("x.tsx", quelle)).toHaveLength(erwartet);
  });

  it.each([
    // B-1411, die Form vor f0202743: rot, wenn die Prüfung je Regel statt je Selektor liefe oder Hintergrund genügte.
    ["nur Hintergrund (B-1411)", `a.q:hover, a.q:focus-visible { background: rgba(255,255,255,.09); }`, 1],
    ["Rahmen in einer zweiten Regel", `a.q:hover, a.q:focus-visible { background: red; }\na.q:focus-visible { outline: 2px solid var(--ink); }`, 0],
    ["Rahmen direkt", `.pfad-knoten:focus-visible { outline: 2px solid var(--ink); outline-offset: 3px; }`, 0],
    ["outline: none", `.x:focus-visible { outline: none; box-shadow: 0 0 0 2px red; }`, 1],
    ["outline-offset allein ist kein Rahmen", `.x:focus-visible { outline-offset: 2px; }`, 1],
    ["Kommentar mit outline zählt nicht", `/* outline: 2px */\n.x:focus-visible { background: red; }`, 1],
    ["outline: 0px", `.x:focus-visible { outline: 0px; }`, 1],
    ["outline: none !important", `.x:focus-visible { outline: none !important; }`, 1],
    ["Mausfokus per :not(:focus-visible)", `.x:focus:not(:focus-visible) { outline: none; }`, 0],
    // Rot, wenn der Parser den Kopf eines @media-Blocks in den Selektor zöge (ein naiver Parser fände hier nichts).
    ["in @media ohne Rahmen", `@media (min-width: 600px) {\n  .x:focus-visible { background: red; }\n}`, 1],
    ["in @media mit Rahmen", `@media (min-width: 600px) {\n  .x:focus-visible { outline: 2px solid red; }\n}`, 0],
    ["ohne focus-visible nichts", `.x:hover { background: red; }`, 0],
  ])("Fokus: %s", (_, css, erwartet) => {
    expect(findeFokusOhneRahmen("x.css", css)).toHaveLength(erwartet);
  });

  it("die Meldung nennt Datei und Zeile", () => {
    expect(findeLinksOhneNamen("./W.tsx", `\n\n<Link to="/a">{inhalt}</Link>`)[0]).toMatch(/^\.\/W\.tsx:3 /);
    expect(findeFokusOhneRahmen("i.css", `/* a\n b */\n.x:focus-visible { background: red; }`)[0]).toMatch(/^i\.css:3 \.x:focus-visible/);
  });
});
