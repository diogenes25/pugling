import { test, expect, type APIRequestContext } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-1693 – Rollengang Nachtlauf c 2026-12-11: das Kind hat sein Tagesziel geschafft, das Wochenziel läuft noch. Auf der
 * Vater-Startseite sagt die Pille „✓ Tagesziel geschafft“, die Zeile ist hervorgehoben und darunter steht „Ziele heute 1/1 ·
 * Woche 0/1“ – vorher stand dort „dran“. Die Regel prüft `VaterDashboard.test.tsx`; die Spec belegt, dass die Zahlen des
 * Servers auf der Seite so ankommen.
 *
 * Dazu B-1672 als Live-Probe gegen die laufende API: solange die Sperre zu ist, markiert der Server die Übung des offenen
 * Tagesziels (`ownGoalOpen`), nicht die des Wochenziels.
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

test("Vater-Startseite: Tagesziel geschafft, Wochenziel offen – Pille geschafft, Zeile hervorgehoben", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8693";
  const name = `Wochenpille ${RUN}`;
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Pillen-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Pillen-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const vokabeln = (title: string, orderIndex: number) => postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title, orderIndex, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: WORDS.map(([front, back]) => ({ front, back })) },
  });
  const exTag = await vokabeln(`Tiere ${RUN}`, 1);
  const exWoche = await vokabeln(`Grammatik ${RUN}`, 2);

  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater, { childId, subjectId, title: `Pillen-Plan ${RUN}`, durationDays: 7, active: true });
  const positions = `/api/v1/supervisor/study-plans/${planId}/positions`;
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  const tagId = await postId(request, positions, vater, { allowShortList: true, exerciseId: exTag, stage: 4, cadence: "Daily", useLeitner: false });
  await postId(request, positions, vater, { allowShortList: true, exerciseId: exWoche, stage: 4, cadence: "Weekly", useLeitner: false });

  const kindLogin = await request.post("/api/v1/auth/child", { data: { childId, pin } });
  expect(kindLogin.ok(), await kindLogin.text()).toBeTruthy();
  const kind = { Authorization: `Bearer ${(await kindLogin.json()).token}` };

  // B-1672: Sperre zu, beide Übungen im Vorschau-Pool – gehalten wird nur die des Tagesziels.
  const bonus = await (await request.get(`/api/v1/student/children/${childId}/extra-training`, { headers: kind })).json();
  expect(bonus.unlocked).toBe(false);
  const flag = (id: number) => bonus.exercises.find((e: { exerciseId: number }) => e.exerciseId === id)?.ownGoalOpen;
  expect(flag(exTag), "Übung des offenen Tagesziels").toBe(true);
  expect(flag(exWoche), "Übung des Wochenziels").toBe(false);

  // Nur das Tagesziel erfüllen: ein bestandener Test der Tages-Position. Das Wochenziel bleibt offen.
  const tests = `/api/v1/student/study-plans/${planId}/positions/${tagId}/tests`;
  const attemptId = await postId(request, tests, kind, {}, "attemptId");
  const submit = await request.post(`${tests}/${attemptId}/submit`, {
    headers: kind, data: { answers: WORDS.map(([front], itemIndex) => ({ itemIndex, givenAnswer: front })) },
  });
  expect(submit.ok(), await submit.text()).toBeTruthy();

  await vaterLogin(page, { id: "1", pin: "0000" });
  const zeile = page.getByRole("list", { name: "Kinder heute" }).getByRole("listitem").filter({ hasText: name });
  await expect(zeile).toContainText("Ziele heute 1/1 · Woche 0/1");
  await expect(zeile).toContainText("✓ Tagesziel geschafft");
  await expect(zeile).toHaveAttribute("data-erfolg", "true");
  await expect(zeile.getByRole("button", { name: `${name} loben` })).toHaveClass(/lime/);
});
