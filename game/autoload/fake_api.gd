class_name FakeApi
extends TowerServer
## A server from memory with the real one's answers, for headless smoke runs and tests. It grades every second word
## as correct (first wrong, then right), so one run shows both outcomes; the switches below stage the rare endings.

## The children this server knows, by number; the PIN is 4711 for each.
const FAKE_CHILDREN: Dictionary[int, String] = {3: "Testkind", 1: "Testbruder"}

## Correct words a run needs.
var goal: int = 3

## Words (and tower meanings) a run carries.
var word_count: int = 12

## The heartbeat with this number reports that today's play time is used up (0: never).
var time_up_at_beat: int = 0

## Assignments from this number on are refused because the run is closed (0: never).
var closed_at_assign: int = 0

## This many calls of [method end_run] fail before one answers.
var failing_ends: int = 0

## This many calls of [method overview] fail as an expired session before one answers.
var expired_overviews: int = 0

## Logins that worked.
var logins: int = 0

## Coins a won level pays, up to the daily cap.
var coins_per_win: int = 5

## Daily chests waiting to be opened.
var chests_waiting: int = 1

## Correct words in the game today, as the game chest and the game streak count them.
var words_today: int = 15

## Lifetime trophies.
var trophies: int = 48

## The wave the last ended run reported.
var reported_wave: int = -1

## Trophies the next ended run earns on top of its words (stages a hero level-up).
var bonus_trophies: int = 0

## The skins the child owns besides the free knight.
var owned_skins: Array[String] = []

var _game_chest_opened: bool = false
var _gems: int = 7
var _assigns: int = 0
var _beats: int = 0
var _solved: int = 0
var _coins_today: int = 0
var _played_seconds: int = 120


func login(_server: String, child: int, pin: String) -> ApiResult:
	await _hop()
	if pin != "4711" or not FAKE_CHILDREN.has(child):
		return ApiResult.failure(LOGIN_REFUSED)
	child_id = child
	child_name = FAKE_CHILDREN[child]
	logins += 1
	return ApiResult.success({"token": "fake", "role": "Student", "id": child, "name": child_name})


func overview() -> ApiResult:
	await _hop()
	if expired_overviews > 0:
		expired_overviews -= 1
		return ApiResult.failure("PIN falsch oder Anmeldung abgelaufen.")
	return ApiResult.success({
		"positions": [
			{"planPositionId": 1.0, "planTitle": "Testplan", "subjectName": "Englisch", "exerciseTitle": "Unit 1 · Wörter", "wordCount": float(word_count)},
			{"planPositionId": 2.0, "planTitle": "Testplan", "subjectName": null, "exerciseTitle": "Ohne Fach", "wordCount": float(word_count)},
			{"planPositionId": 3.0, "planTitle": "Testplan", "subjectName": "Französisch", "exerciseTitle": "Unité 5 · Vocabulaire Volet 2 – Texte A und B", "wordCount": float(word_count)},
			# The same exercise in a second position (a make-up): the word choice lists it once (B-1048).
			{"planPositionId": 4.0, "planTitle": "Testplan", "subjectName": "Französisch", "exerciseTitle": "Unité 5 · Vocabulaire Volet 2 – Texte A und B", "wordCount": float(word_count)},
		],
		"playedSecondsToday": float(_played_seconds),
		"limitSeconds": 1800.0,
		"coinsToday": float(_coins_today),
		"dailyCoinCap": 10.0,
		"progress": {
			"trophies": float(trophies),
			"trophyPath": [
				{"trophies": 20.0, "gems": 1.0, "reached": trophies >= 20},
				{"trophies": 60.0, "gems": 2.0, "reached": trophies >= 60},
				{"trophies": 120.0, "gems": 3.0, "reached": trophies >= 120},
			],
			"streak": 2.0, "wordsToday": float(words_today), "streakWords": 10.0,
			"chest": _game_chest(),
		},
	})


func home() -> ApiResult:
	await _hop()
	return ApiResult.success({
		"wallet": {"childId": float(child_id), "coins": 120.0, "gems": float(_gems)},
		"today": {
			"goalsTotal": 4.0, "goalsMet": 1.0, "currentStreak": 3.0, "dutyDone": false,
			"outstanding": ["Unit 1 · Wörter Part A (Tagesziel) offen", "Unité 5 · Vokabeln (Wochenziel) offen",
				"Grammatik: simple past (Tagesziel) offen"],
			"dailyBox": {"claimedToday": false, "openedToday": false, "waiting": float(chests_waiting), "streakAtClaim": 0.0},
		},
		"missions": [
			{"id": 1.0, "title": "Fertig-Mission", "target": 5.0, "current": 5.0, "completed": true, "rewardPoints": 10.0},
			{"id": 2.0, "title": "20 Vokabeln richtig", "target": 20.0, "current": 8.0, "completed": false, "rewardPoints": 25.0},
		],
	})


