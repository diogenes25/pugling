import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { api } from "../lib/api";
import { disablePush, enablePush, pushState, type PushState } from "../lib/push";
import { useAction } from "../lib/useAction";
import { StatusBanner } from "./StatusBanner";

/**
 * „Erinnerung einschalten“ (B-3205): abonniert dieses Gerät für die Web-Push-Erinnerung des Servers. Für das Kind und für den
 * Vater derselbe Baustein; nur der Vater (`digest`) sieht zusätzlich den Schalter für die Sammelzeile (B-1841, Entscheidung 3, Standard aus).
 * Nur eine Fläche zeigt ihn – sie entscheidet, wo er steht (Ansicht als Kind: nirgends, das wäre das Gerät des Vaters).
 */
export function PushSchalter({ digest = false }: { digest?: boolean }) {
  const { t } = useTranslation();
  const [state, setState] = useState<PushState | null>(null);
  // null = not read yet or read failed: the checkbox stays hidden so a click can never overwrite an unseen server value.
  const [digestOn, setDigestOn] = useState<boolean | null>(null);
  const toggle = useAction();
  const digestAction = useAction();

  useEffect(() => {
    let alive = true;
    void pushState().then((s) => { if (alive) setState(s); }, () => { if (alive) setState("unsupported"); });
    if (digest) void api.pushSettings().then((p) => { if (alive) setDigestOn(p.digestEnabled); }, () => undefined);
    return () => { alive = false; };
  }, [digest]);

  async function turn(on: boolean) {
    const ok = await toggle.run(async () => {
      try {
        if (on) await enablePush(); else await disablePush();
      } catch (e) {
        // Ablehnung und fehlende Unterstützung haben eigene Sätze; alles andere ist ein Server-/Netzfehler.
        const code = e instanceof Error ? e.message : "";
        throw new Error(code === "push_denied" ? t("push.denied") : code === "push_unsupported" ? t("push.unsupported") : t("push.failed"));
      }
    }, on ? t("push.enabledOk") : t("push.disabledOk"));
    // Auch nach einem Fehler neu lesen: nach „Ablehnen“ steht der Browser jetzt auf denied.
    setState(await pushState());
    return ok;
  }

  async function setDigest(enabled: boolean) {
    const ok = await digestAction.run(() => api.setPushDigest(enabled), t("push.digestSaved"));
    if (ok) setDigestOn(enabled);
  }

  // Solange der Zustand noch gelesen wird, steht nur die (leere) Live-Region da – sie muss vor ihrer Meldung im DOM sein (B-134).
  return (
    <section aria-label={t("push.title")} style={{ marginBottom: 12 }}>
      {state !== null && <h3 className="screen-title" style={{ fontSize: 18 }}>{t("push.title")}</h3>}
      {state !== null && <p className="sub">{t("push.hint")}</p>}
      {state === "unsupported" && <p className="sub">{t("push.unsupported")}</p>}
      {state === "denied" && <p className="sub">{t("push.denied")}</p>}
      {state === "off" && (
        <button type="button" className="btn ghost" style={{ width: "auto" }} disabled={toggle.busy} onClick={() => void turn(true)}>
          {t("push.enable")}
        </button>
      )}
      {state === "on" && (
        <div className="row">
          <span className="sub">✅ {t("push.on")}</span>
          <button type="button" className="btn ghost" style={{ width: "auto" }} disabled={toggle.busy} onClick={() => void turn(false)}>
            {t("push.disable")}
          </button>
        </div>
      )}
      <StatusBanner message={toggle.message} />
      {digest && state !== null && digestOn !== null && (
        <label className="checkline">
          <input type="checkbox" checked={digestOn} disabled={digestAction.busy} onChange={(e) => void setDigest(e.target.checked)} />
          {t("push.digest")}
        </label>
      )}
      <StatusBanner message={digestAction.message} />
    </section>
  );
}
