import { test, expect, type APIRequestContext, type Page } from "@playwright/test";
import { sohnLogin, pfadStart, tippen, nochKarten } from "./helpers";

/*
 * B-1564 – Rollengang des Sohns (Friedrich, Französisch, schwacher Leser) an einem Lückentext mit zwölf Lücken im Üben, am
 * Handy (375 × 812). Der Stoff entsteht über die API: sechs Sätze Fließtext, je zwei Lücken – wie Pos. 264 ein Absatz,
 * kein nummeriertes Blatt. Was jeder Schritt prüft und welche Änderung ihn rot macht:
 *
 * 1. Jede der zwölf Karten zeigt nur den Satz ihrer Lücke, mit dem „?“ darin → rot, sobald die Karte den ganzen Absatz
 *    zeigt (ein Satzanfang eines anderen Satzes stünde darin) oder das „?“ fehlt.
 * 2. Die Ansage sagt denselben Satz an → rot, sobald sie den Absatz liest.
 * 3. „ganzen Text zeigen“ blendet den Absatz ein, die gefragte Lücke steht im Bild; die nächste Karte beginnt wieder mit
 *    dem Satz → rot, sobald der Knopf fehlt, nichts einblendet oder sein Zustand an der nächsten Karte klebt.
 * 4. Nichts scrollt seitlich, der Knopf liegt im Fenster → rot, sobald er über den Rand ragt.
 *
 * Eigenes Kind: je Kind und Fach ist genau ein aktiver Plan spielbar.
 */

const RUN = Date.now().toString(36).slice(-5);

/** Sechs Sätze, je zwei Lücken; das erste Wort jedes Satzes ist eindeutig, die Antworten sind die Wörter des Lehrwerks. */
const SAETZE: { anfang: string; satz: string; antworten: [string, string] }[] = [
  { anfang: "Lundi", satz: "Lundi, je {{1}} au collège avec mon {{2}}.", antworten: ["vais", "frère"] },
  { anfang: "Mardi", satz: "Mardi, nous {{3}} du sport et nous {{4}} au foot.", antworten: ["faisons", "jouons"] },
  { anfang: "Mercredi", satz: "Mercredi, ma sœur {{5}} une {{6}} pour maman.", antworten: ["achète", "fleur"] },
  { anfang: "Jeudi", satz: "Jeudi, vous {{7}} le bus devant la {{8}}.", antworten: ["prenez", "gare"] },
  { anfang: "Vendredi", satz: "Vendredi, ils {{9}} un film au {{10}}.", antworten: ["regardent", "cinéma"] },
  { anfang: "Samedi", satz: "Samedi, tu {{11}} chez ta {{12}}?", antworten: ["restes", "grand-mère"] },
];

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return (await res.json()).id as number;
}

/** Der Satz, der gerade gefragt ist, und welche seiner beiden Lücken – gelesen an der Karte, nicht an einer Reihenfolge. */
async function gefragt(page: Page) {
  const prompt = page.locator(".fcard .cloze-prompt");
  const text = (await prompt.innerText()).trim();
  const satz = SAETZE.find((s) => text.startsWith(s.anfang));
  expect(satz, `die Karte beginnt mit einem Satzanfang: „${text}“`).toBeDefined();
  const luecken = prompt.locator(".cloze-gap");
  await expect(luecken, `zwei Lücken im Satz „${text}“`).toHaveCount(2);
  const erste = await luecken.first().evaluate((el) => el.classList.contains("asked"));
  return { satz: satz!, text, antwort: satz!.antworten[erste ? 0 : 1] };
}

test.use({ viewport: { width: 375, height: 812 } });
// Twelve answered cards: 32–42 s on a quiet machine, 1.8 min while other lanes build – the default 60 s cut it at the last card.
test.setTimeout(180_000);

