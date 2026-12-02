import { test, expect, type APIRequestContext } from "@playwright/test";
import { vaterLogin } from "./helpers";
import { formatDate, heuteImLerntag } from "../src/lib/datum";

/*
 * B-733 (Rollengang Vater, AK 7): das Kind lernt heute zwei Wörter kennen und vertippt sich im Test; der Vater öffnet im Kind-Hub „Auswertung“ und
 * liest den heutigen Tag (live) mit der offenen Pflicht, gestern als Lücke – nicht als Nulltag – und das Problemwort mit der
 * getippten Antwort. Die Zählregeln abgeschlossener Tage und ihre Stabilität belegen die
 * Integrationstests (`TagesauswertungTests`); die API spielt nur heute.
 *
 * Rot, wenn die Seite nicht vom Server liest, einen Tag ohne Zeile weglässt oder als Null zeichnet, oder ein Problemwort
 * ohne seine getippte Antwort erscheint.
 */

const FATHER = { id: "1", pin: "0000" };
const RUN = Date.now().toString(36).slice(-5);
const WOERTER = [[`dog${RUN}`, "Hund"], [`cat${RUN}`, "Katze"]] as const;

type Kopf = Record<string, string>;

async function postId(request: APIRequestContext, url: string, headers: Kopf, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return (await res.json())[key] as number;
}

test("Der Vater liest Verlauf mit Lücke und das Problemwort mit der getippten Antwort", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "7" + String(Date.now() % 1000).padStart(3, "0");
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: `Auswertung ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Auswertungsfach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Auswertungs-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: `Wörter ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: WOERTER.map(([front, back]) => ({ front, back })) },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater,
    { childId, subjectId, title: `Plan ${RUN}`, durationDays: 7, active: true });
  const positionId = await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { exerciseId, stage: 4, cadence: "Daily", useLeitner: true });

  // Das Kind lernt die Wörter im Üben richtig kennen (Lernkarten tragen kein Urteil) und vertippt sich dann im Test beim
  // ersten Wort (der Test fragt das Fremdwort, B-597) – eine gewertete falsche Antwort mit Tippfehler; der Test fällt durch,
  // die Tagespflicht bleibt offen.
  const kindLogin = await request.post("/api/v1/auth/child", { data: { childId, pin: childPin } });
  expect(kindLogin.ok(), await kindLogin.text()).toBeTruthy();
  const kind = { Authorization: `Bearer ${(await kindLogin.json()).token}` };
  const prac = `/api/v1/student/study-plans/${planId}/positions/${positionId}/practice-sessions`;
  const sessionId = await postId(request, prac, kind, {});
  for (let i = 0; i < 10; i++) {
    const next = await (await request.get(`${prac}/${sessionId}/next`, { headers: kind })).json();
    if (next.done) break;
    const [front] = WOERTER[next.card.itemIndex];
    const res = await request.post(`${prac}/${sessionId}/review`, { headers: kind, data: { itemIndex: next.card.itemIndex, givenAnswer: front } });
    expect(res.ok(), await res.text()).toBeTruthy();
  }
  const tests = `/api/v1/student/study-plans/${planId}/positions/${positionId}/tests`;
  const attemptId = await postId(request, tests, kind, {}, "attemptId");
  const submit = await request.post(`${tests}/${attemptId}/submit`, {
    headers: kind, data: { answers: WOERTER.map(([front], itemIndex) => ({ itemIndex, givenAnswer: itemIndex === 0 ? `${front}x` : front })) },
  });
  expect(submit.ok(), await submit.text()).toBeTruthy();

  await vaterLogin(page, FATHER);
  await page.goto(`/vater/kind/${childId}`);
  await page.getByRole("link", { name: "🔎 Auswertung" }).click();
  await expect(page.getByRole("heading", { name: `Auswertung · Auswertung ${RUN}` })).toBeVisible();

  const verlauf = page.getByRole("table", { name: "Verlauf" });
  const heute = verlauf.getByRole("row").filter({ hasText: "(heute, läuft)" });
  await expect(heute).toContainText(`Auswertungsfach ${RUN}`);
  await expect(heute).toContainText("offen 1");
  // Gestern hat das Kind nicht geübt: eine Lücke, kein Nulltag – gesucht über das Datum, nie über die Position.
  const gestern = new Date(Date.parse(`${heuteImLerntag()}T00:00:00Z`) - 86_400_000).toISOString().slice(0, 10);
  await expect(verlauf.getByRole("row").filter({ hasText: formatDate(gestern) })).toContainText("Lücke – nicht geübt");

  const woerter = page.getByRole("table", { name: "Problemwörter" });
  const zeile = woerter.getByRole("row").filter({ hasText: WOERTER[0][0] });
  await expect(zeile).toContainText("1 / 0");
  await expect(zeile).toContainText(`„${WOERTER[0][0]}x“`);
  // Keine Art: am ersten Tag fragt der Test ein neues Wort als Auswahl ab, und eine Auswahl trägt nach B-732 keine Fehlerart
  // (B-1030, verworfen). Die Seite zeigt dann „–“ statt einer erfundenen Art. Arten entstehen erst an Wiederholungstagen, die
  // eine E2E nicht vorspulen kann – ihre Darstellung tragen `VaterAuswertung.test.tsx`, ihre Zählung `TagesauswertungTests`.
  await expect(zeile.getByRole("cell").nth(3)).toHaveText("–");
});

