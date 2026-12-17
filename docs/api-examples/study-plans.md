# API-Beispiele – study-plans

_Automatisch erzeugt von `DocsCaptureTests` (Integrationstest). Jedes Beispiel ist verifiziert: Status und – bei Fehlern – der maschinenlesbare `code` wurden im Testlauf geprüft. Nicht von Hand bearbeiten._

## Lehrplan anlegen

`POST /api/v1/supervisor/study-plans`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "childId": 1,
  "title": "Doku-Lehrplan",
  "seriesUnitId": 7,
  "durationDays": 10
}
```

Response — `HTTP 201`:

```json
{
  "id": 4,
  "childId": 1,
  "title": "Doku-Lehrplan",
  "subjectId": 5,
  "startDate": "<date>",
  "endDate": "<date>",
  "active": true,
  "positionCount": 0,
  "description": null,
  "seriesUnitId": 7,
  "seriesUnitLabel": "Unit 1",
  "isPlayable": true
}
```

### Lehrplan ohne Fach — Fehlerfall

`POST /api/v1/supervisor/study-plans`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "childId": 1,
  "title": "Ohne Fach",
  "durationDays": 10
}
```

Response — `HTTP 400`:

```json
{
  "type": "https://pugling.app/errors/validation_error",
  "title": "Invalid request.",
  "status": 400,
  "detail": "A subject is required: send subjectId or a seriesUnitId whose series has a subject.",
  "code": "validation_error",
  "traceId": "<trace-id>"
}
```

## Position anlegen

`POST /api/v1/supervisor/study-plans/4/positions`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "exerciseId": 13,
  "useLeitner": true,
  "stage": 4,
  "cadence": "Daily"
}
```

Response — `HTTP 201`:

```json
{
  "id": 18,
  "studyPlanId": 4,
  "exerciseId": 13,
  "exerciseTitle": "Begr\u00FC\u00DFungen",
  "exerciseType": "Vocabulary",
  "order": 0,
  "stage": 4,
  "itemCount": null,
  "scope": "All",
  "cadence": "Daily",
  "orderStrategy": "WeakestFirst",
  "goalThreshold": null,
  "requireTypedTest": false,
  "useLeitner": true,
  "maxBox": 5,
  "boxIntervalDays": null,
  "stageSchedule": null,
  "pointsGoalMet": 10,
  "penaltyCoins": 0,
  "newContentPoints": 10,
  "comboThreshold": 5,
  "comboBonusPoints": 5,
  "speedThresholdSeconds": 0,
  "speedBonusPoints": 0,
  "timeSlots": null,
  "newItemsPerDay": 0,
  "dailyDoseInForce": 0,
  "learningCheck": {
    "kind": "Typed",
    "typedFromDay": null
  },
  "forgivingDemotion": false,
  "remediation": false,
  "completionBonus": 0,
  "completedOn": null,
  "currentBuildLevel": null,
  "build": null,
  "accentLenient": true,
  "taskNewWordsToday": null,
  "sourceKlassenarbeitId": null,
  "dutyUntil": null,
  "buildLevelFrom": null,
  "towerLevelsPerTest": 0,
  "seriesName": "Doku-Reihe",
  "seriesUnitLabel": "Unit 1",
  "bookPages": null,
  "inSchoolStuff": false
}
```

### Zu kurze Vokabelliste zuweisen — Fehlerfall

`POST /api/v1/supervisor/study-plans/4/positions`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "exerciseId": 26
}
```

Response — `HTTP 400`:

```json
{
  "type": "https://pugling.app/errors/vocabulary_list_too_short",
  "title": "Vocabulary list too short.",
  "status": 400,
  "detail": "This vocabulary exercise has only 2 words; a study plan takes at least 5. If the list is the whole unit, assign it with allowShortList = true.",
  "code": "vocabulary_list_too_short",
  "traceId": "<trace-id>"
}
```

### Position mit unbekannter Übung — Fehlerfall