test("B-1564: zwölf Lücken im Üben am Handy – je Karte nur der Satz, der ganze Text auf Tipp", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };

  const childPin = "8735";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Satz ${RUN}`, pin: childPin });
  const subjectId = await postId(request, "/api/v1/creator/subjects", headers, { name: `Satz-Fach ${RUN}` });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", headers, {
    name: `Satz-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: "fr", targetLanguage: "de", notes: null,
  });
  const unitId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units`, headers, { label: "Unité 5", orderIndex: 1 });
  const exerciseId = await postId(request, `/api/v1/creator/textbook-series/${seriesId}/units/${unitId}/cloze`, headers, {
    title: `Ma semaine ${RUN}`, orderIndex: 1, rewardPoints: 10,
    config: {
      text: SAETZE.map((s) => s.satz).join(" "),
      gaps: SAETZE.flatMap((s, i) => s.antworten.map((answer, j) => ({ index: 2 * i + j + 1, answer }))),
    },
  });
  const planId = await postId(request, "/api/v1/supervisor/study-plans", headers,
    { childId, subjectId, title: `Satz-Plan ${RUN}`, durationDays: 7, active: true });
  await postId(request, `/api/v1/supervisor/study-plans/${planId}/positions`, headers,
    { exerciseId, cadence: "Daily", useLeitner: false, remediation: true });

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await pfadStart(page, "practice");

  const zaehler = page.locator(".pill.cyan", { hasText: /^noch \d+ Karten?$/ });
  const prompt = page.locator(".fcard .cloze-prompt");
  const ganz = page.getByRole("button", { name: "ganzen Text zeigen" });
  const nurSatz = page.getByRole("button", { name: "nur den Satz zeigen" });
  const ansage = page.locator('p[role="status"][aria-live="polite"]', { hasText: "Neue Aufgabe:" });
  const feld = page.getByRole("textbox", { name: "Deine Antwort" });
  const gesehen = new Set<number>();

  for (let n = 0; n < 12; n++) {
    await expect(zaehler).toHaveText(nochKarten(12 - n));
    // 1. Nur der Satz: kein anderer Satzanfang steht auf der Karte, das „?“ schon.
    const { satz, text, antwort } = await gefragt(page);
    for (const andere of SAETZE.filter((s) => s !== satz)) expect(text, `Karte ${n + 1}`).not.toContain(andere.anfang);
    await expect(prompt.locator(".cloze-gap.asked")).toHaveText("?");
    gesehen.add(SAETZE.indexOf(satz));
    // 2. Die Ansage nennt denselben Satz, keinen zweiten.
    await expect(ansage).toContainText(satz.anfang);
    for (const andere of SAETZE.filter((s) => s !== satz)) await expect(ansage).not.toContainText(andere.anfang);
    // 3. Die nächste Karte beginnt zugeklappt.
    await expect(ganz).toBeVisible();
    await expect(nurSatz).toHaveCount(0);

    if (n === 0) {
      // 4. Der Knopf liegt im Fenster, nichts scrollt seitlich.
      const box = await ganz.boundingBox();
      expect(box, "der Knopf hat eine Fläche").not.toBeNull();
      expect(box!.x + box!.width, "rechter Rand des Knopfs im Fenster").toBeLessThanOrEqual(375);
      // 3. Aufklappen: alle sechs Satzanfänge, die gefragte Lücke im Bild des Kastens, das Antwortfeld noch erreichbar.
      await ganz.click();
      for (const s of SAETZE) await expect(prompt).toContainText(s.anfang);
      await expect(prompt.locator(".cloze-gap.asked")).toBeInViewport();
      await expect(nurSatz).toBeVisible();
      const body = page.locator(".sohn-body");
      const [weit, sichtbar] = await body.evaluate((el) => [el.scrollWidth, el.clientWidth]);
      expect(weit, "der Inhalt scrollt nicht seitlich").toBeLessThanOrEqual(sichtbar);
      await page.screenshot({ path: "test-results/b-1564-aufgeklappt.png" });
      await nurSatz.click();
      await expect(prompt).not.toContainText(SAETZE[(SAETZE.indexOf(satz) + 1) % SAETZE.length].anfang);
      await page.screenshot({ path: "test-results/b-1564-satz.png" });
      // Aufgeklappt lassen: die nächste Karte muss trotzdem mit dem Satz beginnen (Schritt 3 der nächsten Runde).
      await ganz.click();
      await expect(nurSatz).toBeVisible();
    }

    await tippen(feld, antwort);
    await page.keyboard.press("Enter");
    await expect(page.locator(".lektion-blatt.richtig"), `„${antwort}“ in „${text}“`).toBeVisible();
    await page.getByRole("button", { name: "Weiter →" }).click();
  }
  await expect(page.getByText("RUNDE FERTIG!")).toBeVisible();
  expect(gesehen.size, "alle sechs Sätze kamen dran").toBe(6);
});
