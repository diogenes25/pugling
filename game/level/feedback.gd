class_name LevelFeedback
extends Node
## The level's visible reactions to its [GameEvents]: spark bursts in the scene and the feedback line on screen. It
## only listens; [LevelSounds] hangs onto the same events the same way.

const SPARK := Color(1.0, 0.95, 0.8)
const GOOD := Color(0.4, 1.0, 0.5)
const BAD := Color(1.0, 0.25, 0.2)

var _scene: Node3D
var _controls: LevelControls
var _towers: Towers


## Connects the reactions: [param scene] holds the bursts, [param controls] shows the feedback line and the
## banners, [param towers] cheer along when a wave is cleared.
func setup(events: GameEvents, scene: Node3D, controls: LevelControls, towers: Towers) -> void:
	_scene = scene
	_towers = towers
	_controls = controls
	events.projectile_hit.connect(_on_projectile_hit)
	events.word_given.connect(_on_word_given)
	events.tower_fired.connect(_on_tower_fired)
	events.tower_grew.connect(_on_tower_grew)
	events.tower_upgraded.connect(_on_tower_upgraded)
	events.tower_bought.connect(_on_tower_bought)
	events.store_grown.connect(func(places: int) -> void: _controls.say("Das Lager hat jetzt %d Plätze!" % places, UiKit.GOLD))
	events.word_appeared.connect(_on_word_appeared)
	events.sparks_dropped.connect(_on_sparks_dropped)
	events.castle_hit.connect(_on_castle_hit)
	events.enemy_healed.connect(_on_enemy_healed)
	events.word_assigned.connect(_on_word_assigned)
	events.server_message.connect(_on_server_message)
	events.time_up.connect(_on_time_up)
	events.wave_started.connect(_on_wave_started)
	events.wave_cleared.connect(_on_wave_cleared)
	events.carry_grew.connect(_on_carry_grew)
	events.level_ended.connect(_on_level_ended)


## The word flies from the hero to the tower - from beside it (give button) or across the field (thrown by aiming).
func _on_word_given(tower: Tower, _token: TowerToken) -> void:
	var hero := (_scene as Level).hero
	Fx.fly(_scene, Models.character("spellbook_closed.gltf"), hero.position + Vector3(0, 2.5, 0), Geo.to3(tower.pos, 3.0), 0.35)


func _on_projectile_hit(projectile: Projectile, at: Vector3) -> void:
	if projectile.from == Projectile.Shooter.HERO:
		# The hero sees what his bolt took: gold and bigger for a long shot, so aiming from afar feels worth it.
		var long := HeroShot.long_shot(projectile.aimed, projectile.flown)
		Fx.number(_scene, at + Vector3(0, 0.6, 0), ("-%d!" if long else "-%d") % projectile.damage,
				UiKit.GOLD if long else Color.WHITE, 1.4 if long else 1.0)
	var kind := projectile.kind
	if kind.arc > 0.0:
		Fx.burst(_scene, at, kind.color.lightened(0.3), 22, 0.7)
	else:
		Fx.burst(_scene, at, SPARK, 10, 0.4)


func _on_tower_fired(shot: Towers.Shot) -> void:
	var tower := shot.tower
	if tower.weapon is Cannon:
		Fx.muzzle_blast(_scene, tower.weapon.muzzle(), tower.weapon.forward())
		return
	if not tower.current().blast:
		return
	Fx.blast(_scene, Geo.to3(tower.pos, tower.current().muzzle_height))
	Fx.recoil(tower.model)


func _on_word_appeared(book: WordBook) -> void:
	Fx.burst(_scene, Geo.to3(book.pos, 0.8), UiKit.GOLD, 14, 0.5)


func _on_sparks_dropped(at: Vector3) -> void:
	Fx.burst(_scene, at, UiKit.GOLD, 36, 0.9)


func _on_enemy_healed(enemy: Enemy) -> void:
	Fx.burst(_scene, enemy.node.position + Vector3(0, 1.2, 0), Color(0.75, 0.4, 1.0), 8, 0.4)


func _on_castle_hit(at: Vector3) -> void:
	Fx.burst(_scene, at, Color(1, 0.3, 0.2), 30)
	_controls.say("Ein Skelett hat die Burg erreicht!", Color.SALMON)


func _on_word_assigned(graded: GameEvents.Assignment) -> void:
	Fx.burst(_scene, Geo.to3(graded.tower.pos, 3.2), GOOD if graded.correct else BAD, 40)
	if graded.correct:
		# The check and the word stand above the tower while the voice reads it ([LevelSounds]).
		Fx.check(_scene, Geo.to3(graded.tower.pos, 6.4), GOOD)
		Fx.number(_scene, Geo.to3(graded.tower.pos, 4.6), VoicePick.spoken_text(graded.word.word), GOOD, 1.2)
	if not graded.correct and graded.tower.ammo.unlimited:
		_controls.say("Falsch – „%s“ heißt „%s“  −%d Kraft" % [graded.target.prompt, graded.expected, graded.lost], Color.SALMON)
	elif not graded.correct:
		_controls.say("Falsch – „%s“ heißt „%s“  −%d Schuss" % [graded.target.prompt, graded.expected, Balance.WRONG_PENALTY], Color.SALMON)
	elif graded.ranked_up:
		_rank_up(graded.tower)
	elif graded.leveled:
		Fx.burst(_scene, Geo.to3(graded.tower.pos, 4.4), UiKit.GOLD, 70, 1.4)
		_controls.say("Turm steigt auf Stufe %d!  +%d Schaden" % [graded.tower.level.level, graded.tower.level.damage_bonus()], UiKit.GOLD)
	elif graded.tower.level.by_writing:
		_controls.say(word_line(graded.word.word, graded.target.prompt, TowerAmmo.refill_size(graded.value), graded.tower.level),
				UiKit.GOLD if graded.tower.level.upgrade_ready else Color.LIGHT_GREEN)
	else:
		_controls.say("Richtig! „%s“ = „%s“  +%d Schuss  +%d Kraft" % [graded.word.word, graded.target.prompt, TowerAmmo.refill_size(graded.value), graded.value], Color.LIGHT_GREEN)


