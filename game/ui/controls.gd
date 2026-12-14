class_name LevelControls
extends Control
## The level's controls on screen: the list of words to pick up, the give and lay-down buttons, the pause button
## with its menu, the feedback line and the big banner. It reports presses as signals; the rules stay in the level.

## The give button was pressed.
signal give_pressed

## The lay-down button was pressed.
signal drop_pressed

## The upgrade button at a tower with enough words was pressed (B-1159).
signal upgrade_pressed

## The pause button or the menu's "Weiter" was pressed.
signal pause_pressed

## The pause menu's "Aufhören" was pressed.
signal give_up_pressed

## A word of the pick-up list was pressed.
signal book_picked(book: WordBook)

## With several words in hand, the give button of one of them was pressed (B-1623).
signal choice_given(token: TowerToken)

## With several words in hand, the lay-down (or store) button of one of them was pressed (B-1623).
signal choice_dropped(token: TowerToken)

## The store's "one more place" button was pressed (B-1624).
signal store_grow_pressed

## The aim-mode button at a tower was pressed (B-953).
signal mode_pressed

## An upgrade of the shop list was pressed (B-1042).
signal upgrade_bought(option: TowerUpgrade)

const PAUSE_MENU: PackedScene = preload("res://ui/pause_menu.tscn")

var _pick_panel: VBoxContainer = VBoxContainer.new()
# With several words in hand: one row per word, "geben" (at an asking tower) and "ablegen"/"einlagern" (B-1623).
var _choice_panel: VBoxContainer = VBoxContainer.new()
var _choice_signature: String = ""
# The skeleton coins' shop beside the tower the hero stands at: one row per upgrade it can still take (B-1042).
var _shop_panel: VBoxContainer = VBoxContainer.new()
var _shop_signature: String = ""
var _shop_buttons: Array[Button] = []
var _mode: Button = UiKit.button("", Color(0.3, 0.4, 0.6), 24)
var _store_grow: Button = UiKit.button("", UiKit.GOLD.darkened(0.35), 24)
var _give: Button = UiKit.button("", UiKit.GO, 34)
var _drop: Button = UiKit.button("", Color(0.3, 0.4, 0.6), 26)
var _upgrade: Button = UiKit.button("Verbessern", UiKit.GOLD.darkened(0.3), 32)
var _pause: Button = UiKit.button("II", UiKit.NIGHT, 30)
var _feedback: Label = Label.new()
var _banner: Label = Label.new()
var _banner_note: Label = Label.new()
# The banners waiting for the one on the screen to fade (B-1812), and whether one is on the screen.
var _banner_queue: BannerQueue = BannerQueue.new()
var _banner_showing: bool = false
var _banner_tween: Tween
var _pause_menu: PauseMenu = PAUSE_MENU.instantiate()
# The pick list is rebuilt only when the books in reach change, so a finger on a button is not cut off.
var _pick_signature: String = ""
## True after a pick or lay-down: the next [method show_nearby] rebuilds even if the ids look the same. An empty
## signature is a real list too (nothing in reach), so it cannot double as the "rebuild" marker.
var _pick_stale: bool = true


func _ready() -> void:
	_pick_panel.add_theme_constant_override("separation", 10)
	add_child(_pick_panel)

	_choice_panel.add_theme_constant_override("separation", 10)
	_choice_panel.visible = false
	add_child(_choice_panel)

	_shop_panel.add_theme_constant_override("separation", 8)
	_shop_panel.visible = false
	add_child(_shop_panel)

	_mode.custom_minimum_size = Vector2(250, 64)
	_mode.visible = false
	_mode.pressed.connect(mode_pressed.emit)
	add_child(_mode)

	_store_grow.custom_minimum_size = Vector2(300, 64)
	_store_grow.visible = false
	_store_grow.pressed.connect(store_grow_pressed.emit)
	add_child(_store_grow)

	_give.custom_minimum_size = Vector2(300, 110)
	_give.visible = false
	_give.pressed.connect(give_pressed.emit)
	add_child(_give)

	_upgrade.custom_minimum_size = Vector2(260, 110)
	_upgrade.visible = false
	_upgrade.pressed.connect(upgrade_pressed.emit)
	add_child(_upgrade)

	_drop.custom_minimum_size = Vector2(240, 70)
	_drop.visible = false
	_drop.pressed.connect(drop_pressed.emit)
	add_child(_drop)

	_pause.custom_minimum_size = Vector2(84, 72)
	_pause.pressed.connect(pause_pressed.emit)
	add_child(_pause)

	_feedback.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_feedback.modulate = Color.TRANSPARENT
	_feedback.add_theme_font_size_override("font_size", 36)
	_feedback.add_theme_color_override("font_outline_color", Color.BLACK)
	_feedback.add_theme_constant_override("outline_size", 10)
	add_child(_feedback)

	for label: Label in [_banner, _banner_note]:
		label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		label.modulate = Color.TRANSPARENT
		label.mouse_filter = Control.MOUSE_FILTER_IGNORE
		label.add_theme_color_override("font_outline_color", Color.BLACK)
		label.add_theme_constant_override("outline_size", 16)
		add_child(label)
	_banner.add_theme_font_size_override("font_size", 92)
	_banner_note.add_theme_font_size_override("font_size", 40)

	_pause_menu.resume.connect(pause_pressed.emit)
	_pause_menu.give_up.connect(give_up_pressed.emit)
	add_child(_pause_menu)


