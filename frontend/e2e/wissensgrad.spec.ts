import { test, expect, type APIRequestContext } from "@playwright/test";
import { lernkarteDurchspielen, pfadStart, sohnLogin, tippen } from "./helpers";

/*
 * B-1158 – der Wissensgrad aus dem Sohn-Sitz (Rollengang). Eine Fläche, ein Weg: Der Sohn lernt zwei neue Wörter auf der
 * Lernkarte kennen (das erste richtige Aufschreiben aus dem Kopf zählt 60 %), tippt das eine in der Abfrage richtig und
 * das andere falsch, und liest nach jeder Antwort den Sprung auf dem Blatt. Danach öffnet er „Meine Wörter“: die Liste
 * zeigt die Vorgabe und den Wissensgrad, die Lösung erst auf Antippen.
 *
 * Der Stoff entsteht über die API (Gegenstand ist das Spielen, nicht das Anlegen): Freitext (Stufe 4) ohne Leitner, damit die
 * Abfrage gleich nach dem Kennenlernen tippt. Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);
const WORDS: [front: string, back: string][] = [
  [`la ville ${RUN}`, "die Stadt"],
  [`la rue ${RUN}`, "die Straße"],
];

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Sohn liest nach jeder Antwort den Sprung des Wissensgrads und sieht die Wörter ohne Lösung", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "4826";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Wissen ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Wissen-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Wissen-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Unité 3", orderIndex: 1 });
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/vocabulary`, headers, {
    title: `Wissen ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "fr", targetLang: "de", items: WORDS.map(([front, back]) => ({ front, back })) },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Wissen-Plan ${RUN}`, durationDays: 7, active: true });
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "practice");
  const counter = page.locator(".pill.cyan", { hasText: /Karte \d+ \/ \d+/ });

  // Kennenlernen: das erste richtige Aufschreiben aus dem Kopf zählt 60 % (das Blatt der Lernkarte zeigt es als 0 % → 60 %;
  // hier geht es um die Abfrage danach).
  for (const [i] of WORDS.entries()) {
    await expect(counter).toHaveText(`Karte ${i + 1} / 2`);
    await lernkarteDurchspielen(page);
  }
  await page.getByRole("button", { name: /Jetzt abfragen/ }).click();
  await expect(counter).toHaveText("Karte 1 / 2");

  // Abfrage, richtig: frei getippt zählt 100 %, vorher stand das Wort bei 60 % von der Lernkarte.
  const answer = page.getByRole("textbox", { name: "Deine Antwort" });
  await tippen(answer, WORDS[0][0]);
  await answer.press("Enter");
  const richtig = page.locator(".lektion-blatt.richtig");
  await expect(richtig).toBeVisible();
  await expect(richtig.locator(".wissen-sprung")).toHaveText("Dein Wissen wächst: 60 % → 100 %");
  await page.getByRole("button", { name: "Weiter →" }).click();

  // Abfrage, falsch: der Fehler nimmt die Hälfte, und das Blatt sagt es ohne Tadel.
  await expect(counter).toHaveText("Karte 2 / 2");
  await tippen(answer, "la ru");
  await answer.press("Enter");
  const falsch = page.locator(".lektion-blatt.falsch");
  await expect(falsch).toBeVisible();
  await expect(falsch.locator(".wissen-sprung")).toHaveText("Das Wort wackelt: 60 % → 30 %");
  await page.getByRole("button", { name: "Weiter →" }).click();

  // „Meine Wörter“: Vorgabe und Wissensgrad, schwächstes Wort zuerst, die Lösung erst auf Antippen.
  await page.goto("/sohn/progress");
  // B-955: die 🏆-Zahl trägt ihr Wort – Punkte im Plan, keine Münzen.
  await expect(page.locator(".chip", { hasText: "Punkte im Plan" })).toBeVisible();
  await page.getByRole("link", { name: /Meine Wörter/ }).click();
  await expect(page).toHaveURL(/\/sohn\/woerter$/);
  const zeilen = page.locator(".wort-zeile");
  await expect(zeilen).toHaveCount(2);
  // Schwächstes Wort zuerst (die Reihenfolge ist die Aussage) – und je Zeile über ihren Text gefunden, nicht über den Index.
  await expect(zeilen.first()).toContainText("die Straße");
  const strasse = zeilen.filter({ hasText: "die Straße" });
  const stadt = zeilen.filter({ hasText: "die Stadt" });
  await expect(strasse.getByRole("progressbar")).toHaveAttribute("aria-valuenow", "30");
  await expect(stadt.getByRole("progressbar")).toHaveAttribute("aria-valuenow", "100");
  // Keine Lösung, bevor das Kind tippt – auch nicht als Text irgendwo in der Zeile.
  await expect(page.getByText(WORDS[1][0], { exact: true })).toHaveCount(0);
  await strasse.getByRole("button", { name: "Lösung zeigen: die Straße", exact: true }).click();
  await expect(strasse.getByText(WORDS[1][0], { exact: true })).toBeVisible();
  await expect(stadt.getByText(WORDS[0][0], { exact: true })).toHaveCount(0);
});
