extends Node
## Smoke run of the level on a [FakeApi]: a bot plays all three maps to their goal the way the C# reference run did
## (pause, a wrong word, lay down, the right word), then stages the other endings and checks the rules a player
## relies on. Every check is logged as "check <what>: ok" or "ABWEICHUNG"; exit code 0 only when none deviated.
## Run: godot --headless --fixed-fps 60 --path . res://tests/smoke_level.tscn
## The fixed frame time keeps the timing checks (recoil, reload, pauses) the same on a loaded machine: without it a slow
## frame stretches the game time of one step and a check that samples a short moment misses it (B-1816).
## With a window and "-- --shots=<folder>" it also saves pictures of the level; "-- --only=<scenario>" runs one.

const LEVEL: PackedScene = preload("res://level/level.tscn")
const WATCHDOG_SECONDS: float = 600.0
## The tries of the towers' count at a level's start, and the game time until the last one has answered.
const PROBE_TRIES: int = Level.PROBE_ATTEMPTS
const PROBE_WAIT: float = Level.PROBE_ATTEMPTS * Level.PROBE_RETRY_SECONDS + 0.5
const ALL_SOUNDS: Array[String] = ["arrow", "fire_arrow", "cannon", "crossbow", "hit", "bones", "castle_hit", "pickup",
	"drop", "correct", "wrong", "victory", "defeat", "wave_start", "wave_clear", "level_up"]
## A plain tower arrow of one damage, for hits the run fires itself.
const BOLT: ProjectileKind = preload("res://data/bolt.tres")

var _level: Level
var _fake: FakeApi
var _failed: int = 0
var _ended: bool = false
var _end_reason: LevelEnd.Reason
var _sounds: Dictionary[String, int] = {}
var _spoken: Array[String] = []
var _spawned: Array[Enemy] = []
var _shots: Array[String] = []
var _messages: Array[String] = []

## What the defeated enemies of the running level are worth in skeleton coins, summed by the smoke itself.
var _kill_coins: int = 0

## Every line the feedback line showed, apart from the banner (which `_messages` mixes in through the screen's texts).
var _lines: Array[String] = []
var _blasts: int = 0
var _pauses: Array[bool] = []
var _min_book_gap: float = INF
var _highest_boulder: float = 0.0
## Where the first stone of a scenario left its tower.
var _boulder_start: float = INF
var _blinked: bool = false
var _boulders_landed: int = 0
var _fired: Dictionary[Tower, int] = {}
var _banners: Array[String] = []
var _hardest_hit: int = 0
var _next_hero_level: int = 1
var _next_skin: HeroSkin
## The knight's clip at the moment he picked a word up (read then: a slow frame may outlast the gesture).
var _picked_clip: String = ""
var _errors := EngineErrors.new()



func _ready() -> void:
	get_tree().create_timer(WATCHDOG_SECONDS, true, false, true).timeout.connect(_give_up)
	OS.add_logger(_errors)
	Engine.time_scale = 3.0 if UiDriver.arg("shots") != "" else 5.0
	DirAccess.remove_absolute(ProjectSettings.globalize_path(Records.file))
	# "-- --only=_crossbow" runs one scenario, for working on it; the full run is what counts.
	var only := UiDriver.arg("only")
	if only != "":
		await call(only)
		_check("die Engine meldet keine Fehler (%d)" % _errors.errors, _errors.errors == 0)
		Log.line("check fertig (nur %s), %d Abweichungen" % [only, _failed])
		get_tree().quit(1 if _failed > 0 else 0)
		return
	for index: int in Catalog.LEVELS.size():
		await _play_to_goal(index)
	await _waves()
	await _banner_queue()
	await _purse_kills()
	await _buy_upgrades()
	await _tower_menu()
	await _store_grow()
	await _aim_modes()
	await _record_banner()
	await _time_up()
	await _run_closed()
	await _castle_falls()
	await _castle_waits()
	await _crossbow()
	await _throw_word()
	await _carry_two()
	await _words_expire()
	await _word_cap()
	await _store()
	await _tower_ranks()
	await _tower_weapons()
	await _castle_tower()
	await _special_enemies()
	await _hero_level_and_skin()
	await _writing_holds_the_level()
	await _upgrade_at_tower()
	# Red if a correct word were no longer handed to the voice, or without the language the server named.
	_check("richtige Wörter werden vorgelesen, in ihrer Sprache (%d×)" % _spoken.size(),
			not _spoken.is_empty() and _spoken.all(func(said: String) -> bool: return said.begins_with("en:word")))
	for sound: String in ALL_SOUNDS:
		_check("Sound %s gespielt (%d×)" % [sound, _sounds.get(sound, 0)], _sounds.get(sound, 0) > 0)
	_check("die Engine meldet keine Fehler (%d)" % _errors.errors, _errors.errors == 0)
	Log.line("check fertig, %d Abweichungen" % _failed)
	get_tree().quit(1 if _failed > 0 else 0)


func _process(_delta: float) -> void:
	if _level == null or _ended:
		return
	var banner := _level.controls.banner()
	if banner != "" and not _banners.has(banner):
		_banners.append(banner)
	for a: WordBook in _level.words.all:
		if a.keep == WordBook.Keep.LOOSE and a.expiring() and not a.node.visible:
			_blinked = true
		for b: WordBook in _level.words.all:
			if a != b:
				_min_book_gap = minf(_min_book_gap, a.pos.distance_to(b.pos))


# --- scenarios ---------------------------------------------------------------------------------------------------

## The reference run: pause and resume, then until the goal: pick a word, give it (wrong), pick the next, lay it
## down, pick it again, give it (right).
func _play_to_goal(index: int) -> void:
	var def := Catalog.LEVELS[index]
	# The second map plays against an older server without tower upgrades: there words still lift the towers (B-1159
	# fallback); on every other map a tower rises only by writing.
	# On the third map the towers' count stays out of reach: that is no older server, so the towers stay with writing
	# also after the last try (red if a failed count switched the run to growing by words and kills).
	var prepare := Callable()
	if index == 1:
		prepare = func(fake: FakeApi) -> void: fake.knows_upgrades = false
	elif index == 2:
		prepare = func(fake: FakeApi) -> void: fake.towers_failures = 99
	await _start(def, prepare)
	await _frames(3)
	var writing := _level.towers.all.filter(func(t: Tower) -> bool: return t.level.by_writing).size()
	# Red without the fallback: against an older server no tower could ever rise (it would wait for writing rounds).
	_check("%s: %s (%d Türme wachsen durch Schreiben)" % [def.title, "alter Server – Türme wachsen wie bisher" if index == 1
			else "Türme wachsen durch Schreiben, die Burg wie bisher", writing], writing == (0 if index == 1 else _level.towers.all.size() - 1))
	var hero := _level.hero
	var towers := _level.towers
	var spots := towers.all.filter(func(t: Tower) -> bool: return t != towers.castle)
	_check("%s: %d Türme (mindestens fünf), alle starten als Holzturm mit Pfeilen, dazu die Burg als Turm" % [def.title, spots.size()],
			spots.size() == def.tower_spots.size() and spots.size() >= 5 and towers.all.back() == towers.castle and towers.castle.pos == def.castle()
			and spots.all(func(t: Tower) -> bool: return t.kind == Catalog.TOWER and t.rank == 0 and t.current().shot.id == "bolt"))
	_check("%s: jeder Turm startet mit 16 Schuss und einer Bedeutung, die Burg fragt auch" % def.title,
			spots.all(func(t: Tower) -> bool: return t.ammo.count == Balance.START_AMMO and Balance.START_AMMO == 16 and t.target != null)
			and towers.castle.target != null)
	if index == 2:
		# After the start checks: the wait lets the towers shoot.
		await _seconds(PROBE_WAIT)
		_check("%s: die Zählung blieb bei allen %d Versuchen aus, die Türme wachsen weiter durch Schreiben" % [def.title, PROBE_TRIES],
				_fake.towers_failures == 99 - PROBE_TRIES and spots.all(func(t: Tower) -> bool: return t.level.by_writing))
	_check("%s: Kamera folgt dem Helden, Abstand (0, 15, 9,5), Sichtwinkel 42" % def.title, _camera_follows())
	# The field stays open (wish of the father, 2026-11-28 and 2026-11-29): only towers, the castle and the store's
	# tent block - no mountain, and no sack or barrel the hero could get stuck on.
	var stray := 0
	for obstacle: Vector3 in (_level.get("_map") as MapInfo).obstacles:
		var at := Vector2(obstacle.x, obstacle.y)
		var known := at.distance_to(def.castle()) < 0.1 or at.distance_to(def.store_spot) < 0.1
		for spot: Vector2 in def.tower_spots:
			known = known or at.distance_to(spot) < 0.1
		if not known:
			stray += 1
	_check("%s: keine Bäume, Steine, Berge und Kisten im Weg (%d fremde Hindernisse)" % [def.title, stray], stray == 0)
	if index == 0:
		await _check_walking(def)
	if index == 1:
		_check_river(def)
	if index == 2:
		_check("Burgberg: zwei Wege, beide enden an der Burg", def.paths.size() == 2 and def.paths[0][def.paths[0].size() - 1] == def.paths[1][def.paths[1].size() - 1])
	_check_store(def)

	await _seconds(2.5)
	_level.toggle_pause()
	var before := _level.tally.elapsed
	await _frames(20)
	_check("%s: Pause hält die Spielzeit an und zeigt das Menü" % def.title,
			_level.tally.elapsed == before and UiDriver.find_button(_level, "Aufhören") != null)
	await UiDriver.shot(get_tree(), "level-%d-pause" % index)
	_check("%s: Knopf „Weiter“ setzt fort" % def.title, UiDriver.press(_level, "Weiter"))
	await _frames(2)
	_check("%s: Pause-Knopf oben rechts ist da" % def.title, UiDriver.find_button(_level, "II") != null)

	var gives := 0
	while not _ended and _level.tally.correct < 3:
		var book := await _wait_for_book()
		if book == null:
			break
		await _stand_at(book.pos)
		_check_pick_list()
		_level.controls.book_picked.emit(book)
		await _frames(2)
		if gives == 0 and index == 0:
			var floating := (hero.get("_books") as Array)[0] as Node3D
			_check("Ritter: PickUp beim Aufheben (%s), das Buch schwebt über ihm (Höhe %.1f)" % [_picked_clip, floating.position.y],
					_picked_clip == "PickUp" and floating.visible and floating.position.y > 2.3)
		if gives % 2 == 1:
			# Sorting: lay the word down, see that it stays as a placed book, and take it again. A book dropped beside
			# the road may lie inside the store's circle (B-1621): step out of it first, there the word would be stored.
			if _level.words.can_store(hero.ground):
				await _stand_at(_outside_store(hero.ground))
			var word := hero.first()
			_check("%s: Knopf „„%s“ ablegen“" % [def.title, word.word], UiDriver.find_button(_level, "„%s“ ablegen" % word.word) != null)
			_level.controls.drop_pressed.emit()
			await _frames(2)
			var laid := _book_of(word)
			_check("%s: abgelegtes Wort liegt als Buch mit weißem Ring" % def.title, hero.carried.is_empty() and laid != null
					and laid.keep == WordBook.Keep.LAID)
			if gives == 1 and index == 0:
				await _check_swap(laid)
			else:
				_level.controls.book_picked.emit(laid)
				await _frames(2)
		# The castle has its own scenario; here the words go to the towers on the spots.
		var tower := towers.nearest_asking(hero.ground, 1000.0)
		if tower == towers.castle:
			tower = towers.all[0]
		if gives == 3 and index == 0:
			# One word short of the stone tower (level 2 one point before 3, one correct word): this one must lift it.
			tower.level.level = 2
			tower.level.words = 1
			tower.level.kills = 0
			tower.level.power = TowerLevel.needed(2) - 1
		if gives == 3 and index == 1:
			# One value point short of the second level: this correct word must lift the tower and say so.
			tower.level.power = 3
		await _stand_at(tower.pos + Vector2(0, 2.0))
		await _frames(2)
		if gives == 0:
			await UiDriver.shot(get_tree(), "level-%d-geben" % index)
		_check("%s: grüner Geben-Knopf am Turm" % def.title, UiDriver.find_button(_level, "geben") != null)
		await _give_and_check(tower, def.title)
		gives += 1
	await _seconds(1.0)
	_check("%s: das Wortziel beendet den Level nicht mehr (endlos)" % def.title, not _ended and _level.tally.goal_reached())
	var points := _level.score.total()
	var lines := 0
	for line: RunScore.Line in _level.score.lines():
		lines += line.points
	# B-1042: the run's own coins - start purse, ten for each of the three correct words, and the kills' share.
	_check("%s: Skelettmünzen: Start %d, drei richtige Wörter zu je %d und die Abschüsse (%d) = Beutel %d" % [def.title,
			Balance.PURSE_START, Balance.WORD_COINS, _kill_coins, _level.purse.coins],
			_level.purse.coins == Balance.PURSE_START + 3 * Balance.WORD_COINS + _kill_coins and _level.purse.spent == 0)
	_check("%s: Punkte aus Monstern, Wörtern und Turm-Aufstiegen (%d), Zeilen ergeben die Summe" % [def.title, points],
			points >= 3 * Balance.WORD_POINTS and lines == points and _level.score.words == 3)
	# B-1043: three correct words are too few for a record. From the second map on the count stands in for two more
	# words, so the first run on that map is a record (the rule reads the count, not the points).
	var enough_words := index > 0
	if enough_words:
		_level.score.words = Balance.RECORD_MIN_WORDS
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	_check("%s: Aufhören beendet den Lauf (%d Richtige von %d)" % [def.title, _level.tally.correct, _level.tally.total],
			_end_reason == LevelEnd.Reason.GAVE_UP and _level.tally.correct == 3 and _level.tally.total == 6)
	var best := Records.best(Settings.child(), def.title)
	if enough_words:
		_check("%s: erster Lauf mit genug Vokabeln ist ein Rekord (%d), Ritter jubelt (Cheer)" % [def.title, best],
				_level.record and best == _level.score.total() and _clip() == "Cheer"
				and _level.summary().best == _level.score.total())
	else:
		_check("%s: drei Vokabeln sind kein Rekord, auch beim ersten Lauf (Rekord %d)" % [def.title, best],
				not _level.record and best == 0 and _clip() == "Cheer")
	_check("%s: Pause, Weiter und Pause gemeldet" % def.title, _pauses == ([true, false, true] as Array[bool]))
	_check("%s: Heartbeat etwa alle 15 s (%d in %.0f s)" % [def.title, _fake.beats(), _level.tally.elapsed],
			absi(_fake.beats() - int(_level.tally.elapsed / 15.0)) <= 1)
	_check_enemies(def)
	if index == 0:
		_check("Lichtung: der Held schießt nicht von selbst, nur wenn der rechte Daumen zielt", not _shots.has("hero-bolt"))
	await _stop()