## Lists the books in reach, nearest first.
func show_nearby(near: Array[WordBook]) -> void:
	var ids := PackedStringArray()
	for book: WordBook in near:
		ids.append(book.data.token_id)
	var signature := "|".join(ids)
	if signature == _pick_signature and not _pick_stale:
		return
	_pick_signature = signature
	_pick_stale = false
	_clear_picks()
	if not near.is_empty():
		_pick_panel.add_child(UiKit.caption("Aufheben:"))
	for book: WordBook in near:
		var button := UiKit.button(book.data.word, Color(0.85, 0.6, 0.12))
		button.pressed.connect(book_picked.emit.bind(book))
		_pick_panel.add_child(button)


## The words on the pick list's buttons right now (buttons already queued for removal do not count).
func listed_words() -> PackedStringArray:
	var words := PackedStringArray()
	for child: Node in _pick_panel.get_children():
		var button := child as Button
		if button != null and not button.is_queued_for_deletion():
			words.append(button.text)
	return words


## Forces the pick list to be rebuilt on the next [method show_nearby].
func refresh_nearby() -> void:
	_pick_stale = true


## Shows the give button for a word (or hides it with "") and the lay-down button for the carried word; in the store
## (with a free place) it stores the word instead.
func show_carry(give_word: String, drop_word: String, storing: bool = false) -> void:
	_give.visible = give_word != ""
	if give_word != "":
		_give.text = "„%s“\ngeben" % give_word
	_drop.visible = drop_word != ""
	if drop_word != "":
		_drop.text = ("„%s“ einlagern" if storing else "„%s“ ablegen") % drop_word


## Shows one row per word in [param carried] when he carries more than one (otherwise hides the rows): a give button
## per word while [param giving] (next to an asking tower) and a lay-down button per word that says "einlagern" while
## [param storing]. A tap acts on exactly that word. The rows are rebuilt only when what they show changes, so a finger
## on a button is not cut off.
func show_choice(carried: Array[TowerToken], giving: bool, storing: bool) -> void:
	var ids := PackedStringArray()
	for token: TowerToken in carried:
		ids.append(token.token_id)
	var signature := "%s|%s|%s" % [",".join(ids), giving, storing]
	if signature == _choice_signature:
		return
	_choice_signature = signature
	# Removed at once, not only queued: the layout measures the panel in this frame and must not count the old rows.
	for child: Node in _choice_panel.get_children():
		_choice_panel.remove_child(child)
		child.queue_free()
	_choice_panel.visible = carried.size() > 1
	if carried.size() <= 1:
		return
	for token: TowerToken in carried:
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 10)
		row.alignment = BoxContainer.ALIGNMENT_END
		if giving:
			var give := UiKit.button("„%s“ geben" % Overlay.short_label(token.word), UiKit.GO, 24)
			give.custom_minimum_size = Vector2(230, 72)
			give.pressed.connect(choice_given.emit.bind(token))
			row.add_child(give)
		# Beside a give button the word stands there already; alone the button names its word.
		var verb := "einlagern" if storing else "ablegen"
		var drop := UiKit.button(verb if giving else "„%s“ %s" % [Overlay.short_label(token.word), verb], Color(0.3, 0.4, 0.6), 22)
		drop.custom_minimum_size = Vector2(150 if giving else 230, 72)
		drop.pressed.connect(choice_dropped.emit.bind(token))
		row.add_child(drop)
		_choice_panel.add_child(row)


## The words on the choice rows' buttons right now (buttons queued for removal do not count).
func choice_texts() -> PackedStringArray:
	var texts := PackedStringArray()
	for row: Node in _choice_panel.get_children():
		if row.is_queued_for_deletion():
			continue
		for child: Node in row.get_children():
			var button := child as Button
			if button != null:
				texts.append(button.text)
	return texts


