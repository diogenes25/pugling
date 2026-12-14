import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin } from "./helpers";

/*
 * B-1154, AK 6 – der Rollengang zum Beute-Bild auf dem Handy: das Kind spielt eine Runde, die sein Tagesziel erfüllt,
 * und sieht am Rundenende, was sie gebracht hat – den Zielbonus und „Truhe verdient!“ –, mit einem Knopf zur Startseite,
 * wo die Truhe bereitsteht (angekündigt, nicht geöffnet). Die Regeln (Stempel an jeder Buchung, zweites `end` bucht
 * nichts) hält der Server (`BeuteTests`). Aufbau wie `truhe.spec.ts`.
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

test("Runde mit erfülltem Tagesziel: das Beute-Bild zeigt Zielbonus und Truhe verdient", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8656";
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: `Aa-Beute ${RUN}`, pin });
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
  // Über den Knoten statt per goto: das Üben findet seinen Plan nur im gemerkten Plan der Mission (B-686), ein
  // nackter Direktaufruf springt zurück auf die Startseite.
  await page.locator(".pfad-knoten").first().click();
  await expect(page).toHaveURL(new RegExp(`/sohn/practice/${positionId}$`));

  const ende = page.getByRole("heading", { name: "RUNDE FERTIG!" });
  for (let i = 0; i < WORDS.length * 2 && !(await ende.isVisible()); i++) {
    const weiter = page.getByRole("button", { name: /^Weiter/ }).first();
    await expect(weiter.or(ende)).toBeVisible();
    if (await ende.isVisible()) break;
    await weiter.click();
  }
  await expect(ende).toBeVisible();

  const beute = page.getByRole("group", { name: "Beute der Runde" });
  await expect(beute).toContainText("Zielbonus +15 🪙");
  await expect(beute).toContainText("🎁 Truhe verdient!");
  await expect(beute).toContainText("🔥 Serie: 1 Tag");
  // Keine Abzüge im Bild (Entscheidung 6).
  await expect(beute).not.toContainText("−");

  await beute.getByRole("button", { name: "Zur Truhe" }).click();
  await expect(page).toHaveURL(/\/sohn$/);
  const truhe = page.getByRole("region", { name: "Tagestruhe" });
  await expect(truhe).toHaveClass(/bereit/);
  await expect(truhe.getByRole("button", { name: "Truhe öffnen" })).toBeVisible();
});
