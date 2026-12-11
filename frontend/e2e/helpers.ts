import { expect, type Locator, type Page } from "@playwright/test";

/**
 * The learn round's counter (B-1567): "noch N Karten", the current card included - it does not shrink when a card comes back
 * at the end of the round. The bonus and mixed rounds keep "Karte x / y".
 */
export const lernZaehler = (page: Page) => page.locator(".pill.cyan", { hasText: /^noch \d+ Karten?$/ });

/** The counter text for `n` cards still to come. */
export const nochKarten = (n: number) => (n === 1 ? "noch 1 Karte" : `noch ${n} Karten`);

/** The round's size as the counter states it at the first card. */
export async function kartenAmStart(counter: Locator) {
  return Number((await counter.textContent())!.match(/noch (\d+)/)![1]);
}

/**
 * Types into an arcade field the way a child does: one key at a time. `fill()` sends the whole text as ONE multi-character
 * `insertText`, which the arcade's copy-paste lock (kopierSperre.ts) drops as a clipboard insert from the keyboard strip.
 */
export async function tippen(feld: Locator, text: string) {
  await feld.fill("");
  await feld.pressSequentially(text);
}

/** Login credentials for the seeded father (`fid`/`pin`) or a child (`childId`/`pin`). */
export interface LoginCredentials {
  id: string;
  pin: string;
}

/** Logs a supervisor in via id/PIN and waits for the dashboard to render. */
export async function vaterLogin(page: Page, credentials: LoginCredentials) {
  await page.goto("/vater");
  // Erst ausfüllen, wenn die Seite steht, und vor dem Klick prüfen, dass beide Werte noch drinstehen: im vollen Lauf
  // leerte ein spätes Neurendern einmal das Id-Feld, und der Login scheiterte mit „Id oder PIN falsch“ (Backlog-Lauf
  // 2026-11-13, `unit-anlegen-bleibt-im-bild` einzeln 3/3 grün). `toPass` füllt dann erneut statt zu raten.
  await expect(async () => {
    await page.locator("#fid").fill(credentials.id);
    await page.locator("#pin").fill(credentials.pin);
    await expect(page.locator("#fid")).toHaveValue(credentials.id, { timeout: 500 });
    await expect(page.locator("#pin")).toHaveValue(credentials.pin, { timeout: 500 });
  }).toPass({ timeout: 10_000 });
  await page.getByRole("button", { name: "Anmelden" }).click();
  await alsVaterStarten(page);
}

/**
 * Answers the step after the PIN (B-663) with "Als Vater" and waits for the Betreuen start page. One place for every
 * father login: the step and the start page's landmark change together, and fifteen copies of the wait would not.
 * Only for accounts with both roles - a teacher account never sees the step.
 */