## Hides the give button while the server grades.
func hide_give() -> void:
	_give.visible = false


## Shows the upgrade button next to the give button while the hero stands at a tower that can be upgraded.
func show_upgrade(shown: bool) -> void:
	_upgrade.visible = shown


## Lists the upgrades the tower the hero stands at can still buy, with the price; a row is greyed while the purse is
## too light. [param tower] null hides the list. The rows are rebuilt only when what they show changes.
func show_shop(tower: Tower, purse: RunPurse) -> void:
	var rows: Array[TowerUpgrade] = []
	if tower != null:
		for option: TowerUpgrade in Catalog.UPGRADES:
			if not tower.bought.has(option):
				rows.append(option)
	var ids := PackedStringArray()
	for option: TowerUpgrade in rows:
		ids.append(option.id)
	var affordable := purse.can_afford(Balance.UPGRADE_PRICE)
	var signature := "%s|%s" % [tower.pos if tower != null else Vector2.ZERO, ",".join(ids)]
	if signature == _shop_signature:
		# Only the greying changes with the purse: the rows stay, so a finger on one is not cut off (review of B-1042).
		for row: Button in _shop_buttons:
			row.disabled = not affordable
		return
	_shop_signature = signature
	# Removed at once, not only queued: the layout measures the panel in this frame and must not count the old rows.
	for child: Node in _shop_panel.get_children():
		_shop_panel.remove_child(child)
		child.queue_free()
	_shop_buttons.clear()
	_shop_panel.visible = tower != null and not rows.is_empty()
	if not _shop_panel.visible:
		return
	_shop_panel.add_child(UiKit.caption("Ausbauen (%d von %d)" % [tower.bought.size(), Balance.MAX_UPGRADES]))
	for option: TowerUpgrade in rows:
		var buy := UiKit.button("%s  %d" % [option.title, Balance.UPGRADE_PRICE], UiKit.GOLD.darkened(0.35), 24)
		buy.custom_minimum_size = Vector2(250, 64)
		buy.disabled = not affordable
		buy.pressed.connect(upgrade_bought.emit.bind(option))
		_shop_panel.add_child(buy)
		_shop_buttons.append(buy)


## The button that buys one more store place while the hero stands in the store (B-1624); [param offered] false hides it.
## It is greyed while the purse is too light.
func show_store_grow(offered: bool, affordable: bool) -> void:
	_store_grow.visible = offered
	_store_grow.text = "Lager +1 Platz  %d" % Balance.STORE_PLACE_PRICE
	_store_grow.disabled = not affordable


## The aim-mode button at the tower the hero stands at, with the mode it has; null hides it.
func show_mode(tower: Tower) -> void:
	_mode.visible = tower != null
	if tower != null:
		_mode.text = "Ziel: %s" % TargetMode.TITLES[tower.mode]


## Shows or hides the pause menu.
func show_pause(paused: bool) -> void:
	_pause_menu.visible = paused


## Takes every control away when the level is over.
func close() -> void:
	_pause_menu.visible = false
	_pause.visible = false
	_give.visible = false
	_upgrade.visible = false
	_drop.visible = false
	_choice_panel.visible = false
	_shop_panel.visible = false
	_store_grow.visible = false
	_mode.visible = false
	_clear_picks()


## Shows a feedback line for a few seconds.
func say(text: String, color: Color) -> void:
	_feedback.text = text
	_feedback.add_theme_color_override("font_color", color)
	var tween := _feedback.create_tween()
	_feedback.modulate = Color.WHITE
	_feedback.pivot_offset = _feedback.size / 2
	_feedback.scale = Vector2.ONE * 1.25
	tween.tween_property(_feedback, "scale", Vector2.ONE, 0.25)
	tween.tween_interval(2.6)
	tween.tween_property(_feedback, "modulate", Color.TRANSPARENT, 0.5)


