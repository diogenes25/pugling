import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin, vaterLogin } from "./helpers";
import { formatDate, heuteImLerntag } from "../src/lib/datum";

/*
 * B-1301 (Rollengang von B-1203 und B-1206, wiederholbar): der Sohn liest auf seinem Pfad an jeder Aufgabe des scharfen
 * Tagesplans, warum sie heute dran ist; der Vater streicht eine davon im Kind-Hub unter „Lerntage“; danach trägt der Pfad
 * des Sohns an der gestrichenen Übung keine Begründung mehr, an der gebliebenen weiter ihre.
 *
 * Den scharfen Plan mit Aufgaben legt die Seed-Naht beim Start der Wegwerf-DB an (`PlannerChildSeed`, Schalter
 * `Seed__PlannerChild` in playwright.config.ts) – über die API ist er nicht herstellbar, weil der Stichtag alle Pläne löscht,
 * bevor er den heutigen baut. Eigene Familie: Planer-Vater (#4, PIN 0002) mit Planer-Kind (PIN 3333). Die Naht baut den Plan
 * zur Startzeit für den Starttag; ein Lauf über Mitternacht findet für den neuen Tag keinen Plan und scheitert mit diesem Grund.
 *
 * Verglichen wird die Begründung des Vaters mit der des Sohns. Der Sohn bekommt die kindgerechte Fassung
 * (`DailyPlanRules.ChildReason`); für das frische Planer-Kind ohne Fehler sind beide gleich – bewusst, und mit Ansage, falls
 * sich das ändert.
 *
 * Rot, wenn die Naht keinen scharfen Plan mit zwei Aufgaben liefert, eine Begründung nicht an ihrer Übung auf dem Pfad
 * steht, das Streichen nicht an den Server geht oder der Pfad die Begründung einer gestrichenen Aufgabe weiter zeigt.
 */

const FATHER = { id: "4", pin: "0002" };
const CHILD_PIN = "3333";

interface Aufgabe { id: number; exerciseTitle: string; reason: string; struckAt: string | null }
interface Tagesplan { day: string; mode: string; tasks: Aufgabe[] }

async function lies<T>(request: APIRequestContext, url: string, headers: Record<string, string>): Promise<T> {
  const res = await request.get(url, { headers });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return await res.json() as T;
}

test("Der Vater streicht eine Aufgabe des scharfen Plans, der Pfad des Sohns verliert ihre Begründung", async ({ page, browser, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: Number(FATHER.id), pin: FATHER.pin } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };
  const kinder = await lies<{ id: number; name: string }[]>(request, "/api/v1/supervisor/children", vater);
  const kind = kinder.find((k) => k.name === "Planer-Kind");
  expect(kind, "Die Seed-Naht hat kein Planer-Kind angelegt – ist Seed__PlannerChild in playwright.config.ts gesetzt?").toBeTruthy();
  const childId = String(kind!.id);
  const plaeneUrl = `/api/v1/supervisor/children/${childId}/daily-plans`;

  const heute = (await lies<Tagesplan[]>(request, plaeneUrl, vater)).find((p) => p.day === heuteImLerntag());
  expect(heute, `Kein Tagesplan für ${heuteImLerntag()} – lief die Suite über Mitternacht? Die Naht baut nur den Starttag.`).toBeTruthy();
  expect(heute!.mode).toBe("Enforced");
  const [gestrichen, geblieben] = heute!.tasks;
  expect(geblieben, "Die Naht soll mindestens zwei Aufgaben liefern: eine zum Streichen, eine, die bleibt.").toBeTruthy();
  expect(gestrichen.reason, "Beide Begründungen sind gleich – dann unterscheidet der Pfad die Aufgaben nicht.").not.toBe(geblieben.reason);

  const sohnCtx = await browser.newContext();
  try {
    const sohn = await sohnCtx.newPage();
    // Die Begründung je Übung: Titel und Grund stehen als Geschwister in derselben Pfadzeile (SohnHome, Knoten).
    const grundVon = (titel: string) =>
      sohn.locator(".pfad-zeile", { has: sohn.locator(".pfad-titel", { hasText: titel }) }).locator(".pfad-grund");

    // Der Sohn sieht an jeder Aufgabe ihre Begründung (B-1206).
    await sohnLogin(sohn, { id: childId, pin: CHILD_PIN });
    await expect(sohn.locator(".pfad-grund")).toHaveCount(heute!.tasks.length);
    await expect(grundVon(gestrichen.exerciseTitle)).toHaveText(gestrichen.reason);
    await expect(grundVon(geblieben.exerciseTitle)).toHaveText(geblieben.reason);

    // Der Vater streicht die erste Aufgabe im Kind-Hub (B-1203).
    await vaterLogin(page, FATHER);
    await page.goto(`/vater/kind/${childId}?bereich=lerntage`);
    const tabelle = page.getByRole("table", { name: `Aufgaben ${formatDate(heute!.day)}`, exact: true });
    await expect(tabelle.getByRole("row")).toHaveCount(heute!.tasks.length + 1);
    page.once("dialog", (d) => d.accept());
    await tabelle.getByRole("button", { name: `„${gestrichen.exerciseTitle}“ streichen` }).click();
    await expect(page.getByRole("status").filter({ hasText: `„${gestrichen.exerciseTitle}“ gestrichen.` })).toBeVisible();
    await expect(tabelle.getByRole("row").filter({ hasText: gestrichen.exerciseTitle })).toContainText("von dir gestrichen");
    await expect(tabelle.getByRole("button", { name: `„${geblieben.exerciseTitle}“ streichen` })).toBeEnabled();

    // Der Server hält den Eingriff fest – nicht nur die Oberfläche.
    const danach = (await lies<Tagesplan[]>(request, plaeneUrl, vater)).find((p) => p.day === heute!.day)!;
    expect(danach.tasks.find((t) => t.id === gestrichen.id)!.struckAt).not.toBeNull();

    // Der Pfad des Sohns trägt die Begründung danach nur noch an der Übung, die geblieben ist.
    await sohn.reload();
    await expect(grundVon(geblieben.exerciseTitle)).toHaveText(geblieben.reason);
    // Die gestrichene Übung ist keine Pflicht mehr und steht im zugeklappten Zusatz-Teil des Fachs: erst aufklappen und den
    // Knoten sehen, sonst wäre „keine Begründung“ nur „nicht gezeigt“.
    await sohn.locator(".fach-zusatz-kopf").click();
    await expect(sohn.locator(".pfad-titel", { hasText: gestrichen.exerciseTitle })).toBeVisible();
    await expect(grundVon(gestrichen.exerciseTitle)).toHaveCount(0);
    await expect(sohn.locator(".pfad-grund")).toHaveCount(heute!.tasks.length - 1);
  } finally {
    await sohnCtx.close();
  }
});
