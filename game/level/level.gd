class_name Level
extends Node3D
## One level of "Vokabel-Türme" in 3D (B-853): skeletons walk fixed roads towards the castle, towers shoot them
## while they have ammo, a defeated skeleton drops a vocabulary book. The hero walks the map - larger than the
## screen, the camera keeps the hero in the centre - picks up a word and hands it to a tower; the server grades it.
## A correct word refills the tower, adds its value to the tower's level and gives it the next meaning; a wrong one
## is gone and costs the tower three shots. The run is endless: the skeletons come in waves that grow, small ones
## bring points and the bigger ones drop the words, and it ends when the castle falls, the day's play time is up or
## the player stops. The hero fights too, with his crossbow: the right thumb aims and lets go, three shots that refill
## one after the other and need no words, so a run with empty towers still has a way back; words he lays down stay
## where they are.
##
## The level only coordinates: each part is its own node of level.tscn (hero, enemies, towers, projectiles, word
## books, controls, overlay), the rules run here in one frame order, and everything worth a sound or an effect is
## emitted on [member events] afterwards.

## What the result screen shows of a finished run.
class Summary:
	extends RefCounted

	## The run's points.
	var score: RunScore = RunScore.new()

	## The last wave the run reached.
	var wave: int = 0

	## The highest level a tower reached.
	var top_tower_level: int = 1

	## The run beat the map's best score.
	var record: bool = false

	## The map's best score (this run included).
	var best: int = 0


## Emitted once when the level ends: run id, correct and total assignments, and why it ended.
signal finished(run_id: int, correct: int, total: int, reason: LevelEnd.Reason)

const CAMERA_OFFSET := Vector3(0, 15, 9.5)

## The hero's look is the one line to change for another figure (see [HeroLook]).
const HERO_LOOK: PackedScene = preload("res://heroes/knight_look.tscn")

## How often the towers' count is asked at the start of a level before the level goes on without it, and the wait
## between two tries.
const PROBE_ATTEMPTS: int = 3
const PROBE_RETRY_SECONDS: float = 2.0

## The level's events for sound and effects.
var events: GameEvents = GameEvents.new()

## The client's count of the run.
var tally: RunTally

## The run's points.
var score: RunScore = RunScore.new()

## The skeleton coins of the run (B-1042): they live and die with it and never reach the server.
var purse: RunPurse = RunPurse.new()

## The run beat the map's best score (known once the level is over).
var record: bool = false

## The tower the right thumb aims at with a word in hand: letting go hands the word over. Null otherwise.
var aim_tower: Tower

var _session: RunSession
var _def: LevelDef
var _map: MapInfo
var _stick: TouchStick = TouchStick.new()
var _aim: AimStick = AimStick.new()
var _give_tower: Tower
var _upgrade_tower: Tower
var _buy_tower: Tower
# Set while the tower menu is open (B-3602): the level stands still like in the pause, but the menu's own buttons work.
var _menu_tower: Tower
var _clock: float = 0.0
var _busy: bool = false
var _over: bool = false
var _paused: bool = false
var _breaches: int = 0
var _hero_level: int = 1
var _skin: HeroSkin = Catalog.SKINS[0]
var _server: TowerServer
var _writing: WritingMask

@onready var hero: Hero = %Hero
@onready var enemies: Enemies = %Enemies
@onready var towers: Towers = %Towers
@onready var projectiles: Projectiles = %Projectiles
@onready var words: WordBooks = %Words
@onready var controls: LevelControls = %Controls
@onready var sounds: LevelSounds = %Sounds
@onready var _world: Node3D = %World
@onready var _camera: Camera3D = %Camera
@onready var _overlay: Overlay = %Overlay
@onready var _feedback: LevelFeedback = %Feedback


