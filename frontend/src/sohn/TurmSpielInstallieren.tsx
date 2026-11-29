import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";

/** Where the API serves the tower game's APK (Program.cs); a static file, not part of the versioned contract. */
export const TURM_APK_URL = "/download/pugling-tower.apk";

/** Android phones only: the APK is of no use on any other device, and an iPhone would just download a dead file. */
export const isAndroid = (): boolean => /Android/i.test(navigator.userAgent);

/**
 * Install button for the tower game. Hidden until the server confirms it has the file: a plain HEAD is enough, but
 * the content type must be the APK's - the dev server (and any SPA fallback) answers every path with index.html and
 * 200, which would otherwise show a button that downloads a web page.
 */
export function TurmSpielInstallieren() {
  const { t } = useTranslation();
  const [available, setAvailable] = useState(false);

  useEffect(() => {
    if (!isAndroid()) return;
    let alive = true;
    fetch(TURM_APK_URL, { method: "HEAD" })
      .then((r) => { if (alive) setAvailable(r.ok && (r.headers.get("content-type") ?? "").includes("android.package-archive")); })
      .catch(() => { /* offline or no server: no button, nothing to report */ });
    return () => { alive = false; };
  }, []);

  if (!available) return null;
  return (
    <div style={{ marginBottom: 10 }}>
      <a href={TURM_APK_URL} download className="btn ghost" style={{ display: "block", textDecoration: "none" }}>
        {t("account.installTower")}
      </a>
      <p className="sub" style={{ marginTop: 4 }}>{t("account.installTowerHint")}</p>
    </div>
  );
}

/** Where the API serves the tower game's web build (Program.cs); a plain page outside the SPA router. */
export const TURM_WEB_URL = "/turm/";
/** The build's data file: probing it (not the folder) tells a real build from the SPA fallback by content type. */
const TURM_WEB_PROBE_URL = "/turm/index.pck";

/**
 * Play button for the tower game's web build, on every device. Hidden until the server really has the build: the SPA
 * fallback answers any unknown path with index.html, so the probe must not come back as a web page.
 */
export function TurmSpielImBrowser() {
  const { t } = useTranslation();
  const [available, setAvailable] = useState(false);

  useEffect(() => {
    let alive = true;
    fetch(TURM_WEB_PROBE_URL, { method: "HEAD" })
      .then((r) => { if (alive) setAvailable(r.ok && !(r.headers.get("content-type") ?? "").includes("text/html")); })
      .catch(() => { /* offline or no server: no button, nothing to report */ });
    return () => { alive = false; };
  }, []);

  if (!available) return null;
  return (
    <a href={TURM_WEB_URL} className="btn ghost" style={{ display: "block", textDecoration: "none", marginBottom: 10 }}>
      {t("account.playTower")}
    </a>
  );
}
