import { Link } from "react-router-dom";
import { Trans, useTranslation } from "react-i18next";
import { inhaltBereit } from "../components/LadenOderAusfall";
import { SohnLadenOderAusfall } from "./SohnAusfall";
import { api } from "../lib/api";
import { useAsync } from "../lib/useAsync";
import { ledgerLabelKey, signedAmount } from "../lib/labels";
import { TurmSpielImBrowser, TurmSpielInstallieren } from "./TurmSpielInstallieren";
import type { Paged, WalletBalance, WalletEntry } from "../lib/types";
import { PushSchalter } from "../components/PushSchalter";
import { CountChip } from "../components/CountChip";
import { AnsichtGesperrt, useAnsichtAlsKind } from "./AnsichtAlsKind";

export function SohnKonto() {
  const { t } = useTranslation();
  // Das Turmspiel ist eine eigene App mit eigenem Login und eigenen Buchungen – in der Ansicht als Kind (B-1442) zu.
  const ansicht = useAnsichtAlsKind();
  const wallet = useAsync<WalletBalance>(() => api.wallet(), []);
  const history = useAsync<Paged<WalletEntry>>(() => api.walletEntries(), []);

  const coins = wallet.data?.coins ?? 0;
  const gems = wallet.data?.gems ?? 0;

  return (
    <div className="sohn-body">
      <div className="row">
        <span className="screen-title" style={{ margin: 0 }}>{t("account.title")}</span>
        <CountChip icon="🪙" value={coins} ready={wallet.data != null} style={{ marginLeft: "auto" }} />
        <CountChip icon="💎" value={gems} ready={wallet.data != null} />
      </div>
      <p className="sub"><Trans i18nKey="account.intro" components={{ b: <b /> }} /></p>

      {/* Der dauerhafte Weg zur Selbstbeschreibung (B-50). Er liegt hier und nicht in der Arcade-Leiste:
          die trägt die fünf Orte, an denen gespielt und ausgegeben wird – dies ist eine Einstellung. */}
      <Link to="/sohn/ich" className="btn ghost" style={{ display: "block", textDecoration: "none", marginBottom: 10 }}>{t("account.aboutMe")}</Link>

      {/* Das Abo hängt am Gerät des Angemeldeten: in der Ansicht als Kind (der Vater am eigenen Gerät) wäre es sein Gerät. */}
      {!ansicht && <PushSchalter />}

      {ansicht ? <AnsichtGesperrt /> : <>
        <TurmSpielImBrowser />
        <TurmSpielInstallieren />
      </>}

      <h3 className="screen-title" style={{ fontSize: 18 }}>{t("account.history")}</h3>
      {!inhaltBereit(history) ? <SohnLadenOderAusfall abfrage={history} platzhalter={t("home.loading")} /> : (
        <div className="list">
          {history.data?.items.map((e) => (
            <div key={e.id} className="row" style={{ justifyContent: "space-between", padding: "5px 0" }}>
              {/* Die Buchungsart ist Chrome (Server-Enum), der Grund dahinter Nutzerdatum. Nicht `pointKindLabel`:
                  der Helfer bleibt fürs Vater-Web deutsch (B-304). Eine unbekannte Art zeigt ihren Rohwert. */}
              <span className="sub">{t(`pointKind.${ledgerLabelKey(e.kind, e.amount)}`, { defaultValue: e.kind })}{e.reason ? ` · ${e.reason}` : ""}</span>
              <b className="tabnum" style={{ color: e.amount < 0 ? "var(--danger,#ff6b6b)" : "var(--lime,#8bd450)" }}>
                {signedAmount(e.amount, e.currency)}</b>
            </div>
          ))}
          {history.data?.items.length === 0 && <p className="sub">{t("account.noEntries")}</p>}
        </div>
      )}
    </div>
  );
}
