import { test, expect, type APIRequestContext } from "@playwright/test";
import { pfadStart, sohnLogin, tippen, vaterLogin } from "./helpers";

/*
 * B-638 – eine Formel im Aufgabentext erscheint im Sohn-Web gesetzt (zugleich der Rollengang Sohn). Der Stoff entsteht
 * über die API: „Löse $x^2 = 9$“ → „3“ auf der Freitext-Stufe, gespielt im Abschlusstest. Die Vater-Seite (Editor,
 * Vorschau) trägt B-1461, im zweiten Test unten.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Die Karte zeigt eine gesetzte Formel (`.katex` mit MathML) und keinen Quelltext – rot, wenn `ClozePrompt` roh
 *    rendert, der dynamische Import im Browser scheitert oder KaTeX im echten Dokument wirft (dann stünde `$x^2 = 9$`).
 * 2. Die Ansage sagt „Formel“, nie LaTeX – rot, wenn `TaskAnnouncer` den Quelltext durchreicht.
 * 3. Die Seite zeigt den Formelstil (KaTeX-Schrift geladen) – rot, wenn das CSS nicht mitkommt (die Formel stünde in
 *    der Grundschrift, Hochzahlen falsch gesetzt).
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Formel: gesetzt auf der Karte, als „Formel“ angesagt", async ({ page, request }) => {
  const fehler: string[] = [];
  page.on("pageerror", (e) => fehler.push(e.message));

  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8638";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Formel-Kind ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Mathe-Formel ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Formel-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: "de", targetLanguage: "de", notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Kapitel IV", orderIndex: 1 });
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/vocabulary`, headers, {
    title: `Formel ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "back-to-front", sourceLang: "de", targetLang: "de",
      items: [{ front: "3", back: `Löse $x^2 = 9$ für x > 0 (${RUN})` }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Formel-Plan ${RUN}`, durationDays: 7, active: true });
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "test");

  // 1. Gesetzt, mit MathML für die Hilfstechnik, ohne Quelltext.
  const aufgabe = page.locator(".fcard .word");
  await expect(aufgabe.locator(".katex")).toBeVisible();
  await expect(aufgabe.locator(".katex math")).toHaveCount(1);
  await expect(aufgabe).not.toContainText("$");
  await expect(aufgabe).toContainText("Löse");

  // 2. Die Ansage nennt die Formel, liest sie nicht vor.
  const ansage = page.locator('p[role="status"][aria-live="polite"]', { hasText: "Löse" });
  await expect(ansage).toContainText("Löse Formel für x > 0");
  await expect(ansage).not.toContainText("^");

  // 3. Der Formelstil ist geladen: KaTeX setzt seine eigene Schrift.
  const schrift = await aufgabe.locator(".katex").first().evaluate((el) => getComputedStyle(el).fontFamily);
  expect(schrift).toContain("KaTeX_Main");

  // Die Karte bleibt spielbar.
  await tippen(page.getByLabel("Lösung", { exact: true }), "3");
  await page.getByRole("button", { name: "Weiter →", exact: true }).click();
  await expect(page.locator(".richtig, .test-prompt").first()).toBeVisible();
  expect(fehler).toEqual([]);
});

/*
 * B-1461 AK 3 – der Vater legt im Editor einen Lückentext mit Formel an (zugleich der Rollengang Creator/Vater).
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Unter dem Textfeld steht die gesetzte Vorschauzeile – rot, wenn das Feld keine `FormelVorschau` trägt oder die
 *    Zeile im echten Browser nicht setzt.
 * 2. Ein Feld ohne Formel trägt keine Vorschauzeile – rot, wenn die Zeile unter jedem Feld steht.
 * 3. Der Testmodus („Ausprobieren“) zeigt die Formel auf dem Auswahlknopf der Wortbank gesetzt – rot, wenn der Knopf
 *    den Quelltext zeigt. (Die Formel im Text setzt `ClozePrompt` schon seit B-638; die übrigen neuen Stellen des
 *    Testmodus hält `ExercisePreviewModal.test.tsx`.)
 * 4. Der Sohn sieht dieselbe Formel auf seiner Karte – rot, wenn der Editor die Formel beim Speichern verändert.
 * B-1543 (in 1): die Vorschau des Lückentexts zeigt die Lücke als „…“ statt `{{1}}` und beschreibt das Textfeld.
 * B-1510 (in 3): eine in der Wortbank gewählte Formel steht gesetzt in ihrer Lücke im Text.
 */