func start_run(plan_position_id: int) -> ApiResult:
	await _hop()
	_assigns = 0
	_beats = 0
	_solved = 0
	var targets: Array[Dictionary] = []
	var tokens: Array[Dictionary] = []
	for i: int in range(1, word_count + 1):
		targets.append({"towerId": "T%d" % i, "prompt": "Bedeutung %d" % i, "value": float(i % 3 + 1)})
		tokens.append({"tokenId": "t%d" % i, "word": "word%d" % i, "speechLang": "en"})
	return ApiResult.success({
		"runId": 1.0, "planPositionId": float(plan_position_id), "goal": float(goal), "towerSlots": 6.0,
		"towers": targets, "tokens": tokens, "tokenGroup": 6.0,
	})


func assign(_run_id: int, _token_id: String, _tower_id: String, slot: int = -1) -> ApiResult:
	await _hop()
	_assigns += 1
	last_assign_slot = slot
	if closed_at_assign > 0 and _assigns >= closed_at_assign:
		return ApiResult.failure("Das Level ist vorbei.", true)
	var correct := _assigns % 2 == 0
	if correct:
		_solved += 1
		if slot >= 0:
			slot_words[slot] = slot_words.get(slot, 0) + 1
	var answer := {"correct": correct, "expected": "x"}
	if slot >= 0 and knows_upgrades:
		answer["tower"] = _tower(slot)
	return ApiResult.success(answer)


# --- tower upgrade (B-1159): the server's writing round, from memory ------------------------------------------------

## The words a writing round asks, as [meaning, word]: an accent, two words, a hyphen (not scramblable) and plain ones.
## Plain arrays on purpose: a const Array[PackedStringArray] built from array literals keeps them as arrays, and a
## PackedStringArray-typed loop over it reads every element as "".
const UPGRADE_WORDS: Array[Array] = [
	["Schule", "école"], ["gehen", "to go"], ["Eis", "ice-cream"], ["Hund", "dog"], ["Haus", "house"],
	["Katze", "cat"], ["Baum", "tree"],
]

## The words a writing round asks, in turn; a smoke may give its own (a word-list entry with an explanation).
var upgrade_words: Array[Array] = UPGRADE_WORDS.duplicate()

## Whether this server knows tower upgrades (B-1159); false plays an older server: no towers call, no tower in the
## assignment's answer - the game then grows its towers by words and kills as before.
var knows_upgrades: bool = true

## Words each tower place received since its last upgrade (correct assignments with a place); tests may set it.
var slot_words: Dictionary[int, int] = {}

## Passed upgrades per tower place.
var slot_levels: Dictionary[int, int] = {}

## Words each tower place held at its last writing round (what stayed after a pass): a new round needs more (B-1245).
var slot_seen: Dictionary[int, int] = {}

## The place the last assignment named (-1: none).
var last_assign_slot: int = -2

## How many of the next [method towers] calls fail as if the server were out of reach (a test sets it).
var towers_failures: int = 0

## The reply to the next answer of a writing round gets lost: the answer is graded, the call fails (a test sets it).
var lose_next_answer: bool = false

## Answers sent in writing rounds, as "order:given".
var upgrade_answers: Array[String] = []

var _round: Dictionary = {}


func towers(_run_id: int) -> ApiResult:
	await _hop()
	if not knows_upgrades:
		var missing := ApiResult.failure("Nicht gefunden – ist der Plan aktiv?")
		missing.not_found = true
		return missing
	if towers_failures > 0:
		towers_failures -= 1
		return ApiResult.failure("Server nicht erreichbar (Zeitüberschreitung).")
	var items: Array[Dictionary] = []
	for slot: int in 8:
		items.append(_tower(slot))
	return ApiResult.success({"items": items})


## Words a tower on [param level] needs for its writing round, like the server: level + 2 (B-1622 decision 1).
static func words_needed(level: int) -> int:
	return level + 2


## Points a round on [param level] needs: its needed words written from memory, five each (B-1622 decision 4).
static func points_needed(level: int) -> int:
	return words_needed(level) * 5