/*
 * B-739 (Rollengang Vater, AK 4): der KI-Creator hat nachts zum gestrigen Tag ein paar Sätze geschrieben (hier über denselben
 * Endpunkt wie der Agent, `PUT …/evaluations/{tag}/summary`); der Vater liest sie in der Auswertung unter den Zahlen des
 * Tages, als Modelltext gekennzeichnet. Gestern entsteht über den Nachtrag des Vaters (B-1028) – die API spielt sonst nur
 * heute. Rot, wenn die Seite die Zusammenfassung nicht zeigt, sie ohne die Zahlen des Tages zeigt oder an einem anderen Tag.
 */
test("Der Vater liest die Zusammenfassung des Vortags neben den Zahlen", async ({ page, request }) => {
  const run = Date.now().toString(36).slice(-6);
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };
  const gestern = new Date(Date.parse(`${heuteImLerntag()}T00:00:00Z`) - 86_400_000).toISOString().slice(0, 10);

  const childId = await postId(request, "/api/v1/supervisor/children", vater,
    { name: `Zusammenfassung ${run}`, pin: "6" + String(Date.now() % 1000).padStart(3, "0") });
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Zusammenfassungsfach ${run}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Zusammenfassungs-Reihe ${run}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${run}`, orderIndex: 1 });
  const exerciseId = await postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: `Wörter ${run}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de", items: [{ front: `owl${run}`, back: "Eule" }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater,
    { childId, subjectId, title: `Plan ${run}`, startDate: gestern, durationDays: 7, active: true });
  const positionId = await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, vater,
    { exerciseId, stage: 4, cadence: "Daily", useLeitner: true });

  // Der Nachtrag: der Vater spielt für gestern eine Übungsrunde (Kennenlernen – eine Lernkarte trägt kein Urteil) und einen
  // Test des Kindes nach; erst die gewertete Testantwort gibt gestern eine Zeile mit Zahlen.
  const prac = `/api/v1/student/study-plans/${planId}/positions/${positionId}/practice-sessions`;
  const sessionId = await postId(request, prac, vater, { day: gestern });
  for (let i = 0; i < 5; i++) {
    const next = await (await request.get(`${prac}/${sessionId}/next`, { headers: vater })).json();
    if (next.done) break;
    const res = await request.post(`${prac}/${sessionId}/review`, { headers: vater, data: { itemIndex: next.card.itemIndex, givenAnswer: `owl${run}` } });
    expect(res.ok(), await res.text()).toBeTruthy();
  }

  const tests = `/api/v1/student/study-plans/${planId}/positions/${positionId}/tests`;
  const attemptId = await postId(request, tests, vater, { day: gestern }, "attemptId");
  const submit = await request.post(`${tests}/${attemptId}/submit`, { headers: vater, data: { answers: [{ itemIndex: 0, givenAnswer: "Eule" }] } });
  expect(submit.ok(), await submit.text()).toBeTruthy();

  const text = `Gestern hat das Kind ein neues Wort kennengelernt. Ruhiger Tag ${run}.`;
  const put = await request.put(`/api/v1/supervisor/children/${childId}/evaluations/${gestern}/summary`, { headers: vater, data: { text } });
  expect(put.ok(), await put.text()).toBeTruthy();

  await vaterLogin(page, FATHER);
  await page.goto(`/vater/kind/${childId}`);
  await page.getByRole("link", { name: "🔎 Auswertung" }).click();
  await expect(page.getByRole("heading", { name: `Auswertung · Zusammenfassung ${run}` })).toBeVisible();

  const verlauf = page.getByRole("table", { name: "Verlauf" });
  const zeilen = verlauf.getByRole("row");
  const zahlen = zeilen.filter({ hasText: formatDate(gestern) }).filter({ hasText: `Zusammenfassungsfach ${run}` });
  await expect(zahlen).toHaveCount(1);
  const zusammenfassung = verlauf.getByTestId("tages-zusammenfassung");
  await expect(zusammenfassung).toHaveCount(1);
  await expect(zusammenfassung).toContainText(text);
  await expect(zusammenfassung).toContainText("KI-Creator");
  await expect(zusammenfassung).toContainText("ohne Gewähr");
  // Direkt unter den Zahlen des Tages, nicht an einem anderen: die nächste Zeile nach der Fachzeile von gestern.
  const alle = await zeilen.allTextContents();
  const idx = alle.findIndex((z) => z.includes(formatDate(gestern)) && z.includes(`Zusammenfassungsfach ${run}`));
  expect(alle[idx + 1]).toContain(text);
  await expect(verlauf.getByTestId("zusammenfassung-veraltet")).toHaveCount(0);

  // B-1432: ein zweiter Nachtrag für gestern wertet den Tag nach dem Schreiben neu aus (schon die gestartete Runde öffnet ihn,
  // ob sich Zahlen ändern, hängt am Kasten) – die Sätze bleiben, mit Hinweis.
  const nachtrag = await postId(request, prac, vater, { day: gestern });
  const karte = await (await request.get(`${prac}/${nachtrag}/next`, { headers: vater })).json();
  if (!karte.done) {
    const res = await request.post(`${prac}/${nachtrag}/review`, { headers: vater, data: { itemIndex: karte.card.itemIndex, givenAnswer: `owl${run}` } });
    expect(res.ok(), await res.text()).toBeTruthy();
  }
  await page.reload();
  await expect(verlauf.getByTestId("tages-zusammenfassung")).toContainText(text);
  await expect(verlauf.getByTestId("zusammenfassung-veraltet")).toContainText("geschrieben vor dem Nachtrag");
});