export async function alsVaterStarten(page: Page) {
  await page.getByRole("button", { name: "Als Vater", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Heute", exact: true })).toBeVisible();
}

/**
 * Ends the current browser session before a role switch (B-1576). The session lives in localStorage, so
 * `clearCookies()` does nothing: `pugling.session` (`src/lib/auth.tsx`) restores the token on the next load, so both
 * keys go; the global widget switch stays.
 */
export async function abmelden(page: Page) {
  await page.evaluate(() => {
    localStorage.removeItem("pugling.session");
    localStorage.removeItem("pugling.token");
  });
}

/**
 * Logs a child in via id + on-screen PIN pad and starts the session. The start button follows the stored arcade
 * language (B-304): "▶ LOS" in German, "▶ GO" in English.
 */

export async function sohnLogin(page: Page, credentials: LoginCredentials) {
  await page.goto("/sohn");
  await page.locator("#childId").fill(credentials.id);
  for (const d of credentials.pin.split("")) {
    await page.locator(".keys button", { hasText: new RegExp(`^${d}$`) }).first().click();
  }
  await page.getByRole("button", { name: /^▶ (LOS|GO)$/ }).click();
}

/**
 * Creates a child on the children admin page (`/vater/kinder`, B-749) and returns its id (B-255). The id comes from the
 * create response, not from a table row: a name that already exists - a retried spec, a second child of the same name -
 * makes any row lookup by name ambiguous.
 */
export async function createChild(page: Page, name: string, pin: string): Promise<string> {
  await page.goto("/vater/kinder");
  await page.locator("#new-child-name").fill(name);
  await page.locator("#new-child-pin").fill(pin);
  // Bounded: a form the client refuses (e.g. a too short PIN) sends no request at all, and the screenshot of the form
  // error is worth more than the full test timeout.
  const created = page.waitForResponse((r) =>
    r.request().method() === "POST" && r.url().endsWith("/api/v1/supervisor/children"), { timeout: 10_000 });
  await page.getByRole("button", { name: "Kind anlegen" }).click();
  const response = await created;
  // A refused create fails here with its status and problem detail, not after a timeout with nothing to read.
  expect(response.ok(), `${response.status()} ${await response.text()}`).toBe(true);
  // Without this a missing id becomes the string "undefined", and the failure shows up as a row that never appears (B-357).
  const body = (await response.json()) as { id?: unknown };
  expect(typeof body.id, `create response without a numeric id: ${JSON.stringify(body)}`).toBe("number");
  const id = String(body.id);
  // The "Kinder" table has picked the child up, so the caller continues on a settled page. Its row carries the name as
  // a link and the id in a cell; either alone could repeat (a same-named child, a coin count equal to the id).
  await expect(page.getByRole("row")
    .filter({ has: page.getByRole("link", { name, exact: true }) })
    .filter({ has: page.getByRole("cell", { name: id, exact: true }) })).toBeVisible();
  return id;
}

/** The learn card's labels, German by default (Playwright pins German, B-294); `sprache.spec` plays it in English. */
export interface LernkartenTexte {
  aufdecken: string; abschreiben: string; erinnern: string; ok: string; aufgeben: string; weiter: string;
}

export const LERNKARTE_DE: LernkartenTexte = {
  aufdecken: "Aufdecken", abschreiben: "Schreib es ab", erinnern: "Und jetzt aus dem Kopf", ok: "OK",
  aufgeben: "Später nochmal", weiter: "Weiter →",
};

/**
 * Plays one learn card (B-598) through: uncover, copy, write from memory, continue. Returns the learnt word the card
 * showed. With `aufgeben` the last step ends with "Später nochmal" instead (B-643; "Weiß ich nicht" before).
 *
 * The first tap retries until the card reacts: right after a feedback sheet the round swallows taps for a moment
 * (`NACH_BLATT_MS`, so a held Enter cannot run through the card), and Playwright taps faster than a child.
 */
export async function lernkarteDurchspielen(page: Page, aufgeben = false, t: LernkartenTexte = LERNKARTE_DE): Promise<string> {
  const wortFeld = page.locator(".lernkarte-wort .rev");
  await expect(async () => {
    await page.getByRole("button", { name: t.aufdecken, exact: true }).click({ timeout: 2000 });
    await expect(wortFeld).toBeVisible({ timeout: 1000 });
  }).toPass();
  const wort = (await wortFeld.innerText()).replace(/^→\s*/, "").trim();
  const kopie = page.getByLabel(t.abschreiben, { exact: true });
  await expect(kopie).toBeVisible();
  await tippen(kopie, wort);
  await page.getByRole("button", { name: t.ok, exact: true }).click();
  if (aufgeben) {
    await page.getByRole("button", { name: t.aufgeben, exact: true }).click();
  } else {
    await tippen(page.getByLabel(t.erinnern, { exact: true }), wort);
    await page.getByRole("button", { name: t.ok, exact: true }).click();
  }
  await page.getByRole("button", { name: t.weiter, exact: true }).click();
  return wort;
}

/**
 * Plays the introduction round of a fresh position (B-419) and starts the quiz round: every never-seen card is met on a
 * learn card first (B-598), and the round's end offers "Jetzt abfragen". Specs about the quiz itself start from here, so
 * the introduction does not have to be restated in each of them. Expects to be on the practice screen.
 */
export async function introduceAndQuiz(page: Page, total: number) {
  const counter = lernZaehler(page);
  for (let i = 0; i < total; i++) {
    await expect(counter).toHaveText(nochKarten(total - i));
    // Since B-598 the first encounter is a learn card.
    await lernkarteDurchspielen(page);
  }
  await page.getByRole("button", { name: /Jetzt abfragen/ }).click();
  await expect(counter).toHaveText(nochKarten(total));
}

/**
 * Starts play from the learning path on the child's home screen (B-525). Since B-686 the node itself starts the round -
 * into practice, and straight into the test only when nothing is left to practise today. A child reaches the test
 * otherwise at the end of the practice round; a spec that is about the test itself opens the test route of the node's
 * position directly (the server still serves it - B-686 removed only the shortcut on the screen).
 *
 * Without `title` the plan must carry exactly one position; Playwright's strict mode fails otherwise.
 */
export async function pfadStart(page: Page, weg: "practice" | "test", title?: string) {
  const knoten = title
    ? page.locator(".pfad-zeile", { hasText: title }).locator(".pfad-knoten")
    : page.locator(".pfad-knoten");
  const ziel = await knoten.getAttribute("href");
  if (!ziel) throw new Error("pfadStart: the path node carries no link target");
  if (ziel.startsWith(`/sohn/${weg}/`)) {
    await knoten.click();
    await expect(page).toHaveURL(new RegExp(`/sohn/${weg}/`));
    return;
  }
  // The node leads the other way. Its tap handler still has to remember the node's plan (B-606), but nothing may follow
  // the link: a click cancelled in the capture phase runs React's onClick, and both the router (`defaultPrevented`) and
  // the browser leave it there. A ctrl-click instead opened the link in a second tab that played a round on its own.
  await knoten.evaluate((el: HTMLElement) => {
    window.addEventListener("click", (e) => e.preventDefault(), { capture: true, once: true });
    el.click();
  });
  await page.goto(`/sohn/${weg}/${ziel.split("/").pop()}`);
}
