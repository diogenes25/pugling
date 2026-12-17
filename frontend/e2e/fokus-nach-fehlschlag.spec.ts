import { test, expect, type APIRequestContext } from "@playwright/test";
import { pfadStart, sohnLogin } from "./helpers";

/*
 * B-1720 – Rollengang Sohn von Sprint 1 der PM-Sitzung 2026-12-12-b. Scheitert „Mach's mir leichter“ oder „Tipp“, bleibt der
 * Knopf für einen zweiten Versuch stehen – und der Fokus muss dorthin zurück. Das gehört in den echten Browser: Chromium nimmt
 * einem Knopf, der während des Abrufs `disabled` ist, den Fokus (er fällt auf <body>); happy-dom tut das nicht, die
 * Vitest-Fälle stellen es nur nach.
 *
 * Der Stoff entsteht über die API (ein Lückentext mit Speicher-Lücke, Stufe 4 Freitext: getippt, mit Tipp und „leichter“ –
 * auf Stufe 3 ist die Bedeutung seit B-1540 Material und kein Tipp). Den
 * Fehlschlag liefert `page.route` – der echte Server schaltet sonst leichter.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. „Mach's mir leichter“ scheitert: die Meldung steht in der Ansage, der Knopf hat den Fokus – rot, wenn der Fokus auf
 *    <body> bleibt (der `catch` von `easier` trägt seinen Knopf nicht ein).
 * 2. „Tipp“ scheitert ebenso – rot, wenn die Senke nur noch „leichter“ kennte (B-1600 rückwärts gebrochen).
 * 3. Ein Tastendruck danach landet wieder auf dem Knopf, nicht im Nichts: Enter löst ihn erneut aus – rot wie 1.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Fehlschlag von „leichter“ und „Tipp“: der Fokus kommt auf den Knopf zurück", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8720";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Fokus-Kind ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Englisch-Fokus ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Fokus-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: "en", targetLanguage: "de", notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Unit 1", orderIndex: 1 });
  const vokabel = await request.post("/api/v1/creator/vocabulary", {
    headers, data: { sourceLanguage: "en", targetLanguage: "de", word: `tower${RUN}`, translation: `der Turm ${RUN}` },
  });
  expect(vokabel.ok(), await vokabel.text()).toBeTruthy();
  const key = (await vokabel.json()).key as string;
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/cloze`, headers, {
    title: `Fokus-Lücke ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { text: "The {{1}} is high.", gaps: [{ index: 1, answer: "", vocabKey: key }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Fokus-Plan ${RUN}`, durationDays: 7, active: true });
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { exerciseId, stage: 4, cadence: "Daily", useLeitner: true, orderStrategy: "Serial" });

  const problem = (code: string, title: string, status: number) => ({
    status, contentType: "application/problem+json", body: JSON.stringify({ title, status, code }),
  });
  await page.route("**/easier", (r) => r.fulfill(problem("cannot_ease", "This card cannot be made easier.", 409)));
  await page.route("**/hint", (r) => r.fulfill(problem("not_found", "This card has no hint.", 404)));

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "practice");
  const ansage = page.locator(".live-region").first();

  // 1. „leichter“ scheitert – der Fokus steht wieder auf dem Knopf.
  const leichter = page.getByRole("button", { name: "Mach's mir leichter", exact: true });
  await expect(leichter).toBeVisible();
  await Promise.all([page.waitForResponse((r) => r.url().endsWith("/easier")), leichter.click()]);
  await expect(ansage).not.toBeEmpty();
  await expect(leichter).toBeEnabled();
  await expect(leichter).toBeFocused();

  // 3. Enter trifft den Knopf erneut – ein zweiter Abruf geht hinaus.
  await Promise.all([page.waitForResponse((r) => r.url().endsWith("/easier")), page.keyboard.press("Enter")]);
  await expect(leichter).toBeFocused();

  // 2. „Tipp“ scheitert ebenso.
  const tipp = page.getByRole("button", { name: "💡 Tipp", exact: true });
  await Promise.all([page.waitForResponse((r) => r.url().endsWith("/hint")), tipp.click()]);
  await expect(ansage).toContainText("Tipp");
  await expect(tipp).toBeFocused();
});
