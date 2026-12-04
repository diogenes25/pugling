import { test, expect, type APIRequestContext } from "@playwright/test";
import { pfadStart, sohnLogin, tippen } from "./helpers";

/*
 * B-625 – ein Eintrag mit mehreren Formen bekommt ein Feld je Form (zugleich der Rollengang Sohn). Der Stoff entsteht
 * über die API: „welcher“ → „quel / quelle / quels / quelles“ auf der Freitext-Stufe, geprüft im Abschlusstest (das
 * Üben beginnt mit der Lernkarte; die halbe Wertung dort tragen `EingabefeldJeTeilPfadTests` und das Blatt in
 * `Antwortfelder.test.tsx`).
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Vier Textfelder statt einem – rot, wenn der Server `answerFields` nicht liefert oder die Fläche es übergeht.
 * 2. Die Felder reisen einzeln (`givenParts`) und verbunden (`givenAnswer`) – rot, wenn das Frontend die Teile verliert.
 * 3. Drei von vier: im Test falsch (binär), die Auswertung zeigt je Feld ✔/✘ – rot ohne `fieldResults` oder ohne
 *    Anzeige je Feld.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Mehrere Formen: ein Feld je Form, Ergebnis je Feld", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8625";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Formen-Kind ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Französisch-Formen ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Formen-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: "fr", targetLanguage: "de", notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Unité 1", orderIndex: 1 });
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/vocabulary`, headers, {
    title: `Formen ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: { direction: "back-to-front", sourceLang: "fr", targetLang: "de",
      items: [{ front: "quel / quelle / quels / quelles", back: `welcher ${RUN}` }] },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Formen-Plan ${RUN}`, durationDays: 7, active: true });
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { allowShortList: true, exerciseId, stage: 4, cadence: "Daily", useLeitner: false, orderStrategy: "Serial" });

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "test");

  // 1. Vier Felder, je mit eigenem Namen.
  const felder = [1, 2, 3, 4].map((n) => page.getByLabel(`Lösung, Feld ${n} von 4`, { exact: true }));
  for (const feld of felder) await expect(feld).toBeVisible();

  // 2. Drei richtige Formen in beliebiger Reihenfolge, die vierte falsch.
  const eingaben = ["quels", "quel", "quelle", "quell"];
  for (let i = 0; i < 4; i++) await tippen(felder[i], eingaben[i]);
  const [antwort] = await Promise.all([
    page.waitForRequest((r) => r.url().includes("/answer") && r.method() === "POST"),
    page.getByRole("button", { name: "Weiter →", exact: true }).click(),
  ]);
  const body = antwort.postDataJSON() as { givenAnswer: string; givenParts: string[] };
  expect(body.givenParts).toEqual(eingaben);
  expect(body.givenAnswer).toBe("quels / quel / quelle / quell");

  // 3. Im Test zählt nur alles: die Auswertung zeigt je Feld, was saß.
  const zeilen = page.locator(".feld-ergebnisse li");
  await expect(zeilen).toHaveCount(4);
  await expect(zeilen.nth(3)).toHaveClass("falsch");
  await expect(zeilen.nth(3)).toContainText("quell");
  for (const i of [0, 1, 2]) await expect(zeilen.nth(i)).toHaveClass("richtig");
});
