import { test, expect, type APIRequestContext } from "@playwright/test";
import { pfadStart, sohnLogin, lernZaehler, tippen } from "./helpers";

/*
 * B-1561 – die Hilfe-Leiter einer Regelaufgabe aus dem Sohn-Sitz (zugleich der Rollengang Sohn der Spur e, 2026-12-16): erst
 * Tipp, dann leichtere Form, dann die Auflösung mit Erklärung, und die Karte kommt am Rundenende wieder. Der Stoff entsteht
 * über die API; das Kind ist neu, weil je Kind und Fach genau ein aktiver Plan spielbar ist.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Eine frische Regelaufgabe bietet „Ich komme nicht weiter“ noch nicht an – rot, wenn der Server `canGiveUp` ohne die
 *    Hilfe davor setzt (Entscheidung des Vaters vom 2026-12-16: erst Hilfe, dann Auflösung).
 * 2. Nach dem Tipp bleibt der Knopf noch weg (die leichtere Form fehlt) – rot, wenn der Tipp allein genügt.
 * 3. Nach „Mach's mir leichter“ stehen die Wortanfänge da und der Knopf erscheint – rot ohne die Leiter auf der Regelaufgabe.
 * 4. Das Aufgeben zeigt Lösung und die Erklärung („Zum Merken“) und hängt die Karte ans Rundenende – rot, wenn die
 *    Auflösung die Erklärung verschweigt oder die Karte nicht wiederkommt (Zähler bleibt bei „noch 2 Karten“).
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Regelaufgabe: Tipp, leichter, dann Auflösung mit Erklärung – die Karte kommt am Rundenende wieder", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8643";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Hilfe-Kind ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Hilfe-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Hilfe-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Unit 1", orderIndex: 1 });
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/grammar`, headers, {
    title: `Pronomen ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: {
      instruction: "Setze das Pronomen ein.",
      tasks: [
        { prompt: "Il ___ parle. (mir)", answer: "me", ruleHint: "Das Objektpronomen steht vor dem Verb." },
        { prompt: "Il ___ parle. (dir)", answer: "te", ruleHint: "te heißt dir und steht vor dem Verb." },
      ],
    },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Hilfe-Plan ${RUN}`, durationDays: 7, active: true });
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "practice");
  const zaehler = lernZaehler(page);
  await expect(zaehler).toHaveText("noch 2 Karten");

  const aufgeben = page.getByRole("button", { name: "Ich komme nicht weiter" });
  const tipp = page.getByRole("button", { name: /Tipp/ });
  const leichter = page.getByRole("button", { name: "Mach's mir leichter" });

  // 1. Frisch: noch keine Auflösung.
  await expect(tipp).toBeVisible();
  await expect(aufgeben).toHaveCount(0);

  // 2. Nach dem Tipp fehlt noch die leichtere Form.
  await tipp.click();
  await expect(page.locator(".sub", { hasText: "Das Objektpronomen steht vor dem Verb." })).toBeVisible();
  await expect(aufgeben).toHaveCount(0);

  // 3. Leichter: Wortanfang und Länge, danach darf er aufgeben.
  await leichter.click();
  await expect(page.locator(".letterboxes input, [data-testid='wortanfang']").first()).toBeVisible();
  await expect(aufgeben).toBeVisible();

  // 4. Auflösung: Lösung und Erklärung, die Karte kommt wieder.
  const [res] = await Promise.all([
    page.waitForResponse((r) => r.url().includes("/review") && r.request().method() === "POST"),
    aufgeben.click(),
  ]);
  const outcome = await res.json();
  expect(outcome.wasCorrect, "aufgegeben ist nicht richtig").toBe(false);
  expect(outcome.expected).toBe("me");
  expect(outcome.repeatsAtEnd, "die Karte kommt am Rundenende wieder").toBe(true);
  const blatt = page.locator(".lektion-blatt");
  await expect(blatt).toContainText("me");
  await expect(blatt).toContainText("Zum Merken: Das Objektpronomen steht vor dem Verb.");
  await page.getByRole("button", { name: "Weiter" }).click();
  // Zwei Karten plus die wiederkehrende: nach dem Aufgeben stehen noch zwei Karten an (die zweite und die Wiederholung).
  await expect(zaehler).toHaveText("noch 2 Karten");
  await tippen(page.getByRole("textbox").first(), "te");
});