## Wires the level to a run and a map; call before adding it to the tree. [param hero_level] is the hero's lasting
## level (see [HeroLevel]), [param skin] how he looks.
func setup(server: TowerServer, run: TowerRun, def: LevelDef, hero_level: int = 1, skin: HeroSkin = null) -> void:
	_session = RunSession.new(server, run)
	_server = server
	_def = def
	_hero_level = hero_level
	if skin != null:
		_skin = skin
	tally = RunTally.new(run.goal)


func _ready() -> void:
	Log.line("start Lauf %d Karte %s, Ziel %d, Held Stufe %d (%s)" % [_session.run.run_id, _def.title, _session.run.goal,
		_hero_level, _skin.title])
	_map = MapBuilder.build(_def, _world)
	towers.setup(_def, _map, Catalog.TOWER, _session.next_target, Catalog.CASTLE_TOWER)
	hero.setup(_map, HERO_LOOK.instantiate() as HeroLook, _def.player_start)
	hero.look.wear(_skin)
	enemies.setup(_def)
	words.setup(_def, _map, _session.run.tokens, _session.run.token_group)

	_camera.look_at_from_position(CAMERA_OFFSET, Vector3.ZERO)
	_camera.make_current()
	_follow_hero()

	_overlay.setup(_camera, words, enemies, towers, hero, tally, _stick, score, _aim, purse)
	controls.give_pressed.connect(_assign)
	controls.choice_given.connect(func(token: TowerToken) -> void: _give_to(_give_tower, token))
	controls.choice_dropped.connect(_lay_down)
	controls.upgrade_pressed.connect(_upgrade_from_menu)
	controls.tower_menu_pressed.connect(open_tower_menu)
	controls.tower_menu_closed.connect(close_tower_menu)
	controls.upgrade_bought.connect(buy_upgrade)
	controls.store_grow_pressed.connect(buy_store_place)
	controls.mode_pressed.connect(cycle_mode)
	controls.drop_pressed.connect(_lay_down)
	controls.pause_pressed.connect(toggle_pause)
	controls.give_up_pressed.connect(_end.bind(LevelEnd.Reason.GAVE_UP))
	controls.book_picked.connect(_pick_up)
	_session.time_up.connect(_on_time_up)
	_feedback.setup(events, self, controls, towers)
	sounds.setup(events)
	_probe_upgrades()


## Opens or closes the pause menu (pause button, Android back button). With the writing mask open, the back button
## leaves the writing round instead.
func toggle_pause() -> void:
	if _over:
		return
	if _menu_tower != null:
		close_tower_menu()
		return
	if _writing != null:
		_writing.cancel()
		return
	_paused = not _paused
	controls.show_pause(_paused)
	Log.line("pause" if _paused else "weiter")
	_stick.release()
	_aim.release()
	events.pause_changed.emit(_paused)


## Opens the tower menu of the tower within reach (B-3602) and returns whether it opened: the upgrades, the aim mode,
## "Verbessern" and laying a word down live there, not on the main screen. The level holds still like in the pause.
func open_tower_menu() -> bool:
	var tower := _menu_candidate()
	if tower == null or _over or _paused or _writing != null:
		return false
	_menu_tower = tower
	_paused = true
	_stick.release()
	_aim.release()
	_update_context()
	controls.open_tower_menu(true)
	controls.layout(get_viewport().get_visible_rect().size)
	Log.line("turmmenue Turm %d" % towers.slot_of(tower))
	events.pause_changed.emit(true)
	return true


## Closes the tower menu and lets the level go on.
func close_tower_menu() -> void:
	if _menu_tower == null:
		return
	_menu_tower = null
	controls.open_tower_menu(false)
	if _over:
		return
	_paused = false
	events.pause_changed.emit(false)


## "Verbessern" in the menu: the menu closes, the writing mask takes over.
func _upgrade_from_menu() -> void:
	var tower := _upgrade_tower
	close_tower_menu()
	open_upgrade(tower)


## The tower the menu would open for: the nearest one within reach, else one that has its words ready.
func _menu_candidate() -> Tower:
	var tower := _buy_tower_or_full()
	return tower if tower != null else _upgrade_tower


