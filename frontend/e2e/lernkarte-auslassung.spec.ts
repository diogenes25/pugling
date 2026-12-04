import { test, expect, type APIRequestContext } from "@playwright/test";
import { LERNKARTE_DE, pfadStart, sohnLogin, tippen } from "./helpers";

/*
 * B-1544 – ein Wort mit „…“ auf der Lernkarte, aus dem Sohn-Sitz (zugleich der Rollengang Sohn von Sprint 1 der
 * PM-Sitzung 2026-12-04; beobachtet von Theodor am 2026-11-28). Der Stoff entsteht über die API: zwei Wörter mit
 * Auslassungszeichen in serieller Reihenfolge.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Karte 1 lässt sich so abschreiben, wie man am Handy tippt („solum...,“ ohne Leerzeichen) – rot ohne die Faltung am
 *    Auslassungszeichen im Client.
 * 2. Aus dem Kopf ohne „…“ (`non solum, sed etiam`) wertet der Server richtig – rot ohne die Form ohne Auslassungszeichen
 *    in `AnswerVariants`.
 * 3. Karte 2 geht über „Klappt nicht?“ mit Grund weiter zum Erinnern – rot ohne den Ausweg oder ohne die Meldung.
 * 4. Der Grund steht beim Vater unter den Rückmeldungen zur Karte – rot, wenn der Ausweg nichts schickt.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Lernkarte: ein Wort mit „…“ lässt sich abschreiben und ohne „…“ erinnern, der Ausweg meldet den Grund", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8643";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Auslasser ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Auslassungs-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Auslassungs-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Lektion 6", orderIndex: 1 });
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/vocabulary`, headers, {
    title: `Auslassung ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "la", targetLang: "de",
      items: [{ front: "non solum …, sed etiam", back: `nicht nur …, sondern auch ${RUN}` },
        { front: "aussi … que", back: `ebenso … wie ${RUN}` }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Auslassungs-Plan ${RUN}`, durationDays: 7, active: true });
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "practice");
  const zaehler = page.locator(".pill.cyan", { hasText: /Karte \d+ \/ \d+/ });
  const t = LERNKARTE_DE;
  const wortFeld = page.locator(".lernkarte-wort .rev");
  const aufdecken = async () => {
    await expect(async () => {
      await page.getByRole("button", { name: t.aufdecken, exact: true }).click({ timeout: 2000 });
      await expect(wortFeld).toBeVisible({ timeout: 1000 });
    }).toPass();
  };

  // Karte 1: abschreiben wie am Handy, aus dem Kopf ohne „…“.
  await expect(zaehler).toHaveText("Karte 1 / 2");
  await aufdecken();
  await expect(wortFeld).toContainText("non solum …, sed etiam");
  const kopie = page.getByLabel(t.abschreiben, { exact: true });
  await tippen(kopie, "non solum..., sed etiam");
  const ok = page.getByRole("button", { name: t.ok, exact: true });
  await expect(ok, "Abschrift mit „...“ direkt am Wort").toBeEnabled();
  await ok.click();
  await tippen(page.getByLabel(t.erinnern, { exact: true }), "non solum, sed etiam");
  const [review] = await Promise.all([
    page.waitForResponse((r) => r.url().includes("/review") && r.request().method() === "POST"),
    ok.click(),
  ]);
  expect((await review.json()).wasCorrect, "ohne „…“ aus dem Kopf ist richtig").toBe(true);
  await page.getByRole("button", { name: t.weiter, exact: true }).click();

  // Karte 2: der Ausweg mit Pflicht-Grund.
  await expect(zaehler).toHaveText("Karte 2 / 2");
  await aufdecken();
  await page.getByRole("button", { name: "Klappt nicht?" }).click();
  const senden = page.getByRole("button", { name: "Senden und weiter" });
  await expect(senden, "ohne Grund kein Weiter").toBeDisabled();
  const grund = `Ich finde die drei Punkte nicht ${RUN}`;
  await page.getByLabel("Warum klappt das Abschreiben nicht? (Pflicht)").fill(grund);
  const [meldung] = await Promise.all([
    page.waitForResponse((r) => r.url().includes("/feedback") && r.request().method() === "POST"),
    senden.click(),
  ]);
  expect(meldung.ok(), await meldung.text()).toBeTruthy();
  await expect(page.getByLabel(t.erinnern, { exact: true })).toBeVisible();
  await expect(page.getByLabel(t.abschreiben, { exact: true })).toHaveCount(0);

  // Der Vater liest den Grund an der Karte.
  const offen = await request.get(`/api/v1/supervisor/feedback?childId=${childId}`, { headers });
  expect(offen.ok(), await offen.text()).toBeTruthy();
  const eintraege = (await offen.json()) as { text: string | null; cue: string | null }[];
  expect(eintraege.some((e) => e.text?.includes(grund)), JSON.stringify(eintraege)).toBe(true);
});
