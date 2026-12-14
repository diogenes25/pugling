class_name Overlay
extends Control
## Draws everything that has to stay readable on a phone flat over the 3D scene: the words on the books, the
## skeletons' health bars, the tower panels with meaning and ammo, the badges pointing to towers off screen, the HUD,
## the joystick, and the aim stick with the hero's shots and his aim line. It only reads the game state; the level asks for a redraw every frame.

const FULL_AMMO_BAR: int = 20
## The sign above a tower that has the words for a writing round (B-1159): "Verbesserung möglich".
const UPGRADE_SIGN := "▲ Verbessern"

## How far the arrow of an off-screen tower's badge reaches beyond the badge's centre.
const ARROW_TIP: float = 46.0
const RANK_COLORS: Array[Color] = [Color(0.08, 0.1, 0.2, 0.82), Color(0.22, 0.27, 0.36, 0.88),
	Color(0.45, 0.18, 0.05, 0.88), Color(0.6, 0.1, 0.05, 0.92)]
const INK := Color(0.2, 0.12, 0.0)
const SHOT_READY := Color(1.0, 0.65, 0.2)
## The HUD in the top left corner and the store's line below it.
const HUD := Rect2(16, 14, 520, 64)
const HUD_STORE := Rect2(16, 86, 150, 40)
## The run's skeleton coins, beside the store's line (B-1042).
const HUD_PURSE := Rect2(174, 86, 250, 40)
## How tall the hero stands on the screen's ground, in metres: his sign must not cover him.
const HERO_HEIGHT: float = 2.2

## The level's clock, for pulsing.
var clock: float = 0.0

## The tower the give button currently points at, or null.
var chosen: Tower

## The tower the aim line leads to with a word in hand (letting go gives the word), or null.
var giving: Tower

## The visible buttons of the level, set by the level every frame: no sign may lie under a button.
var buttons: Array[Rect2] = []

## Where the signs stood in the last plan (B-1047): the smoke counts its overlaps.
var layout: LabelLayout


## Where a tower's sign would stand before the layout moves it: its panel over the tower, or the badge on the screen
## edge pointing to a tower off screen.
class TowerSign:
	extends RefCounted

	var label: String
	var font_size: int
	var on_screen: bool
	## The panel's anchor over the tower, or the point on the screen edge.
	var at: Vector2
	## Off screen: the way to the tower.
	var dir: Vector2
	## Everything the sign covers; empty when nothing is drawn.
	var bounds: Rect2
	## How far the layout moved it.
	var offset: Vector2
	## What the last draw really painted (B-2100): the rectangles of the panel, the badge, the sign and the arrow.
	var drawn: Array[Rect2] = []

	## What the draw painted outside the planned [member bounds] (moved by the layout) - a plan that is too small
	## lets the layout put another sign onto it. Half a pixel is anti-aliasing.
	func escaped() -> Array[Rect2]:
		var plan := bounds
		plan.position += offset
		plan = plan.grow(0.5)
		var out: Array[Rect2] = []
		for rect: Rect2 in drawn:
			if not plan.encloses(rect):
				out.append(rect)
		return out

var _tower_signs: Dictionary[Tower, TowerSign] = {}
var _book_spots: Dictionary[WordBook, Rect2] = {}
var _store_spot: Rect2

var _camera: Camera3D
var _words: WordBooks
var _enemies: Enemies
var _towers: Towers
var _hero: Hero
var _tally: RunTally
var _stick: TouchStick
var _aim: AimStick
var _score: RunScore
var _purse: RunPurse
var _boxes: Dictionary[String, StyleBoxFlat] = {}
var _font: Font = ThemeDB.fallback_font


## Hands the overlay what it draws.
func setup(camera: Camera3D, words: WordBooks, enemies: Enemies, towers: Towers, hero: Hero, tally: RunTally, stick: TouchStick,
		score: RunScore, aim: AimStick, purse: RunPurse) -> void:
	_camera = camera
	_words = words
	_enemies = enemies
	_towers = towers
	_hero = hero
	_tally = tally
	_stick = stick
	_score = score
	_aim = aim
	_purse = purse