## Refreshes what the open menu shows after one of its buttons acted (the level does not update while it stands still).
func _refresh_menu() -> void:
	if _menu_tower != null:
		_update_context()
		controls.layout(get_viewport().get_visible_rect().size)


## Opens the writing mask that upgrades [param tower] (B-1159) and returns it, or null when it cannot open now (the
## castle, the level over or paused, a word with the server, a mask already open). The level holds still like in the
## pause - no skeleton moves and no heartbeat goes out, so the server counts no writing time - until the mask closes.
func open_upgrade(tower: Tower) -> WritingMask:
	var slot := towers.slot_of(tower)
	if slot < 0 or _over or _paused or _busy or _writing != null:
		return null
	_paused = true
	_stick.release()
	_aim.release()
	events.pause_changed.emit(true)
	_writing = WritingMask.new()
	_writing.closed.connect(_on_upgrade_closed.bind(tower))
	controls.get_parent().add_child(_writing)
	var language := _session.run.tokens[0].speech_lang if not _session.run.tokens.is_empty() else ""
	Log.line("verbessern Turm %d" % slot)
	_writing.open(_server, _session.run.run_id, slot, language)
	return _writing


## The mask closed: the tower takes the server's count, and a passed round lifts it to the level the server says.
func _on_upgrade_closed(succeeded: bool, state: Dictionary, tower: Tower) -> void:
	_writing = null
	Log.line("verbessern Turm %d %s, Stufe %d" % [towers.slot_of(tower), "geschafft" if succeeded else "nicht geschafft",
		int(state.get("level", 0))])
	if not state.is_empty():
		tower.level.count_from(state)
	if succeeded and tower.level.upgraded(int(state.get("level", tower.level.level))):
		score.tower_level(tower.level.level)
		var ranked := towers.promote(tower)
		if ranked:
			Log.line("turm Rang %s" % tower.current().title)
		events.tower_upgraded.emit(tower, ranked)
	if _over:
		return
	_paused = false
	events.pause_changed.emit(false)


## Towers rise by writing (B-1159) when the server keeps their words; against a server without tower upgrades (an
## older one, which answers "not found") the run grows them by words and kills as before. A server that is only out of
## reach is no older server: switching then would let towers grow by kills past the level the server counts, and a passed
## writing round would lift nothing. The castle always grows as before.
func _probe_upgrades() -> void:
	for tower: Tower in towers.all:
		tower.level.by_writing = tower != towers.castle
	var counted: ApiResult
	for attempt: int in PROBE_ATTEMPTS:
		@warning_ignore("redundant_await")
		counted = await _server.towers(_session.run.run_id)
		if not is_inside_tree():
			return
		if counted.ok or counted.not_found:
			break
		# Out of reach is not "does not know it": the towers stay with writing, and the count is asked again.
		Log.line("turm-verbessern: Zählung nicht erreichbar (%s), Versuch %d" % [counted.error, attempt + 1])
		await get_tree().create_timer(PROBE_RETRY_SECONDS).timeout
		if not is_inside_tree():
			return
	if counted.not_found:
		Log.line("turm-verbessern: Server kennt es nicht (%s), Türme wachsen wie bisher" % counted.error)
		for tower: Tower in towers.all:
			tower.level.by_writing = false
		return
	if not counted.ok:
		# Every assignment's answer carries its tower's count, so the towers catch up with their next word.
		return
	for item: Variant in counted.data.get("items", []):
		var place := item as Dictionary
		var slot := int(place.get("slot", -1))
		if slot >= 0 and slot < towers.all.size() and towers.all[slot] != towers.castle:
			towers.all[slot].level.count_from(place)


