import { useState } from "react";
import { Pflicht } from "../components/Pflicht";
import { confirmAction } from "../lib/ui";
import { StatusBanner } from "../components/StatusBanner";
import { FieldLabel } from "../components/InfoHint";
import { api } from "../lib/api";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { useChildSelection } from "../lib/useChildSelection";
import { pointKindLabel, signedAmount } from "../lib/labels";
import { PAGE_SIZE, Pager } from "../components/ListControls";
import type { ChildResponse, Currency, WalletEntry } from "../lib/types";
import { formatDate } from "../lib/datum";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";

export function VaterKonto() {
  const children = useAsync<ChildResponse[]>(() => api.children(), []);
  // Vorauswahl aus `?childId=` (die Links vom Kind-Hub tragen sie), sonst das erste Kind.
  const { activeChild, select } = useChildSelection(children.data);

  return (
    <>
      <section>
        <h2 className="h-section">Konto</h2>
        <p className="muted">Münz-/Gem-Stand und Buchungsverlauf deines Kindes. Ausgegeben werden die Münzen
          im <b>Familien-Shop</b> (dort verwaltest du Artikel, Käufe und Aktivierungen).</p>
        <LadenOderAusfall abfrage={children} was="Deine Kinder" />
        {inhaltBereit(children) && (children.data && children.data.length > 0 ? (
            <div className="field" style={{ maxWidth: 320 }}>
              <label htmlFor="konto-child">Kind</label>
              <select id="konto-child" value={activeChild ?? ""} onChange={(e) => select(Number(e.target.value))}>
                {children.data.map((c) => <option key={c.id} value={c.id}>{c.name} (#{c.id})</option>)}
              </select>
            </div>
          ) : <div className="banner">Lege zuerst ein Kind an (unter „Kinder").</div>)}
      </section>

      {activeChild !== null && (
        <AccountView key={activeChild} childId={activeChild}
          childName={children.data?.find((c) => c.id === activeChild)?.name ?? `#${activeChild}`} />
      )}
    </>
  );
}

type AccountData = { coins: number; gems: number; items: WalletEntry[]; total: number };

function AccountView({ childId, childName }: { childId: number; childName: string }) {
  // Buchungsverlauf server-paginiert (Salden sind über alle Zeilen berechnet, bleiben also stabil).
  const [acctSkip, setAcctSkip] = useState(0);
  const account = useAsync<AccountData>(() => api.childPoints(childId, { skip: acctSkip, take: PAGE_SIZE }), [childId, acctSkip]);

  return (
    <>
      <section className="vater-grid">
        <div className="card">
          <div className="muted">Münzstand</div>
          <div className="h-section" style={{ color: (account.data?.coins ?? 0) < 0 ? "var(--danger, #c23a1d)" : "inherit" }}>
            🪙 {account.data?.coins ?? "…"}
          </div>
          {(account.data?.coins ?? 0) < 0 && <div className="muted" style={{ fontSize: 13 }}>Schulden aus verpasster Pflicht oder einem Einzug – schenke Münzen zum Ausgleich.</div>}
        </div>
        <div className="card"><div className="muted">Gems</div><div className="h-section">💎 {account.data?.gems ?? "…"}</div></div>
      </section>

      <GrantForm childId={childId} childName={childName} onGranted={account.reload} />

      <section>
        <h3 className="h-section">Buchungsverlauf {account.data ? `(${account.data.total})` : ""}</h3>
        <LadenOderAusfall abfrage={account} was="Die Buchungen" schluessel={`${childId}|${acctSkip}`} />
        {inhaltBereit(account) && (
          <div style={{ overflowX: "auto" }}>
            <table className="table">
              <thead><tr><th>Datum</th><th>Kategorie</th><th>Grund</th><th className="num">Betrag</th></tr></thead>
              <tbody>
                {account.data?.items.map((e) => (
                  <tr key={e.id}>
                    <td className="muted">{formatDate(e.createdAt)}</td>
                    <td>{pointKindLabel(e.kind, e.amount)}</td>
                    <td className="muted">{e.reason}</td>
                    <td className="num" style={{ color: e.amount < 0 ? "var(--danger, #c23a1d)" : "inherit" }}>
                      {signedAmount(e.amount, e.currency)}</td>
                  </tr>
                ))}
                {account.data?.total === 0 && <tr><td colSpan={4} className="muted">Noch keine Buchungen.</td></tr>}
              </tbody>
            </table>
          </div>
        )}
        {account.data && <Pager skip={acctSkip} take={PAGE_SIZE} total={account.data.total} onSkip={setAcctSkip} busy={account.loading} />}
      </section>
    </>
  );
}

/** Obergrenze einer Buchung – spiegelt den Server (B-1302), damit ein Tippfehler gar nicht erst hinausgeht. */
export const MAX_BUCHUNG = 1000;

export type BuchungsArt = "grant" | "deduct";

/**
 * Macht aus Art, eingegebenem (positivem) Betrag und Grund die Buchung für den Server – oder den Grund, warum nicht.
 * Das Vorzeichen entsteht **hier und nur hier**: der Vater tippt immer eine positive Zahl, „Einziehen" bucht sie negativ.
 * Der Grund ist beim Einziehen Pflicht (das Kind liest ihn im Verlauf), beim Verschenken fällt er auf den bisherigen Text zurück.
 */
export function buchungAus(art: BuchungsArt, betrag: number, grund: string):
  { problem: string } | { amount: number; reason: string } {
  if (!Number.isInteger(betrag) || betrag <= 0) return { problem: "Betrag muss eine ganze Zahl größer als 0 sein." };
  if (betrag > MAX_BUCHUNG) return { problem: `Betrag darf höchstens ${MAX_BUCHUNG} sein.` };
  const reason = grund.trim();
  if (art === "deduct") {
    if (!reason) return { problem: "Beim Einziehen braucht es einen Grund – das Kind liest ihn im Verlauf." };
    return { amount: -betrag, reason };
  }
  return { amount: betrag, reason: reason || "Geschenk vom Papa" };
}

/**
 * Bucht Münzen oder Gems außerhalb der App: **Verschenken** (Belohnung, Ausgleich von Malus-Schulden) oder **Einziehen**
 * (z. B. Gerätezeit ohne Freigabe). Ein Formular mit Umschalter statt zweier Formulare (je Fläche höchstens ein Speichern).
 */
export function GrantForm({ childId, childName, onGranted }: { childId: number; childName: string; onGranted: () => void }) {
  const [art, setArt] = useState<BuchungsArt>("grant");
  const [amount, setAmount] = useState(20);
  const [currency, setCurrency] = useState<Currency>("Coins");
  const [reason, setReason] = useState("");
  const action = useAction();
  const deduct = art === "deduct";

  async function book() {
    const buchung = buchungAus(art, amount, reason);
    if ("problem" in buchung) { action.fail(buchung.problem); return; }
    const label = currency === "Gems" ? "💎 Gems" : "🪙 Münzen";
    // Die Rückfrage steht vor `run`, nie darin (sonst meldet ein „Abbrechen" den Erfolgstext).
    if (deduct && !confirmAction(`${amount} ${label} von ${childName} einziehen? Grund: ${buchung.reason}. `
      + "Das Konto darf dabei ins Minus gehen.")) return;
    const ok = await action.run(
      () => api.grantPoints(childId, buchung.amount, buchung.reason, currency),
      deduct ? `${amount} ${label} eingezogen.` : `${amount} ${label} verschenkt.`);
    if (!ok) return;
    setReason("");
    onGranted();
  }

  return (
    <section>
      <h3 className="h-section">Verschenken oder einziehen</h3>
      <p className="muted">Belohne dein Kind unabhängig von der App, gleiche Malus-Schulden aus – oder ziehe Münzen
        direkt ein, etwa wenn es ohne Freigabe am Gerät war.</p>
      <fieldset style={{ border: 0, padding: 0, margin: "0 0 8px" }}>
        <legend className="muted">Art der Buchung</legend>
        <div className="row" style={{ gap: 16 }}>
          <label className="checkline">
            <input type="radio" name="grant-art" checked={!deduct} onChange={() => setArt("grant")} /> Verschenken
          </label>
          <label className="checkline">
            <input type="radio" name="grant-art" checked={deduct} onChange={() => setArt("deduct")} /> Einziehen
          </label>
        </div>
      </fieldset>
      <div className="row" style={{ gap: 12, alignItems: "flex-end", flexWrap: "wrap" }}>
        <div className="field" style={{ maxWidth: 120 }}>
          <FieldLabel htmlFor="grant-amount" topic={deduct ? "deductAmount" : "grantAmount"}>Betrag</FieldLabel>
          <input id="grant-amount" type="number" min={1} max={MAX_BUCHUNG} value={amount} onChange={(e) => setAmount(Number(e.target.value))} />
        </div>
        <div className="field" style={{ maxWidth: 150 }}>
          <FieldLabel htmlFor="grant-currency" topic="grantCurrency">Währung</FieldLabel>
          <select id="grant-currency" value={currency} onChange={(e) => setCurrency(e.target.value as Currency)}>
            <option value="Coins">🪙 Münzen</option>
            <option value="Gems">💎 Gems</option>
          </select>
        </div>
        <div className="field" style={{ flex: 1, minWidth: 200 }}>
          <label htmlFor="grant-reason">{deduct ? <>Grund <Pflicht /></> : "Grund (optional)"}</label>
          <input id="grant-reason" type="text" value={reason}
            placeholder={deduct ? "z. B. Handy ohne Freigabe" : "z. B. Zimmer aufgeräumt"} onChange={(e) => setReason(e.target.value)} />
        </div>
        <button className="btn" disabled={action.busy || (deduct && !reason.trim())} onClick={book}>
          {action.busy ? (deduct ? "Ziehe ein…" : "Verschenke…") : (deduct ? "Einziehen" : "Verschenken")}
        </button>
      </div>
      <StatusBanner message={action.message} />
    </section>
  );
}
