import { test, expect, type Route } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-369 – Rollengang Vater von Sprint 2 der PM-Sitzung 2026-12-12-b. Scheitert die erste Ladung einer Vater-Liste, steht der
 * Ausfall mit „Erneut laden“; während der Wiederholung bleibt der Kasten stehen, der Fokus liegt auf ihm, und kein „Lade…“
 * tritt an seine Stelle. Stellvertretend „⚙️ Verwalten“ (`VaterKinder`), dieselbe Senke wie alle Stellen (`LadenOderAusfall`).
 *
 * Den Fehlschlag liefert `page.route`; die Wiederholung hält die Route fest, bis der Zwischenstand geprüft ist.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Erste Ladung scheitert: Kasten mit „Erneut laden“, keine Tabelle – rot, wenn der Inhalt neben dem Fehler erscheint.
 * 2. Während der Wiederholung: Kasten mit „Lädt…“, Fokus im Kasten, kein „Lade…“ – rot, wenn der Platzhalter wieder vor dem
 *    Ausfall steht (die alte Ternär-Form `loading && data === null ? Lade… : error ? …`).
 * 3. Scheitert sie erneut, steht der Kasten wieder mit „Erneut laden“; gelingt die nächste, steht die Tabelle, der Kasten ist weg.
 */

const KINDER = /\/api\/v1\/supervisor\/children(\?.*)?$/;

test("Erste Ladung scheitert: der Kasten hält die Wiederholung aus, dann steht die Liste", async ({ page }) => {
  await vaterLogin(page, { id: "1", pin: "0000" });

  let modus: "scheitern" | "festhalten" | "durch" = "scheitern";
  let loslassen: (() => void) | null = null;
  await page.route(KINDER, async (route: Route) => {
    if (route.request().method() !== "GET" || modus === "durch") return route.fallback();
    if (modus === "festhalten") await new Promise<void>((r) => { loslassen = r; });
    await route.fulfill({
      status: 503, contentType: "application/problem+json",
      body: JSON.stringify({ title: "Server kurz weg", status: 503 }),
    });
  });

  await page.goto("/vater/kinder");
  const kasten = page.getByRole("alert").filter({ hasText: "Deine Kinder konnten nicht geladen werden" });
  await expect(kasten).toBeVisible();
  await expect(page.getByRole("table")).toHaveCount(0);

  // 2. Wiederholung, die Antwort hängt.
  modus = "festhalten";
  await kasten.getByRole("button", { name: "Erneut laden" }).click();
  await expect(kasten.getByRole("button", { name: "Lädt…" })).toBeDisabled();
  await expect(kasten).toBeFocused();
  await expect(page.locator(".loading")).toHaveCount(0);
  await expect.poll(() => loslassen !== null).toBe(true);

  // 3. Sie scheitert erneut: der Kasten bleibt, der Knopf ist wieder da.
  modus = "scheitern";
  loslassen!();
  await expect(kasten.getByRole("button", { name: "Erneut laden" })).toBeEnabled();
  await expect(page.getByRole("table")).toHaveCount(0);

  modus = "durch";
  await kasten.getByRole("button", { name: "Erneut laden" }).click();
  await expect(page.getByRole("table")).toBeVisible();
  await expect(kasten).toHaveCount(0);
});
