import { test, expect, type APIRequestContext } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-777 – Rollengang Sprint 101: Das Kind hat heute geantwortet (ein Test, nicht bestanden), aber noch kein Ziel
 * geschafft und keine Punkte. Auf der Vater-Startseite steht es auf „dran“, nicht auf „offen“, unter „Antworten“. Die
 * Regel hält der Server (`ChildrenDashboardAnswersTests.Geuebt_Heisst_Geantwortet_Auch_Ohne_Ziel_Und_Punkte`); die Spec
 * belegt, dass sie auf der Seite ankommt. Rot, wenn `practiced` die Antworten nicht mitzählt.
 *
 * Eigenes Kind: In der geteilten DB hängt jede Karte am Namen.
 */

const RUN = Date.now().toString(36).slice(-5);
const WORDS = [["dog", "Hund"], ["cat", "Katze"], ["house", "Haus"], ["tree", "Baum"]] as const;

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json())[key] as number;
}

test("Vater-Startseite: ein Kind mit Antworten, aber ohne Ziel, steht auf „dran“", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8777";
  const name = `Dran ${RUN}`;
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Dran-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Dran-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: `Tiere ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: WORDS.map(([front, back]) => ({ front, back })) },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater, { childId, subjectId, title: `Dran-Plan ${RUN}`, durationDays: 7, active: true });
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  const positionId = await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false });

  // Das Kind antwortet: ein Test mit lauter falschen Antworten – vier Antworten, kein Ziel, keine Punkte.
  const kindLogin = await request.post("/api/v1/auth/child", { data: { childId, pin } });
  expect(kindLogin.ok(), await kindLogin.text()).toBeTruthy();
  const kind = { Authorization: `Bearer ${(await kindLogin.json()).token}` };
  const tests = `/api/v1/student/study-plans/${planId}/positions/${positionId}/tests`;
  const attemptId = await postId(request, tests, kind, {}, "attemptId");
  const submit = await request.post(`${tests}/${attemptId}/submit`, {
    headers: kind, data: { answers: WORDS.map((_, itemIndex) => ({ itemIndex, givenAnswer: "falsch" })) },
  });
  expect(submit.ok(), await submit.text()).toBeTruthy();

  await vaterLogin(page, { id: "1", pin: "0000" });
  const karte = page.getByRole("list", { name: "Kinder heute" }).getByRole("listitem").filter({ hasText: name });
  await expect(karte).toContainText("4 Antworten");
  // Seit B-1636 heißt die Zeile „Ziele heute 0/1“ (Tagesziele getrennt von den Wochenzielen).
  await expect(karte).toContainText("Ziele heute 0/1");
  await expect(karte.locator(".pill")).toHaveText("dran");
}, );