func _time_up() -> void:
	await _start(Catalog.LEVELS[0], func(fake: FakeApi) -> void: fake.time_up_at_beat = 1)
	await _until_finished()
	_check("Zeit um: Heartbeat nach 15 s beendet den Level (%.0f s)" % _level.tally.elapsed,
			_end_reason == LevelEnd.Reason.TIME_UP and _level.tally.elapsed >= 15.0 and _level.tally.elapsed < 17.0)
	_check("Zeit um: Rückmeldezeile", _messages.has("Die Spielzeit für heute ist um."))
	# The score is final once the level is over (it went into the record): an arrow still flying only fizzles.
	var points := _level.score.total()
	var living := _level.enemies.all.filter(func(enemy: Enemy) -> bool: return not enemy.dying)
	if not living.is_empty():
		var late: Enemy = living[0]
		_level.projectiles.fire(BOLT, Projectile.Shooter.TOWER, late.node.position + Vector3(0, 2, 0), late, 50)
		await _seconds(1.0)
	_check("Zeit um: ein Pfeil nach dem Ende zählt nicht mehr (%d Gegner da, %d → %d Punkte)" % [living.size(), points,
			_level.score.total()], not living.is_empty() and _level.score.total() == points)
	await _stop()


func _run_closed() -> void:
	await _start(Catalog.LEVELS[0], func(fake: FakeApi) -> void: fake.closed_at_assign = 1)
	var book := await _wait_for_book()
	await _stand_at(book.pos)
	_level.controls.book_picked.emit(book)
	await _frames(2)
	await _stand_at(_level.towers.all[0].pos + Vector2(0, 2.0))
	await _frames(2)
	_level.controls.give_pressed.emit()
	await _until_finished()
	_check("Lauf geschlossen: „Das Level ist vorbei.“ beendet den Level",
			_end_reason == LevelEnd.Reason.TIME_UP and _messages.has("Das Level ist vorbei."))
	await _stop()


## The crossbow: a tap with nobody in range fires nothing; the right thumb dragged towards a skeleton and let go fires
## a bolt straight there, turns the knight to it with the shooting clip and takes two hit points; three quick shots
## empty the quiver, a fourth goes nowhere, and one shot is back after the refill time. A bolt aimed where no skeleton
## walks hits nothing, and the buttons are not part of the aim stick's ground.
func _crossbow() -> void:
	await _start(Catalog.LEVELS[0])
	for tower: Tower in _level.towers.all:
		tower.ammo.count = 0
	var hero := _level.hero
	var bolts: Array[Projectile] = []
	var hits: Array[int] = []
	var at_shot: Dictionary = {}
	_level.events.shot_fired.connect(func(projectile: Projectile) -> void:
		if projectile.from != Projectile.Shooter.HERO:
			return
		bolts.append(projectile)
		if at_shot.is_empty():
			at_shot.merge({"clip": _clip(), "yaw": hero.get("_yaw") as float}))
	_level.events.projectile_hit.connect(func(projectile: Projectile, _at: Vector3) -> void:
		if projectile.from == Projectile.Shooter.HERO:
			hits.append(projectile.damage))
	_check("Armbrust: ohne Skelett in Reichweite schießt ein Tippen nicht", _level.shoot(Vector2.ZERO) == null
			and hero.quiver.charges == Balance.HERO_CHARGES and Balance.HERO_CHARGES == 3)
	while _spawned.is_empty() and not _ended:
		await get_tree().process_frame
	var first := _spawned[0]
	await _seconds(1.0)
	var point := _level.enemies.path_point(first)
	hero.ground = point.pos + point.dir.orthogonal() * 5.0
	var toward := (point.pos - hero.ground).normalized()
	# The right thumb lands beside the screen's middle, drags towards the skeleton and lets go - all in one frame.
	var screen := get_viewport().get_visible_rect().size
	var thumb := Vector2(screen.x * 0.68, screen.y * 0.55)
	_aim_and_release(thumb, thumb + toward * 80)
	await _frames(2)
	var wanted := atan2(toward.x, toward.y)
	var turn := absf(angle_difference(float(at_shot.get("yaw", 9.0)), wanted))
	_check("Armbrust: rechter Daumen zielt auf das Skelett und lässt los – ein Bolzen fliegt, der Ritter dreht sich hin (%s, %.2f rad daneben)"
			% [at_shot.get("clip", ""), turn], bolts.size() == 1 and at_shot.get("clip", "") == "1H_Ranged_Shoot" and turn < 0.3
			and hero.quiver.charges == 2)
	var left := 1.0
	while hits.is_empty() and left > 0.0:
		left -= get_process_delta_time()
		await get_tree().process_frame
	# Aimed from five units away: two for the aim, one more for the three units of flight.
	_check("Armbrust: der gezielte Bolzen trifft geradeaus mit 3 (gezielt 2 + 1 für die Weite), das Skelett fällt und zählt für den Helden (%s)"
			% [hits], hits == ([3] as Array[int]) and first.dying and _level.tally.hero_kills == 1 and _level.score.kills == 1)

	# A tap lets the game aim, and takes only one.
	while _spawned.size() < 2 and not _ended:
		await get_tree().process_frame
	var second := _spawned[1]
	await _seconds(1.0)
	while hero.quiver.charges < 3 and not _ended:
		await get_tree().process_frame
	var next := _level.enemies.path_point(second)
	hero.ground = next.pos + next.dir.orthogonal() * 3.0
	var tapped := _level.shoot(Vector2.ZERO)
	left = 1.0
	while hits.size() < 2 and left > 0.0:
		left -= get_process_delta_time()
		await get_tree().process_frame
	_check("Armbrust: Tippen zielt selbst auf das nächste Skelett und nimmt nur 1 (%s)" % [hits],
			tapped != null and not tapped.aimed and hits.size() == 2 and hits[1] == 1)

	# The level tells the aim stick which touches belong to a button (the stick itself is tested in test_aim_stick.gd).
	var on_button := UiDriver.find_button(_level, "II").get_global_rect().get_center()
	_check("Armbrust: der Pause-Knopf gehört nicht zum Zielen, die freie Fläche rechts schon",
			_level.controls.covers(on_button) and not _level.controls.covers(thumb))

	# Wait for a full quiver, then three bolts into the empty field: a burst, then nothing until the refill.
	while hero.quiver.charges < 3 and not _ended:
		await get_tree().process_frame
	hero.ground = Vector2(4, 24)
	var away := Vector2(-1, 0.3)
	var burst := 0
	var started := _level.tally.elapsed
	for i: int in 3:
		if _level.shoot(away) != null:
			burst += 1
		await _seconds(Balance.HERO_SHOT_GAP + 0.05)
	_check("Armbrust: drei Schüsse kurz hintereinander, dann ist der Köcher leer (%d, %d übrig)" % [burst, hero.quiver.charges],
			burst == 3 and hero.quiver.charges == 0 and _level.shoot(away) == null)
	while hero.quiver.charges == 0 and not _ended:
		await get_tree().process_frame
	var refill := _level.tally.elapsed - started
	_check("Armbrust: der erste Schuss ist nach %.1f s wieder da (%.2f s)" % [Balance.HERO_RELOAD, refill],
			refill >= Balance.HERO_RELOAD - 0.05 and refill < Balance.HERO_RELOAD + 0.3)
	await _seconds(0.5)
	_check("Armbrust: ins Leere gezielt trifft nichts", hits.size() == 2)
	await UiDriver.shot(get_tree(), "level-armbrust")
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## The hero's carrying strength (B-1623): his own kills lift it to two words (a tower's kill does not count), he then
## carries two books, the aim stick throws neither, at an asking tower he picks the word to give from a row per word, a
## third word puts the oldest down, and laying down takes the word picked from the same rows.
func _carry_two() -> void:
	await _start(Catalog.LEVELS[0])
	var hero := _level.hero
	var killed := 0
	var left := 60.0
	while hero.strength.words() < 2 and left > 0.0 and not _ended:
		for enemy: Enemy in _level.enemies.all.duplicate():
			if not enemy.dying and hero.strength.words() < 2:
				killed += enemy.kind.points
				_level.call("_on_hit", enemy, 999, Projectile.Shooter.HERO)
		left -= get_process_delta_time()
		await get_tree().process_frame
	await _frames(2)
	_note_feedback()
	_check("Tragkraft: eigene Abschüsse (%d Punkte) heben sie auf 2, mit Banner" % killed,
			hero.strength.words() == 2 and hero.strength.points == killed and killed >= 50 and await _banner_seen("Tragkraft 2!")
			and not _messages.has("Tragkraft 2: du trägst jetzt 2 Wörter")
			and not _lines.has("Tragkraft 2!") and not _lines.has("Du kannst jetzt 2 Wörter tragen."))
	var before := hero.strength.points
	var tower_kill: Enemy = null
	left = 30.0
	while left > 0.0 and not _ended:
		var living := _level.enemies.all.filter(func(e: Enemy) -> bool: return not e.dying)
		if not living.is_empty():
			tower_kill = living[0]
			_level.call("_on_hit", tower_kill, 999, Projectile.Shooter.TOWER, _level.towers.all[0])
			break
		left -= get_process_delta_time()
		await get_tree().process_frame
	_check("Tragkraft: ein Turm-Abschuss zählt nicht (%d → %d)" % [before, hero.strength.points],
			tower_kill != null and tower_kill.dying and hero.strength.points == before)

	var a := await _wait_for_book()
	await _stand_at(a.pos)
	_level.controls.book_picked.emit(a)
	await _frames(2)
	var b := await _wait_for_book()
	await _stand_at(b.pos)
	_level.controls.book_picked.emit(b)
	await _frames(2)
	var shown := (hero.get("_books") as Array).filter(func(book: Node3D) -> bool: return book.visible).size()
	_check("Tragkraft: zwei Wörter in der Hand, zwei Bücher über dem Kopf (%d)" % shown,
			hero.carried == ([a.data, b.data] as Array[TowerToken]) and shown == 2)

	var tower := _level.towers.nearest_asking(hero.ground, 1000.0)
	await _stand_at(_beside(tower.pos))
	_check("Tragkraft: mit zwei Wörtern wirft der Zielstick nichts", _level.aimed_tower(tower.pos - hero.ground) == null)
	var rows := _level.controls.choice_texts()
	var give_a := "„%s“ geben" % Overlay.short_label(a.data.word)
	var give_b := "„%s“ geben" % Overlay.short_label(b.data.word)
	_check("Tragkraft: am fragenden Turm je Wort ein „geben“ (%s), der einzelne Knopf ist weg" % ", ".join(rows),
			rows.has(give_a) and rows.has(give_b) and UiDriver.find_button(_level, "„%s“\ngeben" % a.data.word) == null)
	await UiDriver.shot(get_tree(), "level-zwei-woerter")
	var total := _level.tally.total
	var sent: Array[TowerToken] = []
	_level.events.word_given.connect(func(_at: Tower, token: TowerToken) -> void: sent.append(token))
	_level.controls.choice_given.emit(b.data)
	left = 3.0
	while _level.tally.total == total and left > 0.0:
		left -= get_process_delta_time()
		await get_tree().process_frame
	_check("Tragkraft: der Tipp gibt genau dieses Wort, das andere bleibt in der Hand",
			_level.tally.total == total + 1 and sent == ([b.data] as Array[TowerToken])
			and hero.carried == ([a.data] as Array[TowerToken]))

	var c := await _wait_for_book()
	await _stand_at(c.pos)
	_level.controls.book_picked.emit(c)
	await _frames(2)
	var d := await _wait_for_book()
	var spot := d.pos
	await _stand_at(spot)
	_level.controls.book_picked.emit(d)
	await _frames(2)
	var oldest := _book_of(a.data)
	_check("Tragkraft: volle Hand – das älteste Wort liegt an der Stelle",
			hero.carried == ([c.data, d.data] as Array[TowerToken]) and oldest != null and oldest.keep != WordBook.Keep.LOOSE
			and oldest.pos.distance_to(spot) < 3.0)

	# In the store the same rows store the word picked; each row names its word.
	await _stand_at(_level.words.store.center + Vector2(1.8, 0.6))
	var rows_in_store := _level.controls.choice_texts()
	var giving_here := rows_in_store.has("„%s“ geben" % Overlay.short_label(d.data.word))
	_check("Tragkraft: im Lager nennt jede Zeile ihr Wort (%s)" % ", ".join(rows_in_store),
			rows_in_store.has("„%s“ einlagern" % Overlay.short_label(d.data.word))
			or (giving_here and rows_in_store.has("einlagern")))
	_level.controls.choice_dropped.emit(d.data)
	await _frames(2)
	var kept := _book_of(d.data)
	_check("Tragkraft: Einlagern nimmt das gewählte Wort", kept != null and kept.keep == WordBook.Keep.STORED
			and hero.carried == ([c.data] as Array[TowerToken]))
	d = await _wait_for_book(kept)
	while d != null and d.keep == WordBook.Keep.STORED and not _ended:
		await get_tree().process_frame
		d = await _wait_for_book(kept)
	await _stand_at(d.pos)
	_level.controls.book_picked.emit(d)
	await _frames(2)

	await _stand_at(_outside_store(_far_from_towers(hero.ground)))
	_level.controls.choice_dropped.emit(d.data)
	await _frames(2)
	var laid := _book_of(d.data)
	_check("Tragkraft: Ablegen nimmt das gewählte Wort, das andere bleibt, danach wieder der einzelne Knopf",
			laid != null and laid.keep == WordBook.Keep.LAID and hero.carried == ([c.data] as Array[TowerToken])
			and _level.controls.choice_texts().is_empty()
			and UiDriver.find_button(_level, "„%s“ ablegen" % c.data.word) != null)
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## A walkable spot in reach of the tower at [param at] (beside it, where the hero can stand).
func _beside(at: Vector2) -> Vector2:
	var map := _level.get("_map") as MapInfo
	for k: int in 16:
		var spot := at + Vector2.from_angle(TAU * k / 16.0) * 2.4
		if map.walkable(spot, Balance.HERO_RADIUS):
			return spot
	return at


## A walkable spot near [param from] with no tower in reach (so no give button appears).
func _far_from_towers(from: Vector2) -> Vector2:
	var map := _level.get("_map") as MapInfo
	for ring: int in 30:
		for k: int in maxi(1, ring * 8):
			var spot := from + Vector2.from_angle(TAU * k / maxf(1.0, ring * 8.0)) * ring
			if map.walkable(spot, Balance.HERO_RADIUS) and _level.towers.nearest_asking(spot, Balance.TOWER_REACH + 1.0) == null:
				return spot
	return from


