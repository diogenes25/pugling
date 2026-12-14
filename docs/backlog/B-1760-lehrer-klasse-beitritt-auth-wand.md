---
tags: [typ/story, status/abgenommen, bereich/auth, bereich/backend, rolle/creator, rolle/supervisor]
aliases: [Lehrer-Klasse, Beitrittscode, Klassen-Mitgliedschaft]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: B-09
grund: ""
ersetzt_durch: []
---

# B-1760 · Lehrer legt eine Klasse an, der Vater tritt mit seinem Kind bei – ohne dass der Lehrer an das Kind kommt

Teil (a) der Teilung von [B-09](B-09-lehrer-hausaufgaben.md) (beschlossen 2026-11-05, vollzogen 2026-12-12): die
Klasse mit Beitrittscode, die Mitgliedschaft eines Kindes und die Auth-Wand, die einem Lehrer-Konto jeden Weg zum
Kind verschließt. Ohne diesen Teil haben die Aufträge aus [B-1761](B-1761-lehrer-auftrag-frist-erledigung.md) keinen
Empfänger.

## User Story

Als **Lehrer** möchte ich eine Klasse anlegen und einen Beitrittscode weitergeben, und als **Vater** möchte ich mit
diesem Code mein Kind in die Klasse eintragen und die Verknüpfung wieder lösen können, damit ein Lehrer später
Aufträge an die Klasse geben kann – ohne dass er dadurch Zugriff auf mein Kind, seine PIN, sein Wallet oder seinen
Lernstand bekommt.

## Ist-Stand am Code

(Nachgeprüft am 2026-12-12 im Worktree der Spur d.)

- Lehrer-Konten gibt es: `POST api/v1/creator/teacher-accounts` (anonym, Login-Bremse)
  `backend/Pugling.Api/Controllers/Creator/TeacherAccountsController.cs:30`, `:40`; das Konto trägt nur die Rolle
  Creator, angelegt über `AccountService.EnsureForTeacherAsync` (`backend/Pugling.Api/Auth/AccountService.cs:37`).
- Betreuung läuft nur über `SupervisorLink`; der Eigentums-Check ist `AuthAccess.SupervisorOwnsChildAsync`
  (`backend/Pugling.Api/Auth/AuthAccess.cs:121`), kindbezogene Endpunkte nutzen `ChildOwnershipFilter`
  (`backend/Pugling.Api/Auth/ChildOwnershipFilter.cs:13`).
- Klasse, Beitrittscode, Mitgliedschaft: **nicht vorhanden** (kein `TeacherClass`/`ClassMembership`/`JoinCode` unter
  `backend/`, gegrept 2026-12-12).

## Die echte Lücke

Eine additive Beziehung Lehrer ⇢ Klasse ⇢ Kind, die **keine** Betreuung ist. Die bestehende Auth-Wand bleibt
unverändert und bekommt keine Ausnahme.

## Entscheidungen

Übernommen aus B-09 (Nummern dort), soweit sie diesen Teil betreffen:

1. **(B-09, E3, Ausschnitt)** Zwei neue Entities nach dem Muster `SupervisorLink`: `TeacherClass` (Lehrer, Name,
   Beitrittscode) und `ClassMembership` (Klasse ⇢ Kind, zugleich der Einwilligungs-Datensatz).
2. **(B-09, E6)** Der **Supervisor** löst den Code für sein Kind ein, nicht das Kind:
   `POST supervisor/children/{childId}/class-memberships` mit `ChildOwnershipFilter`.
3. **(B-09, E8)** Die Klasse ist Pflicht, keine 1:1-Verknüpfung Lehrer ⇢ Kind.
4. **(B-09, E2, Nutzer 2026-08-01)** Der Lehrer bekommt nie Zugriff auf das Kind, nur auf seinen Auftrag.
5. **(B-09, E12)** Kein Frontend in diesem Teil; bedienbar über Swagger/REST-Client.

## Offene Punkte

- **Beitrittscode gegen Raten:** Länge/Zeichenvorrat des Codes, ob die Einlöse-Route unter die Login-Bremse
  (`RateLimiting`, Policy `login`) fällt, ob ein Code abläuft oder neu ausgestellt werden kann. B-09 sagt nichts dazu.
- **Darf ein Lehrer die Mitglieder seiner Klasse sehen**, und wenn ja, mit welchem Namen? B-09 E5 erlaubt ihm je Kind
  nur erledigt/nicht erledigt zu einem Auftrag; eine Mitgliederliste ist dort nicht genannt.
- **Freigabe:** Die Freigabe des Nutzers (Autonomer Modus) vom 2026-11-05 steht in B-09; sie gilt nach Freigabe 9 nur
  für die Story, in der sie steht. Ob sie für diesen Teil gilt, entscheidet der Nutzer.

