import { test, expect } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-748 + B-592 – Rollengang Nachtlauf g 2026-12-13: der Vater öffnet morgens die Startseite und liest je Kind oben auf der
 * Karte, ob es gestern die Tagesmission geschafft hat, auf welcher Notenstufe es steht und was von der nächsten Arbeit zu
 * erwarten ist – dazu, solange die heutige Pflicht offen ist, was sie heute Nacht kostet.
 *
 * Die Familie kommt aus `MorningGlanceSeed` (Morgen-Vater, eigene Familie, #6/0004): ein vergangener Tag ist über die API nicht
 * spielbar. Alle Kinder haben seit drei Tagen eine Tagespflicht mit 5 Münzen Malus; „erfüllt“ hat gestern bestanden,
 * „verpasst“ nicht und schreibt in drei Tagen Englisch. In der E2E-Umgebung ist der Sonntag Pflichttag
 * (`LearningDay__SundayFree: false`), der letzte Pflichttag ist also immer gestern.
 */

// Id 6: die Seeds legen ihre Erwachsenen der Reihe nach an (`Program.cs`: Planer #4, Schul-Vater #5, Morgen-Vater #6).
test("Vater-Startseite am Morgen: gestern erfüllt und verpasst, Notenstufe, Chance und heutige Drohung", async ({ page }) => {
  await vaterLogin(page, { id: "6", pin: "0004" });
  const karten = page.getByRole("list", { name: "Kinder heute" });

  const erfuellt = karten.getByRole("group", { name: "Aa-Morgen erfüllt auf einen Blick" });
  await expect(erfuellt).toContainText(/Gestern \(\w\w \d\d\.\d\d\.\): Tagesmission geschafft/);
  await expect(erfuellt.locator("p").first()).toHaveAttribute("data-ton", "gruen");
  await expect(erfuellt).toContainText("Notenstufe Englisch:");
  await expect(erfuellt).toContainText("Keine Klassenarbeit geplant");
  await expect(erfuellt).toContainText("offen · heute droht −5 Münzen");

  const verpasst = karten.getByRole("group", { name: "Aa-Morgen verpasst auf einen Blick" });
  await expect(verpasst).toContainText(/Gestern \(\w\w \d\d\.\d\d\.\): Tagesmission verpasst/);
  await expect(verpasst.locator("p").first()).toHaveAttribute("data-ton", "rot");
  await expect(verpasst).toContainText("Englisch-Arbeit · in 3 Tagen");
  // Nichts gelernt: Notenstufe 6, also „gefährdet“ – als Wort, nicht nur als Farbe.
  await expect(verpasst).toContainText("Notenstufe Englisch: 6 · nächste Arbeit gefährdet");
  await expect(verpasst).toContainText("offen · heute droht −5 Münzen");

  // Die drei Antworten stehen oben auf der Karte, vor Kurs und Hausaufgaben (B-748 AK 4).
  const zeilen = await verpasst.locator("p").allTextContents();
  expect(zeilen[0]).toContain("Tagesmission");
  expect(zeilen[1]).toContain("Notenstufe");
  await expect(verpasst.locator("p").nth(1)).toHaveAttribute("data-ton", "rot");
  expect(zeilen[2]).toContain("Englisch-Arbeit");
});

// B-1851: eine Arbeit in einem Fach, in dem das Kind keine Notenstufe hat (Friedrichs Mathe-Arbeit an der Kopie) – „noch keine Einschätzung“ steht genau einmal,
// auf der Notenstufen-Zeile. Rot, wenn die Arbeitszeile es wiederholt.
test("Vater-Startseite: Arbeit ohne Stufe nennt die fehlende Einschätzung einmal", async ({ page }) => {
  await vaterLogin(page, { id: "6", pin: "0004" });
  const karte = page.getByRole("list", { name: "Kinder heute" }).getByRole("group", { name: "Aa-Morgen ohne Stufe auf einen Blick" });
  await expect(karte).toContainText("Mathe-Arbeit · in 3 Tagen");
  await expect(karte).toContainText("Notenstufe: noch keine Einschätzung");
  await expect(karte.getByText(/noch keine Einschätzung/)).toHaveCount(1);
});
