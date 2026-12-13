import { test, expect, type Route } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-1744 – Rollengang Vater, Sprint 230 (PM-Sitzung 2026-12-13-c). Stellvertretend „📄 Lückentexte“ (`ClozeTexts`), eine der
 * Stellen, die oben einen `ListenAusfall` und darunter `loading && data === null ? Lade… : (Tabelle)` trugen.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Erste Ladung scheitert: Kasten, KEINE Tabelle daneben – rot, wenn der Inhaltszweig wieder an `loading && data === null`
 *    statt an `inhaltBereit` hängt (dann stand die leere Tabelle neben dem Fehler).
 * 2. Während der Wiederholung: Kasten mit „Lädt…“ und kein „Lade…“ – rot, wenn wieder Kasten und Platzhalter
 *    nebeneinander gerendert werden.
 * 3. Gelingt sie, steht die Tabelle, der Kasten ist weg.
 */

const LUECKENTEXTE = /\/api\/v1\/creator\/cloze-texts(\?.*)?$/;

test("Lückentexte: ein Kasten, kein Platzhalter und keine leere Tabelle daneben", async ({ page }) => {
  await vaterLogin(page, { id: "1", pin: "0000" });

  let modus: "scheitern" | "festhalten" | "durch" = "scheitern";
  let loslassen: (() => void) | null = null;
  await page.route(LUECKENTEXTE, async (route: Route) => {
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

  await page.goto("/vater/lueckentexte");
  const kasten = page.getByRole("alert").filter({ hasText: "Die Lückentexte konnten nicht geladen werden" });
  await expect(kasten).toBeVisible();
  await expect(page.getByRole("table")).toHaveCount(0);

  modus = "festhalten";
  await kasten.getByRole("button", { name: "Erneut laden" }).click();
  await expect(kasten.getByRole("button", { name: "Lädt…" })).toBeDisabled();
  await expect(kasten).toBeFocused();
  await expect(page.locator(".loading")).toHaveCount(0);
  await expect(page.getByRole("table")).toHaveCount(0);
  await expect.poll(() => loslassen !== null).toBe(true);

  modus = "durch";
  loslassen!();
  await expect(page.getByRole("table")).toBeVisible();
  await expect(kasten).toHaveCount(0);
});
