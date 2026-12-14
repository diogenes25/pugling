import { useEffect, useRef, useState } from "react";
import { Pflicht } from "../components/Pflicht";
import { StatusBanner } from "../components/StatusBanner";
import { LadenOderAusfall, inhaltBereit } from "../components/LadenOderAusfall";
import { api } from "../lib/api";
import { useAction } from "../lib/useAction";
import { useAsync } from "../lib/useAsync";
import { confirmAction } from "../lib/ui";
import { formatDate, formatDateTime } from "../lib/datum";
import type { KlassenarbeitFehlerArt, KlassenarbeitScan } from "../lib/types";

/** Höchstens so viele Dateien je Upload; der Server lehnt mehr ab (B-3202). */
export const SEITEN_JE_UPLOAD = 5;
/** Höchstens so viele Seiten je Arbeit (B-3202). */
export const SEITEN_JE_ARBEIT = 10;

export const FEHLER_ART_TEXT: Record<KlassenarbeitFehlerArt, string> = {
  Spelling: "Schreibweise / Form", Content: "Inhalt falsch oder fehlt", Other: "Sonstiges",
};

/**
 * Die korrigierte Arbeit (B-684): der Vater fotografiert die Seiten (B-3202) und trägt nach Durchsicht die Fehler ein (B-3203).
 * Die Fehler zeigen dem Lehrer-Agenten, was die Schule wirklich fragt; das Kind sieht beides nicht. Ein Fehler wird nicht
 * bearbeitet – ein Tippfehler heißt löschen und neu eintragen.
 */
export function KlausurKorrektur({ classTestId }: { classTestId: number }) {
  return (
    <section aria-label="Korrigierte Arbeit" style={{ marginTop: 14 }}>
      <h4 className="h-section">Korrigierte Arbeit</h4>
      <Seiten classTestId={classTestId} />
      <Fehler classTestId={classTestId} />
    </section>
  );
}

function Seiten({ classTestId }: { classTestId: number }) {
  const scans = useAsync<KlassenarbeitScan[]>(() => api.classTestScans(classTestId), [classTestId]);
  const action = useAction();
  const input = useRef<HTMLInputElement>(null);
  const anzahl = scans.data?.filter((s) => s.deletedAt == null).length ?? 0;

  async function hochladen(files: FileList | null) {
    const list = files ? Array.from(files) : [];
    // Leeren in jedem Ausgang: dieselbe Auswahl noch einmal wählen löst sonst kein change-Ereignis aus.
    if (input.current) input.current.value = "";
    if (list.length === 0) return;
    if (list.length > SEITEN_JE_UPLOAD) { action.fail(`Höchstens ${SEITEN_JE_UPLOAD} Seiten auf einmal.`); return; }
    if (anzahl + list.length > SEITEN_JE_ARBEIT) { action.fail(`Höchstens ${SEITEN_JE_ARBEIT} Seiten je Arbeit – lösche erst eine.`); return; }
    if (await action.run(() => api.addClassTestScans(classTestId, list), "Seiten gespeichert.")) scans.reload();
  }

  async function loeschen(scan: KlassenarbeitScan) {
    if (!confirmAction("Diese Seite löschen?")) return;
    if (await action.run(() => api.deleteClassTestScan(classTestId, scan.id), "Seite gelöscht.")) scans.reload();
  }

  return (
    <div>
      <LadenOderAusfall abfrage={scans} was="Die Seiten" schluessel={`scans-${classTestId}`} />
      {inhaltBereit(scans) && (
        <>
          <p className="sub">
            Seiten der korrigierten Arbeit ({anzahl} von {SEITEN_JE_ARBEIT}). Pugling löscht die Fotos 90 Tage nach dem Hochladen;
            nur du siehst sie.
          </p>
          <div className="row" style={{ flexWrap: "wrap", alignItems: "flex-start" }}>
            {(scans.data ?? []).map((s, i) => (
              <Seite key={s.id} classTestId={classTestId} scan={s} nummer={i + 1} busy={action.busy} onDelete={() => loeschen(s)} onFehler={scans.reload} />
            ))}
          </div>
          <label className="field" style={{ marginTop: 8 }}>
            <span>Seiten hinzufügen (bis {SEITEN_JE_UPLOAD} Fotos)</span>
            <input ref={input} type="file" accept="image/*" multiple disabled={action.busy || anzahl >= SEITEN_JE_ARBEIT}
              onChange={(e) => void hochladen(e.target.files)} />
          </label>
        </>
      )}
      <StatusBanner message={action.message} />
    </div>
  );
}

