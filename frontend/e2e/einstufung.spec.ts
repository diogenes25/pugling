import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin, tippen } from "./helpers";

/*
 * B-4300 – der Einstufungstest einer Vokabel-Position. Die Regeln (Angebot, Münzen 0, ein Sitzen) prüfen `PlacementTests`
 * und `SohnBonus.test.tsx`; hier liegt, was nur die laufende App zeigt: dass der Server das Angebot meldet, der Link unter dem
 * Pfad-Knoten steht, der Lauf über die Einstufungs-Route ohne Münzen-Sprache endet und der Link danach verschwindet.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar. Der Einstieg ist der Link am Knoten, nie eine
 * Direkt-URL.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json())[key] as number;
}

test("Der Einstufungstest steht am Pfad-Knoten, zahlt keine Münzen und verschwindet nach dem Sitzen", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8654";
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: `Einstufung ${RUN}`, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Einstufung-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Einstufung-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const TITLE = `Einstufung ${RUN}`;
  const exId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: TITLE, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: [{ front: `tree ${RUN}`, back: "Baum" }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater, { childId, subjectId, title: `Plan ${RUN}`, durationDays: 7, active: true });
  // allowShortList: die Spec rechnet mit genau diesem einen Wort; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { allowShortList: true, exerciseId: exId, stage: 4, cadence: "Daily", useLeitner: true, penaltyCoins: 0 });

  await sohnLogin(page, { id: String(childId), pin });
  const angebot = page.getByRole("link", { name: /Schon gekonnt/ });
  await expect(angebot).toHaveCount(1);
  await expect(angebot).toHaveAccessibleName(new RegExp(TITLE));

  await angebot.click();
  await expect(page).toHaveURL(new RegExp(`/sohn/einstufung/${planId}/\\d+$`));
  await expect(page.getByText(/keine Münzen/)).toBeVisible();
  // Die Karte nennt das Wort in der Ausgangssprache oder der Lernsprache; getippt wird das jeweils andere.
  const frage = page.getByText(/^(Baum|tree \w+)$/).first();
  await expect(frage).toBeVisible();
  await tippen(page.getByPlaceholder("Lösung…"), (await frage.innerText()) === "Baum" ? `tree ${RUN}` : "Baum");
  await page.getByRole("button", { name: /Weiter|Prüfen/ }).click();

  await expect(page.getByText(/1 Wort kannst du schon/)).toBeVisible();
  await expect(page.getByText(/Münzen verdient/)).toHaveCount(0);
  await page.getByRole("button", { name: "Zurück zur Startseite" }).click();

  // Ein Sitzen: das Angebot ist weg, der Knoten bleibt.
  await expect(page.locator(".pfad-knoten")).toHaveCount(1);
  await expect(page.getByRole("link", { name: /Schon gekonnt/ })).toHaveCount(0);
});
