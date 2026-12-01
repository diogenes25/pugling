import { test, expect, type Page } from "@playwright/test";
import { pfadStart, sohnLogin, vaterLogin } from "./helpers";

/*
 * B-650, Rollengang als Rundweg Vater → Server → Sohn. Der Vater öffnet einen Lückensatz im Bearbeiten-Dialog, lässt die
 * Wort-für-Wort-Zeile der Lücke aus dem Vokabelspeicher ermitteln, trägt eine fehlende Bedeutung nach und speichert. Der
 * Sohn sieht im Tagestest unter dem Satz die Zeile: jedes Wort mit seiner Bedeutung, an der Stelle der Lücke „___“ über
 * „heim…“ – und das gesuchte Wort nirgends auf der Seite.
 *
 * Rot, wenn der Dialog die Zeile nicht ermittelt oder beim Speichern verliert, der Server das Wort nicht ausblendet oder
 * die Karte die Zeile nicht zeigt.
 */

const FATHER = { id: "1", pin: "0000" };
// Nur Buchstaben: der Tokenizer der Dekodierung nimmt Ziffern nur innerhalb eines Wortes, und der Speicher ist global.
const RUN = Date.now().toString(36).replace(/\d/g, (d) => "abcdefghij"[Number(d)]).slice(-6);

async function api(page: Page, url: string, data: unknown) {
  const token = await page.evaluate(() => localStorage.getItem("pugling.token"));
  const res = await page.request.fetch(url, { method: "POST", data, headers: { Authorization: `Bearer ${token}` } });
  expect(res.ok(), `POST ${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return res.json();
}

test("Satzkarte: der Vater ermittelt die Wort-für-Wort-Zeile, der Sohn sieht sie ohne das gesuchte Wort", async ({ page }) => {
  await vaterLogin(page, FATHER);
  const name = `Satzkarte ${RUN}`;
  const word = `home${RUN}`;
  const subjectId = (await api(page, "/api/v1/creator/subjects", { name })).id;
  const seriesId = (await api(page, "/api/v1/creator/textbook-series", { name, subjectId })).id;
  const unitId = (await api(page, `/api/v1/creator/textbook-series/${seriesId}/units`, { label: "Unit 1", orderIndex: 1 })).id;
  await api(page, "/api/v1/creator/vocabulary", { sourceLanguage: "en", targetLanguage: "de", word, translation: `heim${RUN}` });
  const exerciseId = (await api(page, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/cloze`, {
    title: name, orderIndex: 1, rewardPoints: 10,
    config: { text: "Tom runs {{1}}.", gaps: [{ index: 1, answer: word }] },
  })).id;
  const childPin = "7531";
  const childId = (await api(page, "/api/v1/supervisor/children", { name: `Satzkind ${RUN}`, pin: childPin })).id;
  const planId = (await api(page, "/api/v1/supervisor/study-plans",
    { childId, subjectId, title: name, durationDays: 7, active: true })).id;
  await api(page, `/api/v1/supervisor/study-plans/${planId}/positions`,
    { exerciseId, stage: 3, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });

  // Vater: die Zeile im Bearbeiten-Dialog ermitteln, eine fehlende Bedeutung nachtragen, speichern.
  await page.goto("/vater/exercises");
  await page.locator('select[aria-label="Fach"]').selectOption({ label: name });
  await page.locator('select[aria-label="Reihe"]').selectOption({ label: name });
  await page.locator('select[aria-label="Unit"]').selectOption({ label: "Unit 1" });
  await page.getByRole("button", { name: "✏️ Bearbeiten" }).first().click();
  const zeile = page.getByRole("group", { name: /Wort für Wort/ });
  await expect(zeile.getByLabel("Satz mit eingesetztem Wort")).toHaveValue(`Tom runs ${word}.`);
  await zeile.getByRole("button", { name: "Ermitteln" }).click();
  await expect(zeile.getByLabel(`Bedeutung von „${word}“`, { exact: true })).toHaveValue(`heim${RUN}`);
  await zeile.getByLabel("Bedeutung von „Tom“", { exact: true }).fill("Tom");
  await zeile.getByLabel("Bedeutung von „runs“", { exact: true }).fill("rennt");
  await page.getByRole("button", { name: "Übung speichern" }).click();
  await expect(page.getByText("Gespeichert", { exact: false }).first()).toBeVisible();

  // Sohn: im Tagestest steht die Zeile unter dem Satz, das gesuchte Wort nirgends.
  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "test");
  const decoding = page.getByRole("group", { name: "Wort-für-Wort-Dekodierung" });
  await expect(decoding).toBeVisible();
  await expect(decoding.locator(".decoding-pair")).toHaveText([/Tom.*Tom/, /runs.*rennt/, new RegExp(`___.*heim${RUN}`)]);
  await expect(page.locator("body")).not.toContainText(word);
});