## The line for a correct word at a tower that rises by writing: the shots it brought and the tower's way to its next
## writing round - or that the round can start now.
static func word_line(word: String, prompt: String, shots: int, level: TowerLevel) -> String:
	return "Richtig! „%s“ = „%s“  +%d Schuss  ·  %s" % [word, prompt, shots, level.upgrade_note()]


func _on_tower_upgraded(tower: Tower, ranked_up: bool) -> void:
	if ranked_up:
		_rank_up(tower)
		return
	Fx.burst(_scene, Geo.to3(tower.pos, 4.4), UiKit.GOLD, 70, 1.4)
	_controls.say("Turm steigt auf Stufe %d!  +%d Schaden" % [tower.level.level, tower.level.damage_bonus()], UiKit.GOLD)


## A bought upgrade: gold sparks over the tower and its news on the feedback line.
func _on_tower_bought(tower: Tower, option: TowerUpgrade) -> void:
	Fx.burst(_scene, Geo.to3(tower.pos, 4.0), UiKit.GOLD, 50, 1.2)
	_controls.say(option.news, UiKit.GOLD)


func _on_tower_grew(tower: Tower, leveled: bool, ranked_up: bool) -> void:
	if ranked_up:
		_rank_up(tower)
	elif leveled:
		Fx.burst(_scene, Geo.to3(tower.pos, 4.4), UiKit.GOLD, 40, 1.0)


## A tower reached its next rank: dust and gold where the new model stands, the rank as a banner.
func _rank_up(tower: Tower) -> void:
	var rank := tower.current()
	Fx.burst(_scene, Geo.to3(tower.pos, 1.0), Color(0.6, 0.5, 0.4), 60, 1.6)
	Fx.burst(_scene, Geo.to3(tower.pos, 4.4), UiKit.GOLD, 90, 1.6)
	# Only the banner: its note is the news, and a feedback line with the same words would say it twice (B-1812).
	_controls.announce("%s!" % rank.title, rank.news, UiKit.GOLD)


## The hero's kills let him carry one word more: a banner (and the level-up sound, see Sounds).
func _on_carry_grew(words: int) -> void:
	# Banners wait for each other (B-1812), so the wave's banner no longer wipes this one away and a feedback line is not needed.
	_controls.announce("Tragkraft %d!" % words, "Du kannst jetzt %d Wörter tragen." % words, UiKit.GOLD)


func _on_wave_started(number: int) -> void:
	_controls.announce("Welle %d" % number, wave_note(number, Settings.runs()), Color.WHITE)


## The line under a wave's banner: a new kind of enemy is introduced once, in the wave that first brings it.
## The first runs of a device say in waves 1 and 2 what the towers need (B-1050); [param runs_played] counts the runs
## started before this one.
static func wave_note(number: int, runs_played: int = Balance.INTRO_RUNS) -> String:
	if runs_played < Balance.INTRO_RUNS:
		match number:
			1:
				return "Türme brauchen Wörter: Hebe eins auf und gib es einem Turm!"
			2:
				return "Ein leerer Turm schießt nicht mehr – bring ihm neue Wörter!"
	if number % Balance.BOSS_EVERY == 0:
		return "Boss-Welle!"
	match number:
		Balance.RUNNER_FROM:
			return "Neu: flinke Läufer!"
		Balance.SHIELD_FROM:
			return "Neu: Schildträger – nur starke Türme brechen den Schild!"
		Balance.HEALER_FROM:
			return "Neu: ein Heiler – triff ihn zuerst!"
	return "Die Skelette kommen!"


func _on_wave_cleared(number: int, bonus: int, flawless: bool) -> void:
	if flawless:
		_controls.announce("Welle %d geschafft!" % number, "+%d Punkte  ·  Burg repariert" % bonus, UiKit.GOLD)
	else:
		_controls.announce("Welle %d überstanden" % number, "+%d Punkte" % bonus, Color.WHITE)
	for tower: Tower in _towers.all:
		Fx.burst(_scene, Geo.to3(tower.pos, 4.2), UiKit.GOLD, 24, 0.9)


func _on_level_ended(_reason: LevelEnd.Reason, record: bool) -> void:
	if record:
		_controls.announce("Neuer Rekord!", "", UiKit.GOLD, true)


func _on_server_message(text: String) -> void:
	_controls.say(text, Color.ORANGE)


func _on_time_up() -> void:
	_controls.say("Die Spielzeit für heute ist um.", Color.ORANGE)
