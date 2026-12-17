import { test, expect, type APIRequestContext } from "@playwright/test";
import { pfadStart, sohnLogin, tippen, vaterLogin } from "./helpers";

/*
 * B-223 – der Tipp kostet (zugleich der Rollengang Sohn + Vater). Der Stoff entsteht über die API: ein Lückentext mit einer
 * Speicher-Lücke auf der Freitext-Stufe (4) – dort ist der Tipp die deutsche Bedeutung (auf den Stufen „Übersetzung + …“ ist sie
 * seit B-1540 offenes Material, kein Tipp), und ein Lückentext kennt keine
 * Lernkarte, die Karte kommt also sofort getippt.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Die Karte zeigt den Tipp-Knopf, aber nicht den Text – rot, wenn `hasHint` fehlt oder der Text mit der Karte reist.
 * 2. Der Knopf holt den Text beim Server (`POST …/cards/0/hint`) und sagt, was er kostet – rot ohne Abruf oder ohne
 *    Kostenzeile.
 * 3. Richtig getippt: der Vater liest im Konto die Buchung „(mit Tipp, ½)" mit dem Betrag, den der Sohn bekam – rot, wenn
 *    der Stempel fehlt oder die Buchung den Tipp nicht nennt. Die Halbierung selbst tragen `TippKostetTests` und
 *    `ScoringServiceBoundaryTests`; hier wird nur der Weg bis ins Konto gegangen.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Tipp kostet: der Sohn holt ihn, der Vater sieht die halbe Buchung", async ({ page, browser, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8223";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Tipp-Kind ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Englisch-Tipp ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Tipp-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: "en", targetLanguage: "de", notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Unit 1", orderIndex: 1 });
  const wort = `castle${RUN}`;
  const bedeutung = `die Burg ${RUN}`;
  const vokabel = await request.post("/api/v1/creator/vocabulary", {
    headers, data: { sourceLanguage: "en", targetLanguage: "de", word: wort, translation: bedeutung },
  });
  expect(vokabel.ok(), await vokabel.text()).toBeTruthy();
  const key = (await vokabel.json()).key as string;
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/cloze`, headers, {
    title: `Tipp-Lücke ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { text: "The {{1}} is old.", gaps: [{ index: 1, answer: "", vocabKey: key }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Tipp-Plan ${RUN}`, durationDays: 7, active: true });
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { exerciseId, stage: 4, cadence: "Daily", useLeitner: true, orderStrategy: "Serial" });

  // ---------- Sohn ----------
  const sohnCtx = await browser.newContext();
  const sohn = await sohnCtx.newPage();
  await sohnLogin(sohn, { id: String(childId), pin: childPin });
  await pfadStart(sohn, "practice");

  // 1. Knopf ja, Text nein.
  const knopf = sohn.getByRole("button", { name: "💡 Tipp", exact: true });
  // B-1600: die Kosten beschreiben den Knopf schon vor dem Drücken.
  await expect(knopf).toHaveAccessibleDescription("Kostet die Hälfte der Münzen");
  await expect(knopf).toBeVisible();
  await expect(sohn.getByText(bedeutung)).toHaveCount(0);

  // 2. Der Abruf geht an den Server; Text und Kosten stehen danach da.
  const [abruf] = await Promise.all([
    sohn.waitForResponse((r) => r.url().includes("/cards/0/hint") && r.request().method() === "POST"),
    knopf.click(),
  ]);
  expect(abruf.status()).toBe(200);
  // Sichtbar in der Tipp-Zeile; dieselben Worte sagt die sr-only-Region an (Review des Merges 2026-12-04).
  await expect(sohn.locator(".sub").getByText(bedeutung)).toBeVisible();
  await expect(sohn.locator(".sub").getByText("Kostet die Hälfte der Münzen")).toBeVisible();
  await expect(sohn.getByTestId("tipp-ansage")).toContainText("Kostet die Hälfte der Münzen");
  await expect(knopf).toHaveCount(0);

  // 3. Richtig getippt …
  const feld = sohn.getByRole("textbox").first();
  await tippen(feld, wort);
  const [antwort] = await Promise.all([
    sohn.waitForResponse((r) => r.url().includes("/review") && r.request().method() === "POST"),
    feld.press("Enter"),
  ]);
  const outcome = await antwort.json() as { wasCorrect: boolean; awarded: number };
  expect(outcome.wasCorrect).toBe(true);
  await sohnCtx.close();

  // ---------- Vater: Konto ----------
  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.goto(`/vater/konto?childId=${childId}`);
  const zeile = page.getByRole("row", { name: /mit Tipp, ½/ });
  await expect(zeile).toBeVisible();
  await expect(zeile).toContainText(`+${outcome.awarded} 🪙`);
});