func _input(event: InputEvent) -> void:
	if _paused or _over:
		return
	var width := get_viewport().get_visible_rect().size.x
	var walking := _stick.handle(event, width, controls.covers)
	var turned_away := _aim.handle(event, width, controls.covers)
	# A thumb the aim stick turns away is invisible to the child (no ring, no shot), so the log names every one
	# (B-1620); the left half is no news while the walking stick took the finger.
	var touch_down := event as InputEventScreenTouch
	if turned_away != "" and not (turned_away == "Zone" and (walking or controls.covers(touch_down.position))):
		Log.line("zielstick Finger %d bei %d,%d: %s" % [touch_down.index, roundi(touch_down.position.x), roundi(touch_down.position.y),
				turned_away])
	# Space fires at the nearest skeleton: the desktop fallback for a tap of the right thumb.
	var key := event as InputEventKey
	if key != null and key.pressed and not key.echo and key.keycode == KEY_SPACE:
		shoot(Vector2.ZERO)


func _process(delta: float) -> void:
	_clock += delta
	_overlay.clock = _clock
	_overlay.chosen = aim_tower if aim_tower != null else _give_tower
	_overlay.giving = aim_tower
	if _paused:
		controls.layout(get_viewport().get_visible_rect().size)
		_overlay.queue_redraw()
		return
	if not _over:
		tally.elapsed += delta
		_session.tick(delta)
		_move_hero(delta)
		_spawn_enemies(delta)
		_move_enemies(delta)
		_shoot_towers(delta)
		_shoot_hero(delta)
		_update_context()
	_move_projectiles(delta)
	words.animate(delta, _clock, _over)
	controls.layout(get_viewport().get_visible_rect().size)
	_overlay.buttons = controls.shown_rects()
	_overlay.chosen = aim_tower if aim_tower != null else _give_tower
	_overlay.giving = aim_tower
	_overlay.queue_redraw()


func _move_hero(dt: float) -> void:
	# Keyboard arrows as a desktop fallback for the left thumb. Screen up is world -Z (the camera looks north).
	var keys := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")
	hero.aiming = _aim.vector if _aim.aiming() else Vector2.ZERO
	aim_tower = aimed_tower(hero.aiming)
	hero.move(dt, _stick.vector if _stick.vector != Vector2.ZERO else keys, _clock)
	_follow_hero()


## The camera keeps the hero in the centre: the map moves, the hero stays.
func _follow_hero() -> void:
	_camera.position = hero.position + Vector3(0, 0.8, 0) + CAMERA_OFFSET


func _spawn_enemies(dt: float) -> void:
	var enemy := enemies.spawn(dt)
	var cleared := enemies.waves.take_cleared()
	if cleared > 0:
		# Only a wave that never reached the castle repairs it.
		var flawless := _breaches == 0
		if flawless:
			tally.repair(Balance.WAVE_REPAIR)
		_breaches = 0
		var bonus := score.wave(cleared)
		Log.line("welle %d %s, Punkte %d" % [cleared, "geschafft" if flawless else "überstanden", score.total()])
		hero.look.play(HeroLook.Action.CHEER)
		events.wave_cleared.emit(cleared, bonus, flawless)
	var started := enemies.waves.take_started()
	if started > 0:
		events.wave_started.emit(started)
	if enemy != null:
		events.enemy_spawned.emit(enemy)


func _move_enemies(dt: float) -> void:
	for mended: Enemy in enemies.heal(dt):
		events.enemy_healed.emit(mended)
	for i: int in enemies.move(dt):
		_breaches += 1
		events.castle_hit.emit(Geo.to3(_def.castle(), 2.5))
		if tally.castle_hit():
			_end(LevelEnd.Reason.CASTLE_FALLEN)


func _shoot_towers(dt: float) -> void:
	for shot: Towers.Shot in towers.shoot(dt, enemies, projectiles, enemies.waves.wave):
		events.shot_fired.emit(shot.projectile)
		events.tower_fired.emit(shot)


## Plan B: the hero's crossbow. The quiver refills by itself; every shot the right thumb let go since the last frame
## goes out, as long as a charge is ready - a released shot with nothing loaded is simply lost, like in Brawl Stars.
func _shoot_hero(dt: float) -> void:
	hero.quiver.tick(dt, HeroLevel.reload_time(_hero_level))
	for direction: Vector2 in _aim.take_released():
		var tower := aimed_tower(direction)
		if tower != null:
			_give_to(tower)
		else:
			shoot(direction)