6. **Beitrittscode: 8 Zeichen aus 32 (ohne 0/O/1/I), zufällig, unique, ohne Ablauf; der Lehrer kann einen neuen ausstellen (`POST creator/classes/{id}/join-code`), der alte wird sofort ungültig, Mitglieder bleiben.** Die Einlöse-Route trägt die Login-Bremse; ein unbekannter Code antwortet 404 wie jeder falsche. Begründung: 32^8 ≈ 10^12 plus Bremse macht Raten aussichtslos, Ablauf würde Eltern bestrafen, die den Code später brauchen. Kosten: ein weitergegebener Code gilt, bis der Lehrer ihn erneuert. Verworfen: Ablaufdatum, Einmal-Code je Kind.
7. **Der Lehrer sieht je Klasse nur die Mitgliederzahl, keine Liste.** Namen (Aliasse) kommen erst mit dem Auftrag (B-1761 Entscheidung 7). Begründung: konservativ beim Datenschutz; die Zahl genügt, um zu sehen, dass der Code ankam. Kosten: der Lehrer prüft nicht, ob ein bestimmtes Kind schon beigetreten ist, bis ein Auftrag da ist. Verworfen: Mitgliederliste mit Aliassen.
8. **Der Vater gibt beim Beitritt einen Alias an (Pflicht, höchstens 40 Zeichen) – das ist der einzige Name, den der Lehrer je für das Kind sieht.** Die Mitgliedschaft ist zugleich der Einwilligungs-Datensatz (wer beigetreten ist, wann). Begründung: der Vater entscheidet, wie viel vom Kindernamen die Familie verlässt. Kosten: ein zusätzliches Feld beim Beitritt. Verworfen: Vorname des Kindes automatisch.

## Akzeptanzkriterien

Aus B-09 AK 1, 2, 6, 7 (Entwurf, final mit `gegrillt`):

1. Ein Lehrer-Konto legt über `POST creator/classes` eine Klasse an und bekommt einen Beitrittscode zurück.
2. Der Supervisor löst den Code für sein Kind ein (`POST supervisor/children/{childId}/class-memberships`); der Lehrer
   bekommt dadurch **keinen** `SupervisorLink`.
3. Der Supervisor sieht die Klassen-Verknüpfungen seines Kindes (`GET supervisor/children/{childId}/class-memberships`)
   und kann eine lösen (`DELETE …/class-memberships/{id}`).
4. Ein Regressionstest hält fest, dass ein Lehrer-Konto über **keinen** Weg – auch nicht über die neuen
   Klassen-Endpunkte – an `children/{id}` (PIN), `children/{id}/points` oder `children/{id}/supervisors` kommt.

## Verlauf

- **2026-12-12** — angelegt durch Teilung von [B-09](B-09-lehrer-hausaufgaben.md), Teil (a) (Nachtlauf d, Teilung
  beschlossen am 2026-11-05). Ist-Stand am Code nachgeprüft (Zeilen oben); Entscheidungen aus B-09 übernommen, drei
  offene Punkte neu benannt. Nichts gebaut.
- **2026-12-12** — nicht gegrillt; im Dialog zurückgestellt (P3, kein Lehrer-Konto wartet darauf, B-1761 trägt vier
  voneinander abhängige Punkte). Vorrang hatten B-1204 und B-1564.
- **2026-12-14** — Nachtlauf 2/D (Sonnet): ausformuliert, gegrillt (Entscheidungen 6–8, Freigabe des Nutzers, Autonomer Modus, nach Empfehlung), geschätzt (M, backend, **Migration `LehrerKlassen`**, kein Vertragsbruch, additiv) und gebaut. Neu: `TeacherClass`, `ClassMembership`, `ClassesController` (4 Routen), `ClassMembershipsController` (3 Routen), `ApiErrors.AlreadyInClass`. `LehrerKlassenTests` 8/8. Rote Proben: Code-Normalisierung, Eigentumsfilter am Beitritt und Lehrer-Filter der Liste je entfernt → erwartet 3 rot, gemessen 3. Vorhergesagte Pflichtzeilen ohne Zählung: `SchemaGuardTests` (3 FK-Zeilen), `EndpointCoverageGuard.FullRunTouchedActions` 374→381 (+7 Routen). Review (pugling-reviewer): 🟡 paralleler Beitritt lief auf den Unique-Index (500) → gefangen, 409 `already_in_class` (zählt 1); 🟢 `JoinedByAdultId` ohne FK (bewusst: Momentaufnahme wie `SupervisorId` am Kauf), 429-Test fehlt (Limiter in der Suite aus), kein Deckel je Klasse. Rollengang-Ersatz (kein Frontend in diesem Teil, Entscheidung 5): die Tests laufen über die echte HTTP-Schicht mit Lehrer-, Vater- und Fremd-Vater-Token.