## Handing a word over by aiming: without a word the aim line never turns gold; with one, aiming at a tower turns it
## gold and letting go throws the word there (the server grades it, no bolt leaves, no shot is used); dragging back
## to the middle before letting go cancels and keeps the word in hand.
func _throw_word() -> void:
	await _start(Catalog.LEVELS[0])
	var hero := _level.hero
	var tower := _level.towers.all[1]
	var given: Array[Tower] = []
	var bolts: Array[Projectile] = []
	_level.events.word_given.connect(func(at: Tower, _token: TowerToken) -> void: given.append(at))
	_level.events.shot_fired.connect(func(projectile: Projectile) -> void:
		if projectile.from == Projectile.Shooter.HERO:
			bolts.append(projectile))
	# West of the store, with no road between the hero and the tower: no skeleton can step into the line.
	var spot := tower.pos + Vector2(6, 0)
	hero.ground = spot
	_check("Wurf: ohne Wort führt die Ziellinie zu keinem Turm", _level.aimed_tower(Vector2(-1, 0)) == null)
	var book := await _wait_for_book()
	await _stand_at(book.pos)
	_level.controls.book_picked.emit(book)
	await _frames(2)
	hero.ground = spot
	var word := hero.first()
	var screen := get_viewport().get_visible_rect().size
	var thumb := Vector2(screen.x * 0.68, screen.y * 0.55)
	_touch_at(thumb, true)
	_drag_to(thumb + Vector2(-80, 0))
	await _frames(3)
	_check("Wurf: mit Wort und Ziel auf den Turm wird die Linie golden (Ziel %s)" % [_level.aim_tower],
			word != null and _level.aim_tower == tower and (_level.get("_overlay") as Overlay).giving == tower)
	await UiDriver.shot(get_tree(), "level-wurf-ziel")
	# Back to the middle and let go: nothing happens.
	_drag_to(thumb + Vector2(-3, 1))
	_touch_at(thumb + Vector2(-3, 1), false)
	await _frames(3)
	_check("Wurf: zurück in die Mitte und loslassen bricht ab – Wort bleibt in der Hand, kein Schuss",
			given.is_empty() and bolts.is_empty() and hero.first() == word)
	var total := _level.tally.total
	_aim_and_release(thumb, thumb + Vector2(-80, 0))
	var left := 2.0
	while _level.tally.total == total and left > 0.0:
		left -= get_process_delta_time()
		await get_tree().process_frame
	_check("Wurf: Loslassen wirft das Wort an den Turm, der Server bewertet es, kein Bolzen, kein Schuss verbraucht",
			given == ([tower] as Array[Tower]) and _level.tally.total == total + 1 and bolts.is_empty()
			and hero.quiver.charges == Balance.HERO_CHARGES and hero.carried.is_empty())
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


func _touch_at(at: Vector2, pressed: bool) -> void:
	var touch := InputEventScreenTouch.new()
	touch.index = 1
	touch.pressed = pressed
	touch.position = at
	_touch(touch)


func _drag_to(at: Vector2) -> void:
	var drag := InputEventScreenDrag.new()
	drag.index = 1
	drag.position = at
	_touch(drag)


## One stroke of the right thumb: lands at [param from], drags to [param to] and lets go, in the same frame.
func _aim_and_release(from: Vector2, to: Vector2) -> void:
	var touch := InputEventScreenTouch.new()
	touch.index = 1
	touch.pressed = true
	touch.position = from
	_touch(touch)
	var drag := InputEventScreenDrag.new()
	drag.index = 1
	drag.position = to
	_touch(drag)
	var lifted := InputEventScreenTouch.new()
	lifted.index = 1
	lifted.pressed = false
	lifted.position = to
	_touch(lifted)


## Keeps the hero [param distance] beside a walking skeleton for up to [param seconds] game seconds, or until
## [param done] says so.
func _walk_beside(enemy: Enemy, distance: float, seconds: float, done: Callable) -> void:
	var left := seconds
	while left > 0.0 and not _ended and not enemy.dying and not done.call():
		var point := _level.enemies.path_point(enemy)
		_level.hero.ground = point.pos + point.dir.orthogonal() * distance
		left -= get_process_delta_time()
		await get_tree().process_frame


func _castle_falls() -> void:
	await _start(Catalog.LEVELS[0])
	for tower: Tower in _level.towers.all:
		tower.ammo.count = 0
	# Far from the road, so the hero's own shot does not hold the skeletons.
	_level.hero.ground = Vector2(2, 24)
	await _until_finished()
	_check("Burg: nach 10 Skeletten fällt sie trotz ihrer Pfeile spätestens in Welle 3 (Leben %d, Welle %d)" % [_level.tally.lives,
		_level.enemies.waves.wave], _end_reason == LevelEnd.Reason.CASTLE_FALLEN and _level.tally.lives == 0
		and _level.enemies.waves.wave <= 3)
	_check("Burg: eine Welle mit Durchbruch ist nur überstanden und repariert nichts", _banners.has("Welle 1 überstanden")
			and not _banners.has("Welle 1 geschafft!"))
	# A lost run may still set a record (its points count); the castle's own arrows now bring some.
	_check("Burg: ihre Pfeile besiegen Skelette und bringen Punkte (%d)" % _level.score.kills, _level.score.kills > 0)
	_check("Burg: Rückmeldezeile", _messages.has("Ein Skelett hat die Burg erreicht!"))
	_check("Burg: Ritter fällt (Death_A)", _clip() == "Death_A")
	var spot_shots := 0
	for tower: Tower in _level.towers.all:
		if tower != _level.towers.castle:
			spot_shots += _shot_count_of(tower)
	_check("Burg: leere Türme schießen nicht, nur die Burg (%d Pfeile)" % _shot_count_of(_level.towers.castle),
			spot_shots == 0 and _shot_count_of(_level.towers.castle) > 0)
	await _stop()


func _castle_waits() -> void:
	await _start(Catalog.LEVELS[0])
	_level.towers.castle_from_wave = Balance.CASTLE_FROM_WAVE
	for tower: Tower in _level.towers.all:
		if tower != _level.towers.castle:
			tower.ammo.count = 0
	_level.hero.ground = Vector2(2, 24)
	await _until_finished()
	_check("Burg: vor Welle %d schießt sie nicht, ohne Wörter fällt die Burg in Welle %d (Pfeile %d, Welle %d)" % [
			Balance.CASTLE_FROM_WAVE, _level.enemies.waves.wave, _shot_count_of(_level.towers.castle), _level.enemies.waves.wave],
			_shot_count_of(_level.towers.castle) == 0 and _end_reason == LevelEnd.Reason.CASTLE_FALLEN
			and _level.enemies.waves.wave < Balance.CASTLE_FROM_WAVE)
	await _stop()


func _words_expire() -> void:
	await _start(Catalog.LEVELS[0])
	var first := await _wait_for_book()
	_check("Wörter: Buch fällt neben den Weg (Abstand %.1f)" % Geo.dist_to_polyline(first.pos, Catalog.LEVELS[0].paths[0]),
			Geo.dist_to_polyline(first.pos, Catalog.LEVELS[0].paths[0]) > 1.0 and first.keep == WordBook.Keep.LOOSE)
	# A laid-down word next to it: it must outlive the dropped one.
	var second := await _wait_for_book(first)
	await _stand_at(second.pos)
	_level.controls.book_picked.emit(second)
	await _frames(2)
	var word := _level.hero.first()
	_level.controls.drop_pressed.emit()
	await _frames(2)
	_level.hero.ground = Vector2(2, 24)
	while _level.words.all.has(first) and not _ended:
		await get_tree().process_frame
	_check("Wörter: Buch verfällt nach 30 s (%.1f s) und blinkt vorher" % first.age,
			first.age >= Balance.TOKEN_LIFETIME and first.age < Balance.TOKEN_LIFETIME + 1.0 and _blinked)
	await _seconds(8.0)
	# Seven words fall on the same spot: they must spread out, and the list offers the nearest five.
	var fell := Geo.point_at(Catalog.LEVELS[0].paths[0], 30.0)
	for i: int in 7:
		_level.words.drop_beside(fell.pos, fell.dir)
	var smallest := INF
	for a: WordBook in _level.words.all:
		for b: WordBook in _level.words.all:
			if a != b:
				smallest = minf(smallest, a.pos.distance_to(b.pos))
	_check("Wörter: %d Bücher halten Abstand 2,4 (kleinster %.2f)" % [_level.words.all.size(), smallest],
			_level.words.all.size() >= 8 and smallest >= WordBooks.GAP - 0.001)
	# Seven laid-down words in reach at once (a centre and six around it): the list still offers only five.
	var spot := _open_ground(_level.get("_map") as MapInfo)
	for i: int in 7:
		var offset := Vector2.ZERO if i == 0 else Vector2.from_angle(TAU * i / 6.0) * 2.45
		_level.words.lay_down(TowerToken.new("extra%d" % i, "wort%d" % i), spot + offset)
	await _stand_at(spot)
	var in_reach := _level.words.near(_level.hero.ground, Balance.PICKUP_RADIUS, 99).size()
	var offered := _level.words.near(_level.hero.ground, Balance.PICKUP_RADIUS, 5)
	_check("Wörter: Aufheben-Liste bietet höchstens 5 von %d in Reichweite, das nächste zuerst" % in_reach,
			in_reach == 7 and offered.size() == 5 and offered[0].data.word == "wort0")
	_check_pick_list()
	await UiDriver.shot(get_tree(), "level-aufheben-liste")
	_level.hero.ground = Vector2(2, 24)
	var laid := _book_of(word)
	_check("Wörter: abgelegtes Buch liegt nach 38 s noch", laid != null and laid.keep == WordBook.Keep.LAID)
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	_check("Aufhören beendet den Level", _end_reason == LevelEnd.Reason.GAVE_UP)
	await _stop()


## The store in the middle of the map (B-1621): a word put down in it is stored on its own place on the ring (the button
## says "einlagern"), outside it only laid down, and a full store takes nothing more. Stored words do not count against
## the field's cap and never go; a laid word goes after sixty seconds.
func _store() -> void:
	await _start(Catalog.LEVELS[0])
	var words := _level.words
	var hero := _level.hero
	var places := words.store.places
	_level.hero.ground = Vector2(2, 24)
	var tokens: Array[TowerToken] = []
	for i: int in places + 2:
		tokens.append(TowerToken.new("store%d" % i, "lager%d" % i))
	hero.carry(tokens[0])
	# Beside the tent in the middle (it blocks 1.1 around the centre), inside the store's radius.
	var inside := words.store.center + Vector2(1.8, 0.6)
	await _stand_at(inside)
	_check("Lager: im Lager heißt der Knopf „einlagern“", UiDriver.find_button(_level, "„lager0“ einlagern") != null)
	_level.controls.drop_pressed.emit()
	await _frames(2)
	var first := _book_of(tokens[0])
	_check("Lager: das Wort steht eingelagert auf Platz 1, das Lager zeigt 1/%d" % places,
			first != null and first.keep == WordBook.Keep.STORED and first.slot == 0 and first.pos == words.slot_position(0)
			and words.stored() == 1 and words.store.label() == "Lager 1/%d" % places)
	# AK 5 asks for the count at the store itself: the sign stands on screen just over the tent, not in a corner.
	var sign := (_level.get("_overlay") as Overlay).store_sign()
	var tent := (_level.get("_camera") as Camera3D).unproject_position(Geo.to3(words.store.center, 0.0))
	_check("Lager: das Schild über dem Zelt zeigt die Belegung (Schild %d,%d, Zelt %d,%d)" % [sign.x, sign.y, tent.x, tent.y],
			get_viewport().get_visible_rect().has_point(sign) and sign.y < tent.y and sign.distance_to(tent) < 200.0)
	for i: int in range(1, places):
		hero.carry(tokens[i])
		_level.controls.drop_pressed.emit()
		await _frames(1)
	var taken: Dictionary[Vector2, bool] = {}
	for book: WordBook in words.all:
		if book.keep == WordBook.Keep.STORED:
			taken[book.pos] = true
	_check("Lager: %d Wörter auf %d eigenen Plätzen (%d), Anzeige %s" % [places, places, taken.size(), words.store.label()],
			words.stored() == places and taken.size() == places and words.store.label() == "Lager %d/%d" % [places, places])
	# B-1626: the hero stands among the stored words; their signs give way to his shots and carrying strength.
	_check_signs_apart("Lager voll, Ritter mittendrin")
	hero.carry(tokens[places])
	await _frames(2)
	_check_signs_apart("Lager voll, Wort in der Hand")
	# A word lying where the carried one is drawn (its sign would land on the hero's pill): it must give way. Without
	# this the carried words' block is never needed by any sign and the check above stays green if it is dropped.
	var camera := _level.get("_camera") as Camera3D
	var head := camera.unproject_position(hero.position + Vector3(0, 3.4, 0))
	var ray_start := camera.project_ray_origin(head)
	var ray := camera.project_ray_normal(head)
	var sign_height := ray_start + ray * ((1.1 - ray_start.y) / ray.y)
	var under_head := words.lay_down(tokens[places + 1], Vector2(sign_height.x, sign_height.z))
	under_head.pos = Vector2(sign_height.x, sign_height.z)
	under_head.node.position = Vector3(sign_height.x, 0.0, sign_height.z)
	await _frames(2)
	_check_signs_apart("Wort liegt unter der Hand-Anzeige")
	words.take(under_head)
	_check("Lager: ist es voll, heißt der Knopf wieder „ablegen“",
			UiDriver.find_button(_level, "„lager%d“ ablegen" % places) != null)
	_level.controls.drop_pressed.emit()
	await _frames(2)
	_check("Lager: volles Lager – das Wort wird daneben abgelegt", _book_of(tokens[places]).keep == WordBook.Keep.LAID
			and words.stored() == places)
	# A ring is a mesh hung straight under the book; the stored book has one fewer than the laid one.
	var rings := func(book: WordBook) -> int: return book.node.get_children().filter(func(n: Node) -> bool: return n is MeshInstance3D).size()
	_check("Lager: das eingelagerte Wort steht ohne Ring, das abgelegte hat einen (%d/%d)" % [rings.call(first),
			rings.call(_book_of(tokens[places]))], rings.call(first) + 1 == rings.call(_book_of(tokens[places])))
	_check("Lager: eingelagerte Wörter zählen nicht zum Deckel (%d lose)" % words.loose(), words.loose() == 1)
	# Taking a stored word frees its place.
	_level.controls.book_picked.emit(first)
	await _frames(2)
	_check("Lager: ein herausgenommenes Wort macht seinen Platz frei", words.stored() == places - 1
			and words.can_store(hero.ground))
	hero.take_out(hero.first())
	hero.carry(tokens[places + 1])
	await _stand_at(words.store.center + Vector2(Balance.STORE_RADIUS + 3.0, 0))
	_check("Lager: außerhalb heißt der Knopf „ablegen“", UiDriver.find_button(_level, "„lager%d“ ablegen" % (places + 1)) != null)
	_level.controls.drop_pressed.emit()
	await _frames(2)
	_check("Lager: außerhalb wird abgelegt", _book_of(tokens[places + 1]).keep == WordBook.Keep.LAID)
	# Time runs on: a stored word has lain an hour and stays, a laid one goes after its sixty seconds.
	var stored := _book_of(tokens[1])
	var laid := _book_of(tokens[places + 1])
	stored.age = 3600.0
	laid.age = Balance.LAID_LIFETIME - 1.0
	var fresh := _book_of(tokens[2])
	await _seconds(1.5)
	_check("Lager: ein eingelagertes Wort bleibt nach einer Stunde, ein abgelegtes geht nach 60 s",
			words.all.has(stored) and stored.node.visible and not words.all.has(laid) and words.all.has(fresh)
			and words.stored() == places - 1)
	await UiDriver.shot(get_tree(), "level-lager")
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## Every map's store lies off the roads, inside the map, each of its places can be reached, and the hero gets into it
## from every side: the tent in the middle lets him glide around it instead of holding him (B-1046).
func _check_store(def: LevelDef) -> void:
	var map := _level.get("_map") as MapInfo
	var store := _level.words.store
	var reachable := true
	for i: int in store.places:
		reachable = reachable and map.walkable(_level.words.slot_position(i), 0.3)
	var road := INF
	for path: PackedVector2Array in def.paths:
		road = minf(road, Geo.dist_to_polyline(def.store_spot, path))
	var stuck := PackedStringArray()
	var tried := 0
	for k: int in 8:
		var from := store.center + Vector2.from_angle(TAU * k / 8.0) * (Balance.STORE_RADIUS + 3.0)
		if not map.walkable(from, Balance.HERO_RADIUS):
			continue
		tried += 1
		var at := from
		for step: int in 200:
			at = map.slide(at, (store.center - at).limit_length(0.1), Balance.HERO_RADIUS)
		if at.distance_to(store.center) > Balance.STORE_RADIUS:
			stuck.append("%d°" % (45 * k))
	_check("%s: Lager bei %s, %.1f vom Weg, alle %d Plätze erreichbar, aus %d Richtungen hinein (fest: %s)" % [def.title,
			def.store_spot, road, store.places, tried, ", ".join(stuck)],
			reachable and road >= Balance.STORE_RADIUS + 1.0 and stuck.is_empty() and tried >= 4)


