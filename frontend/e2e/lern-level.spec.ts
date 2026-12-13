import { test, expect, type APIRequestContext } from "@playwright/test";
import { abmelden, pfadStart, sohnLogin } from "./helpers";

/*
 * B-1156 – Rollengang Sohn (AK 3, 4, 6): oben steht das Lern-Level mit Balken; eine bestandene Runde schiebt es über die
 * Schwelle, es gibt genau eine Feier, und nach dem nächsten Anmelden auf demselben Gerät keine zweite. Die Rechnung hält
 * der Server (`LernLevelTests`), Chip und Feier-Regel `LernLevel.test.tsx`; die Spec belegt die Verdrahtung: rot, wenn die
 * Kopfzeile das Level nach der Runde nicht neu liest, beim ersten Laden feiert oder dasselbe Level zweimal feiert.
 *
 * Stoff über die API: je Position ein Wort auf Stufe 2 (Selbstcheck), „Gewusst“ besteht den Test. Bis knapp unter
 * 100 XP besteht das Kind Tests über die API; den letzten spielt es selbst.
 * Eigenes Kind mit „Aa-“-Präfix: die geteilte E2E-DB trägt über hundert Kinder.
 */

const RUN = Date.now().toString(36).slice(-5);
const WORDS = [["tree", "Baum"], ["dog", "Hund"], ["cat", "Katze"], ["house", "Haus"], ["sun", "Sonne"]] as const;

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json())[key] as number;
}

test("Sohn: Lern-Level steigt nach der Runde, die Feier kommt genau einmal", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8156";
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: `Aa-Level ${RUN}`, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Level-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Level-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater,
    { childId, subjectId, title: `Level-Plan ${RUN}`, durationDays: 7, active: true });
  const positions: { id: number; title: string }[] = [];
  for (const [i, [front, back]] of WORDS.entries()) {
    const title = `Wort ${i + 1} ${RUN}`;
    const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
      title, orderIndex: i + 1, rewardPoints: 10,
      config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: [{ front: `${front} ${RUN}`, back }] },
    });
    // allowShortList: ein Wort je Position genügt hier; die Untergrenze (B-596) ist nicht Gegenstand der Spec.
    positions.push({ title, id: await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
      { allowShortList: true, exerciseId, stage: 2, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" }) });
  }

  const kindLogin = await request.post("/api/v1/auth/child", { data: { childId, pin } });
  expect(kindLogin.ok(), await kindLogin.text()).toBeTruthy();
  const kind = { Authorization: `Bearer ${(await kindLogin.json()).token}` };
  const xp = async () => {
    const res = await request.get("/api/v1/student/me/level", { headers: kind });
    expect(res.ok(), await res.text()).toBeTruthy();
    return (await res.json()) as { xp: number; level: number };
  };
  const bestehen = async (positionId: number) => {
    const tests = `/api/v1/student/study-plans/${planId}/positions/${positionId}/tests`;
    const attemptId = await postId(request, tests, kind, {}, "attemptId");
    const res = await request.post(`${tests}/${attemptId}/submit`, {
      headers: kind, data: { answers: [{ itemIndex: 0, givenAnswer: null, wasKnown: true }] } });
    expect(res.ok(), await res.text()).toBeTruthy();
  };

  // Ein bestandener Test bringt seine 25 XP und, wenn er die Tagespflicht der Position erfüllt, 10 dazu – gemessen, nicht
  // angenommen. Bestehen über die API, solange der nächste Test die Schwelle 100 noch nicht reißt.
  await bestehen(positions[0].id);
  const schritt = (await xp()).xp;
  expect(schritt).toBeGreaterThanOrEqual(25);
  let next = 1;
  while ((await xp()).xp + schritt < 100) await bestehen(positions[next++].id);
  const vorher = await xp();
  expect(vorher.level).toBe(1);
  const letzte = positions[next];

  await sohnLogin(page, { id: String(childId), pin });
  // Erstes Laden auf diesem Gerät: das Level steht, gefeiert wird nichts – auch nicht das Level, das das Kind schon hat.
  const chip = page.locator(".level-chip");
  const feier = page.getByText(/^Lern-Level \d+!$/);
  await expect(chip).toHaveAttribute("aria-label", `Lern-Level 1, ${vorher.xp} von 100 XP bis zum nächsten`);
  // Sofort gezählt, nicht `toHaveCount(0)`: das wartet, bis eine Feier wieder verschwindet, und wäre dann grün.
  expect(await feier.count(), "erstes Laden feiert nicht").toBe(0);

  await pfadStart(page, "test", letzte.title);
  await expect(page).toHaveURL(new RegExp(`/sohn/test/${letzte.id}$`));
  await page.getByRole("button", { name: "Aufdecken 🔄" }).click();
  await page.getByRole("button", { name: "Gewusst", exact: true }).click();

  // Nach der Runde liest die Kopfzeile neu: Level 2 mit den Zahlen des Servers, und die Feier nennt es.
  await expect(chip).toHaveAttribute("aria-label", /^Lern-Level 2,/);
  const nachher = await xp();
  expect(nachher.level).toBe(2);
  await expect(chip).toHaveAttribute("aria-label", `Lern-Level 2, ${nachher.xp - 100} von 200 XP bis zum nächsten`);
  await expect(page.getByText("Lern-Level 2!")).toBeVisible();

  // Ab- und neu angemeldet, dasselbe Gerät: das Level steht, die Feier kommt nicht noch einmal.
  await abmelden(page);
  await sohnLogin(page, { id: String(childId), pin });
  // Level und Feier-Entscheidung fallen in denselben Rückruf: steht das Level, wäre auch eine Feier schon da.
  await expect(chip).toHaveAttribute("aria-label", /^Lern-Level 2,/);
  expect(await feier.count(), "dasselbe Level feiert nicht zweimal").toBe(0);

  // Der Level-Chip macht die Kopfzeile breiter: auf einem 375-px-Handy darf sie nicht seitlich �berlaufen (Review B-1156).
  await page.setViewportSize({ width: 375, height: 812 });
  await expect(chip).toBeVisible();
  const breite = await page.evaluate(() => document.documentElement.scrollWidth);
  expect(breite, "Kopfzeile passt in 375 px").toBeLessThanOrEqual(375);
});
