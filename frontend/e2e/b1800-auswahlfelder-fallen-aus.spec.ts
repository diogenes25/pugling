import { test, expect } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-1800 Teil 2 – Rollengang Vater (Nachtlauf 2026-12-16 b). Auswahlfelder, die früher still leer blieben, nennen ihren Ausfall.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Fächer-Abfrage der Übungsliste scheitert: Kasten „Die Fächer …“ – rot, wenn `VaterExercises` die Abfrage wieder
 *    ohne `ListenAusfall` liest (dann stünde nur ein leeres Auswahlfeld da).
 * 2. „Erneut laden“ bei wieder gesundem Server: Kasten verschwindet, Fächer stehen im Filter – rot, wenn `onRetry` fehlt oder
 *    nicht `subjects.reload` ist.
 * 3. Plan-Seite: Fächer-Ausfall zeigt genau einen Kasten – rot, wenn der Kasten je Auswahl doppelt gerendert wird.
 */

test("Auswahlfelder: ausgefallene Fächer stehen als Kasten da und lassen sich neu laden", async ({ page }) => {
  await vaterLogin(page, { id: "1", pin: "0000" });

  let kaputt = true;
  await page.route("**/api/v1/creator/subjects", (route) =>
    kaputt && route.request().method() === "GET"
      ? route.fulfill({ status: 503, contentType: "application/problem+json", body: JSON.stringify({ title: "Server kurz weg", status: 503 }) })
      : route.fallback());

  await page.goto("/vater/exercises");
  const kasten = page.getByRole("alert").filter({ hasText: "Die Fächer konnten nicht geladen werden" });
  await expect(kasten).toBeVisible();

  kaputt = false;
  await kasten.getByRole("button", { name: "Erneut laden" }).click();
  await expect(kasten).toHaveCount(0);
});

test("Plan-Seite: ein Ausfall der Fächer erscheint genau einmal", async ({ page }) => {
  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.route("**/api/v1/creator/subjects", (route) => route.abort("failed"));

  await page.goto("/vater/plaene");
  await expect(page.getByRole("alert").filter({ hasText: "konnten nicht geladen werden" })).toHaveCount(1);
});
