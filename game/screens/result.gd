class_name ResultScreen
extends Page
## The result of a level. Without the server's answer nobody knows whether the level is won: the screen says so and
## offers the end call again (it is idempotent), instead of showing a won level as lost and never booking its coins.

## "Noch einmal": the same words on the same map.
signal again

## "Startseite" was pressed.
signal home

## "Ergebnis nochmal senden" was pressed.
signal resend

## Correct assignments of the level, as the client counted them.
var correct: int = 0

## All graded assignments of the level.
var total: int = 0

## The run's points, line by line.
var score: RunScore = RunScore.new()

## The last wave the run reached.
var wave: int = 0

## The highest level a tower reached.
var top_tower_level: int = 1

## The run beat the map's best score.
var record: bool = false

## The map's best score (this run included).
var best: int = 0

## Why the level ended.
var reason: LevelEnd.Reason = LevelEnd.Reason.GAVE_UP

## The server's answer to the end call.
var end: ApiResult

## The child's trophies before this run: a hero level reached with the run is announced.
var trophies_before: int = 0

## The server's game progress after the run (trophy path, game chest); null when it could not be read.
var progress: GameProgress


## Counts the points up; a tap anywhere shows the end value.
var _count := CountUp.new()

var _points_label: Label


func _ready() -> void:
	set_title(_headline())
	_count = CountUp.new(score.total())
	_points_label = add_text(_points_text(), 34)
	for line: RunScore.Line in score.lines():
		add_text("%s: %d  →  %d Punkte" % [line.label, line.count, line.points], 24)
	add_text("%d von %d Vokabeln richtig  ·  bester Turm Stufe %d" % [correct, total, top_tower_level], 24)
	if end.ok:
		_add_rewards()
		if end.data.has("trophies"):
			var level := HeroLevel.of(int(end.data.get("trophies", 0)))
			if level > HeroLevel.of(trophies_before):
				add_text("Dein Held steigt auf Stufe %d!" % level, 30).add_theme_color_override("font_color", UiKit.GOLD)
		_add_progress()
	else:
		add_action("Ergebnis nochmal senden", resend.emit)
	add_action("Noch einmal", again.emit)
	add_action("Startseite", home.emit)
	add_status()
	status.text = end.error


## What the run earned as chips (the same pills as the start screen), each with its symbol; a reason in words only
## where nothing was earned.
func _add_rewards() -> void:
	var row := HFlowContainer.new()
	row.add_theme_constant_override("h_separation", 14)
	row.add_theme_constant_override("v_separation", 10)
	var trophies := int(end.data.get("trophiesAwarded", 0))
	var coins := int(end.data.get("coinsAwarded", 0))
	var gems := int(end.data.get("gemsAwarded", 0))
	if trophies > 0:
		row.add_child(Chip.make(Icon.Kind.TROPHY, "+%d" % trophies, 34))
	if coins > 0:
		row.add_child(Chip.make(Icon.Kind.COIN, "+%d" % coins, 34))
	if gems > 0:
		row.add_child(Chip.make(Icon.Kind.GEM, "+%d" % gems, 34))
	if row.get_child_count() > 0:
		add_node(row)
	if coins > 0:
		add_text("Münzen heute %d/%d" % [int(end.data.get("coinsToday", 0)), int(end.data.get("dailyCoinCap", 0))], 22)
	else:
		add_text(_coins(), 24)
	if trophies == 0:
		add_text(_trophies(), 24)
	else:
		var lifetime := int(end.data.get("trophies", 0))
		add_text(("Trophäen-Stufe erreicht!  (Trophäen gesamt %d)" if gems > 0 else "Trophäen gesamt %d") % lifetime, 22)


## The two bars of what is still to win: the next trophy-path step and today's game chest.
func _add_progress() -> void:
	if progress == null or not progress.known:
		return
	if progress.trophy_note() != "":
		add_node(_bar_row(Icon.Kind.TROPHY, progress.trophy_note(), progress.trophy_fraction()))
	add_node(_bar_row(Icon.Kind.CHEST, progress.chest_note(), progress.chest_fraction()))


static func _bar_row(kind: Icon.Kind, text: String, fraction: float) -> VBoxContainer:
	var column := VBoxContainer.new()
	var head := HBoxContainer.new()
	head.add_theme_constant_override("separation", 8)
	head.add_child(Icon.make(kind, 30))
	head.add_child(UiKit.text_line(text, 24))
	column.add_child(head)
	var bar := ProgressBar.new()
	bar.show_percentage = false
	bar.custom_minimum_size = Vector2(0, 16)
	bar.max_value = 1.0
	bar.step = 0.001
	bar.value = fraction
	column.add_child(bar)
	return column


func _points_text() -> String:
	return "Welle %d  ·  %d Punkte  ·  %s" % [wave, _count.value(), _record_note()]


func _process(delta: float) -> void:
	if _count.done():
		return
	_count.advance(delta)
	_points_label.text = _points_text()


func _input(event: InputEvent) -> void:
	if _count.done():
		return
	if (event is InputEventScreenTouch or event is InputEventMouseButton) and event.is_pressed():
		_count.skip()
		_points_label.text = _points_text()


func _record_note() -> String:
	if record:
		return "NEUER REKORD!"
	# Says why a run with many points is no record: the points count only with enough words (B-1043).
	if not score.may_set_record():
		return "Rekord zählt ab %d Vokabeln" % Balance.RECORD_MIN_WORDS
	return "Rekord %d" % best


func _headline() -> String:
	if not end.ok:
		return "Ergebnis noch nicht gespeichert."
	if record:
		return "Neuer Rekord!"
	match reason:
		LevelEnd.Reason.TIME_UP:
			return "Spielzeit für heute ist um."
		LevelEnd.Reason.GAVE_UP:
			return "Spiel beendet."
	return "Die Burg ist gefallen."


## The run's trophies by the server's count, with the gems of a trophy-path step it reached.
func _trophies() -> String:
	var earned := int(end.data.get("trophiesAwarded", 0))
	var gems := int(end.data.get("gemsAwarded", 0))
	var line := "+%d Trophäen  (gesamt %d)" % [earned, int(end.data.get("trophies", 0))]
	if gems > 0:
		line += "  ·  Trophäen-Stufe erreicht: +%d Gem%s" % [gems, "" if gems == 1 else "s"]
	elif earned == 0:
		line = "Trophäen gibt es für richtige Vokabeln.  (gesamt %d)" % int(end.data.get("trophies", 0))
	return line


func _coins() -> String:
	var awarded := int(end.data.get("coinsAwarded", 0))
	var today := int(end.data.get("coinsToday", 0))
	var cap := int(end.data.get("dailyCoinCap", 0))
	if awarded > 0:
		return "+%d Münzen  (heute %d/%d)" % [awarded, today, cap]
	if end.data.get("won", false):
		return "Münzdeckel für heute erreicht (%d/%d)." % [today, cap]
	return "Münzen gibt es ab %d richtigen Vokabeln." % int(end.data.get("goal", 0))
