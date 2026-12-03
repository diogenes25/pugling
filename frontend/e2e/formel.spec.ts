import { test, expect, type APIRequestContext } from "@playwright/test";
import { pfadStart, sohnLogin, tippen } from "./helpers";

/*
 * B-638 – eine Formel im Aufgabentext erscheint im Sohn-Web gesetzt (zugleich der Rollengang Sohn). Der Stoff entsteht
 * über die API: „Löse $x^2 = 9$“ → „3“ auf der Freitext-Stufe, gespielt im Abschlusstest. Die Vater-Seite (Editor,
 * Vorschau) trägt B-1461.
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
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { exerciseId, stage: 4, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });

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