## The asking tower the aim line along [param direction] runs into while the hero carries a word, or null: no word,
## the server still grading the last one, no aim or no tower in line. Skeletons in between do not stop the throw.
## With more than one word in hand nothing is thrown (B-1623 decision 5): he walks to the tower and picks the word there.
func aimed_tower(direction: Vector2) -> Tower:
	if hero.carried.size() != 1 or _busy or _over or direction == Vector2.ZERO:
		return null
	var asking: Array[Tower] = []
	var spots := PackedVector2Array()
	for tower: Tower in towers.all:
		if tower.target != null:
			asking.append(tower)
			spots.append(tower.pos)
	var hit := AimLine.tower_hit(hero.ground, direction, spots, Balance.HERO_SHOT_RANGE, Balance.GIVE_AIM_RADIUS)
	return asking[hit] if hit >= 0 else null


## Fires one bolt of the hero's crossbow along [param direction] (ground plane: x east, y south), or at the nearest
## skeleton within range for a zero direction (a tap). Returns the bolt, or null when no charge was ready or a tap
## found nobody to aim at.
func shoot(direction: Vector2) -> Projectile:
	if _over or _paused or not hero.quiver.ready():
		return null
	var aim := direction
	var aimed := aim.length() >= 0.01
	if not aimed:
		var target := enemies.nearest(hero.ground, Balance.HERO_SHOT_RANGE)
		if target == null:
			return null
		aim = target.ground() - hero.ground
	hero.quiver.use(HeroLevel.reload_time(_hero_level))
	hero.face(aim)
	var bolt := projectiles.fire_aimed(Catalog.HERO_BOLT, Projectile.Shooter.HERO, hero.position + Vector3(0, 1.2, 0),
			aim, Balance.HERO_SHOT_RANGE)
	bolt.aimed = aimed
	bolt.damage = HeroShot.damage(aimed, 0.0, _hero_level)
	tally.hero_shot()
	hero.look.play(HeroLook.Action.SHOOT)
	events.shot_fired.emit(bolt)
	return bolt


func _move_projectiles(dt: float) -> void:
	for hit: Projectiles.Hit in projectiles.move(dt, enemies.all):
		var projectile := hit.projectile
		# A bolt's damage depends on how far it flew (a long aimed shot counts most).
		if projectile.from == Projectile.Shooter.HERO:
			projectile.damage = HeroShot.damage(projectile.aimed, projectile.flown, _hero_level)
		events.projectile_hit.emit(projectile, hit.at)
		_on_hit(projectile.target, projectile.damage, projectile.from, projectile.tower)
		# The master catapult's fire burns everyone around the target a little.
		if projectile.kind.splash > 0.0:
			var at := Vector2(hit.at.x, hit.at.z)
			for other: Enemy in enemies.all.duplicate():
				if other != projectile.target and other.ground().distance_to(at) <= projectile.kind.splash:
					_on_hit(other, 1, projectile.from, projectile.tower)


