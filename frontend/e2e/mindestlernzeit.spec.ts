import { expect, test } from "@playwright/test";
import { abmelden, createChild, sohnLogin, vaterLogin } from "./helpers";

/*
 * B-5212: Der Vater stellt die Mindestlernzeit je Kind im Vater-Web ein, das Kind liest die Restzeit auf seiner Startseite.
 * Die Abrechnung und die Zeitsumme prüft `StudyTimeTests` im Backend; hier liegt der Weg Vater → Kind durch die Oberfläche.
 * Das frische Kind hat noch nicht geübt, die Restzeit ist also die ganze Mindestzeit.
 *
 * Eigene Datei (eine Fläche je Spec, B-109).
 */

const FATHER = { id: "1", pin: "0000" };
const STAMP = Date.now().toString(36).slice(-5);

test("Der Vater stellt die Mindestlernzeit ein, das Kind sieht die Restzeit und bei 0 nichts", async ({ page }) => {
  await vaterLogin(page, FATHER);
  const childId = await createChild(page, `Lernzeit ${STAMP}`, "8655");
  await page.goto(`/vater/kind/${childId}?bereich=einstellungen`);

  const bereich = page.locator("section", { has: page.getByRole("heading", { name: "Mindestlernzeit" }) });
  const minuten = bereich.getByLabel("Minuten je Tag", { exact: true });
  const malus = bereich.getByLabel("Malus je verpasstem Tag (Münzen)", { exact: true });
  const speichern = bereich.getByRole("button", { name: "Speichern" });

  // Vorgabe des Servers: 30 Minuten, 5 Münzen; ohne Änderung bleibt Speichern gesperrt.
  await expect(minuten).toHaveValue("30");
  await expect(malus).toHaveValue("5");
  await expect(speichern).toBeDisabled();

  await minuten.fill("700");
  await expect(speichern).toBeDisabled();
  await expect(bereich.getByText("Minuten von 0 bis 600")).toBeVisible();

  await minuten.fill("45");
  await malus.fill("3");
  await speichern.click();
  await expect(bereich.getByText("Mindestlernzeit gespeichert.")).toBeVisible();
  await page.reload();
  await expect(minuten).toHaveValue("45");
  await expect(malus).toHaveValue("3");

  // Das Kind sieht die ganze Mindestzeit als Rest.
  await abmelden(page);
  await sohnLogin(page, { id: childId, pin: "8655" });
  await expect(page.getByRole("region", { name: "Mindestzeit heute" }).getByText("Noch 45 min üben")).toBeVisible();

  // 0 Minuten schaltet die Mindestzeit aus: keine Karte mehr.
  await abmelden(page);
  await vaterLogin(page, FATHER);
  await page.goto(`/vater/kind/${childId}?bereich=einstellungen`);
  // Erst der Serverstand, dann tippen: ein früher Eintrag würde vom Nachladen überschrieben.
  await expect(minuten).toHaveValue("45");
  await minuten.fill("0");
  await speichern.click();
  await expect(bereich.getByText("Mindestlernzeit gespeichert.")).toBeVisible();
  await expect(bereich.getByText("(Mindestzeit aus)")).toBeVisible();

  await abmelden(page);
  // Erst die Antwort des Servers abwarten: „keine Karte“ vor dem Abruf wäre ohnehin wahr.
  const antwort = page.waitForResponse((r) => r.url().endsWith("/api/v1/student/me/study-time"));
  await sohnLogin(page, { id: childId, pin: "8655" });
  expect(((await (await antwort).json()) as { requiredMinutes: number }).requiredMinutes).toBe(0);
  await expect(page.getByText("Noch keine Mission")).toBeVisible();
  await expect(page.getByRole("region", { name: "Mindestzeit heute" })).toHaveCount(0);
});