## Six words lie on the field already: the next carrier drops golden sparks and points instead of a seventh word.
func _word_cap() -> void:
	await _start(Catalog.LEVELS[0])
	for tower: Tower in _level.towers.all:
		tower.ammo.count = 0
	_level.hero.ground = Vector2(2, 24)
	var sparks: Array[Vector3] = []
	_level.events.sparks_dropped.connect(func(at: Vector3) -> void: sparks.append(at))
	var spot := _open_ground(_level.get("_map") as MapInfo)
	for i: int in Balance.MAX_LOOSE_WORDS:
		_level.words.lay_down(TowerToken.new("cap%d" % i, "deckel%d" % i), spot)
	var carrier: Enemy = null
	while carrier == null and not _ended:
		for enemy: Enemy in _spawned:
			if enemy.kind.drops > 0 and is_instance_valid(enemy.node):
				carrier = enemy
		_level.tally.lives = 10
		await get_tree().process_frame
	var points := _level.score.total()
	_level.projectiles.fire(BOLT, Projectile.Shooter.TOWER, carrier.node.position + Vector3(0, 2, 0), carrier, 20)
	while not carrier.dying and not _ended:
		await get_tree().process_frame
	await _frames(2)
	_check("Deckel: bei sechs Wörtern lässt der Krieger kein siebtes fallen (%d)" % _level.words.all.size(),
			_level.words.all.size() == Balance.MAX_LOOSE_WORDS and Balance.MAX_LOOSE_WORDS == 6)
	_check("Deckel: stattdessen goldene Funken und %d Punkte (+%d)" % [Balance.SPARK_POINTS, _level.score.total() - points],
			sparks.size() == 1 and _level.score.sparks == 1 and _level.score.total() - points == Balance.SPARK_POINTS + carrier.kind.points)
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## The castle is a tower too: it asks for a meaning and shoots without ever running out; a correct word lifts it half as
## fast as a tower, a wrong one takes back progress but no shots; its ranks bring fire arrows, then two at once.
func _castle_tower() -> void:
	await _start(Catalog.LEVELS[0])
	var castle := _level.towers.castle
	for tower: Tower in _level.towers.all:
		if tower != castle:
			tower.ammo.count = 0
	_level.hero.ground = Vector2(2, 24)
	_level.towers.castle_from_wave = 1
	_check("Burgturm: die Burg fragt nach einer Bedeutung und schießt Pfeile", castle.target != null and castle.current().title == "Burg"
			and castle.ammo.unlimited)
	var waited := 0.0
	while _shot_count_of(castle) < 3 and not _ended and waited < 60.0:
		_level.tally.lives = 10
		waited += get_process_delta_time()
		await get_tree().process_frame
	_check("Burgturm: sie schießt ohne Munition zu verbrauchen (%d Pfeile, Vorrat %d)" % [_shot_count_of(castle), castle.ammo.count],
			_shot_count_of(castle) >= 3 and castle.ammo.count == Balance.START_AMMO and _shots.has("bolt"))
	# The first assignment of the fake server is wrong, the second right.
	castle.level.power = 5
	var target := castle.target
	_level.hero.carry(TowerToken.new("c1", "burgwort1"))
	await _stand_at(castle.pos + Vector2(0, 2.8))
	_check("Burgturm: an der Burg erscheint der Geben-Knopf", UiDriver.find_button(_level, "geben") != null)
	_level.controls.give_pressed.emit()
	while not _level.hero.carried.is_empty() and not _ended:
		await get_tree().process_frame
	_note_feedback()
	_check("Burgturm: ein falsches Wort kostet sie %d Kraft statt Schuss und keine Stufe (Kraft %d)" % [target.value, castle.level.power],
			castle.level.power == 5 - target.value and castle.level.level == 1 and castle.ammo.count == Balance.START_AMMO
			and _messages.has("Falsch – „%s“ heißt „x“  −%d Kraft" % [target.prompt, target.value]))
	castle.level.power = 3
	castle.level.kills = 0
	target = castle.target
	_level.hero.carry(TowerToken.new("c2", "burgwort2"))
	await _frames(2)
	_level.controls.give_pressed.emit()
	while not _level.hero.carried.is_empty() and not _ended:
		await get_tree().process_frame
	_check("Burgturm: ein richtiges Wort hebt sie halb so schnell – %d Kraft reichen einem Turm, ihr nicht" % castle.level.power,
			castle.level.power == 3 + target.value and castle.level.power >= TowerLevel.needed(1) and castle.level.level == 1)
	# Fire arrows, then two at once.
	castle.level.power = TowerLevel.needed(2) * Balance.CASTLE_LEVEL_FACTOR
	castle.level.words = 2
	castle.level.kill()
	_check("Burgturm: Stufe 3 und zwei Wörter – Feuerpfeile, die Burg bleibt die Burg",
			_level.towers.promote(castle) and castle.current().title == "Feuerburg" and castle.model == null)
	var before := _shots.size()
	waited = 0.0
	while not _shots.slice(before).has("fire-arrow") and not _ended and waited < 30.0:
		_level.tally.lives = 10
		waited += get_process_delta_time()
		await get_tree().process_frame
	_check("Burgturm: sie schießt Feuerpfeile", _shots.slice(before).has("fire-arrow"))
	castle.level.power = TowerLevel.needed(4) * Balance.CASTLE_LEVEL_FACTOR
	castle.level.words = 5
	castle.level.kill()
	_check("Burgturm: Stufe 5 und fünf Wörter – zwei Feuerpfeile auf einmal", _level.towers.promote(castle) and castle.current().volley == 2)
	var volleys: Array[int] = []
	_level.events.tower_fired.connect(func(shot: Towers.Shot) -> void:
		if shot.tower == castle:
			volleys.append(Engine.get_process_frames()))
	waited = 0.0
	while volleys.size() < 2 and not _ended and waited < 30.0:
		_level.tally.lives = 10
		waited += get_process_delta_time()
		await get_tree().process_frame
	_check("Burgturm: beide Pfeile fliegen im selben Augenblick", volleys.size() >= 2 and volleys[0] == volleys[1])
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## A tower grows through its ranks. Kills alone lift its level but never open the stone tower; two correct words do.
## The stone tower throws stones in a bow, the catapult fire with flash, smoke and recoil, and the master catapult's
## fire burns the enemy next to its target too.
func _tower_ranks() -> void:
	await _start(Catalog.LEVELS[0])
	var towers := _level.towers
	var tower := towers.all[1]
	# Only this tower shoots (the castle has arrows without end, but too short a reach to get there first).
	for other: Tower in towers.all:
		other.ammo.count = 0
	tower.ammo.count = 500
	_level.hero.ground = Vector2(2, 24)
	for i: int in 100:
		tower.level.kill()
	tower.level.add(1)
	tower.level.add(1)
	# Red if kills or words still lifted a tower that rises by writing (B-1159).
	_check("Ränge: Abschüsse und Wörter heben den Turm nicht mehr (Stufe %d)" % tower.level.level,
			tower.level.by_writing and tower.level.level == 1 and not towers.promote(tower) and tower.rank == 0)
	var wood := tower.model
	tower.level.upgraded(3)
	_check("Ränge: Stufe 3 aus der Schreibrunde und zwei Wörter machen den Steinturm, das Modell wird getauscht",
			towers.promote(tower) and tower.current().title == "Steinturm" and tower.model != wood and wood.is_queued_for_deletion()
			and tower.model.get_parent() == towers)
	# Measured once a stone has landed: its bow peaks halfway. Each wait gives up after 30 game seconds, so a tower
	# that never throws turns the check red instead of hanging the run.
	var waited := 0.0
	while _boulders_landed == 0 and not _ended and waited < 30.0:
		_level.tally.lives = 10
		waited += get_process_delta_time()
		await get_tree().process_frame
	# The cannon shoots flatter than the catapults, but still in a bow (red if the ball flew a straight line down).
	_check("Steinturm: feuert die Kugel im flachen Bogen (höchster Punkt %.1f über Mündung %.1f)" % [_highest_boulder,
			_boulder_start], _highest_boulder > _boulder_start + 0.3 and _shots.has("boulder"))
	tower.level.upgraded(5)
	for i: int in 3:
		tower.level.add(1)
	_check("Ränge: Stufe 5 und fünf Wörter machen das Katapult", towers.promote(tower) and tower.current().title == "Katapult")
	_blasts = 0
	waited = 0.0
	while (_blasts == 0 or not _shots.has("fire-boulder")) and not _ended and waited < 30.0:
		_level.tally.lives = 10
		waited += get_process_delta_time()
		await get_tree().process_frame
	_check("Katapult: Feuerbälle mit Feuer, Rauch und Rückstoß", _blasts > 0 and _shots.has("fire-boulder") and tower.current().shot.burning)
	await UiDriver.shot(get_tree(), "level-katapult")
	tower.level.upgraded(8)
	for i: int in 5:
		tower.level.add(1)
	_check("Ränge: Stufe 8 und zehn Wörter machen das Meister-Katapult mit Glühring",
			towers.promote(tower) and tower.current().title == "Meister-Katapult" and tower.glow != null)
	# Its fire burns around the target: another skeleton is put right behind the target while the fireball flies.
	var burned: Array[bool] = []
	var neighbour: Array[Enemy] = []
	var before: Array[int] = []
	_level.events.shot_fired.connect(func(projectile: Projectile) -> void:
		if projectile.kind.id != "master-boulder" or not neighbour.is_empty():
			return
		for other: Enemy in _level.enemies.all:
			if other != projectile.target and not other.dying and other.path == projectile.target.path:
				other.distance = projectile.target.distance - 0.6
				neighbour.append(other)
				before.append(other.hp)
				return)
	_level.events.projectile_hit.connect(func(projectile: Projectile, _at: Vector3) -> void:
		if projectile.kind.id == "master-boulder" and not neighbour.is_empty() and burned.is_empty():
			burned.append(true))
	waited = 0.0
	while burned.is_empty() and not _ended and waited < 30.0:
		_level.tally.lives = 10
		waited += get_process_delta_time()
		await get_tree().process_frame
	await _frames(1)
	_check("Meister-Katapult: das Feuer trifft auch das Skelett daneben (%d → %d)" % [before[0] if not before.is_empty() else -1,
			neighbour[0].hp if not neighbour.is_empty() else -1],
			not neighbour.is_empty() and (neighbour[0].hp < before[0] or neighbour[0].dying))
	tower.ammo.count = 3
	await _frames(2)
	_check("Wenig Munition: drei Schuss oder weniger gelten als knapp (rot)", tower.ammo.is_low())
	await UiDriver.shot(get_tree(), "level-randmarker")
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## The first two ranks carry a weapon on top that turns to its skeleton and plays the shot: the ballista lets its
## string snap and draws it again before the next shot, the cannon kicks back with fire and smoke at its mouth. The
## shot leaves from the weapon's muzzle, the way it points.
func _tower_weapons() -> void:
	await _start(Catalog.LEVELS[0])
	var towers := _level.towers
	var tower := towers.all[1]
	for other: Tower in towers.all:
		other.ammo.count = 0
	tower.ammo.count = 500
	await _stand_at(tower.pos + Vector2(0, 3.5))
	var ballista := tower.weapon as Ballista
	_check("Waffen: der Holzturm trägt eine gespannte Armbrust", ballista != null and ballista.loaded())
	var fired: Array[Projectile] = []
	var start: Array[Vector3] = []
	var muzzle: Array[Vector3] = []
	var facing: Array[float] = []
	_level.events.shot_fired.connect(func(projectile: Projectile) -> void:
		if projectile.tower != tower:
			return
		fired.append(projectile)
		start.append(projectile.node.position)
		muzzle.append(tower.weapon.muzzle())
		var to := projectile.target.node.position - tower.weapon.global_position
		facing.append(Vector2(tower.weapon.forward().x, tower.weapon.forward().z).angle_to(Vector2(to.x, to.z))))
	await UiDriver.shot(get_tree(), "turm-armbrust-gespannt")
	await _until_shots(fired, 1)
	var loose := not ballista.loaded()
	await UiDriver.shot(get_tree(), "turm-armbrust-schuss")
	_check("Waffen: nach dem Schuss ist die Armbrust leer, der Pfeil kommt aus ihrer Mündung und fliegt, wohin sie zeigt (%.2f rad)"
			% (absf(facing[0]) if not facing.is_empty() else -1.0), loose and not fired.is_empty() and start[0].distance_to(muzzle[0]) < 0.01
			and absf(facing[0]) < 0.05)
	var reloaded: Array[bool] = []
	_level.events.shot_fired.connect(func(projectile: Projectile) -> void:
		if projectile.tower == tower and is_instance_valid(ballista):
			reloaded.append(ballista.shot_drawn), CONNECT_ONE_SHOT)
	await _until_shots(fired, 2)
	_check("Waffen: vor dem nächsten Schuss ist die Armbrust wieder gespannt und geladen", reloaded.size() == 1 and reloaded[0])
	tower.level.upgraded(3)
	tower.level.add(1)
	tower.level.add(1)
	var promoted := towers.promote(tower)
	await _frames(1)
	var cannon := tower.weapon as Cannon
	_check("Waffen: der Steinturm trägt eine Kanone, die Armbrust ist mit dem Holzturm fort",
			promoted and cannon != null and not is_instance_valid(ballista))
	var kicked: Array[float] = []
	var lights: Array[int] = []
	_level.events.tower_fired.connect(func(shot: Towers.Shot) -> void:
		if shot.tower == tower and kicked.is_empty():
			lights.append(_level.find_children("*", "OmniLight3D", false, false).size()))
	var count := fired.size()
	await _until_shots(fired, count + 1)
	# The kick is over in a fraction of a second, a few sped-up frames: the farthest it got back counts.
	kicked.append(0.0)
	for i: int in 4:
		await _frames(1)
		kicked[0] = maxf(kicked[0], cannon.kicked())
	await UiDriver.shot(get_tree(), "turm-kanone-schuss")
	_check("Waffen: die Kanone springt beim Schuss zurück, mit Feuerblitz an der Mündung (Rückstoß %.2f)" % kicked[0],
			kicked[0] > 0.02 and not lights.is_empty() and lights[0] > 0 and fired[count].kind.id == "boulder"
			and start[count].distance_to(muzzle[count]) < 0.01)
	tower.ammo.count = 0
	await _seconds(0.5)
	await UiDriver.shot(get_tree(), "turm-kanone-rauch")
	await _seconds(1.0)
	_check("Waffen: das Kanonenrohr rollt wieder an seinen Platz (%.2f)" % cannon.kicked(), absf(cannon.kicked()) < 0.01)
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## Waits until [param fired] holds [param count] shots, keeping the castle alive; gives up after 30 game seconds.
func _until_shots(fired: Array[Projectile], count: int) -> void:
	var waited := 0.0
	while fired.size() < count and not _ended and waited < 30.0:
		_level.tally.lives = 10
		waited += get_process_delta_time()
		await get_tree().process_frame


