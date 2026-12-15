import { expect, test, type Route } from "@playwright/test";
import { sohnLogin } from "./helpers";

/*
 * B-1740 – Rollengang Sohn. Scheitert in der Arcade das Lesen der Pläne (Fortschrittsseite), steht ein übersetzter Kasten mit
 * „Nochmal versuchen“ statt einer nackten Fehlerzeile; die Wiederholung lädt wirklich neu.
 *
 * Rot, wenn die Seite wieder nur ein `error-box` ohne Knopf zeigt (Schritt 1) oder der Knopf nicht neu lädt (Schritt 2).
 */

test("Sohn-Fortschritt: scheitert das Laden, bietet der Kasten einen Versuch – und der gelingt", async ({ page }) => {
  await sohnLogin(page, { id: "1", pin: "1111" });
  await expect(page).toHaveURL(/\/sohn/);

  let scheitern = true;
  let abrufe = 0;
  await page.route(/\/api\/v1\/(student|supervisor)\/study-plans(\?.*)?$/, async (route: Route) => {
    if (route.request().method() !== "GET" || !scheitern) return route.fallback();
    abrufe++;
    await route.fulfill({
      status: 503, contentType: "application/problem+json",
      body: JSON.stringify({ title: "Server kurz weg", status: 503 }),
    });
  });

  // Per Klick, nicht per goto: ein Neuladen der Seite verlöre die Anmeldung.
  await page.locator('a[href="/sohn/progress"]').click();
  const kasten = page.getByRole("alert").filter({ hasText: "Das ließ sich nicht laden" });
  await expect(kasten).toBeVisible();
  await expect(kasten.getByRole("button", { name: "Nochmal versuchen" })).toBeEnabled();
  const vorher = abrufe;

  scheitern = false;
  await kasten.getByRole("button", { name: "Nochmal versuchen" }).click();
  await expect(kasten).toHaveCount(0);
  expect(abrufe).toBe(vorher);
});