## A hit by a tower's projectile or the hero's bolt: armour takes its share, and a kill brings its points and its words - and
## counts for the tower that fired. An enemy that fell earlier in the same frame takes nothing more: a second hit
## must not kill twice.
func _on_hit(enemy: Enemy, damage: int, by: Projectile.Shooter, tower: Tower = null) -> void:
	# Once the level is over the score is final (it went into the record): arrows still in flight only fizzle.
	if _over or enemy.dying or not is_instance_valid(enemy.node):
		return
	enemy.hp -= EnemyRules.damage_taken(damage, enemy.kind.armor)
	if enemy.hp > 0:
		return
	Enemies.defeat(enemy)
	if by == Projectile.Shooter.HERO:
		tally.hero_kill()
		# Only his own kills lift his carrying strength (B-1623 decision 2), by what the enemy is worth.
		if hero.strength.add(enemy.kind.points):
			Log.line("tragkraft %d bei %d Punkten" % [hero.strength.words(), hero.strength.points])
			events.carry_grew.emit(hero.strength.words())
	if tower != null:
		var leveled := tower.level.kill()
		var ranked := _grow(tower, leveled)
		if leveled or ranked:
			events.tower_grew.emit(tower, leveled, ranked)
	score.kill(enemy.kind)
	_earn_coins(RunPurse.kill_coins(enemy.kind))
	events.enemy_defeated.emit(enemy, by)
	# Small enemies bring points only; the bigger ones carry the words - from the groups the towers ask for. A full
	# field gets golden sparks instead, so the player is never buried under words.
	var fell := enemies.path_point(enemy)
	for i: int in enemy.kind.drops:
		if words.loose() >= Balance.MAX_LOOSE_WORDS:
			score.spark()
			events.sparks_dropped.emit(Geo.to3(fell.pos, 0.8))
			continue
		var book := words.drop_beside(fell.pos, fell.dir, asking_groups(), asking_targets())
		if book != null:
			events.word_appeared.emit(book)
		else:
			# Every word of the run is out on the field or in the store: sparks, so a carrier is never worth nothing.
			score.spark()
			events.sparks_dropped.emit(Geo.to3(fell.pos, 0.8))


## The meanings (tower ids) the towers ask for right now.
func asking_targets() -> Array[String]:
	var ids: Array[String] = []
	for tower: Tower in towers.all:
		if tower.target != null:
			ids.append(tower.target.tower_id)
	return ids


## The token groups of the meanings the towers ask for right now; empty when the server named no groups.
func asking_groups() -> Array[int]:
	var groups: Array[int] = []
	for tower: Tower in towers.all:
		if tower.target != null and tower.target.group >= 0 and not groups.has(tower.target.group):
			groups.append(tower.target.group)
	return groups


func _update_context() -> void:
	# Every book within reach is offered on the right, nearest first.
	controls.show_nearby(words.near(hero.ground, Balance.PICKUP_RADIUS, 5))
	# The give button stays up as long as the hero carries a word next to a tower that still asks for one. With one
	# word in hand it is the one button as ever; with more the same choice of words serves giving and laying down
	# (B-1623 decisions 5 and 7).
	var carrying: Array[TowerToken] = []
	if not _busy:
		carrying = hero.carried
	_give_tower = towers.nearest_asking(hero.ground, Balance.TOWER_REACH) if not carrying.is_empty() else null
	var storing := words.can_store(hero.ground)
	if carrying.size() == 1:
		controls.show_carry(carrying[0].word if _give_tower != null else "", carrying[0].word, storing, _menu_candidate() != null)
		controls.show_choice([], false, storing)
	else:
		controls.show_carry("", "", storing)
		controls.show_choice(carrying, _give_tower != null, storing)
	# "Verbessern" beside a tower that has its words, whether or not the hero carries one.
	_upgrade_tower = null if _busy else towers.nearest_ready(hero.ground, Balance.TOWER_REACH)
	controls.show_upgrade(_upgrade_tower != null)
	controls.show_tower_button(_menu_candidate() != null and _menu_tower == null)
	# The shop beside a tower that can still take an upgrade; a purchase is refused while the server grades a word, but the
	# list stays, so it does not flicker with every graded word.
	_buy_tower = towers.nearest_buyable(hero.ground, Balance.TOWER_REACH)
	controls.show_shop(_buy_tower, purse)
	controls.show_mode(_buy_tower_or_full())
	controls.show_store_grow(_in_store() and words.store.can_grow(), purse.can_afford(Balance.STORE_PLACE_PRICE))


