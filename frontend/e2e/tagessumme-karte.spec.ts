import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin } from "./helpers";

/*
 * B-1032 – der Rollengang zur Tagessumme: vor der ersten Antwort steht auf der Startseite keine Münz-Karte; nach einer Runde
 * zeigt „Münzen heute“ die Summe des Tages als eine Zahl. Aufbau wie `beute.spec.ts` (eigenes Kind, „Aa-“).
 *
 * Eigenes Kind, Name vorne sortiert („Aa-“): die geteilte E2E-DB trägt über hundert Kinder.
 */

const RUN = Date.now().toString(36).slice(-5);
const WORDS = [["dog", "Hund"], ["cat", "Katze"], ["house", "Haus"]] as const;

test.use({ viewport: { width: 375, height: 812 } });

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json())[key] as number;
}

test("Tagessumme: erst keine Karte, nach der Runde „Münzen heute“ mit der Summe des Tages", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8657";
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: `Aa-Summe ${RUN}`, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Beute-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Beute-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: `Tiere ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: WORDS.map(([front, back]) => ({ front, back })) },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater, { childId, subjectId, title: `Beute-Plan ${RUN}`, durationDays: 7, active: true });
  // Stufe 1 (beide Seiten zeigen): eine durchgespielte Runde erfüllt das Tagesziel – ohne Test. allowShortList: die Spec
  // rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  const positionId = await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { allowShortList: true, exerciseId, stage: 1, cadence: "Daily", useLeitner: false, pointsGoalMet: 15 });

  await sohnLogin(page, { id: String(childId), pin });
  await expect(page.getByRole("region", { name: "Tagestruhe" })).toContainText("Noch 1 Tagesziel");
  // Vor der ersten Antwort gibt es nichts zu summieren – keine „+0“-Karte.
  await expect(page.getByRole("region", { name: "Münzen heute" })).toHaveCount(0);
  // Über den Knoten statt per goto: das Üben findet seinen Plan nur im gemerkten Plan der Mission (B-686), ein
  // nackter Direktaufruf springt zurück auf die Startseite.
  await page.locator(".pfad-knoten").first().click();
  await expect(page).toHaveURL(new RegExp(`/sohn/practice/${positionId}$`));

  const ende = page.getByRole("heading", { name: "RUNDE FERTIG!" });
  // Das Rundenende kann zwischen Prüfung und Klick eintreten (langsamer Server): ein verpasster Klick ist dann kein Fehler.
  for (let i = 0; i < WORDS.length * 2 && !(await ende.isVisible()); i++) {
    const weiter = page.getByRole("button", { name: /^Weiter/ }).first();
    await expect(weiter.or(ende)).toBeVisible();
    await weiter.click({ timeout: 5_000 }).catch(() => {});
  }
  await expect(ende).toBeVisible();

  // Das Rundenende ist ein Bild vom Server (B-1154); die Tagessumme steht erst auf der Startseite als eigene Karte.
  await page.getByRole("group", { name: "Beute der Runde" }).getByRole("button", { name: "Zur Truhe" }).click();
  await expect(page).toHaveURL(/\/sohn$/);
  const heute = page.getByRole("region", { name: "Münzen heute" });
  await expect(heute).toBeVisible();
  await expect(heute).toContainText(/\+\d+ 🪙/);
});