func _draw() -> void:
	if _camera == null:
		return
	var screen := get_viewport_rect().size
	plan(screen)

	for book: WordBook in _book_spots:
		# Stored words stand close together: a smaller, paler label keeps them apart and marks them as kept.
		if book.keep == WordBook.Keep.STORED:
			_pill_in(_book_spots[book], short_label(book.data.word), 18, Color(0.95, 0.9, 0.75, 0.95), INK)
		else:
			_pill_in(_book_spots[book], short_label(book.data.word), 22, Color(UiKit.GOLD, 0.95), INK)

	for enemy: Enemy in _enemies.all:
		var at := _project(enemy.node.position + Vector3(0, 2.1, 0), screen)
		if enemy.dying or not _inside(at, screen, 0.0):
			continue
		var bar := Rect2(at - Vector2(26, 5), Vector2(52, 10))
		_box(bar.grow(2), Color(0, 0, 0, 0.6), Color.TRANSPARENT, 0, 5)
		var healthy := enemy.hp * 2 > enemy.max_hp
		_box(Rect2(bar.position, Vector2(bar.size.x * enemy.hp / enemy.max_hp, bar.size.y)),
				Color(0.4, 0.9, 0.3) if healthy else Color(0.95, 0.35, 0.25), Color.TRANSPARENT, 0, 4)

	for tower: Tower in _towers.all:
		if _tower_signs.has(tower):
			_draw_tower(tower, _tower_signs[tower])

	# How full the store is, on a sign over its tent (B-1621 AK 5); the HUD line repeats it while the tent is off screen.
	if _store_spot.has_area():
		_pill_in(_store_spot, _words.store.label(), 20, UiKit.NIGHT, Color(0.95, 0.9, 0.75))

	# Every word in hand over his head, the newest on top (B-1623).
	var head := _project(_hero.position + Vector3(0, 3.4, 0), screen)
	if _inside(head, screen, 0.0):
		for i: int in _hero.carried.size():
			_pill(head - Vector2(0, 44 * i), _hero.carried[i].word, _carried_size(), UiKit.GOLD, INK, Color.WHITE, 3)

	_draw_aim(screen)
	_draw_hud()

	# Joystick: a hint where the left thumb goes, and the stick while it is held.
	var center := _stick.center if _stick.held() else Vector2(150, screen.y - 150)
	draw_circle(center, 95, Color(1, 1, 1, 0.12))
	draw_arc(center, 95, 0, TAU, 48, Color(1, 1, 1, 0.35), 3, true)
	draw_circle(center + _stick.vector * TouchStick.REACH, 40, Color(1, 1, 1, 0.45))


## Decides where every sign stands this frame, before anything is drawn (B-1047, B-1626). The HUD, the buttons and the
## hero - his body, his shots and carrying strength below him, the words over his head - are blocked; then the towers'
## panels (the one he stands at first), the store's sign and the books' words take the nearest free spot in that order,
## so a word on the ground gives way to a tower and never the other way round.
func plan(screen: Vector2) -> LabelLayout:
	layout = LabelLayout.new(Rect2(Vector2.ZERO, screen))
	_tower_signs.clear()
	_book_spots.clear()
	_store_spot = Rect2()
	layout.block(HUD)
	layout.block(HUD_STORE)
	layout.block(HUD_PURSE)
	for button: Rect2 in buttons:
		layout.block(button)
	var feet := _project(_hero.position, screen)
	if _inside(feet, screen, 0.0):
		layout.block(_hero_bounds(feet, screen))
	var head := _project(_hero.position + Vector3(0, 3.4, 0), screen)
	if _inside(head, screen, 0.0):
		for i: int in _hero.carried.size():
			layout.block(_pill_rect(head - Vector2(0, 44 * i), _hero.carried[i].word, _carried_size()))

	var towers: Array[Tower] = _towers.all.duplicate()
	towers.sort_custom(func(a: Tower, b: Tower) -> bool: return _tower_rank(a) < _tower_rank(b))
	for tower: Tower in towers:
		var sign := _tower_sign(tower, screen)
		if sign.bounds.has_area():
			sign.offset = layout.place(sign.bounds).position - sign.bounds.position
			_tower_signs[tower] = sign

	var tent := store_sign()
	if _inside(tent, screen, 0.0):
		_store_spot = layout.place(_pill_rect(tent, _words.store.label(), 20))

	for book: WordBook in _words.all:
		var at := _project(book.node.position + Vector3(0, 1.1, 0), screen)
		if book.node.visible and _inside(at, screen, 0.0):
			var font_size := 18 if book.keep == WordBook.Keep.STORED else 22
			_book_spots[book] = layout.place(_pill_rect(at, short_label(book.data.word), font_size))
	return layout