func _pick_up(book: WordBook) -> void:
	# Not while a word is with the server: the answer books the word in the hand, and that must still be the graded one.
	if _over or _busy or not words.take(book):
		return
	# Full hands (B-822, B-1623 decision 4): picking another word puts the oldest one down here.
	if hero.full():
		var oldest := hero.first()
		hero.take_out(oldest)
		events.word_appeared.emit(words.put_down(oldest, hero.ground))
	hero.carry(book.data)
	hero.look.play(HeroLook.Action.PICK_UP)
	events.word_picked_up.emit(book.data)
	controls.refresh_nearby()


## Sorting words: a carried word goes down next to the hero for later - into the store when he stands in it (it
## stays there), otherwise beside him. [param token] is the word chosen from several; with one in hand it is that one.
func _lay_down(token: TowerToken = null) -> void:
	if token == null:
		token = hero.first()
	if _over or _busy or token == null or not hero.carried.has(token):
		return
	var book := words.put_down(token, hero.ground)
	events.word_appeared.emit(book)
	Log.line("%s '%s'" % ["eingelagert" if book.keep == WordBook.Keep.STORED else "abgelegt", token.word])
	hero.take_out(token)
	hero.look.play(HeroLook.Action.LAY_DOWN)
	events.word_laid_down.emit(token)
	controls.refresh_nearby()
	_refresh_menu()


func _assign() -> void:
	_give_to(_give_tower)


## Hands a carried word to [param tower] - by the give button beside it, thrown along the aim line, or chosen from
## several in hand ([param token]) - and lets the server grade it. The answer books exactly this word; the others stay.
func _give_to(tower: Tower, token: TowerToken = null) -> void:
	if token == null:
		token = hero.first()
	if _busy or _over or tower == null or tower.target == null or token == null or not hero.carried.has(token):
		return
	var target := tower.target
	_busy = true
	controls.hide_give()
	hero.face(tower.pos - hero.ground)
	hero.look.play(HeroLook.Action.GIVE)
	events.word_given.emit(tower, token)
	var result := await _session.assign(token, target, towers.slot_of(tower))
	_busy = false
	if not is_inside_tree():
		return
	if not result.ok:
		events.server_message.emit(result.error)
		if result.run_closed:
			_end(LevelEnd.Reason.TIME_UP)
		return
	var graded := GameEvents.Assignment.new()
	graded.tower = tower
	graded.word = token
	graded.target = target
	graded.correct = result.data.get("correct", false)
	graded.expected = str(result.data.get("expected", ""))
	tally.assigned(graded.correct)
	hero.take_out(token)
	Log.line("assign '%s' -> '%s': %s" % [token.word, target.prompt,
		"richtig" if graded.correct else "falsch, erwartet " + graded.expected])
	if graded.correct:
		words.pool.consume(token.token_id, target.tower_id)
		graded.value = target.value
		tower.ammo.refill(target.value)
		graded.leveled = tower.level.add(target.value)
		var counted: Variant = result.data.get("tower")
		if counted is Dictionary:
			tower.level.count_from(counted)
		score.word(target.value)
		_earn_coins(Balance.WORD_COINS)
		graded.ranked_up = _grow(tower, graded.leveled)
		tower.target = _session.next_target()
	else:
		# The word is gone from the hand; it goes back into the pool and drops again later. A tower loses shots, the
		# castle - which has shots without end - a piece of its way to the next level.
		words.pool.give_back(token.token_id)
		if tower.ammo.unlimited:
			graded.lost = tower.level.lose(target.value)
		else:
			tower.ammo.penalize()
	hero.look.play(HeroLook.Action.CORRECT if graded.correct else HeroLook.Action.WRONG)
	events.word_assigned.emit(graded)


## Buys [param option] for the tower the hero stands at with the run's skeleton coins (B-1042); returns whether it
## went through. Refused out of reach of a tower, with the level over or paused, and by [UpgradeShop] - the same rules the
## buttons show.
func buy_upgrade(option: TowerUpgrade) -> bool:
	var tower := _buy_tower
	if tower == null or _over or (_paused and _menu_tower == null) or _busy:
		return false
	if UpgradeShop.buy(tower.bought, option, purse) != UpgradeShop.Refusal.NONE:
		return false
	towers.show_reach(tower)
	Log.line("ausbau Turm %d %s, Münzen %d" % [towers.slot_of(tower), option.id, purse.coins])
	events.tower_bought.emit(tower, option)
	_refresh_menu()
	return true


