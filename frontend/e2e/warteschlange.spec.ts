import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin } from "./helpers";

/*
 * Rollengang B-220/B-1414 (Sicht Sohn): die Startseite zeigt den Block „Was steht an?“ aus `student/children/{id}/queue`.
 * Eine offene Tagespflicht ist eine Zeile mit Preis und ihren fälligen Karten, eine freie Position eine Kartenzeile mit
 * „freiwillig“, eine offene Mission steht mit ihrem Rest darunter, und ein Tipp auf die Pflicht führt in ihre Position.
 * Die Regeln selbst halten `KindQueueTests` (Server) und `Warteschlange.test.tsx` (Block); hier steht, was nur die
 * laufende App zeigt.
 */

const RUN = Date.now().toString(36).slice(-5);

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown, key = "id") {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json())[key] as number;
}

test("Der Block „Was steht an?“ nennt Pflicht mit Preis, Kür und Mission und führt in die Position", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const pin = "8684";
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name: `Schlange ${RUN}`, pin });
  const FACH = `Schlangen-Fach ${RUN}`;
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: FACH });
  const seriesId = await postId(request, "/api/v1/creator/textbook-series", vater, {
    name: `Schlangen-Reihe ${RUN}`, publisherId: null, subjectName: null, subjectId, schoolTypes: null,
    sourceLanguage: null, targetLanguage: null, notes: null,
  });
  const units = `/api/v1/creator/textbook-series/${seriesId}/units`;
  const unitId = await postId(request, units, vater, { label: `Unit ${RUN}`, orderIndex: 1 });
  const vokabeln = (titel: string, n: number) => postId(request, `${units}/${unitId}/vocabulary`, vater, {
    title: titel, orderIndex: 1, rewardPoints: 10,
    config: {
      direction: "front-to-back", sourceLang: "en", targetLang: "de",
      items: Array.from({ length: n }, (_, i) => ({ front: `${titel} word${i} ${RUN}`, back: `Wort${i}` })),
    },
  });
  const PFLICHT = `Tiere ${RUN}`;
  const KUER = `Farben ${RUN}`;
  const pflichtUebung = await vokabeln(PFLICHT, 3);
  const kuerUebung = await vokabeln(KUER, 2);
  const planId = await postId(request, "/api/v1/supervisor/study-plans", vater,
    { childId, subjectId, title: `Schlangen-Plan ${RUN}`, durationDays: 7, active: true });
  const positions = `/api/v1/supervisor/study-plans/${planId}/positions`;
  // allowShortList: die Spec rechnet mit genau diesen Wörtern; die Untergrenze (B-596) ist nicht ihr Gegenstand.
  const pflichtId = await postId(request, positions, vater,
    { allowShortList: true, exerciseId: pflichtUebung, stage: 4, cadence: "Daily", useLeitner: true, penaltyCoins: 15 });
  await postId(request, positions, vater, { allowShortList: true, exerciseId: kuerUebung, stage: 4, cadence: "None", useLeitner: true });
  const MISSION = `Fünf richtig ${RUN}`;
  await postId(request, `/api/v1/supervisor/children/${childId}/missions`, vater,
    { title: MISSION, metric: "CorrectReviews", target: 5, period: "Daily", rewardPoints: 0 });

  // Der Vater liest dieselbe Warteschlange für sein Kind: die Pflicht ist eine Zeile (B-1414), mit Preis und Karten.
  const res = await request.get(`/api/v1/student/children/${childId}/queue`, { headers: vater });
  expect(res.ok(), await res.text()).toBeTruthy();
  const schlange = await res.json();
  const zeilen = schlange.today.filter((e: { positionId?: number }) => e.positionId === pflichtId);
  expect(zeilen).toHaveLength(1);
  expect(zeilen[0]).toMatchObject({ kind: "duty", penaltyCoins: 15, duty: true, cardsOverdue: false });
  expect(zeilen[0].count).toBeGreaterThan(0);

  await sohnLogin(page, { id: String(childId), pin });
  const block = page.getByRole("region", { name: "Was steht an?" });
  await expect(block).toBeVisible();
  const heute = block.locator(".queue-gruppe.heute");
  await expect(heute.getByRole("heading", { level: 3, name: /^Heute/ })).toBeVisible();
  // B-1418: zugeklappt nennt die Gruppe nur ihre Anzahl; der Tipp auf die Kopfzeile klappt sie auf.
  const kopf = heute.getByRole("button", { name: /^Heute/ });
  await expect(kopf).toHaveAttribute("aria-expanded", "false");
  await expect(kopf).toContainText("3");
  await expect(heute.getByRole("listitem")).toHaveCount(0);
  await kopf.click();
  await expect(kopf).toHaveAttribute("aria-expanded", "true");

  // Erst die Pflicht mit ihrem Preis, dann – ohne Preis – Kür und Mission: die Reihenfolge des Servers.
  const eintraege = heute.getByRole("listitem");
  await expect(eintraege).toHaveCount(3);
  await expect(eintraege.nth(0)).toContainText(PFLICHT);
  await expect(eintraege.nth(0)).toContainText("sonst −15 Münzen");
  await expect(eintraege.nth(0)).toContainText("Karten fällig");
  await expect(heute.getByRole("listitem").filter({ hasText: KUER })).toContainText("freiwillig");
  await expect(heute.getByRole("listitem").filter({ hasText: MISSION })).toContainText("noch 5 bis zum Ziel");

  // Der Tipp auf die Pflicht führt in ihre Position (wie ein Knoten des Pfads).
  await block.getByRole("link", { name: new RegExp(`^${PFLICHT}, `) }).click();
  await expect(page).toHaveURL(new RegExp(`/sohn/(practice|test)/${pflichtId}$`));
});