## What the hero covers on the screen: his body and, below his feet, his shots and his carrying strength.
func _hero_bounds(feet: Vector2, screen: Vector2) -> Rect2:
	var top := _project(_hero.position + Vector3(0, HERO_HEIGHT, 0), screen).y
	var shots := _hero.quiver.capacity() * 35.0 - 5.0
	var strength := CarryStrength.most() * 24.0 - 6.0
	var half := maxf(shots, strength) / 2 + 4
	# The strength row ends 44 + 22 + 5 + 5 pixels below his feet (_draw_strength).
	return Rect2(feet.x - half, minf(top, feet.y), half * 2, feet.y + 76 - minf(top, feet.y))


## The order in which towers claim their spot: the chosen one, then the one the hero stands at, then the rest.
func _tower_rank(tower: Tower) -> int:
	if tower == chosen:
		return 0
	return 1 if _near(tower) else 2


func _near(tower: Tower) -> bool:
	return tower.pos.distance_to(_hero.ground) <= Balance.TOWER_REACH * 1.5


func _carried_size() -> int:
	return 26 if _hero.carried.size() == 1 else 22


## The hero's crossbow: his shots below his feet, the line where the bolt will fly while the right thumb aims, and
## the aim stick (a hint where the right thumb goes while it is not held).
func _draw_aim(screen: Vector2) -> void:
	var feet := _project(_hero.position, screen)
	var quiver := _hero.quiver
	var width := 30.0
	var left := feet.x - (quiver.capacity() * (width + 5) - 5) / 2
	for i: int in quiver.capacity():
		var bar := Rect2(left + i * (width + 5), feet.y + 22, width, 10)
		_box(bar.grow(2), Color(0, 0, 0, 0.6), Color.TRANSPARENT, 0, 5)
		var fill := 1.0 if i < quiver.charges else quiver.refill_progress() if i == quiver.charges else 0.0
		if fill > 0.0:
			_box(Rect2(bar.position, Vector2(maxf(8, bar.size.x * fill), bar.size.y)),
					SHOT_READY if i < quiver.charges else Color(SHOT_READY, 0.45), Color.TRANSPARENT, 0, 4)
	_draw_strength(feet + Vector2(0, 44))
	# Gold means "letting go hands the word to that tower"; orange is a shot.
	var tint := UiKit.GOLD if giving != null else Color(1, 0.6, 0.3)
	if _aim.aiming():
		var direction := Vector3(_aim.vector.x, 0, _aim.vector.y).normalized()
		var from := _project(_hero.position + Vector3(0, 0.15, 0) + direction * 0.8, screen)
		var to := _project(_hero.position + Vector3(0, 0.15, 0) + direction * Balance.HERO_SHOT_RANGE, screen)
		var color := Color(SHOT_READY, 0.75) if quiver.ready() else Color(1, 1, 1, 0.3)
		if giving != null:
			to = _project(Geo.to3(giving.pos, 0.15), screen)
			color = Color(UiKit.GOLD, 0.9)
		draw_line(from, to, Color(0, 0, 0, 0.35), 22, true)
		draw_line(from, to, color, 12, true)
		draw_circle(to, 26 if giving != null else 16, color)
	var center := _aim.center if _aim.held() else aim_hint(screen)
	draw_circle(center, 95, Color(tint, 0.14 if giving != null else 0.12))
	draw_arc(center, 95, 0, TAU, 48, Color(tint, 0.6 if giving != null else 0.45), 4 if giving != null else 3, true)
	var knob := center + _aim.vector * AimStick.REACH
	draw_circle(knob, 40, Color(tint, 0.7 if giving != null else 0.55))
	# With one word in hand the knob carries it: the right thumb can throw it as well as shoot. With more it throws
	# nothing (B-1623 decision 5), so the knob stays empty.
	if _hero.carried.size() == 1:
		_pill(knob, short_label(_hero.carried[0].word, 12), 20, Color(UiKit.GOLD, 0.95), INK)