`POST /api/v1/supervisor/study-plans/4/positions`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "exerciseId": 999999
}
```

Response — `HTTP 400`:

```json
{
  "type": "https://pugling.app/errors/invalid_reference",
  "title": "Invalid request.",
  "status": 400,
  "detail": "Exercise 999999 not found.",
  "code": "invalid_reference",
  "traceId": "<trace-id>"
}
```

### Unbekannten Lehrplan lesen — Fehlerfall

`GET /api/v1/supervisor/study-plans/999999`

Rolle: **father** — `Authorization: Bearer <father-token>`

Response — `HTTP 404`:

```json
{
  "type": "https://pugling.app/errors/not_found",
  "title": "Resource not found.",
  "status": 404,
  "detail": "Study plan not found.",
  "code": "not_found",
  "traceId": "<trace-id>"
}
```

## Übungssitzung starten (Lern-Modus)

`POST /api/v1/student/study-plans/4/positions/18/practice-sessions`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{
  "mode": "Lern"
}
```

Response — `HTTP 201`:

```json
{
  "id": 1,
  "planId": 4,
  "positionId": 18,
  "day": "<date>",
  "startedAt": "<timestamp>",
  "endedAt": null,
  "activeSeconds": 0,
  "reviewCount": 0,
  "mode": "Lern",
  "cursor": 0,
  "total": 5,
  "testable": true,
  "testAttemptsLeft": 2,
  "remediation": null,
  "loot": null
}
```

## Nächste Karte (server-geführter Cursor)

`GET /api/v1/student/study-plans/4/positions/18/practice-sessions/1/next`

Rolle: **child** — `Authorization: Bearer <child-token>`

Response — `HTTP 200`:

```json
{
  "card": {
    "itemIndex": 0,
    "stage": 8,
    "type": "Vocabulary",
    "prompt": "hallo",
    "hasHint": false,
    "answerLength": null,
    "reveal": "hello",
    "choices": null,
    "audioUrl": null,
    "imageUrl": null,
    "imageAlt": null,
    "gapIndex": null,
    "passage": null,
    "anyOrder": false,
    "revealAlternatives": null,
    "decoding": null,
    "displayOnly": false,
    "answerPattern": null,
    "letterTiles": null,
    "introduction": true,
    "cueBox": null,
    "speechLang": null,
    "dictationSpokenAnswer": null,
    "dictationLang": null,
    "learnCard": true,
    "revealSpeechLang": "en",
    "revealAudioUrl": null,
    "canEase": true,
    "eased": false,
    "keyboardLang": null,
    "solvedGaps": null,
    "setAnswer": false,
    "answerFields": null,
    "answerPatterns": null,
    "steps": null,
    "canGiveUp": false,
    "wordTiles": null,
    "shownSteps": null,
    "canShowStep": false
  },
  "done": false,
  "cursor": 0,
  "total": 5
}
```

## Karte bewerten (Review, mit nächster Karte)

`POST /api/v1/student/study-plans/4/positions/18/practice-sessions/1/review`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{
  "itemIndex": 0,
  "givenAnswer": "hallo"
}
```

Response — `HTTP 200`:

```json
{
  "wasCorrect": false,
  "expected": "hello",
  "awarded": 0,
  "box": 1,
  "dueOn": "<date>",
  "combo": 0,
  "comboBonus": 0,
  "speedBonus": 0,
  "next": {
    "itemIndex": 1,
    "stage": 8,
    "type": "Vocabulary",
    "prompt": "tsch\u00FCss",
    "hasHint": false,
    "answerLength": null,
    "reveal": "goodbye",
    "choices": null,
    "audioUrl": null,
    "imageUrl": null,
    "imageAlt": null,
    "gapIndex": null,
    "passage": null,
    "anyOrder": false,
    "revealAlternatives": null,
    "decoding": null,
    "displayOnly": false,
    "answerPattern": null,
    "letterTiles": null,
    "introduction": true,
    "cueBox": null,
    "speechLang": null,
    "dictationSpokenAnswer": null,
    "dictationLang": null,
    "learnCard": true,
    "revealSpeechLang": "en",
    "revealAudioUrl": null,
    "canEase": true,
    "eased": false,
    "keyboardLang": null,
    "solvedGaps": null,
    "setAnswer": false,
    "answerFields": null,
    "answerPatterns": null,
    "steps": null,
    "canGiveUp": false,
    "wordTiles": null,
    "shownSteps": null,
    "canShowStep": false
  },
  "done": false,
  "misspelled": true,
  "explanation": null,
  "repeatsAtEnd": true,
  "taskDone": false,
  "completionBonus": 0,
  "accentSlip": false,
  "knowledge": {
    "from": 0,
    "to": 0
  },
  "fieldResults": null,
  "partlyRight": false,
  "steps": null
}
```

## Übungssitzung starten (Info-Modus, freies Üben)

`POST /api/v1/student/study-plans/4/positions/18/practice-sessions`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "mode": "Info"
}
```