test("Formel: der Vater sieht sie im Editor und im Testmodus, der Sohn auf der Karte", async ({ page, request }) => {
  const fehler: string[] = [];
  page.on("pageerror", (e) => fehler.push(e.message));

  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8639";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Formel-Vater-Kind ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Mathe-Editor ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Editor-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Kapitel V", orderIndex: 1 });

  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.goto(`/vater/exercises/neu?subjectId=${subjectId}&seriesId=${seriesId}&seriesUnitId=${unitId}`);
  await expect(page.locator('select[aria-label="Unit"]')).toHaveValue(String(unitId));
  await page.locator('select[aria-label="Übungstyp"]').selectOption("Cloze");
  const titel = `Formel-Lücke ${RUN}`;
  await page.locator("#ex-title").fill(titel);

  // 1. Die Vorschauzeile unter dem Textfeld.
  const text = page.getByPlaceholder("Je {{1}} du pain à la {{2}}.");
  await text.fill("Die kleinere Lösung von $x^2 - 6x + 8 = 0$ ist {{1}}.");
  const feld = page.locator(".field", { has: text });
  await expect(feld.locator(".formel-vorschau .katex")).toBeVisible();
  await expect(feld.locator(".formel-vorschau")).toContainText("So sieht es das Kind:");
  await expect(feld.locator(".formel-vorschau annotation")).toHaveText("x^2 - 6x + 8 = 0");
  // B-1543: die Vorschau zeigt die Lücke wie beim Kind, nicht `{{1}}`, und das Feld nennt sie für die Hilfstechnik.
  await expect(feld.locator(".formel-vorschau")).not.toContainText("{{");
  await expect(feld.locator(".formel-vorschau").getByRole("img", { name: "Lücke 1" })).toHaveText("…");
  const vorschauId = await feld.locator(".formel-vorschau").getAttribute("id");
  await expect(text).toHaveAttribute("aria-describedby", vorschauId!);

  // 2. Die Lösung „2“ trägt keine Formel – und darum keine Zeile.
  await page.getByLabel("Lösung", { exact: true }).fill("2");
  await expect(page.locator(".formel-vorschau")).toHaveCount(1);

  // Der Wortpool: ein Bruch als Ablenker, dazu die Lösung. Er trägt die Auswahl im Testmodus (Schritt 3).
  await page.getByRole("button", { name: "+ Wort", exact: true }).click();
  await page.getByLabel("Wort 1", { exact: true }).fill("2");
  await page.getByRole("button", { name: "+ Wort", exact: true }).click();
  await page.getByLabel("Wort 2", { exact: true }).fill("$\\frac{1}{2}$");
  await expect(page.locator(".formel-vorschau")).toHaveCount(2);

  const angelegt = page.waitForResponse((r) => r.request().method() === "POST" && r.url().endsWith(`/units/${unitId}/cloze`));
  await page.getByRole("button", { name: "Übung anlegen" }).click();
  const antwort = await angelegt;
  expect(antwort.status(), await antwort.text()).toBe(201);
  const exerciseId = (await antwort.json()).id as number;
  await expect(page.getByText(`Übung „${titel}" angelegt.`)).toBeVisible();

  // 3. Der Testmodus zeigt die Formel gesetzt – im Text (das trug `ClozePrompt` schon vor B-1461) und auf dem
  //    Auswahlknopf der Wortbank (das ist neu: rot, wenn der Knopf `{c}` statt `MathText` rendert).
  await page.getByRole("button", { name: "🧪 Ausprobieren" }).click();
  const dialog = page.getByRole("dialog");
  await expect(dialog.locator(".cloze-prompt .katex")).toBeVisible();
  await dialog.getByLabel("Abfrageform").selectOption({ label: "Wortbank" });
  const auswahl = dialog.getByRole("group", { name: "Antwortmöglichkeiten" });
  await expect(auswahl.locator(".katex annotation")).toHaveText("\\frac{1}{2}");
  await expect(auswahl).not.toContainText("$");
  // B-1510: die gewählte Formel steht gesetzt in ihrer Lücke und heißt „Formel“ – rot, wenn die Lücke `$\frac{1}{2}$` roh zeigt.
  await auswahl.getByRole("button").filter({ has: page.locator(".katex") }).click();
  // Der Text hat eine Lücke: sie bleibt nach der Wahl die gefragte und heißt darum „gesuchte Lücke“.
  const luecke = dialog.getByRole("button", { name: "gesuchte Lücke: Formel", exact: true });
  await expect(luecke.locator(".katex annotation")).toHaveText("\\frac{1}{2}");
  await expect(luecke).not.toContainText("$");
  await page.keyboard.press("Escape");

  // 4. Der Sohn sieht dieselbe Formel.
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Editor-Plan ${RUN}`, durationDays: 7, active: true });
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });
  await page.evaluate(() => localStorage.clear());
  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "test");
  const karte = page.locator(".cloze-prompt");
  await expect(karte.locator(".katex annotation")).toHaveText("x^2 - 6x + 8 = 0");
  await expect(karte).not.toContainText("$");
  expect(fehler).toEqual([]);
});