## The hero's carrying strength below his shots (B-1623): one book per word he may carry (gold when unlocked, filled
## while in hand, dim when still locked) and a thin bar on the way to the next one.
func _draw_strength(top: Vector2) -> void:
	var strength := _hero.strength
	var cell := Vector2(18, 22)
	var most := CarryStrength.most()
	var left := top.x - (most * (cell.x + 6) - 6) / 2
	for i: int in most:
		var book := Rect2(Vector2(left + i * (cell.x + 6), top.y), cell)
		var unlocked := i < strength.words()
		var held := i < _hero.carried.size()
		_box(book, UiKit.GOLD if held else Color(0, 0, 0, 0.55), Color(UiKit.GOLD, 0.9) if unlocked else Color(1, 1, 1, 0.2),
				2, 4)
	if strength.next_step() >= 0:
		var bar := Rect2(Vector2(left, top.y + cell.y + 5), Vector2(most * (cell.x + 6) - 6, 5))
		_box(bar, Color(0, 0, 0, 0.55), Color.TRANSPARENT, 0, 2)
		_box(Rect2(bar.position, Vector2(bar.size.x * strength.progress(), bar.size.y)), UiKit.GOLD, Color.TRANSPARENT, 0, 2)


## A long word or meaning cut down for the field: without the parts in brackets, only the first of several
## meanings (split by ";" or ","), and at most [param limit] characters. What is left is never empty.
static func short_label(text: String, limit: int = 16) -> String:
	var plain := ""
	var depth := 0
	for c: String in text:
		if c == "(":
			depth += 1
		elif c == ")":
			depth = maxi(0, depth - 1)
		elif depth == 0:
			plain += c
	plain = plain.strip_edges()
	if plain == "":
		plain = text.strip_edges()
	for separator: String in [";", ","]:
		var first := plain.get_slice(separator, 0).strip_edges()
		if first != "":
			plain = first
	plain = " ".join(plain.split(" ", false))
	return plain if plain.length() <= limit else plain.left(limit - 1).strip_edges() + "…"


## Where the aim stick is hinted while the right thumb rests: the bottom right corner, where the thumb lies.
static func aim_hint(screen: Vector2) -> Vector2:
	return Vector2(screen.x - AimStick.CORNER / 2, screen.y - 160)


