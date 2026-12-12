import { test, expect, type APIRequestContext, type Page } from "@playwright/test";
import { lerntagIn } from "../src/lib/datum";
import { sohnLogin, tippen } from "./helpers";

/*
 * B-1750/B-1751 – der Rollengang des Sohns: an der Karte seiner nächsten Klassenarbeit schreibt er eine Probeklausur, eine
 * Frage nach der anderen, und sieht am Ende „Prognose: Note n“ samt seinen Fehlern. Eine zweite Probe am selben Tag ist
 * freies Üben. Der Stoff entsteht über die API (Gegenstand ist die Sohn-App); eigenes Kind je Lauf, damit keine fremde
 * Arbeit davor steht. Was gewertet und gebucht wird, prüfen `ProbeKlausurTests`.
 */

const RUN = Date.now().toString(36).slice(-5);
const WOERTER = [["apple", "Apfel"], ["pear", "Birne"], ["plum", "Pflaume"], ["cherry", "Kirsche"]]
  .map(([en, de]) => [`${en}${RUN}`, `${de}${RUN}`] as const);

async function postJson(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return res.json();
}

/** Beantwortet alle vier Fragen; die Frage `falschBei` (1-basiert) bekommt eine falsche Antwort, keine = alle richtig. */
async function probeSchreiben(page: Page, falschBei: number | null) {
  for (let n = 1; n <= WOERTER.length; n++) {
    await expect(page.getByText(`Frage ${n} von ${WOERTER.length}`)).toBeVisible();
    const text = await page.locator(".fcard").first().innerText();
    const wort = WOERTER.find(([en, de]) => text.includes(en) || text.includes(de))!;
    const richtig = text.includes(wort[1]) ? wort[0] : wort[1];
    await tippen(page.getByRole("textbox", { name: "Lösung" }), n === falschBei ? "keine Ahnung" : richtig);
    await page.getByRole("button", { name: "Weiter →" }).click();
  }
}

test("Das Kind schreibt an der Klassenarbeit eine Probe und sieht seine Prognose-Note", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };
  const pin = "8667";
  const childId = (await postJson(request, "/api/v1/supervisor/children", headers, { name: `Probe ${RUN}`, pin })).id;
  const subjectId = (await postJson(request, "/api/v1/creator/subjects", headers, { name: `Probe-Fach ${RUN}` })).id;
  const seriesId = (await postJson(request, "/api/v1/creator/textbook-series", headers, { name: `Probe-Reihe ${RUN}`, subjectId })).id;
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = (await postJson(request, units, headers, { label: "Unit 1", orderIndex: 1 })).id;
  const exerciseId = (await postJson(request, `${units}/${unitId}/vocabulary`, headers, {
    title: `Probe-Wörter ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "front-to-back", sourceLang: "en", targetLang: "de",
      items: WOERTER.map(([front, back]) => ({ front, back })) },
  })).id;
  await postJson(request, "/api/v1/supervisor/class-tests", headers,
    { childId, title: `Vokabeltest ${RUN}`, scheduledDate: lerntagIn(5), subjectId, exerciseIds: [exerciseId] });

  await sohnLogin(page, { id: String(childId), pin });
  const karte = page.getByRole("region", { name: "Nächste Klassenarbeit" });
  await expect(karte).toContainText(`Vokabeltest ${RUN}`);
  await karte.getByRole("button", { name: "Probeklausur schreiben" }).click();

  // Erste Probe des Tages: drei von vier richtig = 75 % → Note 3 nach dem Standard-Schlüssel (92/81/67/50/30).
  await expect(page.getByText("Wie in der echten Arbeit: kein Tipp, kein Zurück – die Lösungen kommen am Ende.")).toBeVisible();
  await probeSchreiben(page, 2);
  await expect(page.getByText("Prognose: Note 3")).toBeVisible();
  await expect(page.getByText("3 von 4 richtig (75 %)")).toBeVisible();
  await expect(page.getByText("Das ist deine Prognose für heute – es zählt immer die erste Probe des Tages.")).toBeVisible();
  await expect(page.locator(".victory")).toContainText("keine Ahnung");

  // Zweite Probe am selben Tag: alles richtig, aber nur noch Üben – die Prognose des Tages bleibt die erste.
  await page.getByRole("button", { name: "Zur Startseite" }).click();
  await karte.getByRole("button", { name: "Probeklausur schreiben" }).click();
  await probeSchreiben(page, null);
  await expect(page.getByText("Prognose: Note 1")).toBeVisible();
  await expect(page.getByText("Heute zählt schon deine erste Probe als Prognose – diese hier war zum Üben.")).toBeVisible();
});