func start_upgrade(_run_id: int, slot: int) -> ApiResult:
	await _hop()
	var count: int = slot_words.get(slot, 0)
	var level: int = 1 + slot_levels.get(slot, 0)
	if count < words_needed(level):
		return ApiResult.failure("Dieser Turm braucht erst noch mehr Wörter.")
	if count <= slot_seen.get(slot, -1):
		return ApiResult.failure("Dieser Turm hatte schon seinen Versuch – ein neues Wort für ihn schaltet den nächsten frei.")
	slot_seen[slot] = count
	var words: Array[Array] = []
	for i: int in count:
		words.append(upgrade_words[i % upgrade_words.size()])
	_round = {"slot": slot, "words": words, "eases": [], "next": 0, "points": 0, "succeeded": null, "used": 0,
			"points_needed": points_needed(level)}
	for i: int in count:
		(_round["eases"] as Array).append("Free")
	return ApiResult.success(_round_state())


func ease_upgrade(_run_id: int, order: int, ease: String) -> ApiResult:
	await _hop()
	if _round.is_empty() or _round["succeeded"] != null:
		return ApiResult.failure("Die Verbesserung ist schon vorbei.")
	if order != _round["next"]:
		return ApiResult.failure("Gerade kam etwas dazwischen – bitte nochmal.")
	var word := str((_round["words"][order] as Array)[1])
	if ease == "LetterScramble" and not _scramblable(word):
		return ApiResult.failure("Fehler vom Server (HTTP 400).")
	(_round["eases"] as Array)[order] = ease
	return ApiResult.success(_round_state())


func answer_upgrade(_run_id: int, order: int, given: String) -> ApiResult:
	await _hop()
	upgrade_answers.append("%d:%s" % [order, given])
	if _round.is_empty() or _round["succeeded"] != null:
		return ApiResult.failure("Die Verbesserung ist schon vorbei.")
	if order != _round["next"]:
		return ApiResult.failure("Gerade kam etwas dazwischen – bitte nochmal.")
	var word := str((_round["words"][order] as Array)[1])
	# Like the server: the entry and its core without the bracketed explanations count.
	var correct := given.strip_edges().to_lower() in [word.to_lower(), _copy_form(word).to_lower()]
	var points := 0
	if correct:
		points = {"Free": 5, "LetterBoxes": 3, "LetterScramble": 1}[(_round["eases"] as Array)[order]]
	_round["points"] = int(_round["points"]) + points
	_round["next"] = order + 1
	if points == 5:
		_round["used"] = int(_round["used"]) + 1
	var left: int = (_round["words"] as Array).size() - int(_round["next"])
	var slot: int = _round["slot"]
	# Every word is asked to the end (B-1245); a pass uses up only the words written from memory.
	if left == 0:
		_round["succeeded"] = int(_round["points"]) >= int(_round["points_needed"])
		if _round["succeeded"]:
			slot_levels[slot] = slot_levels.get(slot, 0) + 1
			slot_words[slot] = slot_words.get(slot, 0) - int(_round["used"])
			slot_seen[slot] = slot_words[slot]
	if lose_next_answer:
		lose_next_answer = false
		return ApiResult.failure("Server nicht erreichbar (Zeitüberschreitung).")
	return ApiResult.success({"correct": correct, "expected": word, "copy": _copy_form(word), "pointsAwarded": float(points),
		"knowledge": {"from": 40.0, "to": 100.0 if correct else 20.0}, "state": _round_state()})


func upgrade(_run_id: int) -> ApiResult:
	await _hop()
	if _round.is_empty():
		return ApiResult.failure("Die Verbesserung ist schon vorbei.")
	return ApiResult.success(_round_state())


func cancel_upgrade(_run_id: int) -> ApiResult:
	await _hop()
	if _round.is_empty() or _round["succeeded"] != null:
		return ApiResult.failure("Die Verbesserung ist schon vorbei.")
	_round["succeeded"] = false
	return ApiResult.success(_round_state())


func _round_state() -> Dictionary:
	var open: bool = _round["succeeded"] == null
	var words: Array = _round["words"]
	var next: int = _round["next"]
	var current: Variant = null
	if open and next < words.size():
		var pair: Array = words[next]
		var ease: String = (_round["eases"] as Array)[next]
		var pattern: Variant = null
		var letters: Variant = null
		if ease == "LetterBoxes":
			pattern = _mask(pair[1])
		elif ease == "LetterScramble":
			pattern = _mask(pair[1]) if pair[1].contains(" ") else null
			var tiles: Array[String] = []
			for c: String in pair[1].replace(" ", "").split(""):
				tiles.push_front(c)
			letters = tiles
		current = {"order": float(next), "prompt": pair[0], "ease": ease, "pattern": pattern, "letters": letters,
			"scramblable": _scramblable(pair[1])}
	return {"slot": float(_round["slot"]), "points": float(_round["points"]), "pointsNeeded": float(_round["points_needed"]),
		"wordsUsed": float(_round["used"]) if _round["succeeded"] == true else 0.0,
		"wordsLeft": float(words.size() - next) if open else 0.0, "current": current, "succeeded": _round["succeeded"],
		"tower": _tower(_round["slot"])}


