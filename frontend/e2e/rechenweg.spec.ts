import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin, pfadStart, tippen } from "./helpers";

/*
 * B-1551 – Rollengang Sohn von Sprint 1 der PM-Sitzung 2026-12-06-a: eine Rechenaufgabe mit Rechenweg führt sich in der
 * Lern-Runde mit ihm ein, eine ohne wird sofort gefragt, und nach einer falschen Antwort steht der Rechenweg im Blatt.
 * Der Stoff entsteht über die API: zwei Aufgaben, eine mit, eine ohne Rechenweg.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Karte 1 ist die Einführungskarte: Aufgabe, Rechenweg Schritt für Schritt, Ergebnis, nur „Weiter“ – rot, wenn der
 *    Server die Einführung typweit entscheidet (beide oder keine eingeführt), die Karte den Rechenweg nicht trägt oder die
 *    Sohn-Karte ihn nicht zeigt.
 * 2. Karte 2 (ohne Rechenweg) wird gleich getippt; falsch → Lösung, kein Rechenweg – rot, wenn eine leere
 *    Einführungskarte käme oder das Blatt einen fremden Rechenweg zeigte.
 * 3. Die nächste Runde fragt Karte 1 getippt, ohne Rechenweg auf der Karte; falsch → der Rechenweg im Blatt – rot, wenn
 *    die Einführung nicht als Kontakt zählt (sie käme wieder) oder die Bewertung ihn nicht mitschickt.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Rechenaufgabe mit Rechenweg: Einführung, danach getippt, nach falscher Antwort der Rechenweg", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8651";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Rechenweg ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Rechenweg-Mathe ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Rechenweg-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Kapitel III", orderIndex: 1 });
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/arithmetic`, headers, {
    title: `Potenzen ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: {
      problems: [
        { prompt: "2 · 3²", answer: 18, tolerance: 0, steps: "Erst die Potenz: 3² = 9\nDann mal 2: 2 · 9 = 18" },
        { prompt: "7 × 6", answer: 42, tolerance: 0 },
      ],
    },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Rechenweg-Plan ${RUN}`, durationDays: 7, active: true });
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { exerciseId, stage: 4, cadence: "Daily", useLeitner: true, orderStrategy: "Serial" });

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "practice");
  const aufgabe = page.locator(".word");
  const rechenweg = page.locator(".lektion-rechenweg li");
  const feld = page.getByRole("textbox", { name: "Deine Antwort" });
  const weiter = page.getByRole("button", { name: "Weiter →" });

  // 1. Einführungskarte.
  await expect(aufgabe).toHaveText("2 · 3²");
  await expect(rechenweg).toHaveText(["Erst die Potenz: 3² = 9", "Dann mal 2: 2 · 9 = 18"]);
  await expect(page.locator(".rev").first()).toContainText("18");
  await expect(feld, "die Einführungskarte fragt nichts").toHaveCount(0);
  await weiter.click();

  // 2. Ohne Rechenweg sofort gefragt; falsch → nur die Lösung.
  await expect(aufgabe).toHaveText("7 × 6");
  await expect(rechenweg).toHaveCount(0);
  await tippen(feld, "41");
  await feld.press("Enter");
  await expect(page.locator(".lektion-blatt")).toContainText("Lösung:");
  await expect(page.locator(".lektion-blatt")).toContainText("42");
  await expect(rechenweg).toHaveCount(0);
  await weiter.click();

  // 3. Nächste Runde: Karte 1 getippt, falsch → Rechenweg im Blatt.
  await page.getByRole("button", { name: "▶ Jetzt abfragen" }).click();
  await expect(aufgabe).toHaveText("2 · 3²");
  await expect(rechenweg, "die gefragte Karte zeigt den Rechenweg nicht vorab").toHaveCount(0);
  await tippen(feld, "12");
  await feld.press("Enter");
  const blatt = page.locator(".lektion-blatt");
  await expect(blatt).toContainText("Lösung:");
  await expect(blatt.locator(".rev")).toContainText("18");
  await expect(blatt).toContainText("Rechenweg:");
  await expect(blatt.locator(".lektion-rechenweg li")).toHaveText(["Erst die Potenz: 3² = 9", "Dann mal 2: 2 · 9 = 18"]);
});
