import { test, expect, type APIRequestContext } from "@playwright/test";
import { formatDate, lerntagIn } from "../src/lib/datum";
import { abmelden, sohnLogin, vaterLogin } from "./helpers";

/*
 * B-1694, Rollengang Vater → Sohn. Der Vater bindet im Positionsformular ein Wochenziel an eine künftige Klassenarbeit und
 * sieht an der Zeile „Pflicht bis …“ (Tag vor der Arbeit). Die Auswahl bietet die Arbeit von gestern nicht an
 * (Entscheidung 5: künftige Arbeiten). Ein zweites Wochenziel wird darum über die API an die Arbeit von gestern gebunden,
 * so wie es die Skripte tun (Entscheidung 6). Danach zählt der Sohn in seinem Fach nur noch ein Wochenziel statt zwei.
 * Stoff über die API, je Lauf eigene Namen. Das Kind beginnt mit „Aa-“, damit es in der großen E2E-DB vorne steht.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postJson(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return res.json();
}

test("Vater bindet Wochenziele an Klassenarbeiten, nach der Arbeit ist es für den Sohn keine Pflicht mehr", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };
  const fach = `VE-Fach ${RUN}`;
  const pin = "8664";
  const childId = (await postJson(request, "/api/v1/supervisor/children", headers, { name: `Aa-VE ${RUN}`, pin })).id;
  const subjectId = (await postJson(request, "/api/v1/creator/subjects", headers, { name: fach })).id;
  const seriesId = (await postJson(request, "/api/v1/creator/textbook-series", headers, { name: `VE-Reihe ${RUN}`, subjectId })).id;
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = (await postJson(request, units, headers, { label: "Unit 1", orderIndex: 1 })).id;
  const uebung = async (titel: string) => (await postJson(request, `${units}/${unitId}/vocabulary`, headers, {
    title: titel, orderIndex: 1, rewardPoints: 10,
    config: {
      direction: "forward", sourceLang: "en", targetLang: "de",
      items: Array.from({ length: 8 }, (_, i) => ({ front: `${titel} w${i}`, back: `Wort${i}` })),
    },
  })).id;
  const planId = (await postJson(request, "/api/v1/supervisor/study-plans", headers,
    { childId, title: `VE-Plan ${RUN}`, subjectId, durationDays: 30 })).id;
  const positionen = `/api/v1/supervisor/study-plans/${planId}/positions`;
  const vorUebung = `VE-Vor ${RUN}`;
  await postJson(request, positionen, headers, { exerciseId: await uebung(vorUebung), cadence: "Weekly", penaltyCoins: 2 });
  const nach = (await postJson(request, positionen, headers,
    { exerciseId: await uebung(`VE-Nach ${RUN}`), cadence: "Weekly", penaltyCoins: 2 })).id;
  const arbeit = async (titel: string, tage: number) => (await postJson(request, "/api/v1/supervisor/class-tests", headers, {
    childId, title: titel, subjectId, scheduledDate: lerntagIn(tage), prepWindowDays: 0,
  })).klassenarbeit.id;
  await arbeit(`VE-Arbeit ${RUN}`, 10);
  const gestern = await arbeit(`VE-Gestern ${RUN}`, -1);

  // Der Sohn sieht zwei Wochenziele in seinem Fach.
  await sohnLogin(page, { id: String(childId), pin });
  const fachKopf = page.getByRole("button", { name: new RegExp(fach) });
  await expect(fachKopf).toContainText("Woche 0/2");
  await abmelden(page);

  // Der Vater bindet das erste Wochenziel im Formular an die künftige Arbeit.
  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.goto(`/vater/plan/${planId}`);
  const zeile = page.getByRole("row", { name: new RegExp(vorUebung) });
  await zeile.getByRole("button", { name: "Bearbeiten" }).click();
  const auswahl = page.getByRole("combobox", { name: "Vorbereitung auf Klassenarbeit" });
  const optionen = await auswahl.locator("option").allTextContents();
  expect(optionen).toContain(`VE-Arbeit ${RUN} am ${formatDate(lerntagIn(10))}`);
  expect(optionen.some((o) => o.includes(`VE-Gestern ${RUN}`))).toBe(false); // nur künftige Arbeiten
  await auswahl.selectOption({ label: `VE-Arbeit ${RUN} am ${formatDate(lerntagIn(10))}` });
  // exact: ohne träfe „OK“ auch die Erklärung zu „Level je Test (Vokabel-Türme)“ – „Vok“ enthält „ok“.
  await page.getByRole("button", { name: "OK", exact: true }).click();
  await expect(page.getByRole("row", { name: new RegExp(vorUebung) }))
    .toContainText(`Pflicht bis ${formatDate(lerntagIn(9))}`);

  // Das zweite Wochenziel bindet der Weg der Skripte an die Arbeit von gestern: die Pflicht endet vorgestern.
  const res = await request.patch(`${positionen}/${nach}`, { headers, data: { sourceKlassenarbeitId: gestern } });
  expect(res.ok(), await res.text()).toBeTruthy();
  expect((await res.json()).dutyUntil).toBe(lerntagIn(-2));

  // Der Sohn zählt nur noch das an die künftige Arbeit gebundene Wochenziel.
  await abmelden(page);
  await sohnLogin(page, { id: String(childId), pin });
  await expect(page.getByRole("button", { name: new RegExp(fach) })).toContainText("Woche 0/1");
});