## The wave, the points, the castle's lives and the correct words.
func _draw_hud() -> void:
	var hud := HUD
	_box(hud, UiKit.NIGHT, Color(1, 1, 1, 0.25), 2, 18)
	_text(Vector2(hud.position.x + 52, hud.get_center().y - 4), str(maxi(1, _enemies.waves.wave)), 30, Color.WHITE)
	_text(Vector2(hud.position.x + 52, hud.get_center().y + 25), "Welle", 14, Color.WHITE, 0)
	_text(Vector2(hud.position.x + 170, hud.get_center().y - 4), str(_score.total()), 30, UiKit.GOLD)
	_text(Vector2(hud.position.x + 170, hud.get_center().y + 25), "Punkte", 14, Color.WHITE, 0)
	for i: int in Balance.CASTLE_LIVES:
		_box(Rect2(hud.position.x + 270 + i * 16, hud.get_center().y - 13, 12, 18),
				Color(0.95, 0.3, 0.35) if i < _tally.lives else Color(1, 1, 1, 0.15), Color.TRANSPARENT, 0, 4)
	_text(Vector2(hud.position.x + 348, hud.get_center().y + 25), "Burg", 14, Color.WHITE, 0)
	_text(Vector2(hud.position.x + 474, hud.get_center().y - 4), str(_tally.correct), 30, Color.LIGHT_GREEN)
	_text(Vector2(hud.position.x + 474, hud.get_center().y + 25), "Wörter", 14, Color.WHITE, 0)
	# What the store holds, below the HUD: the words the child collected for later.
	var store := HUD_STORE
	_box(store, UiKit.NIGHT, Color(1, 1, 1, 0.25), 2, 14)
	_text(store.get_center(), _words.store.label(), 20, Color(0.95, 0.9, 0.75))
	# The skeleton coins of the run: what the towers' upgrades are bought with.
	_box(HUD_PURSE, UiKit.NIGHT, Color(1, 1, 1, 0.25), 2, 14)
	_text(HUD_PURSE.get_center(), "Skelettmünzen %d" % _purse.coins, 20, UiKit.GOLD)


## Where a tower's sign would stand, before the layout moves it.
func _tower_sign(tower: Tower, screen: Vector2) -> TowerSign:
	var sign := TowerSign.new()
	var asking := tower.target != null
	var is_chosen := tower == chosen
	sign.label = "fertig"
	# The full meaning only on the tower the hero stands at; the others show its short form, so a screen full of
	# towers stays readable (wish of the father, 2026-11-28).
	var near := _near(tower)
	if asking:
		sign.label = tower.target.prompt if is_chosen or near else short_label(tower.target.prompt)
	# Above the weapon on the tower's top, so the panel does not hide it turning and shooting.
	sign.at = _project(Geo.to3(tower.pos, 5.4), screen)
	sign.on_screen = _inside(sign.at, screen, 40.0)
	if sign.on_screen:
		sign.font_size = 26 if is_chosen or near else 22
		var panel := _panel(sign)
		# The level badge sticks out 30 pixels up and left: its centre is 6 beyond the corner, its radius 21 and the
		# ring's line reaches 2.5 beyond that (the painted rectangles say so, B-2100).
		sign.bounds = panel.grow_individual(30, 30, 0, 0)
		# The upgrade sign is wider than a short panel and bobs 4 pixels: it may stick out on both sides.
		if asking and tower.level.upgrade_ready:
			sign.bounds = sign.bounds.merge(_pill_rect(Vector2(panel.get_center().x, panel.position.y - 24),
					UPGRADE_SIGN, 20).grow_individual(0, 4, 0, 4))
		return sign
	if not asking:
		return sign
	# Off screen: a badge on the edge points the way.
	var mid := screen / 2
	sign.dir = (sign.at - mid).normalized()
	var inset := Vector2(70, 70)
	var stretch := minf((mid.x - inset.x) / maxf(0.001, absf(sign.dir.x)), (mid.y - inset.y) / maxf(0.001, absf(sign.dir.y)))
	sign.at = mid + sign.dir * stretch
	# The arrow's tip reaches 46 pixels out, beyond the badge's 34 (B-2100).
	sign.bounds = Rect2(sign.at - Vector2(34, 34), Vector2(68, 68)).expand(sign.at + sign.dir * ARROW_TIP).merge(
			_pill_rect(_edge_label_at(sign), short_label(sign.label), 18))
	return sign


## The panel over a tower on the screen, before the layout moves it.
func _panel(sign: TowerSign) -> Rect2:
	var width := maxf(130, _font.get_string_size(sign.label, HORIZONTAL_ALIGNMENT_LEFT, -1, sign.font_size).x + 34)
	return Rect2(sign.at - Vector2(width / 2, 40), Vector2(width, 66))