## The big banner across the screen for the moments to cheer (a wave starts, a wave is cleared, a record): the
## headline pops in, stays a moment and fades; [param note] is the smaller line below it. A banner that comes while
## another one shows waits for its turn instead of wiping it away unread (B-1812). With [param urgent] it does not wait:
## it clears the queue and replaces the banner on the screen (the record at the end of a level, which a run about to
## close would never get to show).
func announce(headline: String, note: String, color: Color, urgent: bool = false) -> void:
	if _banner_showing:
		if not urgent:
			_banner_queue.push(headline, note, color)
			return
		_banner_queue = BannerQueue.new()
		# The replaced banner's fade must not report "gone" while the new one shows.
		_banner_tween.kill()
	_banner_showing = true
	_banner.text = headline
	_banner_note.text = note
	_banner.add_theme_color_override("font_color", color)
	_banner_note.add_theme_color_override("font_color", Color.WHITE)
	for label: Label in [_banner, _banner_note]:
		label.modulate = Color.WHITE
		label.pivot_offset = label.size / 2
		label.scale = Vector2.ONE * 0.3
		var tween := label.create_tween()
		tween.tween_property(label, "scale", Vector2.ONE, 0.35).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
		tween.tween_interval(1.8)
		tween.tween_property(label, "modulate", Color.TRANSPARENT, 0.6)
		if label == _banner:
			_banner_tween = tween
			tween.finished.connect(_banner_faded)


## The banner on the screen is gone: the next one waiting takes its place.
func _banner_faded() -> void:
	_banner_showing = false
	var next := _banner_queue.pop()
	if not next.is_empty():
		announce(next["headline"], next["note"], next["color"])


## The banner's headline while it shows, "" otherwise.
func banner() -> String:
	return _banner.text if _banner.modulate.a > 0.0 else ""


## The small line under the banner's headline while the banner shows, "" otherwise.
func banner_note() -> String:
	return _banner_note.text if _banner.modulate.a > 0.0 else ""


## The feedback line while it shows, "" otherwise: what [method say] put there, apart from what a banner says.
func line() -> String:
	return _feedback.text if _feedback.modulate.a > 0.0 else ""


## Whether a screen point lies on one of the buttons, so the aim stick leaves that touch to the button.
func covers(point: Vector2) -> bool:
	if _pause_menu.visible:
		return true
	return AimStick.on_button(shown_rects(), point)


## Where the visible buttons and button lists are on the screen: touches go to them, and no sign may lie under them.
func shown_rects() -> Array[Rect2]:
	var shown: Array[Rect2] = []
	for control: Control in [_give, _upgrade, _drop, _pause, _pick_panel, _choice_panel, _shop_panel, _store_grow, _mode] as Array[Control]:
		if control.visible:
			shown.append(control.get_global_rect())
	return shown


## Places the controls for the current screen size; call every frame.
func layout(screen: Vector2) -> void:
	# A container grows but never shrinks by itself: without this an emptied list keeps blocking its old area.
	_pick_panel.reset_size()
	_pick_panel.position = Vector2(screen.x - _pick_panel.size.x - 28, 110)
	# The bottom right corner belongs to the aim stick - shooting is what the right thumb does most (wish of the
	# father, 2026-11-28); giving and laying down sit one button width left of it (B-1620).
	var right := AimStick.buttons_right(screen.x, _give.size.x)
	_give.position = Vector2(right - _give.size.x, screen.y - _give.size.y - 28)
	_drop.position = Vector2(right - _drop.size.x, (_give.position.y if _give.visible else screen.y) - _drop.size.y - 18)
	# "Verbessern" stands left of "geben", on the same line: both belong to the tower the hero stands at.
	_upgrade.position = Vector2((_give.position.x if _give.visible else right) - _upgrade.size.x - (18 if _give.visible else 0),
			screen.y - _upgrade.size.y - 28)
	# The word rows stand where the give button would, growing upwards.
	_choice_panel.reset_size()
	_choice_panel.position = Vector2(right - _choice_panel.size.x, screen.y - _choice_panel.size.y - 28)
	# Above the word rows, not beside them: beside them it would run off the left edge of the screen.
	if _choice_panel.visible:
		_upgrade.position = Vector2(right - _upgrade.size.x, _choice_panel.position.y - _upgrade.size.y - 18)
	# Under the HUD, in the top left: the walking thumb's half, but nothing else is there.
	_shop_panel.reset_size()
	_shop_panel.position = Vector2(16, 140)
	_store_grow.position = Vector2(16, 140)
	# Under the shop list, or right under the HUD when the tower has nothing left to buy.
	_mode.position = Vector2(16, (_shop_panel.position.y + _shop_panel.size.y + 10) if _shop_panel.visible else 140.0)
	_pause.position = Vector2(screen.x - _pause.size.x - 20, 14)
	_feedback.size = Vector2(screen.x, 60)
	_feedback.position = Vector2(0, screen.y * 0.16)
	_banner.size = Vector2(screen.x, 120)
	_banner.position = Vector2(0, screen.y * 0.3)
	_banner_note.size = Vector2(screen.x, 56)
	_banner_note.position = Vector2(0, screen.y * 0.3 + 124)


func _clear_picks() -> void:
	for child: Node in _pick_panel.get_children():
		child.queue_free()