Response — `HTTP 201`:

```json
{
  "id": 2,
  "planId": 4,
  "positionId": 18,
  "day": "<date>",
  "startedAt": "<timestamp>",
  "endedAt": null,
  "activeSeconds": 0,
  "reviewCount": 0,
  "mode": "Info",
  "cursor": 0,
  "total": 5,
  "testable": true,
  "testAttemptsLeft": 2,
  "remediation": null,
  "loot": null
}
```

## Karten am Stück (Info-Modus/Offline-Batch)

`GET /api/v1/student/study-plans/4/positions/18/practice-sessions/2/cards`

Rolle: **father** — `Authorization: Bearer <father-token>`

Response — `HTTP 200`:

```json
[
  {
    "itemIndex": 0,
    "stage": 4,
    "type": "Vocabulary",
    "prompt": "hallo",
    "hasHint": false,
    "answerLength": null,
    "reveal": null,
    "choices": null,
    "audioUrl": null,
    "imageUrl": null,
    "imageAlt": null,
    "gapIndex": null,
    "passage": null,
    "anyOrder": false,
    "revealAlternatives": null,
    "decoding": null,
    "displayOnly": false,
    "answerPattern": null,
    "letterTiles": null,
    "introduction": false,
    "cueBox": null,
    "speechLang": null,
    "dictationSpokenAnswer": null,
    "dictationLang": null,
    "learnCard": false,
    "revealSpeechLang": null,
    "revealAudioUrl": null,
    "canEase": false,
    "eased": false,
    "keyboardLang": null,
    "solvedGaps": null,
    "setAnswer": false,
    "answerFields": null,
    "answerPatterns": null,
    "steps": null,
    "canGiveUp": false,
    "wordTiles": null,
    "shownSteps": null,
    "canShowStep": false
  },
  {
    "itemIndex": 1,
    "stage": 4,
    "type": "Vocabulary",
    "prompt": "tsch\u00FCss",
    "hasHint": false,
    "answerLength": null,
    "reveal": null,
    "choices": null,
    "audioUrl": null,
    "imageUrl": null,
    "imageAlt": null,
    "gapIndex": null,
    "passage": null,
    "anyOrder": false,
    "revealAlternatives": null,
    "decoding": null,
    "displayOnly": false,
    "answerPattern": null,
    "letterTiles": null,
    "introduction": false,
    "cueBox": null,
    "speechLang": null,
    "dictationSpokenAnswer": nu
… (gekürzt)
```

## Review im Info-Modus (kein Feedback → 204)

`POST /api/v1/student/study-plans/4/positions/18/practice-sessions/2/review`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "itemIndex": 0,
  "givenAnswer": "hallo"
}
```

Response — `HTTP 204`:

```json
(kein Inhalt)
```

### Info-Modus ist nur für den Vater (B-3600) — Fehlerfall

`POST /api/v1/student/study-plans/4/positions/18/practice-sessions`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{
  "mode": "Info"
}
```

Response — `HTTP 403`:

```json
{
  "type": "https://pugling.app/errors/forbidden",
  "title": "Forbidden",
  "status": 403,
  "traceId": "<trace-id>",
  "code": "forbidden"
}
```

## Test starten (Klausur, ohne Aufgaben-Bulk)

`POST /api/v1/student/study-plans/4/positions/18/tests`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{}
```

Response — `HTTP 201`:

```json
{
  "attemptId": 1,
  "planId": 4,
  "positionId": 18,
  "day": "<date>",
  "stage": 4,
  "totalItems": 1
}
```

## Nächste Prüfungsfrage (One-at-a-time)

`GET /api/v1/student/study-plans/4/positions/18/tests/1/next`

Rolle: **child** — `Authorization: Bearer <child-token>`

Response — `HTTP 200`:

```json
{
  "item": {
    "itemIndex": 0,
    "prompt": "hello",
    "stage": 6,
    "reveal": null,
    "answerLength": null,
    "choices": [
      "danke",
      "hallo",
      "tsch\u00FCss",
      "bitte"
    ],
    "audioUrl": null,
    "gapIndex": null,
    "passage": null,
    "anyOrder": false,
    "type": "Vocabulary",
    "revealAlternatives": null,
    "answerPattern": null,
    "decoding": null,
    "letterTiles": null,
    "cueBox": null,
    "dictationSpokenAnswer": null,
    "dictationLang": null,
    "keyboardLang": null,
    "setAnswer": false,
    "answerFields": null,
    "answerPatterns": null
  },
  "done": false,
  "cursor": 0,
  "total": 1
}
```

## Prüfungsantwort abgeben (ohne Korrektheit)

`POST /api/v1/student/study-plans/4/positions/18/tests/1/answer`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{
  "givenAnswer": "hallo"
}
```

