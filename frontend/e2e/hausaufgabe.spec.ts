import { test, expect, type APIRequestContext } from "@playwright/test";
import { sohnLogin, vaterLogin } from "./helpers";

/*
 * B-762/B-763 – eine Hausaufgabe mit Foto, einmal ganz herum (zugleich der Rollengang von Sprint A am 2026-12-02): der
 * Vater legt sie im Kind-Hub an, der Sohn gibt mit einem Foto ab, der Vater sieht das Foto hinter der Anmeldung, gibt zur
 * Nacharbeit zurück, der Sohn liest die Notiz und gibt erneut ab, der Vater nimmt an.
 *
 * Was jeder Schritt prüft – und welche Änderung ihn rot macht:
 * 1. Reiter „Hausaufgaben“ im Kind-Hub, Formular mit Fach/Text/Frist → rot ohne Reiter, Formular oder POST.
 * 2. Die Sohn-Karte trägt Text und ein Foto-Feld; ohne Foto ist „Abgeben“ gesperrt; mit Foto „✓ abgegeben“ → rot, wenn die
 *    Abgabe ohne Foto geht oder das Foto nicht ankommt.
 * 3. Der Vater sieht das Foto als `blob:`-Bild (geholt mit Token, nie eine öffentliche Adresse) samt Upload-Zeit → rot, wenn
 *    das Bild über eine URL ohne Token lädt oder nicht dekodiert.
 * 4. Nacharbeit mit Notiz → der Sohn liest „Nochmal ran: …“ → rot ohne Notiz an der Karte.
 * 5. Zweite Abgabe, Annehmen → „angenommen (+20 Münzen)“ → rot, wenn die Annahme nicht bucht.
 */

const RUN = Date.now().toString(36).slice(-5);

/** Ein echtes 1×1-PNG – der Server dekodiert und kodiert neu, ein Platzhalter-Byte-Strom würde abgelehnt. */
const PNG = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==", "base64");

async function postId(request: APIRequestContext, url: string, headers: Record<string, string>, data: unknown) {
  const res = await request.post(url, { headers, data });
  expect(res.ok(), await res.text()).toBeTruthy();
  return (await res.json()).id as number;
}

test("Hausaufgabe: Vater legt an, Sohn gibt mit Foto ab, Vater sieht es, gibt zurück und nimmt an", async ({ page, request }) => {
  const login = await request.post("/api/v1/auth/adult", { data: { adultId: 1, pin: "0000" } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const headers = { Authorization: `Bearer ${(await login.json()).token}` };
  const childPin = "6541";
  const childId = await postId(request, "/api/v1/supervisor/children", headers, { name: `Heft ${RUN}`, pin: childPin });
  const aufgabe = `S. 12 Nr. 3 ${RUN}`;

  // ---- 1. Vater: legt die Hausaufgabe im Kind-Hub an ----
  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.goto(`/vater/kind/${childId}?bereich=hausaufgaben`);
  await expect(page.getByRole("heading", { name: "Hausaufgaben" })).toBeVisible();
  // Leerfall: das Formular steht offen.
  await page.getByLabel(/^Aufgabe/).fill(aufgabe);
  await page.getByRole("button", { name: "Anlegen" }).click();
  await expect(page.getByRole("status").filter({ hasText: "Hausaufgabe angelegt." })).toHaveCount(1);
  const zeileVater = page.getByRole("list", { name: "Hausaufgaben" }).getByRole("listitem").filter({ hasText: aufgabe });
  await expect(zeileVater).toContainText("offen");

  // ---- 2. Sohn: gibt mit einem Foto ab ----
  await sohnLogin(page, { id: String(childId), pin: childPin });
  const karte = page.getByRole("region", { name: "Hausaufgaben" });
  await expect(karte).toContainText(aufgabe);
  const abgeben = karte.getByRole("button", { name: "Abgeben" });
  await expect(abgeben).toBeDisabled();
  await karte.locator("input[type=file]").setInputFiles({ name: "heft.png", mimeType: "image/png", buffer: PNG });
  await expect(karte).toContainText("1 Foto gewählt");
  await abgeben.click();
  await expect(karte).toContainText("✓ abgegeben");

  // ---- 3. Vater: sieht das Foto hinter der Anmeldung ----
  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.goto(`/vater/kind/${childId}?bereich=hausaufgaben`);
  await expect(zeileVater).toContainText("abgegeben – wartet auf dich");
  const bild = zeileVater.getByRole("img", { name: /Foto 1 der Abgabe/ });
  await expect(bild).toHaveAttribute("src", /^blob:/);
  await expect.poll(() => bild.evaluate((img: HTMLImageElement) => img.naturalWidth)).toBeGreaterThan(0);
  await expect(zeileVater).toContainText("hochgeladen");

  // ---- 4. Nacharbeit mit Notiz ----
  await zeileVater.getByRole("button", { name: /zur Nacharbeit zurückgeben$/ }).click();
  await zeileVater.getByLabel(/Was fehlt/).fill(`Nr. 3c fehlt ${RUN}`);
  await zeileVater.getByRole("button", { name: "Zurückgeben" }).click();
  await expect(zeileVater).toContainText("zur Nacharbeit zurückgegeben");

  await sohnLogin(page, { id: String(childId), pin: childPin });
  await expect(karte).toContainText(`Nochmal ran: Nr. 3c fehlt ${RUN}`);
  await karte.locator("input[type=file]").setInputFiles({ name: "heft2.png", mimeType: "image/png", buffer: PNG });
  await karte.getByRole("button", { name: "Abgeben" }).click();
  await expect(karte).toContainText("✓ abgegeben");

  // ---- 5. Vater nimmt an ----
  await vaterLogin(page, { id: "1", pin: "0000" });
  await page.goto(`/vater/kind/${childId}?bereich=hausaufgaben`);
  await expect(zeileVater.getByRole("img")).toHaveCount(2);
  await zeileVater.getByRole("button", { name: /annehmen$/ }).click();
  await expect(zeileVater).toContainText("angenommen (+20 Münzen)");
});
