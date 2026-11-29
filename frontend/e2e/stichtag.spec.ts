import { test, expect, type APIRequestContext } from "@playwright/test";
import { vaterLogin } from "./helpers";

/*
 * B-737 (Rollengang Vater, AK 8; Sohn als Zeuge für AK 1): der Vater setzt im Kind-Hub unter „Lerntage“ den Stichtag. Der Knopf
 * bleibt gesperrt, bis der Name des Kindes dasteht; nach der Rückfrage meldet die Fläche die gelöschten Mengen, liest den Modus
 * „wirksam“ vom Server und bietet weder den Stichtag noch das Ausschalten mehr an. Am Server sind die Pläne des Kindes weg, seine
 * Münzen und Gems unverändert. Läuft an jedem Tag: der Stichtag braucht keinen Tagesplan.
 *
 * Rot, wenn der Knopf ohne Namen klickbar ist, der Schritt nicht an den Server geht, der Modus nicht vom Server gelesen wird,
 * die Pläne bleiben oder das Guthaben sich ändert.
 */

const FATHER = { id: "1", pin: "0000" };
const RUN = Date.now().toString(36).slice(-5);

type Kopf = Record<string, string>;

async function postId(request: APIRequestContext, url: string, headers: Kopf, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), `${url}: ${res.status()} ${await res.text()}`).toBeTruthy();
  return (await res.json()).id as number;
}

test("Der Vater setzt den Stichtag: Pläne weg, Guthaben bleibt, Planer wirksam", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const vater = { Authorization: `Bearer ${(await login.json()).token}` };

  const name = `Stichtag ${RUN}`;
  const childId = await postId(request, "/api/v1/supervisor/children", vater, { name, pin: "6" + String(Date.now() % 1000).padStart(3, "0") });
  const kindUrl = `/api/v1/supervisor/children/${childId}`;
  const schatten = await request.patch(kindUrl, {
    headers: vater,
    data: { dailyTasksMin: 1, dailyTasksMax: 4, dailyNewWordsMin: 2, dailyNewWordsMax: 6, plannerMode: "Shadow" },
  });
  expect(schatten.ok(), await schatten.text()).toBeTruthy();
  const geschenk = await request.post(`${kindUrl}/points`, { headers: vater, data: { amount: 30, reason: "Vorschuss", currency: "Coins" } });
  expect(geschenk.ok(), await geschenk.text()).toBeTruthy();
  const subjectId = await postId(request, "/api/v1/creator/subjects", vater, { name: `Stichtagfach ${RUN}` });
  await postId(request, "/api/v1/supervisor/study-plans", vater, { childId, subjectId, title: `Alter Plan ${RUN}`, durationDays: 7, active: true });
  const vorher = await (await request.get(kindUrl, { headers: vater })).json();

  await vaterLogin(page, FATHER);
  await page.goto(`/vater/kind/${childId}?bereich=lerntage`);
  const knopf = page.getByRole("button", { name: "Stichtag setzen" });
  await expect(knopf).toBeDisabled();
  await expect(page.getByText(/kein Zurück außer der Datensicherung/)).toBeVisible();
  await page.getByLabel(`Zur Bestätigung den Namen „${name}“ eintippen`, { exact: false }).fill(name.toLowerCase());
  page.once("dialog", (d) => d.accept());
  await knopf.click();

  await expect(page.getByText(/Stichtag gesetzt – der Tagesplaner ist wirksam\. Gelöscht: 1 Pläne/)).toBeVisible();
  await expect(page.getByText("Status: wirksam", { exact: false })).toBeVisible();
  await expect(page.getByRole("button", { name: "Stichtag setzen" })).toHaveCount(0);
  await expect(page.getByRole("button", { name: "Tagesplaner ausschalten" })).toHaveCount(0);

  const plaene = await (await request.get(`/api/v1/supervisor/study-plans?childId=${childId}`, { headers: vater })).json();
  expect(plaene).toHaveLength(0);
  const nachher = await (await request.get(kindUrl, { headers: vater })).json();
  expect(nachher).toMatchObject({ plannerMode: "Enforced", coins: vorher.coins, gems: vorher.gems });
  expect(vorher.coins).toBe(30);
});
