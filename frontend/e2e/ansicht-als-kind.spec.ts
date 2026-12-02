import { test, expect, type APIRequestContext } from "@playwright/test";
import { introduceAndQuiz, pfadStart, sohnLogin, vaterLogin } from "./helpers";

/*
 * B-1442, AK 10 – der Rollengang zur „Ansicht als Kind": der Vater öffnet auf der Kind-Seite die Arcade mit dem Stand
 * seines Kindes, ohne dessen PIN, spielt eine Übungsrunde wie das Kind und kommt über „Beenden" zur Kind-Seite zurück –
 * weiter angemeldet. Danach stehen Münzen und Gems des Kindes, wo sie standen. Dass auch Kasten, Lernstand, Ziele und
 * Truhe unberührt bleiben, hält der Server (`ImpersonationTests`); hier zählt der Weg durch die Oberfläche.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar. Selbsteinschätzung mit Leitner, damit jede
 * gewusste Karte Münzen brächte, die die Ansicht mit „zählt nicht" zeigt. Das Kind lernt die Wörter vorher selbst kennen:
 * die Ansicht speichert keine Einführung, eine nie gesehene Karte bliebe darin also eine Lernkarte.
 */

const RUN = Date.now().toString(36).slice(-5);
const NAME = `Ansicht ${RUN}`;
const WORDS = [["dog", "Hund"], ["cat", "Katze"]] as const;

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Vater sieht als Kind, spielt eine Runde und beendet – beim Kind zählt nichts", async ({ browser, page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "7319";
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: NAME, pin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Ansicht-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Ansicht-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: `Tiere ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: WORDS.map(([front, back]) => ({ front, back })) },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater, { childId, subjectId, title: `Ansicht-Plan ${RUN}`, durationDays: 7, active: true });
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { exerciseId, stage: 2, cadence: "Daily", useLeitner: true });

  const wallet = async () => {
    const res = await request.get(`/api/v1/supervisor/children/${childId}`, { headers: vater });
    expect(res.ok(), await res.text()).toBeTruthy();
    const c = await res.json() as { coins: number; gems: number };
    return { coins: c.coins, gems: c.gems };
  };

  // Das Kind lernt die Wörter heute kennen und hört vor der Abfrage auf.
  const kind = await (await browser.newContext()).newPage();
  await sohnLogin(kind, { id: String(childId), pin });
  await pfadStart(kind, "practice");
  await introduceAndQuiz(kind, WORDS.length);
  await kind.context().close();
  const vorher = await wallet();

  // AK 1: der Knopf auf der Kind-Seite öffnet die Arcade mit dem Band – ohne PIN des Kindes.
  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.goto(`/vater/kind/${childId}`);
  await page.getByRole("button", { name: `👀 Als ${NAME} ansehen` }).click();
  await expect(page).toHaveURL(/\/sohn$/);
  await expect(page.getByText(`Ansicht als ${NAME} – zählt nicht`)).toBeVisible();

  // AK 6: ein Schreibweg außerhalb des Spielens ist gesperrt und sagt warum, statt in eine Fehlermeldung zu laufen.
  await page.getByRole("link", { name: /Shop/ }).click();
  await expect(page.getByText("In der Ansicht als Kind nicht verfügbar.")).toBeVisible();
  await page.getByRole("link", { name: /Pfad/ }).click();

  // Eine Abfrage-Runde wie das Kind, mit „Gewusst!" je Karte.
  await pfadStart(page, "practice");
  const counter = page.locator(".pill.cyan", { hasText: /Karte \d+ \/ \d+/ });
  await expect(counter).toBeVisible();
  const total = Number((await counter.textContent())!.match(/\/ (\d+)/)![1]);
  for (let i = 0; i < total; i++) {
    await expect(counter).toHaveText(new RegExp(`Karte ${i + 1} / `));
    await page.getByRole("button", { name: "Aufdecken 🔄" }).click();
    await page.getByRole("button", { name: "Gewusst!" }).click();
  }
  await expect(page.getByText("RUNDE FERTIG!")).toBeVisible();
  // AK 5: was die Runde dem Kind gebracht hätte, steht da – mit „zählt nicht".
  await expect(page.locator(".reward")).toContainText("zählt nicht");

  // AK 9: „Beenden" führt zur Kind-Seite, und der Vater ist weiter angemeldet.
  await page.getByRole("button", { name: "Beenden" }).click();
  await expect(page).toHaveURL(new RegExp(`/vater/kind/${childId}$`));
  await expect(page.getByRole("heading", { name: NAME })).toBeVisible();
  await expect(page.getByText(/Ansicht als .* zählt nicht/)).toHaveCount(0);

  // AK 10: Münzen und Gems des Kindes stehen, wo sie standen.
  expect(await wallet()).toEqual(vorher);
});