## The nearest tower within reach for the aim-mode button - any tower but the castle, whether or not it can still buy.
func _buy_tower_or_full() -> Tower:
	var nearest: Tower = null
	var best := INF
	for tower: Tower in towers.all:
		var distance := tower.pos.distance_to(hero.ground)
		if tower != towers.castle and distance <= Balance.TOWER_REACH and distance < best:
			nearest = tower
			best = distance
	return nearest


## Sets the next aim mode on the tower the hero stands at (B-953); returns whether one was there.
func cycle_mode() -> bool:
	var tower := _buy_tower_or_full()
	if tower == null or _over or (_paused and _menu_tower == null):
		return false
	tower.mode = TargetMode.next(tower.mode)
	Log.line("ziel Turm %d %s" % [towers.slot_of(tower), TargetMode.TITLES[tower.mode]])
	_refresh_menu()
	return true


## Whether the hero stands inside the store's circle.
func _in_store() -> bool:
	return hero.ground.distance_to(words.store.center) <= Balance.STORE_RADIUS


## Buys one more place for the store with the run's skeleton coins (B-1624) while the hero stands in it; returns whether
## it went through. Refused at the top size, out of the store, with the level over or paused, and with a light purse.
func buy_store_place() -> bool:
	if _over or _paused or _busy or not _in_store() or not words.store.can_grow():
		return false
	if not purse.spend(Balance.STORE_PLACE_PRICE):
		return false
	words.grow_store()
	Log.line("lager ausgebaut auf %d Plätze, Münzen %d" % [words.store.places, purse.coins])
	events.store_grown.emit(words.store.places)
	return true


## Puts skeleton coins into the run's purse (B-1042) and tells the screen.
func _earn_coins(amount: int) -> void:
	events.coins_earned.emit(purse.earn(amount))


## Books a tower's new level and lifts it to the rank it reached; returns whether the rank rose.
func _grow(tower: Tower, leveled: bool) -> bool:
	if leveled:
		score.tower_level(tower.level.level)
		Log.line("turm Stufe %d" % tower.level.level)
	if not towers.promote(tower):
		return false
	Log.line("turm Rang %s" % tower.current().title)
	return true


## The run for the result screen.
func summary() -> Summary:
	var result := Summary.new()
	result.score = score
	result.wave = enemies.waves.wave
	for tower: Tower in towers.all:
		result.top_tower_level = maxi(result.top_tower_level, tower.level.level)
	result.record = record
	result.best = Records.best(Settings.child(), _def.title)
	return result


func _on_time_up() -> void:
	events.time_up.emit()
	_end(LevelEnd.Reason.TIME_UP)


## The server pays by its own count of solved towers; the client only says the run is over and keeps the score.
func _end(reason: LevelEnd.Reason) -> void:
	if _over:
		return
	_over = true
	_paused = false
	controls.close()
	record = score.may_set_record() and Records.submit(Settings.child(), _def.title, score.total())
	hero.look.play(HeroLook.Action.DEFEAT if reason == LevelEnd.Reason.CASTLE_FALLEN else HeroLook.Action.VICTORY)
	Log.line("%s, Welle %d, Punkte %d" % [tally.summary(LevelEnd.LOG_NAMES[reason]), enemies.waves.wave, score.total()])
	events.level_ended.emit(reason, record)
	# A short moment to see the hero cheer (or fall) before the result screen.
	await get_tree().create_timer(0.3 if reason == LevelEnd.Reason.GAVE_UP else 1.6).timeout
	finished.emit(_session.run.run_id, tally.correct, tally.total, reason)
