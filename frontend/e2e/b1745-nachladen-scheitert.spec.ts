import { test, expect, type Route } from "@playwright/test";
import { createChild, vaterLogin } from "./helpers";

/*
 * B-1745 – Rollengang Vater, Sprint 230 (PM-Sitzung 2026-12-13-c). Der Kind-Hub (`VaterKind`) lädt das Kind nach dem
 * Speichern der Stammdaten neu. Scheitert genau dieses Nachladen, steht seit B-1801 der Kasten ÜBER der Fläche – die
 * Formulare bleiben samt ihrem Zustand stehen. Drückt der Vater „Erneut laden“, muss der Kasten stehen bleiben, bis die
 * Antwort da ist.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Speichern, das Nachladen scheitert: Kasten mit „Erneut laden“, das Formular mit dem eingetippten Namen bleibt – rot,
 *    wenn der Kasten die Fläche wieder ersetzt (B-1801 rückwärts).
 * 2. Während der Wiederholung: Kasten mit „Lädt…“, Fokus im Kasten – rot, wenn der Start der Wiederholung den Kasten
 *    abräumt (der Fehler nicht über den Start gehalten wird, B-1745) und der Fokus mit ihm verschwindet.
 * 3. Gelingt sie, steht der gespeicherte Name im Formular, der Kasten ist weg.
 */

test("Kind-Hub: scheitert das Nachladen nach dem Speichern, hält der Kasten die Wiederholung aus", async ({ page }) => {
  await vaterLogin(page, { id: "1", pin: "0000" });
  const name = `Nachlade ${Date.now().toString(36).slice(-5)}`;
  const childId = await createChild(page, name, "4711");
  const KIND = new RegExp(`/api/v1/supervisor/children/${childId}$`);

  await page.goto(`/vater/kind/${childId}?bereich=profil`);
  const stammdaten = page.locator("section", { has: page.getByRole("heading", { name: "Stammdaten" }) });
  await expect(stammdaten).toBeVisible();

  let modus: "durch" | "scheitern" | "festhalten" = "durch";
  let loslassen: (() => void) | null = null;
  await page.route(KIND, async (route: Route) => {
    if (route.request().method() !== "GET" || modus === "durch") return route.fallback();
    if (modus === "festhalten") {
      await new Promise<void>((r) => { loslassen = r; });
      return route.fallback();
    }
    await route.fulfill({
      status: 503, contentType: "application/problem+json",
      body: JSON.stringify({ title: "Server kurz weg", status: 503 }),
    });
  });

  // 1. Speichern; das Nachladen danach scheitert.
  modus = "scheitern";
  await page.locator("#kd-name").fill(`${name} neu`);
  await stammdaten.getByRole("button", { name: "Speichern" }).click();
  const kasten = page.getByRole("alert").filter({ hasText: "Die Angaben zum Kind konnten nicht geladen werden" });
  await expect(kasten).toBeVisible();
  await expect(page.locator("#kd-name")).toHaveValue(`${name} neu`);

  // 2. Wiederholung, die Antwort hängt: der Kasten bleibt, die Fläche darunter auch.
  modus = "festhalten";
  await kasten.getByRole("button", { name: "Erneut laden" }).click();
  await expect(kasten.getByRole("button", { name: "Lädt…" })).toBeDisabled();
  await expect(kasten).toBeFocused();
  await expect(page.locator("#kd-name")).toHaveValue(`${name} neu`);
  await expect.poll(() => loslassen !== null).toBe(true);

  // 3. Sie gelingt.
  modus = "durch";
  loslassen!();
  await expect(page.locator("#kd-name")).toHaveValue(`${name} neu`);
  await expect(kasten).toHaveCount(0);
});
