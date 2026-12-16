import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin } from "./helpers";

/*
 * B-1157, Stufe b – Rollengang zum Sammelalbum: das Kind tippt ein Wort frei und richtig (Wissensgrad 100 → Karte), geht über die
 * Erfolge ins Album und sieht „1 von 3“ in der Unit. Die Regeln (Schwelle, Seltenheit, genau eine Karte) hält der Server
 * (`SammelkartenTests`); hier zählt nur der sichtbare Weg. Das Wort läuft über die API, das Album über die Oberfläche.
 * Eigenes Kind, Name vorne sortiert („Aa-“): die geteilte E2E-DB trägt über hundert Kinder.
 */

const RUN = Date.now().toString(36).slice(-5);
const WORDS = [["dog", "Hund"], ["cat", "Katze"], ["house", "Haus"]] as const;

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json())[key] as number;
}

test("ein frei getipptes Wort wird eine Karte und steht im Album der Unit", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8657";
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: `Aa-Album ${RUN}`, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Album-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Album-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Album-Unit ${RUN}`, orderIndex: 1 });
  const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: `Tiere ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: WORDS.map(([front, back]) => ({ front, back })) },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater, { childId, subjectId, title: `Album-Plan ${RUN}`, durationDays: 7, active: true });
  // Stufe 4 = freies Tippen: nur eine frei getippte Antwort hebt den Wissensgrad auf 100.
  const positionId = await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false, pointsGoalMet: 15 });

  const kind = await request.post("/api/v1/auth/child", { data: { childId, pin } });
  expect(kind.ok(), await kind.text()).toBeTruthy();
  const kindKopf = { Authorization: `Bearer ${(await kind.json()).token}` };
  const base = `/api/v1/student/study-plans/${planId}/positions/${positionId}/practice-sessions`;
  // Eine eigene Runde je Versuch: ein Fehlversuch derselben Runde wertet die Wiederholung nicht (Anti-Farming).
  const review = async (answer: string) => {
    const sessionId = await postId(request, base, kindKopf, {});
    const res = await request.post(`${base}/${sessionId}/review`, { headers: kindKopf, data: { itemIndex: 0, givenAnswer: answer } });
    expect(res.ok(), await res.text()).toBeTruthy();
    return res.json();
  };
  // Der Server fragt hier die Vorderseite ab („expected: dog“): frei getippt und richtig → Wissensgrad 100.
  // Die erste Begegnung ist eine Lernkarte (Gewicht 60, unter der Schwelle); erst die zweite Runde fragt frei ab.
  await review(WORDS[0][0]);
  const antwort = await review(WORDS[0][0]);
  expect(antwort.knowledge.to).toBeGreaterThanOrEqual(80);

  await sohnLogin(page, { id: String(childId), pin });
  await page.getByRole("link", { name: /Erfolge/ }).click();
  await page.getByRole("link", { name: /Mein Album/ }).click();
  await expect(page).toHaveURL(/\/sohn\/album$/);
  const seite = page.getByRole("region", { name: `Album-Unit ${RUN}` });
  await expect(seite).toContainText("1 von 3");
  await expect(seite).toContainText("gewöhnlich");
});
