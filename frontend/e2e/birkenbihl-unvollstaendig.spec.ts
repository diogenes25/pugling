import { test, expect, type Page } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-648 AK 4 und der Bestätigungsweg aus Entscheidung 5, als Rundweg Creator → Server → Dialog. Ein Satz mit zwei
 * unbekannten Wörtern: beide tragen die Marke „unvollständig“. Die Glosse des einen legt seine Vokabel an und nimmt
 * die Marke weg; das andere ist eine gebeugte Form, deren Grundform im Speicher steht – der Dialog schlägt sie vor,
 * die Bestätigung verknüpft das Wort, und auch seine Marke geht.
 *
 * Rot, wenn die Marke fehlt, am Entwurf statt am gespeicherten Stand hängt, der Vorschlag nicht ankommt oder das
 * Bestätigen das Wort nicht verknüpft.
 */

const FATHER = { id: "1", pin: "0000" };
// Nur Buchstaben: der Tokenizer nimmt Ziffern nur innerhalb eines Wortes, und der Speicher ist global.
const RUN = Date.now().toString(36).replace(/\d/g, (d) => "abcdefghij"[Number(d)]).slice(-6);

async function api(page: Page, method: "POST", url: string, data: unknown) {
  const token = await page.evaluate(() => localStorage.getItem("pugling.token"));
  const res = await page.request.fetch(url, { method, data, headers: { Authorization: `Bearer ${token}` } });
  expect(res.ok(), `${method} ${url}: ${res.status()}`).toBeTruthy();
  return res.json();
}

test("Ein Birkenbihl-Wort ohne Glosse ist sichtbar unvollständig, bis Glosse oder Grundform es verankern", async ({ page }) => {
  await vaterLogin(page, FATHER);
  const name = `Birkenbihl ${RUN}`;
  const neu = `zork${RUN}`;
  const grund = `blorp${RUN}`;
  const subjectId = (await api(page, "POST", "/api/v1/creator/subjects", { name })).id;
  const seriesId = (await api(page, "POST", "/api/v1/creator/textbook-series", { name, subjectId })).id;
  const unitId = (await api(page, "POST", `/api/v1/creator/textbook-series/${seriesId}/units`, { label: "Unit 1", orderIndex: 1 })).id;
  await api(page, "POST", "/api/v1/creator/vocabulary",
    { sourceLanguage: "en", targetLanguage: "de", word: `(to) ${grund}`, translation: "blorpen" });
  const route = `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/birkenbihl`;
  const id = (await api(page, "POST", route,
    { title: name, orderIndex: 1, rewardPoints: 10, config: { learningLang: "en", nativeLang: "de" } })).id;
  await api(page, "POST", `${route}/${id}/sentences`, { learningSentence: `${neu} ${grund}s.`, naturalTranslation: "" });

  await page.goto("/vater/exercises");
  await page.locator('select[aria-label="Fach"]').selectOption({ label: name });
  await page.locator('select[aria-label="Reihe"]').selectOption({ label: name });
  await page.locator('select[aria-label="Unit"]').selectOption({ label: "Unit 1" });
  await page.getByRole("button", { name: "✏️ Bearbeiten" }).first().click();
  const panel = page.getByRole("region", { name: "Wort für Wort" });
  await expect(panel.getByText("unvollständig", { exact: true })).toHaveCount(2);

  // Glosse setzen: die Marke geht erst mit dem gespeicherten Stand.
  await panel.getByLabel(`wörtlich: ${neu} (Satz 1)`).fill("zorken");
  await expect(panel.getByText("unvollständig", { exact: true })).toHaveCount(2);
  await panel.getByRole("listitem").filter({ hasText: neu }).getByRole("button", { name: "Übernehmen" }).click();
  await expect(panel.getByText("unvollständig", { exact: true })).toHaveCount(1);

  // Die gebeugte Form: der Server schlägt die Grundform vor, die Bestätigung verknüpft das Wort.
  const bestaetigen = panel.getByRole("button", { name: `Als Form von „(to) ${grund}" anlegen` });
  await expect(bestaetigen).toBeVisible();
  await panel.getByLabel(`Zeit: ${grund}s (Satz 1)`).fill("present");
  await bestaetigen.click();
  await expect(page.getByText("Form angelegt und verknüpft.")).toBeVisible();
  await expect(panel.getByText("unvollständig", { exact: true })).toHaveCount(0);
  await expect(bestaetigen).toHaveCount(0);
});
