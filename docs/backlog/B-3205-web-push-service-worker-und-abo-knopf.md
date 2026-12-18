---
tags: [typ/story, status/in-arbeit, bereich/gamification, rolle/student, rolle/supervisor]
aliases: []
status: in-arbeit
prio: P3
art: Wunsch
groesse: M
wo: frontend
migration: nein
vertragsbruch: nein
quelle: docs/backlog/B-1841-web-push-erinnerung.md (Teilung Nachtlauf 2/C)
grund: ""
ersetzt_durch: []
wartet_auf: "Handy-Probe: Berechtigung, Zustellung und Klick am Gerät (HTTPS)"
---

# B-3205 · Web push service worker und abo knopf

Frontend-Teil von [B-1841](B-1841-web-push-erinnerung.md): `injectManifest`-Service-Worker mit Push-Handler, „Erinnerung einschalten“ (Kind-Einstellungen) und der Vater-Schalter für die Sammelzeile (B-1841 Entscheidung 3), Abo-Aufruf an B-3204. Abnahme am echten Handy über HTTPS (Mensch).

## Verlauf

- **2026-12-14** — angelegt (Nachtlauf 2/C) aus B-1841; Entscheidungen dort.

## Entscheidungen (Nachtlauf 3/C, nach Empfehlung des Agenten)

2. **Handler per `importScripts` am generierten Worker, nicht `injectManifest`** (Abweichung von B-1841 Entscheidung 4): `public/push-sw.js` wird über `workbox.importScripts` geladen. Der Precache der ganzen App (inklusive Formel-Schrift, B-638) bleibt unberührt – eine Umstellung wäre eine Offline-Änderung für alle Seiten, die sich ohne Handy nicht abnehmen lässt. Belegt: `vite build` erzeugt `dist/sw.js` mit `push-sw.js` und weiter `woff2` im Precache. Kosten: der Handler ist reines JavaScript ohne Typen.
3. **Wo der Schalter steht:** Kind in „Mein Konto“ (nicht in der Ansicht als Kind – das wäre das Gerät des Vaters), Vater in „Mein Konto“ mit dem Sammelzeilen-Schalter, Lehrer-Konto nicht (kein Betreuungsauftrag, keine Pflicht, an die erinnert würde).
4. **Zustände ehrlich:** `unsupported` (kein Worker – Entwicklung, iPhone ohne Home-Bildschirm), `denied` (nur der Nutzer kann es im Browser zurücknehmen), `off`, `on`; ein Server-Fehler nach erfolgtem Browser-Abo nimmt das frische Abo zurück, damit die Oberfläche nicht „an“ zeigt, wo der Server das Gerät nicht kennt.

## Verlauf (Nachtlauf 3/C)

- **2026-12-14** — Freigabe des Nutzers (Autonomer Modus) 2026-12-14, Entscheidung nach Empfehlung des Agenten. Gebaut: `public/push-sw.js`, `src/lib/push.ts`, `PushSchalter` (Kind- und Vater-Konto), Api-Methoden, i18n de/en. Tests: `push.test.ts`, `PushSchalter.test.tsx`, `pushHandler.test.ts` (lädt den Handler gegen ein nachgebautes `self`), `viteConfig.test.ts` – 16 grün; Vitest voll vor den Review-Fixes 2213/2214 (der eine rote war der Live-Regionen-Wächter, siehe unten, behoben). Rote Proben: Herkunftsprüfung im Klick-Handler entfernt → 1 von 3 fällt. Review (`frontend-reviewer`): 3 🟡 – offene Weiterleitung über `//host`, `navigate()` ohne Rückfall, verwaistes Browser-Abo bei Server-Fehler –, behoben (Zähler dieses Sprints: 3 + 1 eigener Fund, der Live-Regionen-Wächter rot: ohne Zählung nicht – Behebung änderte Code, zählt: 4); 🟢 `pushState`-Fehlerpfad mitgenommen. **Nicht belegt:** Berechtigungsdialog, echte Zustellung, Klick auf die Benachrichtigung am Gerät, iOS-Standalone. Bleibt `in-arbeit`, `wartet_auf` Handy-Probe (HTTPS).

- **2026-12-18** (Nachtlauf Push + Karten) — Freigabe des Nutzers (Autonomer Modus) 2026-12-18, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Server (`PushController`, `PushReminderService`, `WebPushCrypto`) und Frontend (`push-sw.js`, `PushSchalter`) stehen unverändert; `PushErinnerungTests` + `WebPushCryptoTests` + `SammelkartenTests` 42/42 grün (Release, gezielt). Nichts gebaut: der Rest ist die Zustellung am echten Handy über HTTPS (`Reminders:Subject`), nicht ohne Gerät prüfbar. Bleibt `in-arbeit`, `wartet_auf` Handy-Probe.
