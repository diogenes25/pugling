import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin, vaterLogin } from "./helpers";
import { formatDate, heuteImLerntag } from "../src/lib/datum";

/*
 * B-1204 (Rollengang): der Vater legt im Kind-Hub unter „Lerntage“ eine Position zum heutigen scharfen Plan dazu – mit Vorschau,
 * was sie verlangt –, die Tabelle vermerkt „von dir dazugelegt“, und der Sohn liest an dieser Übung auf seinem Pfad
 * „Von Planer-Vater dazugelegt“.
 *
 * Familie aus der Seed-Naht (`PlannerChildSeed`, wie `tagesplan-eingriff.spec.ts`): Planer-Vater (#4, PIN 0002), Planer-Kind
 * (PIN 3333), zwei Aufgaben, die die Tagesobergrenze ganz verbrauchen. Läuft diese Spec nach `tagesplan-eingriff` (eine
 * Arbeitskraft, Dateien alphabetisch), ist dort die erste Aufgabe schon gestrichen und ihre Position wählbar; läuft sie allein,
 * streicht sie selbst eine über die API – Streichen und Dazulegen ist das ehrliche „Rückgängig“ (Entscheidung 5).
 *
 * Rot, wenn das Panel am heutigen scharfen Plan fehlt, keine Position wählbar ist, das Dazulegen nicht an den Server geht, die
 * Tabelle den Vermerk nicht zeigt oder der Pfad des Sohns den dazulegenden Erwachsenen nicht nennt.
 */

const FATHER = { id: "4", pin: "0002" };
const CHILD_PIN = "3333";

interface Aufgabe { id: number; planPositionId: number; exerciseTitle: string; struckAt: string | null; strikable: boolean;
  addedByAdultId: number | null; addedByYou: boolean }
interface Tagesplan { day: string; mode: string; tasks: Aufgabe[] }
interface Kandidat { planPositionId: number; exerciseTitle: string; selectable: boolean; dueReviews: number; newWords: number }
interface Vorschau { confirmLate: boolean; positions: Kandidat[] }

async function lies<T>(request: APIRequestContext, url: string, headers: Record<string, string>): Promise<T> {
  const res = await request.get(url, { headers });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return await res.json() as T;
}

test("Der Vater legt eine Aufgabe zum heutigen Plan dazu, der Sohn liest, von wem sie kommt", async ({ page, browser, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: Number(FATHER.id), pin: FATHER.pin } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };
  const kinder = await lies<{ id: number; name: string }[]>(request, "/api/v1/supervisor/children", vater);
  const kind = kinder.find((k) => k.name === "Planer-Kind");
  expect(kind, "Die Seed-Naht hat kein Planer-Kind angelegt – ist Seed__PlannerChild in playwright.config.ts gesetzt?").toBeTruthy();
  const childId = String(kind!.id);
  const plaeneUrl = `/api/v1/supervisor/children/${childId}/daily-plans`;
  const vorschauUrl = `/api/v1/supervisor/children/${childId}/daily-tasks/candidates`;

  const heute = (await lies<Tagesplan[]>(request, plaeneUrl, vater)).find((p) => p.day === heuteImLerntag());
  expect(heute, `Kein Tagesplan für ${heuteImLerntag()} – lief die Suite über Mitternacht? Die Naht baut nur den Starttag.`).toBeTruthy();
  expect(heute!.mode).toBe("Enforced");

  let vorschau = await lies<Vorschau>(request, vorschauUrl, vater);
  if (!vorschau.positions.some((p) => p.selectable)) {
    const streichbar = heute!.tasks.find((t) => t.strikable);
    expect(streichbar, "Keine Position wählbar und keine Aufgabe streichbar – die Naht liefert einen anderen Tag als erwartet.").toBeTruthy();
    const res = await request.delete(`/api/v1/supervisor/children/${childId}/daily-tasks/${streichbar!.id}`, { headers: vater });
    expect(res.status(), await res.text()).toBe(204);
    vorschau = await lies<Vorschau>(request, vorschauUrl, vater);
  }
  const wahl = vorschau.positions.find((p) => p.selectable);
  expect(wahl, "Nach dem Streichen ist keine Position wählbar – die Sperre zählt gestrichene Aufgaben mit.").toBeTruthy();

  // Der Vater legt die Position im Kind-Hub dazu (B-1204 AK 9).
  await vaterLogin(page, FATHER);
  await page.goto(`/vater/kind/${childId}?bereich=lerntage`);
  const karte = page.getByRole("article", { name: `Tagesplan ${formatDate(heute!.day)}` });
  await karte.getByRole("button", { name: "Eigene Aufgabe dazulegen" }).click();
  // Nur der Titel: eine wählbare Zeile kann seit B-1820 auch „üben, nichts fällig, nichts neu“ lauten.
  const name = `${wahl!.exerciseTitle} – `.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  const radio = karte.getByRole("radio", { name: new RegExp(name) });
  await expect(radio).toBeEnabled();
  await radio.check();
  // Ab 18 Uhr fragt die Fläche nach (Entscheidung 7). Immer annehmen: die Grenze kann zwischen Vorschau und Klick fallen.
  page.on("dialog", (d) => d.accept());
  await karte.getByRole("button", { name: "Zum heutigen Plan dazulegen" }).click();
  await expect(page.getByRole("status").filter({ hasText: `„${wahl!.exerciseTitle}“ dazugelegt.` })).toBeVisible();
  const tabelle = page.getByRole("table", { name: `Aufgaben ${formatDate(heute!.day)}`, exact: true });
  await expect(tabelle.getByRole("row").filter({ hasText: "von dir dazugelegt" })).toContainText(wahl!.exerciseTitle);

  // Der Server hält fest, wer dazugelegt hat – nicht nur die Oberfläche.
  const danach = (await lies<Tagesplan[]>(request, plaeneUrl, vater)).find((p) => p.day === heute!.day)!;
  const neu = danach.tasks.find((t) => t.planPositionId === wahl!.planPositionId && t.struckAt === null);
  expect(neu, "Keine gültige Aufgabe an der gewählten Position – das Dazulegen kam nicht am Server an.").toBeTruthy();
  expect(neu!.addedByAdultId).toBe(Number(FATHER.id));
  expect(neu!.addedByYou).toBe(true);

  // Der Sohn liest an dieser Übung, von wem sie kommt.
  const sohnCtx = await browser.newContext();
  try {
    const sohn = await sohnCtx.newPage();
    await sohnLogin(sohn, { id: childId, pin: CHILD_PIN });
    const grund = sohn.locator(".pfad-zeile", { has: sohn.locator(".pfad-titel", { hasText: wahl!.exerciseTitle }) }).locator(".pfad-grund");
    await expect(grund).toContainText("Von Planer-Vater dazugelegt");
  } finally {
    await sohnCtx.close();
  }
});