Response — `HTTP 200`:

```json
{
  "done": true,
  "cursor": 1,
  "total": 1
}
```

## Test abgeben (auswerten)

`POST /api/v1/student/study-plans/4/positions/18/tests/1/submit`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{}
```

Response — `HTTP 200`:

```json
{
  "attemptId": 1,
  "stage": 4,
  "totalItems": 1,
  "correctItems": 1,
  "scorePercent": 100,
  "passed": true,
  "passPercent": 80,
  "items": [
    {
      "itemIndex": 0,
      "prompt": "hello",
      "expected": "hallo",
      "givenAnswer": "hallo",
      "wasCorrect": true,
      "gapIndex": null,
      "misspelled": false,
      "knowledge": {
        "from": 0,
        "to": 40
      },
      "fieldResults": null
    }
  ],
  "attemptsRemaining": 1,
  "wrongMentions": null,
  "loot": {
    "coins": 10,
    "gems": 0,
    "lines": [
      {
        "kind": "Goal",
        "currency": "Coins",
        "amount": 10
      }
    ],
    "chestEarned": false,
    "goalsToChest": 1,
    "streakBefore": 0,
    "streakAfter": 0,
    "coinsToday": 25,
    "chests": []
  }
}
```

### Test erneut abgeben — Fehlerfall

`POST /api/v1/student/study-plans/4/positions/18/tests/1/submit`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{}
```

Response — `HTTP 400`:

```json
{
  "type": "https://pugling.app/errors/test_already_submitted",
  "title": "Test already submitted.",
  "status": 400,
  "detail": "The test has already been submitted.",
  "code": "test_already_submitted",
  "traceId": "<trace-id>"
}
```

## Tagesmission (Overview)

`GET /api/v1/student/study-plans/4/overview`

Rolle: **child** — `Authorization: Bearer <child-token>`

Response — `HTTP 200`:

```json
{
  "planId": 4,
  "title": "Doku-Lehrplan",
  "startDate": "<date>",
  "endDate": "<date>",
  "active": true,
  "currentStreak": 0,
  "today": {
    "day": "<date>",
    "dutyDone": true,
    "goalsTotal": 1,
    "goalsMet": 1,
    "pointsAwarded": 10,
    "outstanding": [],
    "positions": [
      {
        "positionId": 18,
        "exerciseId": 13,
        "exerciseTitle": "Begr\u00FC\u00DFungen",
        "exerciseType": "Vocabulary",
        "renderer": "flashcards",
        "order": 0,
        "cadence": "Daily",
        "checkMode": "StudyPlanTest",
        "useLeitner": true,
        "testable": true,
        "goalMet": true,
        "goalProgress": 1,
        "dueCount": 5,
        "poolSize": 5,
        "pointsGoalMet": 10,
        "introducedCount": 1,
        "penaltyCoins": 0,
        "owesDuty": true,
        "seriesUnitId": 7,
        "seriesUnitLabel": "Unit 1",
        "seriesName": "Doku-Reihe",
        "bookPages": null,
        "planId": 4,
        "planTitle": "Doku-Lehrplan",
        "subjectName": "Doku-Fach",
        "imprintedCount": 0,
        "build": null,
        "taskReason": null,
        "levelsRequired": 0,
        "levelsPassed": 0,
        "placementOffered": false
      }
    ],
    "rewardsUnlocked": true
  },
  "dailyBox": {
    "claimedToday": false,
    "openedToday": false,
    "waiting": 0,
    "coinsAwarded": null,
    "gemsAwarded": null,
    "streakAtClaim": 0
  }
}
```

## Verlauf – Paging & Sortierung (neueste zuerst)

`GET /api/v1/student/study-plans/4/overview/progress?take=3&sort=-day`

Rolle: **child** — `Authorization: Bearer <child-token>`

Response — `HTTP 200`:

```json
{
  "planId": 4,
  "startDate": "<date>",
  "endDate": "<date>",
  "daysComplete": 1,
  "totalDays": 10,
  "totalPoints": 10,
  "currentStreak": 0,
  "days": [
    {
      "day": "<date>",
      "dutyDone": false,
      "goalsTotal": 1,
      "goalsMet": 0,
      "pointsAwarded": 0
    },
    {
      "day": "<date>",
      "dutyDone": false,
      "goalsTotal": 1,
      "goalsMet": 0,
      "pointsAwarded": 0
    },
    {
      "day": "<date>",
      "dutyDone": false,
      "goalsTotal": 1,
      "goalsMet": 0,
      "pointsAwarded": 0
    }
  ]
}
```

## Verlauf – nur erledigte Tage

`GET /api/v1/student/study-plans/4/overview/progress?dutyDone=true`

Rolle: **child** — `Authorization: Bearer <child-token>`

Response — `HTTP 200`:

```json
{
  "planId": 4,
  "startDate": "<date>",
  "endDate": "<date>",
  "daysComplete": 1,
  "totalDays": 10,
  "totalPoints": 10,
  "currentStreak": 0,
  "days": [
    {
      "day": "<date>",
      "dutyDone": true,
      "goalsTotal": 1,
      "goalsMet": 1,
      "pointsAwarded": 10
    }
  ]
}
```

### Dritter Testversuch des Tages (Deckel) — Fehlerfall

`POST /api/v1/student/study-plans/4/positions/18/tests`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{}
```

Response — `HTTP 409`:

```json
{
  "type": "https://pugling.app/errors/test_attempts_exhausted",
  "title": "No test attempts left.",
  "status": 409,
  "detail": "No test attempts left for today. Ask your parent.",
  "code": "test_attempts_exhausted",
  "traceId": "<trace-id>"
}
```

### Test auf Übung ohne prüfbaren Inhalt — Fehlerfall

`POST /api/v1/student/study-plans/4/positions/19/tests`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{}
```

Response — `HTTP 400`:

```json
{
  "type": "https://pugling.app/errors/no_checkable_content",
  "title": "No checkable content.",
  "status": 400,
  "detail": "The exercise contains no checkable content.",
  "code": "no_checkable_content",
  "traceId": "<trace-id>"
}
```

### Ungefüllte Übung zuweisen — Fehlerfall

`POST /api/v1/supervisor/study-plans/4/positions`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "exerciseId": 28,
  "cadence": "Daily"
}
```

Response — `HTTP 400`:

```json
{
  "type": "https://pugling.app/errors/exercise_empty",
  "title": "Exercise has no content yet.",
  "status": 400,
  "detail": "This exercise has no items yet. Add its content before assigning it to a study plan.",
  "code": "exercise_empty",
  "traceId": "<trace-id>"
}
```

### Tag-Schnappschuss ohne Treffer — Fehlerfall

`POST /api/v1/creator/textbook-series/5/units/7/vocabulary/28/refs-from-tags`

Rolle: **father** — `Authorization: Bearer <father-token>`

Request:

```json
{
  "tags": [
    "gibt-es-nicht"
  ]
}
```

Response — `HTTP 400`:

```json
{
  "type": "https://pugling.app/errors/no_tag_matches",
  "title": "No vocabulary matched these tags.",
  "status": 400,
  "detail": "No vocabulary matched these tags; the exercise was left unchanged.",
  "code": "no_tag_matches",
  "traceId": "<trace-id>"
}
```

### Bespielte Position löschen — Fehlerfall

`DELETE /api/v1/supervisor/study-plans/4/positions/18`

Rolle: **father** — `Authorization: Bearer <father-token>`

Response — `HTTP 409`:

```json
{
  "type": "https://pugling.app/errors/position_has_data",
  "title": "Position has practice/test data.",
  "status": 409,
  "detail": "This position already has practice/test data and cannot be deleted.",
  "code": "position_has_data",
  "traceId": "<trace-id>"
}
```

### Deaktivierten Plan spielen — Fehlerfall

`POST /api/v1/student/study-plans/4/positions/18/practice-sessions`

Rolle: **child** — `Authorization: Bearer <child-token>`

Request:

```json
{}
```

Response — `HTTP 403`:

```json
{
  "type": "https://pugling.app/errors/plan_inactive",
  "title": "Study plan is not active.",
  "status": 403,
  "detail": "This study plan is not currently active. Ask your parent.",
  "code": "plan_inactive",
  "traceId": "<trace-id>"
}
```