function Seite({ classTestId, scan, nummer, busy, onDelete, onFehler }: {
  classTestId: number; scan: KlassenarbeitScan; nummer: number; busy: boolean; onDelete: () => void; onFehler: () => void;
}) {
  const geloescht = scan.deletedAt != null;
  const [versuch, setVersuch] = useState(0);
  // Das Ergebnis trägt seinen Schlüssel: ein Wechsel der Seite oder ein neuer Versuch entwertet das alte Bild bzw. den Fehler.
  const schluessel = `${classTestId}/${scan.id}/${versuch}`;
  const [stand, setStand] = useState<{ schluessel: string; url: string | null; fehler: boolean } | null>(null);
  const [gross, setGross] = useState(false);

  useEffect(() => {
    if (geloescht) return;
    let alive = true;
    let objectUrl: string | null = null;
    api.classTestScanImage(classTestId, scan.id).then(
      (u) => { if (alive) { objectUrl = u; setStand({ schluessel, url: u, fehler: false }); } else URL.revokeObjectURL(u); },
      () => { if (alive) { setStand({ schluessel, url: null, fehler: true }); onFehler(); } },
    );
    // `onFehler` bewusst nicht in den Abhängigkeiten: eine neue Funktion je Render lüde das Bild endlos neu.
    // eslint-disable-next-line react-hooks/exhaustive-deps
    return () => { alive = false; if (objectUrl) URL.revokeObjectURL(objectUrl); };
  }, [classTestId, scan.id, geloescht, schluessel]);

  const aktuell = stand?.schluessel === schluessel ? stand : null;
  const alt = `Seite ${nummer} der korrigierten Arbeit`;
  if (geloescht) return <span className="sub">Seite {nummer}: Foto gelöscht am {formatDate(scan.deletedAt!)} (90 Tage nach dem Hochladen)</span>;
  return (
    <figure style={{ margin: 0 }}>
      {aktuell?.fehler ? (
        <span className="sub">
          Seite {nummer} ließ sich nicht laden{" "}
          <button type="button" className="btn ghost small" style={{ width: "auto" }} onClick={() => setVersuch((v) => v + 1)}
            aria-label={`${alt} nochmal laden`}>Nochmal laden</button>
        </span>
      ) : aktuell?.url ? (
        <button type="button" className="btn ghost" style={{ width: "auto", padding: 0 }} onClick={() => setGross(!gross)}
          aria-expanded={gross} aria-label={gross ? `${alt} verkleinern` : `${alt} groß zeigen`}>
          <img src={aktuell.url} alt={alt} style={{ display: "block", maxWidth: gross ? "min(100%, 900px)" : 160, height: "auto" }} />
        </button>
      ) : <span className="muted">Lade Seite {nummer}…</span>}
      <figcaption>
        <span className="sub">hochgeladen {formatDateTime(scan.uploadedAt)}</span>{" "}
        <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={busy} onClick={onDelete}
          aria-label={`Seite ${nummer} löschen`}>Löschen</button>
      </figcaption>
    </figure>
  );
}

function Fehler({ classTestId }: { classTestId: number }) {
  const fehler = useAsync(() => api.classTestErrors(classTestId), [classTestId]);
  const action = useAction();
  const [text, setText] = useState("");
  const [art, setArt] = useState<KlassenarbeitFehlerArt>("Spelling");

  async function eintragen(e: React.FormEvent) {
    e.preventDefault();
    if (!text.trim()) return;
    if (await action.run(() => api.addClassTestError(classTestId, { text: text.trim(), art }), "Fehler eingetragen.")) {
      setText("");
      fehler.reload();
    }
  }

  async function loeschen(id: number) {
    if (await action.run(() => api.deleteClassTestError(classTestId, id))) fehler.reload();
  }

  return (
    <div style={{ marginTop: 10 }}>
      <h5 className="h-section">Fehler in der Arbeit ({fehler.data?.length ?? 0})</h5>
      <LadenOderAusfall abfrage={fehler} was="Die Fehler" schluessel={`fehler-${classTestId}`} />
      {inhaltBereit(fehler) && (
        (fehler.data ?? []).length === 0 ? <p className="muted">Noch keine Fehler eingetragen.</p> : (
          <ul>
            {(fehler.data ?? []).map((f) => (
              <li key={f.id}>
                <span className="muted">{FEHLER_ART_TEXT[f.art]}:</span> {f.text}
                {f.exerciseTitle && <span className="muted"> (Übung „{f.exerciseTitle}“)</span>}{" "}
                <button type="button" className="btn ghost small" style={{ width: "auto" }} disabled={action.busy}
                  onClick={() => void loeschen(f.id)} aria-label={`Fehler „${f.text}“ löschen`}>Löschen</button>
              </li>
            ))}
          </ul>
        )
      )}
      <form className="row" style={{ alignItems: "end", flexWrap: "wrap" }} onSubmit={eintragen} aria-label="Fehler eintragen">
        <label className="field">
          <span>Art</span>
          <select value={art} onChange={(e) => setArt(e.target.value as KlassenarbeitFehlerArt)}>
            {(Object.keys(FEHLER_ART_TEXT) as KlassenarbeitFehlerArt[]).map((a) => <option key={a} value={a}>{FEHLER_ART_TEXT[a]}</option>)}
          </select>
        </label>
        <label className="field" style={{ flex: 1 }}>
          <span>Was war falsch? <Pflicht /></span>
          <input value={text} maxLength={500} onChange={(e) => setText(e.target.value)} placeholder="z. B. Akzent bei „é“ vergessen" />
        </label>
        <button className="btn" type="submit" disabled={action.busy || !text.trim()}>Eintragen</button>
      </form>
      <StatusBanner message={action.message} />
    </div>
  );
}
