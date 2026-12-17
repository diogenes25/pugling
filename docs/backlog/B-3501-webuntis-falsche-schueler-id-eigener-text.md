---
tags: [typ/story, status/abgenommen, bereich/hausaufgaben, rolle/supervisor]
aliases: [WebUntis falsche Schüler-Id]
status: abgenommen
prio: P3
art: Wunsch
groesse: ""
wo: ""
migration: ""
vertragsbruch: ""
quelle: "Review B-1445 (2026-12-03), offen gelassen; Nachtlauf 2026-12-16 Spur c"
unverifiziert: false
grund: ""
ersetzt_durch: []
---

# B-3501 · Falsche Schüler-Id im Schulzugang meldet „später erneut" statt eines eigenen Texts

WebUntis antwortet auf `getTimetable` mit einer falschen Schüler-Id mit dem Fehler `-8509`; der Stundenplan-Import meldet das
als „nicht erreichbar, später noch einmal" – der Vater wartet auf etwas, das sich nicht von selbst löst. Gewünscht: ein
eigener Fehlercode samt deutschem Text („Schüler-Id prüfen"), wie `school_login_failed` für das Passwort. Ob die Schule
`-8509` tatsächlich so liefert, zeigt erst ein echter Abruf (Datenlauf).

## Entscheidungen (Spur d, 2026-12-17)

1. **Eigener Code `school_student_id_rejected` (409)** für den RPC-Fehler `-8509` aus `getTimetable`; eigener `SchoolConnectorFailure.StudentIdRejected`. Begründung: Warten hilft nicht, der Vater kann am Zugang etwas ändern. Andere RPC-Fehler bleiben „später erneut“.
2. **Kein Sperren des Zugangs** (anders als `school_login_failed`): der Fehler wird notiert, aber der nächste Abruf fragt die Schule wieder – der Vater kann die Id korrigieren oder die Schule ändern ihre Rechte.
3. **Text hedgt:** `-8509` heißt bei WebUntis laut Behauptung der Story „falsche Id“, kann aber auch „Elternkonto darf den Stundenplan nicht sehen“ bedeuten; der deutsche Text nennt beides. Ob die Schule so antwortet, klärt erst ein echter Abruf (Datenlauf, nicht in dieser Nacht).

## Verlauf

- **2026-12-17** (Nachtlauf d) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Am Code nachgeprüft: Stundenplan-Parser warf bei jedem RPC-Fehler `Unreachable`; ein Bestandstest (`Stundenplan_In_Fremder_Form_Ist_Unreachable`) pinnte `-8509` ausdrücklich so – gewollte Verhaltensänderung, Zeile ausgenommen (Fund, zählt 1). Gebaut: Enum, Parser, Service-Abbildung, `ApiErrors`, `GERMAN_PROBLEM_TEXT`. Neue Tests: Parser-Theorie (4 Fälle), Import-Test „sperrt nicht“. Rote Probe: vor dem Bau lieferte der Parser für `-8509` `Unreachable` (Bestandstest lief so grün; nach dem Bau Actual `StudentIdRejected` am alten Fall = rot, damit belegt). Neuer Code ohne DocsCapture-Treffer: Zeile im Code-Index folgt beim nächsten Suite-Lauf. Abnahme nach Review am Lauf-Ende.

- **2026-12-17** (Nachtlauf d, Abnahme) — Freigabe des Nutzers (Autonomer Modus) 2026-12-17, Entscheidung nach Empfehlung des Agenten. Review: pugling-reviewer und frontend-reviewer ohne 🔴/🟡 (🟢: der deutsche Text nennt zwei Ursachen – bewusst, weil `-8509` beides meinen kann). Rollengang: kein Browser im Lauf, Ersatz sind die Integrationstests bzw. Komponententests dieser Story (benannt oben); Nachprüfung am echten Kind-/Vater-Web bleibt dem Morgen.
