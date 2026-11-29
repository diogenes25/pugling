import { expect, test } from "@playwright/test";
import { createChild, vaterLogin } from "./helpers";

/*
 * B-655: Der Vater richtet im Reiter „Schule“ den WebUntis-Zugang eines Kindes ein, sieht danach nur „eingerichtet“ (nie
 * das Passwort), ruft die Hausaufgaben ab und springt von einer Aufgabe in die Übungserstellung. Der Zugang läuft gegen
 * die echte API; der Abruf selbst ist per `page.route` gestubbt – den echten Weg zur Schule hält B-654 AK 6 (Heimnetz).
 *
 * Eigene Datei (eine Fläche je Spec, B-109).
 */

const FATHER = { id: "1", pin: "0000" };
const STAMP = Date.now().toString(36).slice(-5);
const SECRET = `E2e-Geheim-${STAMP}`;

test("Der Vater richtet den Schulzugang ein, ruft Hausaufgaben ab und macht daraus eine Übung", async ({ page }) => {
  await vaterLogin(page, FATHER);
  const childId = await createChild(page, `Schule ${STAMP}`, "8655");
  await page.goto(`/vater/kind/${childId}?bereich=schule`);

  const bereich = page.locator("section", { has: page.getByRole("heading", { name: "Schulzugang (WebUntis)" }) });
  await expect(bereich.getByText("Noch kein Schulzugang eingerichtet.")).toBeVisible();
  await expect(bereich.getByRole("button", { name: "Hausaufgaben abrufen" })).toHaveCount(0);

  await bereich.locator("#school-server").fill("nessa.webuntis.com");
  await bereich.locator("#school-name").fill("e2e-gymnasium");
  await bereich.locator("#school-user").fill("eltern.e2e");
  await bereich.locator("#school-student").fill("4711");
  const speichern = bereich.getByRole("button", { name: "Zugang speichern" });
  await expect(speichern).toBeDisabled(); // beim Einrichten ist das Passwort Pflicht
  await bereich.locator("#school-password").fill(SECRET);
  await speichern.click();
  await expect(bereich.getByText("Schulzugang gespeichert.")).toBeVisible();

  // AK 2: nach dem Neuladen „eingerichtet“, Passwortfeld leer, der Wert nirgends im Dokument.
  await page.reload();
  await expect(bereich.getByText(/eingerichtet · Benutzer eltern\.e2e/)).toBeVisible();
  await bereich.getByRole("button", { name: "Schulzugang ändern" }).click();
  await expect(bereich.locator("#school-password")).toHaveValue("");
  expect(await page.content()).not.toContain(SECRET);

  // AK 3: die Liste mit einer namenfreien Antwort; das Fach ohne Pugling-Gegenstück bleibt ohne subjectId.
  await page.route(`**/api/v1/supervisor/children/${childId}/school-homework**`, (route) => route.fulfill({
    status: 200,
    contentType: "application/json",
    body: JSON.stringify([
      { id: 91, subject: "Franz.", subjectId: null, teacher: null, assignedOn: "2026-11-20", dueOn: "2026-11-23",
        text: "Vokabeln Unité 5 lernen", remark: null, completed: false, missed: true },
      { id: 92, subject: "Englisch", subjectId: null, teacher: null, assignedOn: "2026-11-21", dueOn: "2026-11-25",
        text: "Workbook p. 12 no. 3", remark: null, completed: true, missed: false },
    ]),
  }));
  await bereich.getByRole("button", { name: "Hausaufgaben abrufen" }).click();
  const liste = bereich.getByRole("list", { name: "Hausaufgaben aus der Schule" });
  await expect(liste.getByRole("listitem")).toHaveCount(2);
  await expect(liste.getByRole("listitem").nth(0)).toContainText("verpasst");
  await expect(liste.getByRole("listitem").nth(1)).toContainText("erledigt");

  // AK 5: der Text reist als Beschreibung in die Übungserstellung.
  await liste.getByRole("listitem").nth(0).getByRole("link", { name: /^Übung aus Franz\., fällig/ }).click();
  await expect(page).toHaveURL(/\/vater\/exercises\/neu\?/);
  await expect(page.locator("#ex-description")).toHaveValue("Vokabeln Unité 5 lernen");
  // Ohne subjectId bleibt das Fach leer – kein Standardfach.
  expect(new URL(page.url()).searchParams.has("subjectId")).toBe(false);
  await expect(page.locator("#ex-subject")).toHaveValue("");
});
