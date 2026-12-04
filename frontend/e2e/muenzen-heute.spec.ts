import { test, expect, type APIRequestContext } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-955 (Rollengang Vater): ein Wort, eine Zahl. Das Kind besteht heute einen Test und verdient damit Münzen; der Vater liest
 * auf der Startseite „Münzen heute“ und findet im Kind-Hub dieselbe Zahl unter demselben Wort, während Bonus und Spiel ihre
 * eigenen Worte tragen.
 *
 * Rot, wenn die Kopfzahl im Kind-Hub fehlt, eine andere Zahl zeigt als die Startseite, oder ein Abschnitt wieder „Münzen
 * heute“ bzw. „Heute verdient“ für seinen Teil sagt. Eigene Datei (eine Fläche je Spec, B-109).
 */

const FATHER = { id: "1", pin: "0000" };
const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return (await res.json())[key] as number;
}

test("Der Vater liest „Münzen heute“ auf Startseite und Kind-Hub als dieselbe Zahl", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  // Ein Kind, das heute per bestandenem Test Münzen verdient – sonst wäre „0 = 0“ kein Vergleich.
  const pin = "6" + String(Date.now() % 1000).padStart(3, "0");
  const name = `Muenz ${RUN}`;
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Muenzfach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, { name: `Muenzreihe ${RUN}`, subjectId });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: "Unit 1", orderIndex: 1 });
  const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: `Muenzwoerter ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: [{ front: `cat ${RUN}`, back: "Katze" }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater,
    { childId, subjectId, title: `Muenzplan ${RUN}`, durationDays: 7, active: true });
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  const positionId = await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { allowShortList: true, exerciseId, cadence: "Daily", stage: 4 });

  const kindLogin = await request.post("/api/v1/auth/child", { data: { childId, pin } });
  expect(kindLogin.ok(), await kindLogin.text()).toBeTruthy();
  const kind = { Authorization: `Bearer ${(await kindLogin.json()).token}` };
  const tests = `/api/v1/student/study-plans/${planId}/positions/${positionId}/tests`;
  const attemptId = await postId(request, tests, kind, {}, "attemptId");
  const submit = await request.post(`${tests}/${attemptId}/submit`, { headers: kind, data: { answers: [{ itemIndex: 0, givenAnswer: `cat ${RUN}` }] } });
  expect(submit.ok(), await submit.text()).toBeTruthy();

  await vaterLogin(page, FATHER);
  await page.goto("/vater");
  const karte = page.locator("li.card", { has: page.getByRole("link", { name, exact: true }) });
  const zeile = (await karte.locator(".vater-heute-zahlen").textContent()) ?? "";
  const startseite = /Münzen heute: (\d+)/.exec(zeile)?.[1];
  expect(Number(startseite), `Startseite zeigt „${startseite}“`).toBeGreaterThan(0);

  await page.goto(`/vater/kind/${childId}?bereich=einstellungen`);
  await expect(page.getByText(`Münzen heute: ${startseite}`, { exact: true })).toBeVisible();
  await expect(page.getByText(/^Bonus-Münzen heute: /)).toBeVisible();
  await expect(page.getByText(/· Spiel-Münzen heute: /)).toBeVisible();
  // Kein Abschnitt sagt mehr das Wort der Summe oder das alte „Heute verdient“.
  await expect(page.getByText(/· Münzen heute:|Heute verdient:/)).toHaveCount(0);
});