func _tower(slot: int) -> Dictionary:
	var words: int = slot_words.get(slot, 0)
	var waits: bool = words <= slot_seen.get(slot, -1)
	var needed := words_needed(1 + slot_levels.get(slot, 0))
	return {"slot": float(slot), "level": float(1 + slot_levels.get(slot, 0)), "words": float(words),
		"wordsNeeded": float(needed), "upgradeReady": words >= needed and not waits, "waitsForNewWord": waits}


static func _mask(word: String) -> String:
	var mask := ""
	for c: String in word.split(""):
		mask += "_" if c.to_upper() != c.to_lower() else c
	return mask


static func _scramblable(word: String) -> bool:
	for part: String in word.split(" "):
		if part.length() < 2 or part.length() > 12 or part.contains("-") or part.contains("'"):
			return false
	return true


func heartbeat(_run_id: int) -> ApiResult:
	await _hop()
	_beats += 1
	_played_seconds += 15
	return ApiResult.success({
		"playedSecondsToday": float(_played_seconds), "limitSeconds": 1800.0,
		"timeUp": time_up_at_beat > 0 and _beats >= time_up_at_beat,
	})


func end_run(_run_id: int, wave: int) -> ApiResult:
	await _hop()
	if failing_ends > 0:
		failing_ends -= 1
		return ApiResult.failure("Server nicht erreichbar (keine Verbindung).")
	reported_wave = wave
	var won := _solved >= goal
	var awarded := mini(coins_per_win, 10 - _coins_today) if won else 0
	_coins_today += awarded
	# Like the server: three trophies per solved word and one per cleared wave, never more waves than words.
	var earned := 3 * _solved + mini(maxi(0, wave - 1), _solved) + bonus_trophies
	bonus_trophies = 0
	var gems := 2 if trophies < 60 and trophies + earned >= 60 else 0
	trophies += earned
	_gems += gems
	return ApiResult.success({
		"won": won, "solved": float(_solved), "goal": float(goal), "coinsAwarded": float(awarded),
		"coinsToday": float(_coins_today), "dailyCoinCap": 10.0,
		"wave": float(wave), "trophiesAwarded": float(earned), "trophies": float(trophies), "gemsAwarded": float(gems),
	})


func open_daily_chest() -> ApiResult:
	await _hop()
	if chests_waiting <= 0:
		return ApiResult.failure("Hier ist gerade keine Truhe zu öffnen.")
	chests_waiting -= 1
	_gems += 1
	return ApiResult.success({"coins": 20.0, "gems": 1.0, "streakAtClaim": 3.0, "day": "2026-11-27", "waitingAfter": float(chests_waiting)})


func open_game_chest() -> ApiResult:
	await _hop()
	if _game_chest_opened or words_today < 15:
		return ApiResult.failure("Hier ist gerade keine Truhe zu öffnen.")
	_game_chest_opened = true
	_gems += 2
	return ApiResult.success({"gemsAwarded": 2.0, "chest": _game_chest()})


func skins() -> ApiResult:
	await _hop()
	var offers: Array[Dictionary] = []
	var prices: Dictionary[String, int] = {"tower-knight": 0, "tower-red": 8, "tower-gold": 400, "tower-future": 5}
	for id: String in prices:
		offers.append({"id": id, "cost": float(prices[id]), "owned": prices[id] == 0 or owned_skins.has(id)})
	return ApiResult.success({"gems": float(_gems), "skins": offers})


func buy_skin(skin_id: String) -> ApiResult:
	await _hop()
	var price := 8 if skin_id == "tower-red" else 400
	if _gems < price:
		return ApiResult.failure("Dafür reichen deine Gems noch nicht.")
	_gems -= price
	owned_skins.append(skin_id)
	@warning_ignore("redundant_await")
	return await skins()


func _game_chest() -> Dictionary:
	return {"words": float(mini(words_today, 15)), "wordsNeeded": 15.0,
		"ready": words_today >= 15 and not _game_chest_opened, "openedToday": _game_chest_opened}


## Heartbeats the current run has received.
func beats() -> int:
	return _beats


## An answer never arrives in the frame that asked for it.
func _hop() -> void:
	await Engine.get_main_loop().process_frame


# The server's copy form (AnswerVariants.CopyForm) for the fake's words: bracketed parts dropped.
static func _copy_form(word: String) -> String:
	var regex := RegEx.create_from_string("\\([^()]*\\)")
	return " ".join(regex.sub(word, " ", true).split(" ", false))