## Banners that come together show one after the other and none is wiped away unread (B-1812); the feedback line does
## not repeat what a banner says.
func _banner_queue() -> void:
	await _start(Catalog.LEVELS[0])
	_level.hero.ground = Vector2(2, 24)
	_level.tally.lives = 8
	_banners.clear()
	_level.controls.announce("QA eins", "", Color.WHITE)
	_level.controls.announce("QA zwei", "", Color.WHITE)
	_level.controls.announce("QA drei", "", Color.WHITE)
	var shown := _level.controls.banner()
	_check("Banner: von drei zugleich kommenden zeigt sich zuerst der erste („%s“)" % shown, shown == "QA eins")
	await _seconds(10.0)
	var order: Array[String] = _banners.filter(func(text: String) -> bool: return text.begins_with("QA "))
	_check("Banner: alle drei erscheinen, einer nach dem anderen (%s)" % ", ".join(order),
			order == (["QA eins", "QA zwei", "QA drei"] as Array[String]))
	# An urgent banner (the record at the end of a level) replaces the one on the screen and drops the waiting ones.
	_level.controls.announce("QA lang", "", Color.WHITE)
	# The old banner has run for 2.5 of its 2.75 seconds when the urgent one replaces it: were its fade not stopped, it
	# would end a moment later and report "gone" while the urgent one still shows, and the next banner would wipe it away.
	await _seconds(2.5)
	_level.controls.announce("QA wartet", "", Color.WHITE)
	_level.controls.announce("QA dringend", "", Color.WHITE, true)
	await _frames(2)
	_check("Banner: ein dringendes ersetzt das laufende und die wartenden (%s)" % _level.controls.banner(),
			_level.controls.banner() == "QA dringend" and not _banners.has("QA wartet"))
	await _seconds(2.0)
	_level.controls.announce("QA nachher", "", Color.WHITE)
	_check("Banner: ein Banner danach wartet, bis das dringende ausgelaufen ist (%s)" % _level.controls.banner(),
			_level.controls.banner() == "QA dringend")
	await _seconds(5.0)
	_check("Banner: das dringende lässt die wartenden nicht nachkommen, das spätere kommt (%s)" % ", ".join(_banners),
			not _banners.has("QA wartet") and _banners.has("QA nachher"))
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## A tower the hero stands at offers the three upgrades for the run's skeleton coins (B-1042): the purse pays, a light
## purse greys the rows, a tower holds two, the castle none - and the double arrow really sends two arrows for two
## shots' ammunition.
func _buy_upgrades() -> void:
	await _start(Catalog.LEVELS[0])
	var towers := _level.towers
	var tower := towers.all[1]
	var others: Array[Tower] = []
	for other: Tower in towers.all:
		if other != tower:
			other.ammo.count = 0
			others.append(other)
	_level.hero.ground = tower.pos + Vector2(0, 2.0)
	await _frames(3)
	_check("Ausbau: der Hauptbildschirm zeigt am Turm nur den Knopf „Turm“, keine Ausbauten (%s)" % ", ".join(UiDriver.texts(_level.controls)),
			UiDriver.find_button(_level, "Turm") != null and UiDriver.find_button(_level, "Reichweite") == null
			and UiDriver.find_button(_level, "Ziel:") == null)
	_level.controls.tower_menu_pressed.emit()
	await _frames(3)
	_check("Ausbau: am Turm stehen die drei Ausbauten mit Preis (%s)" % ", ".join(UiDriver.texts(_level.controls)),
			UiDriver.find_button(_level, "Reichweite  60") != null and UiDriver.find_button(_level, "Schnellfeuer  60") != null
			and UiDriver.find_button(_level, "Doppelpfeil  60") != null)
	await UiDriver.shot(get_tree(), "level-ausbau")
	var ring_before := tower.range_ring.scale.x
	UiDriver.press(_level, "Reichweite")
	await _frames(3)
	_note_feedback()
	_check("Ausbau: Reichweite kostet 60 (Beutel %d), der Turm sieht 1,3-fach weiter (%.1f) und sein Ring wächst mit (%.2f)" % [
			_level.purse.coins, tower.reach(), tower.range_ring.scale.x],
			_level.purse.coins == Balance.PURSE_START - Balance.UPGRADE_PRICE and tower.bought == ([Catalog.UPGRADES[0]] as Array[TowerUpgrade])
			and is_equal_approx(tower.reach(), tower.kind.attack_range * 1.3) and is_equal_approx(tower.range_ring.scale.x, ring_before * 1.3)
			and _lines.has("Der Turm sieht jetzt weiter!"))
	var rapid := UiDriver.find_button(_level, "Schnellfeuer")
	_check("Ausbau: mit 40 Münzen sind die Zeilen grau (%d)" % _level.purse.coins, rapid != null and rapid.disabled
			and UiDriver.find_button(_level, "Reichweite") == null)
	_check("Ausbau: ein Kauf mit zu leichtem Beutel geht nicht durch", not _level.buy_upgrade(Catalog.UPGRADES[1])
			and _level.purse.coins == 40 and tower.bought.size() == 1)
	_level.purse.earn(100)
	await _frames(2)
	UiDriver.press(_level, "Doppelpfeil")
	await _frames(3)
	_check("Ausbau: zwei Ausbauten halten den Turm, die Liste verschwindet (Beutel %d)" % _level.purse.coins,
			tower.bought.size() == 2 and _level.purse.coins == 80 and UiDriver.find_button(_level, "Schnellfeuer") == null
			and not _level.buy_upgrade(Catalog.UPGRADES[1]) and _level.purse.coins == 80)
	_check("Ausbau: die Burg nimmt keinen Ausbau (nächster kaufbarer Turm an der Burg: %s)" % str(towers.nearest_buyable(_def_castle(), 0.5)),
			towers.nearest_buyable(_def_castle(), 0.5) == null)
	_level.close_tower_menu()
	# The double arrow: one shot sends two arrows and takes two shots' worth of ammunition.
	_level.hero.ground = Vector2(2, 24)
	tower.ammo.count = 100
	var fired: Array[int] = [0]
	_level.events.tower_fired.connect(func(shot: Towers.Shot) -> void:
		if shot.tower == tower:
			fired[0] += 1)
	var waited := 0.0
	while tower.ammo.count == 100 and not _ended and waited < 60.0:
		waited += get_process_delta_time()
		await get_tree().process_frame
	await _frames(1)
	_check("Ausbau: das Doppelpfeil-Turm schießt zwei Geschosse (%d) und zahlt zwei Schuss (%d)" % [fired[0], 100 - tower.ammo.count],
			fired[0] == 2 and 100 - tower.ammo.count == 2 * Balance.shot_cost(1))
	await _stop()


## Whether the tower menu offers a button labelled [param text] right now: it opens the menu for a look and closes it again.
func _menu_offers(text: String) -> bool:
	if not _level.open_tower_menu():
		return false
	await _frames(2)
	var found := UiDriver.find_button(_level, text) != null
	_level.close_tower_menu()
	await _frames(2)
	return found


## The tower menu (B-3602): at a tower the main screen keeps one "Turm" button; the menu holds the upgrades, the aim mode,
## "Verbessern" and laying a word down, stands the level still while it is open, and closes by "Zurück", a tap beside it
## and the back button.
func _tower_menu() -> void:
	await _start(Catalog.LEVELS[0])
	var tower := _level.towers.all[1]
	for other: Tower in _level.towers.all:
		other.ammo.count = 0
	_level.hero.ground = Vector2(2, 24)
	await _frames(3)
	_check("Turmmenü: fern vom Turm gibt es keinen Turm-Knopf und das Menü öffnet nicht",
			UiDriver.find_button(_level, "Turm") == null and not _level.open_tower_menu())
	_level.hero.ground = tower.pos + Vector2(0, 2.0)
	_level.hero.carry(TowerToken.new("menu0", "menu0"))
	await _frames(3)
	_check("Turmmenü: am Turm trägt der Hauptbildschirm weder „ablegen“ noch Ausbauten, nur den Turm-Knopf (%s)" % ", ".join(UiDriver.texts(_level.controls)),
			UiDriver.find_button(_level, "Turm") != null and UiDriver.find_button(_level, "ablegen") == null
			and UiDriver.find_button(_level, "Reichweite") == null and UiDriver.find_button(_level, "Ziel:") == null)
	UiDriver.press(_level, "Turm")
	await _frames(3)
	_check("Turmmenü: der Knopf öffnet es, das Level steht still", _level.controls.tower_menu_open() and _level.get("_paused"))
	var clock: float = _level.tally.elapsed
	await _frames(6)
	_check("Turmmenü: solange es offen ist, zählt die Spielzeit nicht", is_equal_approx(clock, _level.tally.elapsed))
	_check("Turmmenü: darin stehen Ausbauten, Zielmodus und „ablegen“ (%s)" % ", ".join(UiDriver.texts(_level.controls)),
			UiDriver.find_button(_level, "Reichweite") != null and UiDriver.find_button(_level, "Ziel:") != null
			and UiDriver.find_button(_level, "ablegen") != null)
	await UiDriver.shot(get_tree(), "level-turmmenue")
	_check("Turmmenü: ein Zielstick-Finger wird im Menü abgewiesen",
			_level.controls.covers(Vector2(1800, 700)))
	UiDriver.press(_level, "ablegen")
	await _frames(3)
	_check("Turmmenü: „ablegen“ legt das Wort ab und der Knopf geht weg", _level.hero.carried.is_empty()
			and UiDriver.find_button(_level, "ablegen") == null)
	UiDriver.press(_level, "Zurück")
	await _frames(3)
	_check("Turmmenü: „Zurück“ schließt es und das Level läuft", not _level.controls.tower_menu_open() and not _level.get("_paused"))
	_level.controls.tower_menu_pressed.emit()
	await _frames(2)
	_level.controls.tower_menu_closed.emit()
	await _frames(2)
	_check("Turmmenü: ein Tipp neben das Panel schließt es", not _level.controls.tower_menu_open() and not _level.get("_paused"))
	_level.controls.tower_menu_pressed.emit()
	await _frames(2)
	_level.toggle_pause()
	await _frames(2)
	_check("Turmmenü: die Zurück-Taste schließt es, ohne das Pausenmenü zu öffnen",
			not _level.controls.tower_menu_open() and not _level.get("_paused"))
	await _stop()


func _def_castle() -> Vector2:
	return (_level.get("_def") as LevelDef).castle()


## The store grows in the run for skeleton coins (B-1624): in the store with a full purse one press adds a place (the
## words in it stay on their places, set on the wider ring), a light purse buys nothing, six places are the limit.
func _store_grow() -> void:
	await _start(Catalog.LEVELS[0])
	var words := _level.words
	var hero := _level.hero
	var places := words.store.places
	var tokens: Array[TowerToken] = []
	for i: int in 8:
		tokens.append(TowerToken.new("grow%d" % i, "wachs%d" % i))
	_level.hero.ground = Vector2(2, 24)
	await _frames(2)
	_check("Lagerausbau: fern vom Lager gibt es keinen Knopf", UiDriver.find_button(_level, "Lager +1") == null
			and not _level.buy_store_place() and _level.purse.coins == Balance.PURSE_START)
	await _stand_at(words.store.center + Vector2(1.8, 0.6))
	for i: int in 2:
		hero.carry(tokens[i])
		_level.controls.drop_pressed.emit()
		await _frames(1)
	var before: Array[int] = []
	for book: WordBook in words.all:
		before.append(book.slot)
	await _frames(2)
	_check("Lagerausbau: im Lager steht der Knopf mit Preis (%s)" % ", ".join(UiDriver.texts(_level.controls)),
			UiDriver.find_button(_level, "Lager +1 Platz  %d" % Balance.STORE_PLACE_PRICE) != null)
	UiDriver.press(_level, "Lager +1")
	await _frames(3)
	_note_feedback()
	var even := true
	for book: WordBook in words.all:
		if book.keep == WordBook.Keep.STORED:
			even = even and book.pos == words.slot_position(book.slot)
	var after: Array[int] = []
	for book: WordBook in words.all:
		after.append(book.slot)
	_check("Lagerausbau: ein Kauf macht aus %d %d Plätze und kostet %d (Beutel %d), die Wörter behalten ihre Plätze auf dem neuen Ring" % [
			places, words.store.places, Balance.STORE_PLACE_PRICE, _level.purse.coins],
			words.store.places == places + 1 and _level.purse.coins == Balance.PURSE_START - Balance.STORE_PLACE_PRICE
			and before == after and even and words.store.label() == "Lager 2/%d" % (places + 1) and _lines.has("Das Lager hat jetzt %d Plätze!" % (places + 1)))
	var grey := UiDriver.find_button(_level, "Lager +1")
	_check("Lagerausbau: mit 20 Münzen ist der Knopf grau und ein Kauf geht nicht durch", grey != null and grey.disabled
			and not _level.buy_store_place() and words.store.places == places + 1 and _level.purse.coins == 20)
	_level.purse.earn(200)
	await _frames(2)
	UiDriver.press(_level, "Lager +1")
	await _frames(3)
	_check("Lagerausbau: sechs Plätze sind die Grenze, danach kein Knopf und kein Kauf (%d Plätze, Beutel %d)" % [words.store.places,
			_level.purse.coins], words.store.places == Balance.STORE_MAX_SLOTS and _level.purse.coins == 140
			and UiDriver.find_button(_level, "Lager +1") == null and not _level.buy_store_place() and _level.purse.coins == 140)
	hero.carry(tokens[2])
	_level.controls.drop_pressed.emit()
	await _frames(2)
	_check("Lagerausbau: der neue Platz nimmt das nächste Wort (%d von %d)" % [words.stored(), words.store.places],
			words.stored() == 3 and _book_of(tokens[2]).keep == WordBook.Keep.STORED)
	await _stop()


