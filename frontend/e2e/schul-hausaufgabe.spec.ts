import { test, expect } from "@playwright/test";
import { sohnLogin, vaterLogin } from "./helpers";

/*
 * B-761 Entscheidung 9 – der Bestätigungs-Weg einmal ganz herum (Rollengang Sohn und Vater, Nachtlauf c 2026-12-09): das Kind
 * hat zwei Hausaufgaben aus der Schule in zwei Fächern, tippt bei Mathe „Ja, erledigt“, und der Vater sieht sie danach als
 * vom Kind erledigt – ohne Foto, ohne Annahme, ohne Münzen.
 *
 * Schul-Hausaufgaben entstehen nur über den WebUntis-Abruf des Servers, den der Browser nicht stubben kann; die Seed-Naht legt
 * sie beim Start der Wegwerf-DB an (`SchoolHomeworkSeed`, Schalter `Seed__SchoolHomeworkChild` in playwright.config.ts). Eigene
 * Familie: Schul-Vater (#5, PIN 0003) mit Schul-Kind (PIN 4444). Fällig ist der Starttag; ein Lauf über Mitternacht findet die
 * Karte leer und scheitert mit diesem Grund.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Zwei Zeilen, je ein „Ja, erledigt“ mit Fach und Frist im Namen → rot, wenn die Knöpfe gleich heißen (der Klick unten
 *    träfe zwei) oder die Schul-Hausaufgabe eine Foto-Abgabe zeigt.
 * 2. Der Tipp bei Mathe erledigt nur Mathe → rot, wenn die Bestätigung nicht ankommt oder die falsche Zeile trifft.
 * 3. Der Vater sieht „vom Kind erledigt“ samt Abgabe ohne Foto und keinen Annehmen-Knopf → rot, wenn die Bestätigung beim
 *    Vater zur Annahme landet.
 */

const FATHER = { id: "5", pin: "0003" };
const CHILD_PIN = "4444";

test("Schul-Hausaufgabe: das Kind tippt „Ja, erledigt“, der Vater sieht sie erledigt ohne Annahme", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: Number(FATHER.id), pin: FATHER.pin } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };
  const kinder = await request.get("/api/v1/supervisor/children", { headers: vater });
  expect(kinder.ok(), await kinder.text()).toBeTruthy();
  const kind = ((await kinder.json()) as { id: number; name: string }[]).find((k) => k.name === "Schul-Kind");
  expect(kind, "die Seed-Naht hat kein Schul-Kind angelegt").toBeTruthy();
  const childId = kind!.id;

  // ---- 1./2. Sohn: zwei Schul-Hausaufgaben, Mathe bestätigen ----
  await sohnLogin(page, { id: String(childId), pin: CHILD_PIN });
  const karte = page.getByRole("region", { name: "Hausaufgaben" });
  await expect(karte.getByRole("button", { name: /^Ja, erledigt: / })).toHaveCount(2);
  await expect(karte.locator("input[type=file]")).toHaveCount(0);
  await karte.getByRole("button", { name: /^Ja, erledigt: Mathe, fällig / }).click();
  const mathe = karte.getByRole("listitem").filter({ hasText: "Mathe" });
  await expect(mathe).toContainText("✓ erledigt");
  await expect(karte.getByRole("button", { name: /^Ja, erledigt: Englisch, fällig / })).toBeEnabled();

  // ---- 3. Vater: erledigt, ohne Foto, nichts anzunehmen ----
  await vaterLogin(page, FATHER);
  await page.goto(`/vater/kind/${childId}?bereich=hausaufgaben`);
  const liste = page.getByRole("list", { name: "Hausaufgaben" });
  const zeileMathe = liste.getByRole("listitem").filter({ hasText: "Mathe" });
  await expect(zeileMathe).toContainText("vom Kind erledigt (aus der Schule, ohne Münzen)");
  await expect(zeileMathe).toContainText("„Ja, erledigt“ (aus der Schule, ohne Foto)");
  await expect(zeileMathe.getByRole("button", { name: /annehmen$/ })).toHaveCount(0);
  await expect(liste.getByRole("listitem").filter({ hasText: "Englisch" })).toContainText("offen");
});