## Where the name stands beside a badge on the screen edge: below it on the top half, above it on the bottom half.
static func _edge_label_at(sign: TowerSign) -> Vector2:
	return sign.at + Vector2(0, -54 if sign.dir.y > 0 else 54)


func _draw_tower(tower: Tower, sign: TowerSign) -> void:
	var ammo := tower.ammo
	var asking := tower.target != null
	var low := asking and ammo.is_low()
	var is_chosen := tower == chosen
	var border := UiKit.GOLD if is_chosen else Color(1.0, 0.3, 0.25) if low else Color(1, 1, 1, 0.3)
	var label := sign.label
	sign.drawn.clear()
	if sign.on_screen:
		var font_size := sign.font_size
		var panel := _panel(sign)
		panel.position += sign.offset
		var pulse := 1 + 0.06 * sin(clock * 8) if is_chosen else 1.0
		panel = panel.grow((pulse - 1) * 40)
		# The panel takes the rank's colour: night for wood, slate for stone, embers for the catapults.
		var fill_color: Color = RANK_COLORS[mini(tower.rank, RANK_COLORS.size() - 1)]
		if not asking:
			fill_color = Color(0.2, 0.2, 0.2, 0.7)
		_box(panel, fill_color, border, 5 if is_chosen else 2, 16)
		sign.drawn.append(panel)
		_text(Vector2(panel.get_center().x, panel.position.y + 22), label, font_size, Color.WHITE if asking else Color(1, 1, 1, 0.6))
		if not asking:
			return
		# The level badge on the panel's corner, with a ring that fills towards the next level.
		var badge := panel.position + Vector2(-6, -6)
		draw_circle(badge, 21, Color(0.1, 0.1, 0.2, 0.95))
		draw_arc(badge, 21, -PI / 2, -PI / 2 + TAU * tower.level.progress(), 24, UiKit.GOLD, 5, true)
		# The ring's line is 5 wide around the radius: 2.5 pixels beyond it.
		sign.drawn.append(Rect2(badge - Vector2(23.5, 23.5), Vector2(47, 47)))
		_text(badge, str(tower.level.level), 24, UiKit.GOLD, 4)
		# B-1159: the tower has its words - it bobs a golden sign above the panel until it is upgraded.
		if tower.level.upgrade_ready:
			var bob := 4.0 * sin(clock * 6.0)
			_pill(Vector2(panel.get_center().x, panel.position.y - 24 + bob), UPGRADE_SIGN, 20, UiKit.GOLD.darkened(0.25),
					Color.WHITE, Color.WHITE, 2)
			sign.drawn.append(_pill_rect(Vector2(panel.get_center().x, panel.position.y - 24 + bob), UPGRADE_SIGN, 20))
		var bar := Rect2(panel.position.x + 14, panel.end.y - 22, panel.size.x - 64, 12)
		_box(bar, Color(0, 0, 0, 0.55), Color.TRANSPARENT, 0, 6)
		# The castle's arrows never run out: a full bar and the sign for "without end".
		var fill := 1.0 if ammo.unlimited else clampf(float(ammo.count) / FULL_AMMO_BAR, 0.0, 1.0)
		var shots_color := _ammo_color(FULL_AMMO_BAR if ammo.unlimited else ammo.count)
		if fill > 0.0:
			_box(Rect2(bar.position, Vector2(maxf(12, bar.size.x * fill), bar.size.y)), shots_color, Color.TRANSPARENT, 0, 6)
		_text(Vector2(panel.end.x - 26, bar.get_center().y), "∞" if ammo.unlimited else str(ammo.count), 20, shots_color, 4)
		return

	if not asking:
		return
	# Off screen: a badge on the edge points the way, red when the tower is running dry.
	var dir := sign.dir
	var edge := sign.at + sign.offset
	var tip := edge + dir * ARROW_TIP
	var side := dir.orthogonal() * 16
	var arrow := PackedVector2Array([tip, edge + dir * 24 + side, edge + dir * 24 - side])
	draw_colored_polygon(arrow, border)
	sign.drawn.append(Rect2(arrow[0], Vector2.ZERO).expand(arrow[1]).expand(arrow[2]))
	_box(Rect2(edge - Vector2(34, 34), Vector2(68, 68)), Color(0.85, 0.2, 0.2, 0.92) if low else UiKit.NIGHT, border, 3, 34)
	sign.drawn.append(Rect2(edge - Vector2(34, 34), Vector2(68, 68)))
	_text(edge, "∞" if ammo.unlimited else str(ammo.count), 26, _ammo_color(FULL_AMMO_BAR if ammo.unlimited else ammo.count))
	_pill(_edge_label_at(sign) + sign.offset, short_label(label), 18, UiKit.NIGHT, Color.WHITE)
	sign.drawn.append(_pill_rect(_edge_label_at(sign) + sign.offset, short_label(label), 18))


