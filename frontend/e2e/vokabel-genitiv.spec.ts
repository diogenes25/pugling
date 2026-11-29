import { test, expect } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-647: `NounInfo.Genitive` ist im Vokabel-Editor anlegbar und wird zurückgelesen. Rundweg Editor → Server → neu geladene
 * Seite: ein Feld, das nur im lokalen Zustand lebte (oder das der PATCH nicht mitschickt), stünde nach dem Neuladen leer.
 * Die Zusammenfassung der Zeile zeigt den Genitiv ebenfalls.
 */

const RUN = Date.now().toString(36).slice(-6);

test("Der Genitiv eines lateinischen Nomens wird im Editor gespeichert und nach dem Neuladen gelesen", async ({ page }) => {
  await vaterLogin(page, { id: "1", pin: "0000" });
  const wort = `pater${RUN}`;
  const token = await page.evaluate(() => localStorage.getItem("pugling.token"));
  const res = await page.request.post("/api/v1/creator/vocabulary", {
    headers: { Authorization: `Bearer ${token}` },
    data: { sourceLanguage: "la", targetLanguage: "de", word: wort, translation: "der Vater", partOfSpeech: "Noun" },
  });
  expect(res.ok(), await res.text()).toBeTruthy();

  await page.goto(`/vater/vocab?src=la&tgt=de&search=${wort}`);
  const zeile = page.getByRole("row").filter({ hasText: wort });
  await zeile.getByRole("button", { name: "Bearbeiten" }).click();
  await page.getByLabel("Genus").selectOption("Masculine");
  await page.getByLabel("Genitiv").fill("patris");
  await page.getByRole("button", { name: "OK" }).click();
  await expect(page.getByText("Gen. patris")).toBeVisible();

  await page.reload();
  await page.getByRole("row").filter({ hasText: wort }).getByRole("button", { name: "Bearbeiten" }).click();
  await expect(page.getByLabel("Genitiv")).toHaveValue("patris");
});