## The aim mode of a tower (B-953): the button at the tower cycles the four modes, and among real skeletons on the map
## each mode picks the one an independent scan of the same skeletons names.
func _aim_modes() -> void:
	await _start(Catalog.LEVELS[0])
	var tower := _level.towers.all[1]
	for other: Tower in _level.towers.all:
		other.ammo.count = 0
	_level.hero.ground = tower.pos + Vector2(0, 2.0)
	await _frames(3)
	_level.controls.tower_menu_pressed.emit()
	await _frames(3)
	_check("Ziel: der Knopf am Turm zeigt den Standard (%s)" % ", ".join(UiDriver.texts(_level.controls)),
			UiDriver.find_button(_level, "Ziel: Erster") != null and tower.mode == TargetMode.Mode.FIRST)
	UiDriver.press(_level, "Ziel:")
	await _frames(3)
	_check("Ziel: ein Druck stellt „Letzter“ ein (%s)" % TargetMode.TITLES[tower.mode], tower.mode == TargetMode.Mode.LAST
			and UiDriver.find_button(_level, "Ziel: Letzter") != null)
	_level.close_tower_menu()
	# Wait for a crowd with different hit points on the road.
	var left := 60.0
	while _level.enemies.all.size() < 5 and left > 0.0 and not _ended:
		left -= get_process_delta_time()
		await get_tree().process_frame
	var living: Array[Enemy] = []
	for enemy: Enemy in _level.enemies.all:
		if not enemy.dying:
			living.append(enemy)
	var first := living[0]
	var last := living[0]
	var nearest := living[0]
	var toughest := living[0]
	for enemy: Enemy in living:
		first = enemy if enemy.remaining < first.remaining else first
		last = enemy if enemy.remaining > last.remaining else last
		nearest = enemy if enemy.ground().distance_to(tower.pos) < nearest.ground().distance_to(tower.pos) else nearest
		toughest = enemy if enemy.hp > toughest.hp or (enemy.hp == toughest.hp and enemy.remaining < toughest.remaining) else toughest
	var picks: Array[Enemy] = []
	for mode: TargetMode.Mode in [TargetMode.Mode.FIRST, TargetMode.Mode.LAST, TargetMode.Mode.NEAREST, TargetMode.Mode.STRONGEST]:
		picks.append(_level.enemies.pick(tower.pos, 999.0, mode))
	_check("Ziel: unter %d Skeletten wählt jeder Modus wie die Gegenprobe (erster/letzter/nächster/stärkster)" % living.size(),
			picks == ([first, last, nearest, toughest] as Array[Enemy]) and first != last)
	# The mode is what the tower really shoots at: with "Stärkster" every arrow's target is the toughest skeleton in reach
	# at that moment, and at least once that is not the one furthest along (else the check could not tell the modes apart).
	tower.mode = TargetMode.Mode.STRONGEST
	tower.ammo.count = 500
	# The wave's last skeleton gets a boss's hit points, so the toughest is not the one furthest along.
	last.hp = 40
	last.max_hp = 40
	var verdicts: Array[bool] = []
	var differed: Array[bool] = [false]
	_level.events.tower_fired.connect(func(shot: Towers.Shot) -> void:
		if shot.tower != tower or verdicts.size() >= 40:
			return
		var best: Enemy = null
		var front: Enemy = null
		for enemy: Enemy in _level.enemies.all:
			if enemy.dying or enemy.ground().distance_to(tower.pos) > tower.reach():
				continue
			if best == null or enemy.hp > best.hp or (enemy.hp == best.hp and enemy.remaining < best.remaining):
				best = enemy
			if front == null or enemy.remaining < front.remaining:
				front = enemy
		differed[0] = differed[0] or best != front
		verdicts.append(shot.projectile.target == best))
	left = 120.0
	while (verdicts.size() < 4 or not differed[0]) and left > 0.0 and not _ended:
		left -= get_process_delta_time()
		await get_tree().process_frame
	_check("Ziel: der Turm schießt im Modus „Stärkster“ auf den Stärksten (%d von %d Schüssen, mehrmals nicht der Vorderste: %s)" % [
			verdicts.count(true), verdicts.size(), differed[0]], verdicts.size() >= 4 and not verdicts.has(false) and differed[0])
	await _stop()


## The first map's play-through alone, for "-- --only=_first_map" while working on it.
func _first_map() -> void:
	await _play_to_goal(0)


## Skeletons the towers and the hero finish off fill the purse alike, by what they are worth (B-1042).
func _purse_kills() -> void:
	await _start(Catalog.LEVELS[0])
	_level.hero.ground = Vector2(2, 24)
	# A lambda copies a number: the running sum lives in an array.
	var heard: Array[int] = [0]
	_level.events.coins_earned.connect(func(amount: int) -> void: heard[0] += amount)
	var expected := 0
	var left := 30.0
	_kill_coins = 0
	while _level.score.kills < 4 and left > 0.0 and not _ended:
		for enemy: Enemy in _level.enemies.all.duplicate():
			if not enemy.dying and _level.score.kills < 4:
				expected += RunPurse.kill_coins(enemy.kind)
				# One by the hero's sword-side bolt, the rest by a tower's arrow: both pay.
				_level.call("_on_hit", enemy, 999, Projectile.Shooter.HERO if _level.score.kills % 2 == 0 else Projectile.Shooter.TOWER,
						_level.towers.all[0] if _level.score.kills % 2 == 1 else null)
		left -= get_process_delta_time()
		await get_tree().process_frame
	_check("Skelettmünzen: vier Abschüsse (Held und Turm) bringen %d (Beutel %d, gemeldet %d)" % [expected, _level.purse.coins, heard[0]],
			_level.score.kills == 4 and expected >= 4 and expected == _kill_coins and _level.purse.coins == Balance.PURSE_START + expected
			and _level.purse.earned == expected and heard[0] == expected)
	await _stop()


## The record's banner shows although another banner still runs when the run ends (B-1812): it replaces it instead of
## waiting behind it, because the result screen comes a moment later.
func _record_banner() -> void:
	await _start(Catalog.LEVELS[0])
	_level.score.words = Balance.RECORD_MIN_WORDS
	_level.score.kill(Catalog.MINION)
	_banners.clear()
	_level.controls.announce("QA läuft", "", Color.WHITE)
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	_check("Rekord: „Neuer Rekord!“ zeigt sich trotz laufendem Banner (Rekord %s, gezeigt: %s)" % [_level.record, ", ".join(_banners)],
			_level.record and _banners.has("Neuer Rekord!"))
	await _stop()


## Well stocked towers clear the first wave without a breach: banner, jingle, bonus, repair, then the second wave
## comes with a bigger troop.
func _waves() -> void:
	await _start(Catalog.LEVELS[0])
	for tower: Tower in _level.towers.all:
		tower.ammo.count = 500
		# Level 4 by writing for the towers, by power for the castle (it grows as before).
		if tower.level.by_writing:
			tower.level.upgraded(4)
		else:
			tower.level.add(TowerLevel.needed(3))
	_level.tally.lives = 8
	# Far from the road: the towers do the work, and no word is picked up.
	_level.hero.ground = Vector2(2, 24)
	var cleared: Array[int] = []
	var bonuses: Array[int] = []
	_level.events.wave_cleared.connect(func(number: int, bonus: int, _flawless: bool) -> void:
		cleared.append(number)
		bonuses.append(bonus))
	var started: Array[int] = []
	_level.events.wave_started.connect(func(number: int) -> void: started.append(number))
	# The fake server sends its forty words in groups of six; the three towers ask for meanings 1 to 3 (group 0).
	_check("Wörter: die Türme fragen nach Gruppe %s" % str(_level.asking_groups()), _level.asking_groups() == ([0] as Array[int]))
	await _seconds(2.5)
	_check("Wellen: die erste Welle wird groß angekündigt", _banners.has("Welle 1") and started == ([1] as Array[int]))
	while cleared.is_empty() and not _ended:
		await get_tree().process_frame
	var kills := _level.score.kills
	_check("Wellen: Welle 1 geschafft nach %d besiegten Monstern, Bonus %d" % [kills, bonuses[0]],
			cleared == ([1] as Array[int]) and kills == 9 and bonuses[0] == 100 and _level.score.waves == 1)
	_check("Wellen: Punkte = 5 kleine × 10 + 4 Krieger × 30 + 100 Bonus (%d)" % _level.score.total(), _level.score.total() == 270)
	var tower_kills := 0
	for tower: Tower in _level.towers.all:
		tower_kills += tower.level.kills
	_check("Wellen: jeder Abschuss zählt für den Turm, der ihn getroffen hat (%d von %d)" % [tower_kills, kills], tower_kills == kills)
	_check("Wellen: eine Welle ohne Durchbruch repariert die Burg um 1 (Leben %d)" % _level.tally.lives, _level.tally.lives == 9)
	await _frames(3)
	_check("Wellen: Banner „Welle 1 geschafft!“ und der Ritter jubelt mitten im Lauf", _banners.has("Welle 1 geschafft!") and _clip() == "Cheer")
	await UiDriver.shot(get_tree(), "level-welle-geschafft")
	var words_dropped := _level.words.all.size()
	_check("Wellen: vier Krieger haben vier Wörter fallen lassen (%d)" % words_dropped, words_dropped == 4)
	var fitting := _level.words.all.filter(func(book: WordBook) -> bool: return int(book.data.word.substr(4)) <= 6)
	_check("Wörter: alle gefallenen Wörter stammen aus der Gruppe der gefragten Türme (%s)" % ", ".join(
			_level.words.all.map(func(book: WordBook) -> String: return book.data.word)), fitting.size() == words_dropped)
	var before := _spawned.size()
	await _seconds(Balance.WAVE_REST - 1.0)
	_check("Wellen: während der Pause von 5 s kommt niemand", _spawned.size() == before and _level.enemies.waves.wave == 1)
	await _seconds(2.0)
	_check("Wellen: danach beginnt Welle 2", started == ([1, 2] as Array[int]) and _level.enemies.waves.wave == 2
			and _banners.has("Welle 2"))
	_check("Wellen: stärkere Türme treffen härter (Stufe %d, +%d Schaden)" % [_level.towers.all[0].level.level, _level.towers.all[0].level.damage_bonus()],
			_level.towers.all[0].level.level == 4 and _level.towers.all[0].level.damage_bonus() == 3
			and _hardest_hit == _level.towers.all[0].current().shot.damage + 3)
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## Wave 6 brings all three special kinds: runners are quick and fall to one hit, a shield takes one off every hit, a
## healer mends the hurt ones around it but never beyond what they came with.
func _special_enemies() -> void:
	await _start(Catalog.LEVELS[0])
	for tower: Tower in _level.towers.all:
		tower.ammo.count = 0
	_level.hero.ground = Vector2(2, 24)
	_level.tally.lives = 10
	_level.enemies.waves.wave = 5
	var healed: Array[Enemy] = []
	_level.events.enemy_healed.connect(func(enemy: Enemy) -> void: healed.append(enemy))
	var troop := _level.enemies.waves.troop(6)
	_check("Spezial: Welle 6 bringt Läufer, Schildträger und einen Heiler (%d/%d/%d)" % [troop.count(Catalog.RUNNER),
			troop.count(Catalog.SHIELD), troop.count(Catalog.HEALER)],
			troop.count(Catalog.RUNNER) == 5 and troop.count(Catalog.SHIELD) == 2 and troop.count(Catalog.HEALER) == 1)
	_check("Spezial: jede neue Art wird einmal angekündigt", LevelFeedback.wave_note(3) == "Neu: flinke Läufer!"
			and LevelFeedback.wave_note(4).begins_with("Neu: Schildträger") and LevelFeedback.wave_note(6).begins_with("Neu: ein Heiler")
			and LevelFeedback.wave_note(5) == "Boss-Welle!" and LevelFeedback.wave_note(2) == "Die Skelette kommen!")
	var kinds: Dictionary[EnemyKind, Enemy] = {}
	while not (kinds.has(Catalog.RUNNER) and kinds.has(Catalog.SHIELD) and kinds.has(Catalog.HEALER) and kinds.has(Catalog.MINION)) and not _ended:
		for enemy: Enemy in _spawned:
			if not kinds.has(enemy.kind) and is_instance_valid(enemy.node):
				kinds[enemy.kind] = enemy
		_level.tally.lives = 10
		await get_tree().process_frame
	_check("Spezial: Banner von Welle 6 kündigt den Heiler an", _banners.has("Welle 6"))
	var runner := kinds[Catalog.RUNNER]
	var shield := kinds[Catalog.SHIELD]
	var healer := kinds[Catalog.HEALER]
	_check("Spezial: der Läufer ist fast doppelt so schnell wie ein kleines Skelett (%.1f gegen %.1f) und hält einen Treffer aus" % [runner.speed, kinds[Catalog.MINION].speed],
			runner.speed > kinds[Catalog.MINION].speed * 1.8 and Catalog.RUNNER.hp == 1)
	_check("Spezial: die Arten sind eingefärbt, damit man sie unterscheidet",
			Catalog.RUNNER.tint != Color.WHITE and Catalog.SHIELD.tint != Color.WHITE and Catalog.HEALER.tint != Color.WHITE
			and (runner.node.find_children("*", "MeshInstance3D", true, false)[0] as MeshInstance3D).get_surface_override_material(0) != null)
	_check("Spezial: der Schildträger trägt ein Wort wie ein Krieger", Catalog.SHIELD.drops == 1 and Catalog.SHIELD.armor == 1)
	# A shot of three damage takes two from the shield bearer; a shot of one still takes one.
	var before := shield.hp
	_level.projectiles.fire(BOLT, Projectile.Shooter.TOWER, shield.node.position + Vector3(0, 2, 0), shield, 2)
	while shield.hp == before and not _ended:
		await get_tree().process_frame
	_check("Spezial: der Schild nimmt 1 von jedem Treffer (3 Schaden kosten %d)" % (before - shield.hp), before - shield.hp == 2)
	before = shield.hp
	_level.projectiles.fire(BOLT, Projectile.Shooter.TOWER, shield.node.position + Vector3(0, 2, 0), shield)
	while shield.hp == before and not _ended:
		await get_tree().process_frame
	_check("Spezial: ein Treffer nimmt immer mindestens 1 (%d)" % (before - shield.hp), before - shield.hp == 1)
	# The healer mends the hurt shield bearer next to it, one point per pulse, and stops at what it came with.
	_level.toggle_pause()
	shield.node.position = healer.node.position
	var hurt := shield.hp
	healed.clear()
	_level.enemies.heal(Catalog.HEALER.heal_interval + 0.1)
	_check("Spezial: der Heiler heilt Verletzte in seiner Nähe um 1 (%d → %d)" % [hurt, shield.hp], shield.hp == hurt + 1)
	for i: int in 10:
		_level.enemies.heal(Catalog.HEALER.heal_interval + 0.1)
	_check("Spezial: nie über die Lebenspunkte hinaus, mit denen der Gegner kam (%d von %d)" % [shield.hp, shield.max_hp],
			shield.hp == shield.max_hp)
	shield.node.position = healer.node.position + Vector3(Catalog.HEALER.heal_radius + 1.0, 0, 0)
	shield.hp = 1
	_level.enemies.heal(Catalog.HEALER.heal_interval + 0.1)
	_check("Spezial: außerhalb seines Kreises heilt er nicht", shield.hp == 1)
	await UiDriver.shot(get_tree(), "level-spezialgegner")
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