static func _ammo_color(ammo: int) -> Color:
	if ammo <= Balance.WRONG_PENALTY:
		return Color(1.0, 0.35, 0.3)
	return Color(1.0, 0.8, 0.3) if ammo <= 6 else Color(0.45, 0.95, 0.45)


## Where the store's sign stands on the screen: over the tent, above the labels of the words around it.
func store_sign() -> Vector2:
	return _project(Geo.to3(_words.store.center, 2.6), get_viewport_rect().size)


## Where a world point lands on the screen; a point behind the camera is mirrored so its direction stays right.
func _project(world: Vector3, screen: Vector2) -> Vector2:
	var at := _camera.unproject_position(world)
	return screen - at if _camera.is_position_behind(world) else at


static func _inside(at: Vector2, screen: Vector2, margin: float) -> bool:
	return at.x >= margin and at.y >= margin and at.x <= screen.x - margin and at.y <= screen.y - margin


## A rounded panel; the style boxes are reused per look, because this runs every frame.
func _box(rect: Rect2, fill: Color, border: Color, border_width: int, radius: int) -> void:
	var key := "%s|%s|%d|%d" % [fill.to_html(), border.to_html(), border_width, radius]
	if not _boxes.has(key):
		var box := StyleBoxFlat.new()
		box.bg_color = fill
		box.border_color = border
		box.anti_aliasing = true
		box.set_corner_radius_all(radius)
		box.set_border_width_all(border_width)
		_boxes[key] = box
	_boxes[key].draw(get_canvas_item(), rect)


## Text centred on a point, with a dark outline so it reads on any ground.
func _text(center: Vector2, content: String, font_size: int, color: Color, outline: int = 6) -> void:
	var width := _font.get_string_size(content, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size).x
	var at := center + Vector2(-width / 2, (_font.get_ascent(font_size) - _font.get_descent(font_size)) / 2)
	if outline > 0:
		draw_string_outline(_font, at, content, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size, outline, Color(0, 0, 0, 0.85 * color.a))
	draw_string(_font, at, content, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size, color)


## A word on a rounded badge, centred on a point.
func _pill(center: Vector2, content: String, font_size: int, fill: Color, text_color: Color,
		border: Color = Color.TRANSPARENT, border_width: int = 0) -> void:
	_pill_in(_pill_rect(center, content, font_size), content, font_size, fill, text_color, border, border_width)


## The badge a word gets around [param center].
func _pill_rect(center: Vector2, content: String, font_size: int) -> Rect2:
	var width := _font.get_string_size(content, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size).x + 26
	return Rect2(center - Vector2(width / 2, font_size * 0.75 + 6), Vector2(width, font_size * 1.5 + 12))


## A word on a rounded badge filling [param rect] (from [method _pill_rect], perhaps moved by the layout).
func _pill_in(rect: Rect2, content: String, font_size: int, fill: Color, text_color: Color,
		border: Color = Color.TRANSPARENT, border_width: int = 0) -> void:
	_box(rect, fill, border, border_width, int(rect.size.y / 2))
	_text(rect.get_center(), content, font_size, text_color, 0)
