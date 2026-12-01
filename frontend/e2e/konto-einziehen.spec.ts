import { test, expect, type Page } from "@playwright/test";
import { createChild, sohnLogin, vaterLogin } from "./helpers";

/*
 * B-1302: Der Vater zieht im Konto Münzen ein (Gerätezeit ohne Freigabe) und der Sohn liest den Abzug mit Grund in „Mein Konto".
 * Rollengang Vater → Sohn mit einem frischen Kind, damit die Buchungen dieser Spec die einzigen sind.
 *
 * Rot, wenn „Einziehen" ohne Grund abschickbar ist, den Betrag positiv bucht (Saldo steigt statt zu fallen), die Rückfrage
 * fehlt oder der Sohn den Grund nicht im Verlauf sieht.
 */

const FATHER = { id: "1", pin: "0000" };
const RUN = Date.now().toString().slice(-6);

async function api(page: Page, url: string, data: unknown) {
  const token = await page.evaluate(() => localStorage.getItem("pugling.token"));
  const res = await page.request.post(url, { data, headers: { Authorization: `Bearer ${token}` } });
  expect(res.ok(), `POST ${url}: ${res.status()}`).toBeTruthy();
  return res.json();
}

test("Vater zieht Münzen ein, das Konto geht ins Minus und der Sohn liest den Grund", async ({ page, browser }) => {
  await vaterLogin(page, FATHER);
  const childId = await createChild(page, `Einzugskind ${RUN}`, "4831");
  await api(page, `/api/v1/supervisor/children/${childId}/points`, { amount: 20, reason: `Start ${RUN}` });
  const grund = `Handy ohne Freigabe ${RUN}`;

  await page.goto(`/vater/konto?childId=${childId}`);
  await page.getByLabel("Einziehen", { exact: true }).check();
  const einziehen = page.getByRole("button", { name: "Einziehen", exact: true });
  await expect(einziehen).toBeDisabled();

  await page.getByLabel("Betrag", { exact: true }).fill("50");
  await page.getByLabel(/^Grund/).fill(grund);
  await expect(einziehen).toBeEnabled();
  // Die Rückfrage nennt Kind und Grund; ohne Handler verwirft Playwright sie und es würde nichts gebucht.
  page.once("dialog", async (dialog) => {
    expect(dialog.message()).toContain(`Einzugskind ${RUN}`);
    expect(dialog.message()).toContain(grund);
    await dialog.accept();
  });
  await einziehen.click();

  await expect(page.getByText("50 🪙 Münzen eingezogen.")).toBeVisible();
  await expect(page.getByText("🪙 -30")).toBeVisible();
  await expect(page.getByRole("row", { name: new RegExp(grund) })).toContainText(/[-−]50/);

  const sohnCtx = await browser.newContext();
  const sohn = await sohnCtx.newPage();
  await sohnLogin(sohn, { id: childId, pin: "4831" });
  await sohn.getByRole("link", { name: /Konto/ }).click();
  await expect(sohn.locator(".list .row", { hasText: grund })).toContainText(/[-−]50/);
  await sohnCtx.close();
});