## A hero of level 5 in the red skin: a shot refills in 1.6 s instead of 2.0 s, and his bolt takes one more.
func _hero_level_and_skin() -> void:
	_next_hero_level = 5
	_next_skin = Catalog.skin("tower-red")
	await _start(Catalog.LEVELS[0])
	_next_hero_level = 1
	_next_skin = null
	for tower: Tower in _level.towers.all:
		tower.ammo.count = 0
	_level.hero.ground = Vector2(4, 24)
	var started := _level.tally.elapsed
	var bolt := _level.shoot(Vector2(-1, 0.3))
	while _level.hero.quiver.charges < Balance.HERO_CHARGES and not _ended:
		await get_tree().process_frame
	var refill := _level.tally.elapsed - started
	_check("Held Stufe 5: ein Schuss lädt in 1,6 s statt in 2,0 s nach (%.2f s)" % refill, refill >= 1.57 and refill < 1.8)
	_check("Held Stufe 5: sein Bolzen trifft mit 3 statt 2 (%d)" % (bolt.damage if bolt != null else 0),
			bolt != null and bolt.damage == 3)
	var tinted := 0
	for node: Node in _level.hero.look.find_children("*", "MeshInstance3D", true, false):
		var material := (node as MeshInstance3D).get_surface_override_material(0) as BaseMaterial3D
		if material != null and material.albedo_color.g < 0.9:
			tinted += 1
	_check("Skin: der Rote Ritter ist eingefärbt (%d Teile)" % tinted, tinted > 0)
	_check("Skin: unbekannte Id fällt auf den freien Ritter zurück", Catalog.skin("gibt-es-nicht") == Catalog.SKINS[0]
			and Catalog.skin("tower-gold").title == "Goldritter")
	await UiDriver.shot(get_tree(), "level-held-stufe-5")
	_level.toggle_pause()
	await _frames(2)
	UiDriver.press(_level, "Aufhören")
	await _until_finished()
	await _stop()


# --- checks ------------------------------------------------------------------------------------------------------

## The writing mask (B-1159) holds the level: while it is open no skeleton moves and no heartbeat goes out, so the
## server counts no writing time; the castle cannot be upgraded; the back button leaves the round and the level runs on.
func _writing_holds_the_level() -> void:
	await _start(Catalog.LEVELS[0], func(fake: FakeApi) -> void: fake.slot_words[0] = 5)
	await _seconds(2.0)
	_check("Schreiben: die Burg lässt sich nicht verbessern", _level.open_upgrade(_level.towers.castle) == null)
	var mask := _level.open_upgrade(_level.towers.all[0])
	_check("Schreiben: die Maske öffnet für Turm 0", mask != null)
	await _frames(4)
	_check("Schreiben: eine zweite Maske öffnet nicht", _level.open_upgrade(_level.towers.all[1]) == null)
	var beats := _fake.beats()
	var played := _level.tally.elapsed
	var walked: Array[float] = []
	for enemy: Enemy in _level.enemies.all:
		walked.append(enemy.distance)
	await _seconds(Balance.BEAT_INTERVAL + 5.0)
	var still := true
	for i: int in walked.size():
		still = still and is_equal_approx(_level.enemies.all[i].distance, walked[i])
	# Red if the level kept running under the mask: time would be played and beaten while the child writes.
	_check("Schreiben: kein Heartbeat und keine Spielzeit, solange die Maske offen ist (%d → %d Schläge, %.1f → %.1f s)" % [
			beats, _fake.beats(), played, _level.tally.elapsed], _fake.beats() == beats and is_equal_approx(_level.tally.elapsed, played))
	_check("Schreiben: die Skelette stehen still (%d unterwegs)" % walked.size(), still)
	await UiDriver.shot(get_tree(), "level-schreiben")
	_level.toggle_pause()
	await _seconds(1.0)
	_check("Schreiben: die Zurück-Taste verlässt die Runde, kein Pausemenü", not is_instance_valid(mask)
			and _fake.slot_words[0] == 5 and UiDriver.find_button(_level, "Weiter") == null)
	await _seconds(2.0)
	_check("Schreiben: danach läuft das Level weiter (%.1f → %.1f s)" % [played, _level.tally.elapsed], _level.tally.elapsed > played + 1.0)
	await _stop()


## The whole way of B-1159: a tower with four words (B-1245) wears the sign and offers "Verbessern" to the hero beside it
## (the castle and a tower without its words never do); the button opens the mask, four words written freely pass the
## round, and the tower rises to level 2 with its message and fanfare - its words used up, the sign and the button gone. A
## second round with four new words lifts it to level 3, and with two words received that is the stone tower,
## announced big - the rank now comes from writing, not from a word.
func _upgrade_at_tower() -> void:
	await _start(Catalog.LEVELS[0], func(fake: FakeApi) -> void: fake.slot_words[0] = 4)
	await _frames(4)
	var towers := _level.towers
	var tower := towers.all[0]
	_check("Verbessern: der Turm mit vier Wörtern ist bereit, die anderen nicht",
			tower.level.upgrade_ready and not towers.all[1].level.upgrade_ready and not towers.castle.level.upgrade_ready)
	await _stand_at(towers.all[1].pos + Vector2(0, 2.0))
	await _frames(3)
	_check("Verbessern: kein Knopf an einem Turm ohne seine Wörter", not await _menu_offers("Verbessern"))
	# The castle grows as before: even marked ready it offers no writing round.
	towers.castle.level.upgrade_ready = true
	await _stand_at(towers.castle.pos + Vector2(0, 3.0))
	await _frames(3)
	_check("Verbessern: kein Knopf an der Burg", not await _menu_offers("Verbessern"))
	towers.castle.level.upgrade_ready = false
	await _stand_at(tower.pos + Vector2(0, 2.0))
	await _frames(3)
	_check("Verbessern: am bereiten Turm steht der Knopf im Turmmenü, nicht auf dem Hauptbildschirm",
			UiDriver.find_button(_level, "Verbessern") == null and await _menu_offers("Verbessern"))
	# B-1047: the panel of the tower he stands at, with its upgrade sign, stays off the hero and the buttons.
	_check_signs_apart("am bereiten Turm")
	await UiDriver.shot(get_tree(), "level-verbessern-knopf")
	var levels := _level.score.tower_levels
	var fanfares: int = _sounds.get("level_up", 0)
	_level.controls.tower_menu_pressed.emit()
	await _frames(2)
	UiDriver.press(_level, "Verbessern")
	await _seconds(1.0)
	var mask := _open_mask()
	_check("Verbessern: der Knopf öffnet die Schreibmaske", mask != null)
	if mask == null:
		await _stop()
		return
	await _write_round(mask)
	await UiDriver.shot(get_tree(), "level-verbessern-geschafft")
	UiDriver.press(mask, "Weiter")
	await _frames(4)
	_note_feedback()
	_check("Verbessern: der Turm steigt auf Stufe 2, meldet es und zählt als Turmstufe (Stufe %d)" % tower.level.level,
			tower.level.level == 2 and tower.level.damage_bonus() == 1 and _level.score.tower_levels == levels + 1
			and _messages.has("Turm steigt auf Stufe 2!  +1 Schaden") and _sounds.get("level_up", 0) > fanfares)
	_check("Verbessern: seine Wörter sind verbraucht, Zeichen und Knopf sind weg",
			_fake.slot_words[0] == 0 and not tower.level.upgrade_ready and not await _menu_offers("Verbessern"))
	_check("Verbessern: danach läuft das Level weiter", not _level.get("_paused"))

	# Four new words and two received by the hand: the next round makes level 3 and the stone tower.
	_fake.slot_words[0] = 4
	var counted: ApiResult = await _fake.towers(1)
	tower.level.count_from((counted.data["items"] as Array)[0])
	tower.level.add(1)
	tower.level.add(1)
	await _frames(3)
	_level.controls.tower_menu_pressed.emit()
	await _frames(2)
	UiDriver.press(_level, "Verbessern")
	await _seconds(1.0)
	mask = _open_mask()
	if mask != null:
		await _write_round(mask)
		UiDriver.press(mask, "Weiter")
	await _frames(4)
	_note_feedback()
	_check("Verbessern: die zweite Runde macht Stufe 3 und den Steinturm, groß angekündigt (Stufe %d, %s)" % [tower.level.level,
			tower.current().title], tower.level.level == 3 and tower.current().title == "Steinturm" and await _banner_seen("Steinturm!")
			and _level.controls.banner_note() == "Der Turm feuert jetzt Kanonenkugeln!"
			and not _lines.has("Der Turm feuert jetzt Kanonenkugeln!"))
	await _stop()


func _open_mask() -> WritingMask:
	for node: Node in _level.find_children("*", "WritingMask", true, false):
		return node as WritingMask
	return null


## Writes every word the mask asks freely (the fake server's words) until the round is over.
func _write_round(mask: WritingMask) -> void:
	for i: int in 8:
		if not is_instance_valid(mask) or UiDriver.find_button(mask, "Fertig") == null:
			return
		var prompt := UiDriver.texts(mask)
		var answer := ""
		for pair: Array in FakeApi.UPGRADE_WORDS:
			if prompt.has(str(pair[0])):
				answer = str(pair[1])
		for c: String in answer.split(""):
			mask.press_key(KeyLayout.SPACE if c == " " else c)
		UiDriver.press(mask, "Fertig")
		await _seconds(WritingMask.VERDICT_SECONDS + 0.6)


func _camera_follows() -> bool:
	var camera := _level.get_viewport().get_camera_3d()
	return camera.position.is_equal_approx(_level.hero.position + Vector3(0, 15.8, 9.5)) and is_equal_approx(camera.fov, 42.0)


## Keyboard, joystick and sliding along an obstacle.
func _check_walking(def: LevelDef) -> void:
	var hero := _level.hero
	# The walk needs open ground to the right and up: on the Lichtung the store's tent stands 3.5 right of the start (B-1621).
	await _stand_at(_free_run(hero.ground, Balance.HERO_SPEED))
	var start := hero.ground
	var player := Models.animator(hero.look)
	var has_clips := true
	for clip: String in ["Idle", "Running_A", "PickUp", "Interact", "Cheer", "Death_A", "1H_Ranged_Shoot"]:
		has_clips = has_clips and player != null and player.has_animation(clip)
	_check("Ritter: Modell mit den Clips Idle, Running_A, PickUp, Interact, Cheer, Death_A und dem Armbrustschuss, Armbrust in der Hand, kein Schwert", has_clips
			and hero.look.find_child("Crossbow", true, false) != null
			and not (hero.look.find_child("1H_Sword", true, false) as MeshInstance3D).visible)
	Input.action_press("ui_right")
	await _seconds(0.4)
	var running := _clip()
	Input.action_release("ui_right")
	_check("Laufen: Pfeiltaste rechts bewegt den Helden nach rechts", hero.ground.x > start.x + 1.0 and is_equal_approx(hero.ground.y, start.y))
	_check("Laufen: Kamera bleibt beim Helden", _camera_follows())
	await _seconds(0.3)
	_check("Ritter: läuft mit Running_A, steht mit Idle, schaut in Laufrichtung (%.2f rad)" % hero.look.rotation.y,
			running == "Running_A" and _clip() == "Idle" and hero.look.rotation.y > 1.0)

	# The left thumb lands anywhere on the left part of the screen and drags up.
	var from := hero.ground
	var touch := InputEventScreenTouch.new()
	touch.index = 0
	touch.pressed = true
	touch.position = Vector2(300, 400)
	_touch(touch)
	var drag := InputEventScreenDrag.new()
	drag.index = 0
	drag.position = Vector2(300, 250)
	_touch(drag)
	await _seconds(0.4)
	await UiDriver.shot(get_tree(), "level-0-joystick")
	var lifted := InputEventScreenTouch.new()
	lifted.index = 0
	lifted.pressed = false
	lifted.position = Vector2(300, 250)
	_touch(lifted)
	await _frames(2)
	_check("Laufen: Joystick links (frei aufgesetzt) bewegt den Helden nach oben (%.1f, %.1f → %.1f, %.1f)" % [from.x, from.y,
			hero.ground.x, hero.ground.y], hero.ground.y < from.y - 1.0)
	var rest := hero.ground
	await _frames(5)
	_check("Laufen: losgelassener Joystick hält an", hero.ground == rest)

	# Diagonally into a tower: the blocked axis stops, the free one keeps going.
	var tower := def.tower_spots[0]
	hero.ground = tower + Vector2(-1.5, 0)
	var at := hero.ground
	hero.move(0.02, Vector2(1, 1).normalized(), 0.0)
	_check("Laufen: Gleiten am Turm (x bleibt, y läuft weiter)", is_equal_approx(hero.ground.x, at.x) and hero.ground.y > at.y)
	hero.ground = Vector2(0.5, 5)
	hero.move(0.02, Vector2.LEFT, 0.0)
	_check("Laufen: Kartenrand hält den Helden", hero.ground.x >= Balance.HERO_RADIUS)
	hero.ground = def.player_start


func _check_river(def: LevelDef) -> void:
	var map := MapInfo.new(def)
	_check("Flussfurt: drei Brücken, der Fluss sperrt, die Brücke trägt",
			def.bridges.size() == 3 and not map.walkable(Vector2(24.5, 11.5), Balance.HERO_RADIUS)
			and map.walkable(def.bridges[1], Balance.HERO_RADIUS))


func _check_pick_list() -> void:
	var near := _level.words.near(_level.hero.ground, Balance.PICKUP_RADIUS, 5)
	var listed := 0
	for book: WordBook in near:
		if UiDriver.find_button(_level, book.data.word) != null:
			listed += 1
	_check("Aufheben-Liste zeigt die %d Wörter in Reichweite (höchstens 5)" % near.size(),
			listed == near.size() and near.size() <= 5 and UiDriver.texts(_level).has("Aufheben:"))


## Carrying nothing next to a placed book and a second book: picking one, then the other, swaps them.
func _check_swap(laid: WordBook) -> void:
	var hero := _level.hero
	var first := laid.data
	_level.controls.book_picked.emit(laid)
	await _frames(2)
	var other := await _wait_for_book()
	if other == null:
		return
	await _stand_at(other.pos)
	_level.controls.book_picked.emit(other)
	await _frames(2)
	var back := _book_of(first)
	_check("Tauschen: neues Wort in der Hand, das getragene liegt abgelegt da",
			hero.first() == other.data and back != null and back.keep != WordBook.Keep.LOOSE)


