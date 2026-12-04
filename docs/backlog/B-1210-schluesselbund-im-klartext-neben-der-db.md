---
tags: [typ/story, status/verworfen, bereich/backend, bereich/auth, rolle/supervisor]
aliases: [Schlüsselbund verschlüsseln, DPAPI für den Schlüsselbund]
status: verworfen
prio: P2
art: Frage
groesse: ""
wo: backend
migration: ""
vertragsbruch: ""
quelle: docs/pm-sitzung-2026-11-29-b.md
unverifiziert: false
grund: "entschieden: bleibt portabel, kein DPAPI"
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
wartet_auf: ""
---

# B-1210 · Der Schlüsselbund für die Schul-Passwörter liegt unverschlüsselt neben der Datenbank

Aus dem Review von [B-654](B-654-webuntis-connector-backend.md) (Nachtlauf b, 2026-11-29, Fund 4). Bewusst als Frage abgelegt: die
Abwägung gehört dem Vater, weil sie zwischen Datenschutz und einer Sicherung abwägt, die sich auf einem anderen Rechner zurückspielen
lässt.

## User Story

Als **Supervisor** möchte ich wissen, wer mit einer Kopie des Datenordners die WebUntis-Passwörter meiner Kinder lesen kann, damit ich
entscheide, ob die Sicherung portabel bleiben soll.

## Ist-Stand am Code

- `Program.cs`: `AddDataProtection().SetApplicationName("Pugling").PersistKeysToFileSystem(…)` ohne `ProtectKeysWith…`. Pfad aus
  `DataProtectionKeys.ResolvePath` (`Services/Shared/DataProtectionKeys.cs`): `DataProtection:KeysPath` oder `pugling-keys` neben
  `pugling.db`. Data Protection legt die Schlüssel-XML dann im Klartext ab und meldet das beim Start als Warnung.
- `scripts/heimnetz.ps1` kopiert den Ring bei jedem Start nach `pugling.db.keys-sicherung` – neben die Sicherungen
  `pugling.db.bak-auto-*`.
- Vorher (bis `d7568d4e`) lag der Ring im Benutzerprofil und war unter Windows mit DPAPI geschützt; geschützt wurden damit aber nur
  kurzlebige Turm-Ids.

## Die echte Lücke

Wer den Datenordner oder die Sicherungen besitzt, entschlüsselt jedes gespeicherte Schul-Passwort. Die Verschlüsselung schützt heute
nur vor einer einzeln entwendeten `pugling.db`.

## Offene Punkte

1. **Portabel lassen** (heutiger Stand, B-651 Entscheidung 3: „Schlüsselbund neben `pugling.db`, `heimnetz.ps1` sichert ihn mit“).
   Kosten: Ordner-Kopie = Passwörter.
2. **`ProtectKeysWithDpapi()`**: der Ring ist an diesen Rechner und Benutzer gebunden. Kosten: eine Sicherung lässt sich nur dort
   zurückspielen; nach einem Rechnerwechsel sind alle Schul-Passwörter neu einzugeben (`school_secret_lost` nennt den Weg).
3. **Zertifikat** (`ProtectKeysWithCertificate`): portabel mit dem Zertifikat. Kosten: ein weiteres Betriebsartefakt, das gesichert
   und getrennt aufbewahrt werden muss.

## Entscheidungen

1. **Portabel lassen, kein DPAPI** (Offener Punkt 1; Entscheidung des Nutzers, Chat 2026-12-03). Begründung: Eine Sicherung des
   Datenordners soll sich auf einem anderen Rechner zurückspielen lassen, ohne alle Schul-Passwörter neu einzugeben. Kosten: Wer den
   Datenordner oder die Sicherungen besitzt, kann die Schul-Passwörter lesen. Verworfen: `ProtectKeysWithDpapi()` (Punkt 2) und ein
   Zertifikat (Punkt 3).

## Verlauf

- **2026-11-29** — angelegt aus dem Review von B-654 (Nachtlauf b). Der Kommentar in `Program.cs` nennt den heutigen Stand als
  vorläufig akzeptiert und verweist hierher.
- **2026-12-03** — Entscheidung des Nutzers (Chat 2026-12-03, eingetragen beim Merge der Nachtläufe i–l am 2026-12-04): Schlüsselbund bleibt portabel neben der DB, kein DPAPI (Entscheidung 1). Die Frage ist beantwortet: **verworfen** mit `grund` „entschieden: bleibt portabel, kein DPAPI“, `wartet_auf` geleert. Der Kommentar in `Program.cs`, der den Stand „vorläufig akzeptiert“ nennt und hierher verweist, ist nicht angepasst (dieser Eintrag ändert nur den Backlog).
