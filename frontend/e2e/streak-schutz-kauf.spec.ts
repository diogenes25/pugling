import { test, expect } from "@playwright/test";
import { sohnLogin } from "./helpers";

/*
 * B-594 – der Rollengang zum Streak-Schutz: das Kind ohne Gems kann ihn nicht kaufen; der Vater schenkt Gems; das Kind
 * kauft den Schutz auf der Skin-Seite (mit Rückfrage) und sieht danach „bereit“; ein zweiter Kauf ist gesperrt.
 *
 * Eigenes Kind, Name vorne sortiert („Aa-“): die geteilte E2E-DB trägt über hundert Kinder.
 */

const RUN = Date.now().toString(36).slice(-5);

test.use({ viewport: { width: 375, height: 812 } });

test("Streak-Schutz: ohne Gems gesperrt, mit Gems gekauft, danach bereit", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8658";
  const created = await request.post("/api/v1/supervisor/children", { headers: vater, data: { name: `Aa-Schutz ${RUN}`, pin } });
  expect(created.ok(), await created.text()).toBeTruthy();
  const childId = (await created.json()).id as number;

  page.on("dialog", (d) => d.accept());
  await sohnLogin(page, { id: String(childId), pin });
  // Über die Navigation statt per goto: ein Neuladen der Seite beendet die Sitzung des Kindes.
  const zuSkins = () => page.getByRole("link", { name: /Skins/ }).first().click();
  await zuSkins();
  const karte = page.getByRole("region", { name: "Streak-Schutz" });
  const kaufen = karte.getByRole("button", { name: /Kaufen/ });
  await expect(kaufen).toBeDisabled();

  const gift = await request.post(`/api/v1/supervisor/children/${childId}/points`, {
    headers: vater, data: { amount: 40, reason: "Test", currency: "Gems" },
  });
  expect(gift.ok(), await gift.text()).toBeTruthy();
  await page.getByRole("link", { name: /Pfad/ }).first().click();
  await zuSkins();
  await expect(kaufen).toBeEnabled();
  await kaufen.click();
  await expect(karte).toContainText("bereit");
  await expect(karte.getByRole("button", { name: /Kaufen/ })).toHaveCount(0);
});