func _give_and_check(tower: Tower, map: String) -> void:
	var word := _level.hero.first()
	var target := tower.target
	var ammo := tower.ammo.count
	var rank := tower.rank
	var model := tower.model
	var levels_before := _level.score.tower_levels
	var power := tower.level.power
	var level := tower.level.level
	var shots_before := _shot_count_of(tower)
	_level.controls.give_pressed.emit()
	while _level.hero.first() == word and not _ended:
		await get_tree().process_frame
	_note_feedback()
	var spent := _shot_count_of(tower) - shots_before
	var graded_right := _level.tally.correct * 2 == _level.tally.total
	if graded_right:
		# A word's value decides the refill: 10, 12 or 14 shots.
		var refill := 8 + 2 * target.value
		_check("%s: richtig gibt +%d Schuss (Wert %d) und die nächste Bedeutung" % [map, refill, target.value],
				tower.ammo.count == ammo + refill - spent and tower.target != target)
		_check("%s: der Turm bekommt den Wert des Wortes (%d) als Kraft" % [map, target.value],
				tower.level.power == power + target.value and target.value >= 1 and target.value <= 3)
		_check("%s: das Wort zählt für den Platz des Turms (%d)" % [map, _fake.last_assign_slot],
				_fake.last_assign_slot == _level.towers.slot_of(tower))
		if tower.level.by_writing:
			# Red if a word still lifted a tower that rises by writing (one point short of the next level here).
			var slot := _level.towers.slot_of(tower)
			_check("%s: ein Wort hebt den Turm nicht, es zählt für die Schreibrunde (Stufe %d, %d/%d Wörter, Server %d)" % [map,
					tower.level.level, tower.level.pending_words, tower.level.words_needed, _fake.slot_words.get(slot, 0)],
					tower.level.level == level and tower.rank == rank and _level.score.tower_levels == levels_before
					and tower.level.pending_words == _fake.slot_words.get(slot, 0) and tower.level.pending_words > 0
					and _messages.has(LevelFeedback.word_line(word.word, target.prompt, 8 + 2 * target.value, tower.level)))
		elif tower.rank > rank:
			_check("%s: das Wort macht den Turm zum %s: neues Modell, Steine statt Pfeile" % [map, tower.current().title],
					tower.current().title == "Steinturm" and tower.model != model and model.is_queued_for_deletion()
					and tower.current().shot.id == "boulder" and _level.score.tower_levels == levels_before + 1)
		elif tower.level.level > level:
			var reached := tower.level.level
			_check("%s: der Turm steigt auf Stufe %d, meldet es und schießt mit +%d Schaden" % [map, reached, tower.level.damage_bonus()],
					reached == level + 1 and tower.level.damage_bonus() == reached - 1
					and _messages.has("Turm steigt auf Stufe %d!  +%d Schaden" % [reached, reached - 1])
					and _level.score.tower_levels == levels_before + 1)
		else:
			_check("%s: Rückmeldezeile richtig" % map,
					_messages.has("Richtig! „%s“ = „%s“  +%d Schuss  +%d Kraft" % [word.word, target.prompt, 8 + 2 * target.value, target.value]))
	else:
		_check("%s: falsch kostet 3 Schuss, die Bedeutung bleibt" % map,
				tower.ammo.count == maxi(0, ammo - spent - 3) and tower.target == target)
		_check("%s: Rückmeldezeile falsch" % map, _messages.has("Falsch – „%s“ heißt „x“  −3 Schuss" % target.prompt))
		_check("%s: falsches Wort ist aus der Hand und wieder im Pool" % map,
				_level.hero.carried.is_empty() and _book_of(word) == null)


func _check_enemies(def: LevelDef) -> void:
	var troop := _level.enemies.waves.troop(1)
	var wrong_kind := 0
	for i: int in mini(troop.size(), _spawned.size()):
		if _spawned[i].kind != troop[i]:
			wrong_kind += 1
	_check("%s: die erste Welle marschiert wie geplant (5 kleine, 4 Krieger mit 4 HP, langsamer; %d gekommen)" % [def.title, _spawned.size()],
			wrong_kind == 0 and _spawned.size() >= 4 and troop.count(Catalog.MINION) == 5 and troop.count(Catalog.WARRIOR) == 4
			and Catalog.WARRIOR.hp == 4 and Catalog.MINION.hp == 2 and _spawned[1].speed < _spawned[0].speed
			and is_equal_approx(_spawned[0].speed, def.monster_speed))
	_check("%s: nur die Krieger tragen Wörter, die kleinen bringen Punkte" % def.title,
			Catalog.MINION.drops == 0 and Catalog.WARRIOR.drops == 1 and Catalog.BOSS.drops == 3
			and Catalog.MINION.points < Catalog.WARRIOR.points and Catalog.WARRIOR.points < Catalog.BOSS.points)
	var paths: Dictionary[int, bool] = {}
	for enemy: Enemy in _spawned:
		paths[enemy.path] = true
	_check("%s: Skelette nutzen alle %d Wege" % [def.title, def.paths.size()], paths.size() == def.paths.size())


## A spot where a book and six more around it (2.45 apart) all find free, walkable ground.
func _open_ground(map: MapInfo) -> Vector2:
	for x: int in range(4, int(map.def.size.x) - 4):
		for y: int in range(4, int(map.def.size.y) - 4):
			var centre := Vector2(x, y)
			var free := map.walkable(centre, 0.3)
			for i: int in 6:
				free = free and map.walkable(centre + Vector2.from_angle(TAU * i / 6.0) * 2.45, 0.3)
			for book: WordBook in _level.words.all:
				free = free and book.pos.distance_to(centre) > 2.45 + WordBooks.GAP
			if free:
				return centre
	return map.def.player_start


# --- plumbing ----------------------------------------------------------------------------------------------------

func _start(def: LevelDef, prepare: Callable = Callable()) -> void:
	_fake = FakeApi.new()
	add_child(_fake)
	if prepare.is_valid():
		prepare.call(_fake)
	var started := await _fake.start_run(1)
	_ended = false
	_spawned.clear()
	_shots.clear()
	_messages.clear()
	_pauses.clear()
	_blasts = 0
	_min_book_gap = INF
	_highest_boulder = 0.0
	_boulder_start = INF
	_blinked = false
	_boulders_landed = 0
	_fired.clear()
	_banners.clear()
	_hardest_hit = 0
	_kill_coins = 0
	_level = LEVEL.instantiate()
	_level.setup(_fake, TowerRun.from_json(started.data), def, _next_hero_level, _next_skin)
	_level.finished.connect(_on_finished)
	add_child(_level)
	# The scenarios below expect the castle to shoot from the first wave; _castle_waits checks the real delay.
	_level.towers.castle_from_wave = 1
	_level.sounds.played.connect(func(sound: String) -> void: _sounds[sound] = _sounds.get(sound, 0) + 1)
	_level.sounds.spoken.connect(func(text: String, lang: String) -> void: _spoken.append("%s:%s" % [lang, text]))
	var events := _level.events
	events.enemy_spawned.connect(func(enemy: Enemy) -> void: _spawned.append(enemy))
	events.shot_fired.connect(_on_shot)
	events.enemy_defeated.connect(func(enemy: Enemy, _by: Projectile.Shooter) -> void: _kill_coins += RunPurse.kill_coins(enemy.kind))
	events.word_picked_up.connect(func(_token: TowerToken) -> void: _picked_clip = _clip())
	events.projectile_hit.connect(func(projectile: Projectile, _at: Vector3) -> void:
		if projectile.kind.id == "bolt":
			_hardest_hit = maxi(_hardest_hit, projectile.damage))
	events.tower_fired.connect(_on_tower_fired)
	events.pause_changed.connect(func(paused: bool) -> void: _pauses.append(paused))
	events.server_message.connect(func(text: String) -> void: _messages.append(text))
	await _frames(2)
	await UiDriver.shot(get_tree(), "level-start-%s" % def.title)


## The clip the knight plays (or played last).
func _clip() -> String:
	var player := Models.animator(_level.hero.look)
	return player.assigned_animation if player != null else ""


func _on_shot(projectile: Projectile) -> void:
	_shots.append(projectile.kind.id)
	_check_sound_matches(projectile)
	if projectile.kind.arc > 0.0:
		_follow_boulder(projectile)


func _check_sound_matches(projectile: Projectile) -> void:
	var wanted: Dictionary[String, String] = {"bolt": "arrow", "hero-bolt": "crossbow", "fire-arrow": "fire_arrow", "boulder": "cannon",
		"fire-boulder": "cannon", "master-boulder": "cannon"}
	if LevelSounds.shot_sound(projectile.kind) != wanted[projectile.kind.id]:
		_check("Sound zum Geschoss %s" % projectile.kind.id, false)


func _follow_boulder(projectile: Projectile) -> void:
	if _boulder_start == INF:
		_boulder_start = projectile.node.position.y
	while is_instance_valid(projectile.node):
		_highest_boulder = maxf(_highest_boulder, projectile.node.position.y)
		await get_tree().process_frame
	_boulders_landed += 1


## A catapult's launch must leave fire, smoke and a squashed model behind.
func _on_tower_fired(shot: Towers.Shot) -> void:
	_fired[shot.tower] = _fired.get(shot.tower, 0) + 1
	if not shot.tower.current().blast:
		return
	var rest := shot.tower.model.scale
	await _frames(2)
	if not is_instance_valid(_level) or not is_instance_valid(shot.tower.model):
		return
	var particles := _level.find_children("*", "CPUParticles3D", false, false).size()
	if particles >= 3 and not shot.tower.model.scale.is_equal_approx(rest):
		_blasts += 1
		if _blasts == 1:
			await UiDriver.shot(get_tree(), "level-katapult")


func _on_finished(_run_id: int, _correct: int, _total: int, reason: LevelEnd.Reason) -> void:
	_ended = true
	_end_reason = reason


func _until_finished() -> void:
	while not _ended:
		_note_feedback()
		await get_tree().process_frame
	_note_feedback()


## Whether the banner [param headline] has shown by now: banners wait for each other (B-1812), so one that came during
## another may show up to a few seconds late.
func _banner_seen(headline: String) -> bool:
	var left := 9.0
	while not _banners.has(headline) and left > 0.0 and not _ended:
		left -= get_process_delta_time()
		await get_tree().process_frame
	return _banners.has(headline)


func _stop() -> void:
	await UiDriver.shot(get_tree(), "level-ende-%s" % LevelEnd.LOG_NAMES[_end_reason])
	_level.queue_free()
	_fake.queue_free()
	_level = null
	await _frames(3)


## Remembers every line the feedback label shows.
func _note_feedback() -> void:
	if not is_instance_valid(_level):
		return
	for text: String in UiDriver.texts(_level):
		if not _messages.has(text):
			_messages.append(text)
	var line := _level.controls.line()
	if line != "" and not _lines.has(line):
		_lines.append(line)


func _wait_for_book(other_than: WordBook = null) -> WordBook:
	while not _ended:
		_note_feedback()
		for book: WordBook in _level.words.all:
			if book != other_than and book.age < Balance.TOKEN_LIFETIME - 8.0:
				return book
		await get_tree().process_frame
	return null


## B-1047/B-1626: no sign on the field lies on another sign, on the HUD, on a button or on the hero. What must stay
## readable is measured here (the HUD's place, the buttons, the hero through the camera), not taken from the overlay's
## own list: a sign the overlay forgot to keep away would otherwise be forgotten by the check as well.
func _check_signs_apart(where: String) -> void:
	# What the last frame painted against what was planned for it (B-2100): read before plan() starts over.
	var drawn := 0
	var escaped := 0
	for sign: Overlay.TowerSign in (_level.get("_overlay") as Overlay).get("_tower_signs").values():
		drawn += sign.drawn.size()
		escaped += sign.escaped().size()
	_check("Schilder %s: nichts wird ausserhalb der geplanten Flaeche gemalt (%d von %d Flaechen)" % [where, escaped, drawn],
			escaped == 0 and drawn > 0)
	var screen := get_viewport().get_visible_rect().size
	var signs := (_level.get("_overlay") as Overlay).plan(screen).signs()
	var camera := _level.get("_camera") as Camera3D
	var hero := _level.hero
	var feet := camera.unproject_position(hero.position)
	var waist := camera.unproject_position(hero.position + Vector3(0, 1.4, 0))
	var head := camera.unproject_position(hero.position + Vector3(0, 3.4, 0))
	# The cores only, so the check never blames a sign for touching an edge: his body, his shots and carrying
	# strength below his feet, the words over his head.
	var kept: Array[Rect2] = [Overlay.HUD, Overlay.HUD_STORE, Overlay.HUD_PURSE, Rect2(waist.x - 12, waist.y, 24, feet.y - waist.y),
		Rect2(feet.x - 40, feet.y + 24, 80, 46)]
	for i: int in hero.carried.size():
		kept.append(Rect2(head - Vector2(20, 10 + 44 * i), Vector2(40, 20)))
	kept.append_array(_level.controls.shown_rects())
	var hits := 0
	for i: int in signs.size():
		for spot: Rect2 in kept:
			if signs[i].intersects(spot):
				hits += 1
		for j: int in range(i + 1, signs.size()):
			if signs[i].intersects(signs[j]):
				hits += 1
	_check("Schilder %s: keines liegt auf einem anderen, auf HUD, Knopf oder Held (%d Überdeckungen, %d Schilder, %d Flächen)"
			% [where, hits, signs.size(), kept.size()], hits == 0 and not signs.is_empty())


func _stand_at(spot: Vector2) -> void:
	_level.hero.ground = spot
	await _frames(2)
	_note_feedback()


## A spot near [param from] with [param length] of open ground to its right and above it.
func _free_run(from: Vector2, length: float) -> Vector2:
	var map := _level.get("_map") as MapInfo
	for ring: int in 12:
		for k: int in maxi(1, ring * 8):
			var at := from + Vector2.from_angle(TAU * k / maxf(1.0, ring * 8.0)) * ring
			# The whole field right of and above the spot: the walk goes right, then the joystick drags the hero up from
			# wherever the right walk ended, and both are timed, so how far each goes varies with the machine's load.
			var open := true
			for step: int in 9:
				for up: int in 9:
					open = open and map.walkable(at + Vector2(length * step / 8.0, -length * up / 8.0), Balance.HERO_RADIUS)
			if open:
				return at
	return from


## The nearest walkable point outside the store's circle, straight out from its centre through [param from].
func _outside_store(from: Vector2) -> Vector2:
	var store := _level.words.store
	var map := _level.get("_map") as MapInfo
	var out := (from - store.center).normalized()
	for k: int in 16:
		var at := store.center + out.rotated(TAU * k / 16.0) * (Balance.STORE_RADIUS + 1.0)
		if map.walkable(at, Balance.HERO_RADIUS):
			return at
	return from


func _book_of(token: TowerToken) -> WordBook:
	for book: WordBook in _level.words.all:
		if book.data == token:
			return book
	return null


## Shots a tower has fired in this level.
func _shot_count_of(tower: Tower) -> int:
	return _fired.get(tower, 0)


## Feeds a touch in viewport coordinates. Headless has no window, so the way through Input would scale the position
## by a window of size zero.
func _touch(event: InputEvent) -> void:
	get_viewport().push_input(event, true)


func _frames(count: int) -> void:
	for i: int in count:
		await get_tree().process_frame


## Waits game seconds (the run is sped up).
func _seconds(seconds: float) -> void:
	await get_tree().create_timer(seconds, false).timeout


func _unique(values: Array[String]) -> Array[String]:
	var seen: Array[String] = []
	for value: String in values:
		if not seen.has(value):
			seen.append(value)
	return seen


func _check(what: String, ok: bool) -> void:
	if not ok:
		_failed += 1
	Log.line("check %s: %s" % [what, "ok" if ok else "ABWEICHUNG"])


func _give_up() -> void:
	Log.line("check ABBRUCH: Zeit abgelaufen")
	get_tree().quit(1)
