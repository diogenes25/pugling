---
tags: [typ/story, status/idee, bereich/turmspiel, rolle/student]
aliases: [Animierter Dad im Turmspiel]
status: idee
prio: P3
art: Wunsch
groesse: ""
wo: "game"
migration: ""
vertragsbruch: ""
quelle: "Rückmeldung des Vaters zum Turmspiel-Prototyp, 2026-11-27 (docs/turm-spiel-plan.md → Learning Dad, Sound, Katapult)"
unverifiziert: true
grund: ""
ersetzt_durch: []
entgangen_bei: []
nachgeschaut: ""
---

# B-1035 · Turmspiel: ein eigener, komplett animierter Learning Dad als Held

Der Vater möchte im Turmspiel später einen **eigenen, voll animierten Learning Dad** als Spielfigur statt des
KayKit-Ritters.

**Was schon ausprobiert und verworfen ist:** Am 2026-11-27 lief Learning Dad als flache Figur in der 3D-Welt,
die immer zur Kamera schaut. Die Bilder kamen aus den App-Clips (Boxschlag, Daumen hoch, Facepalm, Box-Sieg,
wütend). Das Ergebnis gefiel weniger als der Ritter, deshalb wurde es wieder ausgebaut:

- Es gab keinen Laufzyklus; die Figur hüpfte in Boxhaltung.
- Aus der Draufsicht wirkte sie flach.

**Gebraucht wird darum ein echtes 3D-Modell** mit Skelett und Clips:

- Bewegungen: Stehen, Laufen, Aufheben, Geben, Schlagen/Schießen, Jubel, Enttäuschung, Niederlage
- Stil passend zum KayKit-Look (Low-Poly)
- Format: glTF/glb

**Andockstelle:** `IHeroLook` (`game/Scripts/Heroes/`). Eine neue Klasse nach dem Muster von `KnightLook`
genügt; Position, Tragen und Kamera bleiben in `Hero`.

**Offen:**

- Woher kommt das Modell (selbst modellieren, beauftragen, KI-Generator mit Auto-Rigging)?
- Unter welcher Lizenz steht es?
- Soll es dem App-Dad (blaues Poloshirt, blonde Haare) ähneln?

## Entscheidungen

Entscheidet wie der Vater (Autonomer Modus), nach Empfehlung des Agenten:

1. **Nicht bauen, bis ein Modell vorliegt:** Es fehlt Material, kein Code – `IHeroLook`-Andockstelle und Clips-Liste stehen in der Story. *Kosten:* der Ritter bleibt Held.
2. **Quelle (Empfehlung):** zuerst ein lizenzklares Low-Poly-Paket im KayKit-Stil prüfen (selber Look, Skelett und Clips fertig), erst danach KI-Generator mit Auto-Rigging; Selbstmodellieren scheidet aus. *Kosten:* ein Paket ist kein „Dad“ – die Ähnlichkeit (blaues Poloshirt, blonde Haare) wäre Textur- bzw. Skin-Arbeit auf dem Fremdmodell.
3. **Lizenz ist Eintrittsbedingung:** nur Quellen, die Weitergabe im Spiel erlauben (CC0/CC-BY mit Namensnennung im Spiel); sonst nicht aufnehmen.
4. **Ähnlichkeit zum App-Dad:** als Skin (B-1626-Linie), nicht als eigenes Modell – dann bleibt ein Held mit Wechsel-Optik.

## Verlauf

- **2026-11-27** — Idee aufgenommen, nachdem der Billboard-Dad im Spiel gegen den Ritter verlor (Commit siehe `git log -- game/Scripts/Heroes`).
- **2026-12-14** (Nachtlauf 3/a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Entscheidungen 1–4; am Code geprüft: `game/Scripts/Heroes` und `IHeroLook` gibt es im GDScript-Spiel nicht mehr; die Andockstelle ist heute `game/heroes/hero_look.gd` (Vorbild `knight_look.gd`) plus der Skin-Katalog `Catalog.skin`. Nicht gebaut (Material fehlt); Status `idee`, `wartet_auf` das Modell.
- **2026-12-15** (Nachtlauf h) — Freigabe des Nutzers (Autonomer Modus) 2026-12-15, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: `game/heroes/hero_look.gd` und `knight_look.gd` vorhanden, aber im Repo liegt weiterhin kein Dad-Modell (kein glb mit Skelett unter `game/assets`); Entscheidung 1 gilt unverändert, nichts zu bauen (Material fehlt, Godot nicht lauffähig). Bleibt `idee`, `wartet_auf` das Modell.
- **2026-12-16** — Vater: Modell als lizenzklares Fremdpaket (KayKit-Stil, Skelett und Clips fertig) plus eigene Textur für Poloshirt und Haare. Er legt das Paket nach `game/assets`; erst dann ist die Story baubar (`wartet_auf: Paket im Repo`).
- **2026-12-17** (Nachtlauf a) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Nachgeprüft: unter `game/assets` liegt nur `kaykit/` (Knight, Skelette, Hex-Kacheln), kein Dad-Paket; `wartet_auf: Paket im Repo` gilt unverändert. Nichts zu bauen.
