class_name AimStick
extends RefCounted
## The right thumb's aim stick, like in Brawl Stars: it appears where the finger lands on the right part of the screen
## (not on a button), the drag points the shot, and letting go fires. A short tap without dragging fires at the nearest
## skeleton; dragging out and back to the middle before letting go cancels, like in Brawl Stars. The level collects
## the released shots every frame; the overlay draws the stick and the aim line.

## Pixels the knob travels for a full aim.
const REACH: float = 90.0

## The share of the screen width on the left that belongs to the walking stick.
const RIGHT_FROM: float = 0.5

## Width of the bottom right corner kept free for the aim stick.
const CORNER: float = 330.0

## A drag shorter than this share of [constant REACH] counts as a tap.
const TAP_SHARE: float = 0.25

## Where the thumb landed.
var center: Vector2 = Vector2.ZERO

## The aim, length 0..1 (screen axes: x right, y down).
var vector: Vector2 = Vector2.ZERO

var _finger: int = -1
# The finger has been out far enough to aim during this touch: coming back to the middle then cancels, not taps.
var _was_aiming: bool = false
var _released: Array[Vector2] = []


## A finger is aiming.
func held() -> bool:
	return _finger >= 0


## The finger is dragged far enough for an aimed shot (otherwise letting go is a tap).
func aiming() -> bool:
	return held() and vector.length() >= TAP_SHARE


## Feeds a touch event; only a finger landing on the right part of the screen outside [param blocked] aims.
## [param blocked] says whether a screen point lies on a button. Returns why a landing finger was turned away
## ("Zone", "Knopf"), "belegt, übernommen" when it took over a finger still held, and "" otherwise - the level logs it.
func handle(event: InputEvent, screen_width: float, blocked: Callable) -> String:
	var touch := event as InputEventScreenTouch
	var drag := event as InputEventScreenDrag
	if touch != null:
		if touch.pressed:
			if touch.position.x < screen_width * RIGHT_FROM:
				return "Zone"
			if blocked.call(touch.position):
				return "Knopf"
			# A child has one thumb on the right: a second landing means the first one's release never reached the
			# stick (the cause was never measured, B-1620), so the new finger takes over and the old aim is dropped
			# without a shot.
			var took_over := _finger >= 0
			_finger = touch.index
			center = touch.position
			vector = Vector2.ZERO
			_was_aiming = false
			return "belegt, übernommen" if took_over else ""
		elif touch.index == _finger and touch.canceled:
			# Android cancels a touch on a system gesture: that is no letting go, so nothing fires.
			release()
		elif touch.index == _finger:
			# A tap fires at the nearest skeleton: the level reads the zero vector as "aim for me".
			if vector.length() >= TAP_SHARE:
				_released.append(vector)
			elif not _was_aiming:
				_released.append(Vector2.ZERO)
			release()
	elif drag != null and drag.index == _finger:
		vector = (drag.position - center).limit_length(REACH) / REACH
		_was_aiming = _was_aiming or vector.length() >= TAP_SHARE
	return ""


## Whether [param point] lies on one of the [param buttons]. Only the visible face counts: a margin around them
## turned away thumbs that landed beside "geben" just when the hero carried a word (B-1620).
static func on_button(buttons: Array[Rect2], point: Vector2) -> bool:
	for button: Rect2 in buttons:
		if button.has_point(point):
			return true
	return false


## The right edge of the buttons at the bottom of a screen [param screen_width] wide: one [param button_width] left
## of the aim corner, because the buttons appear exactly when the right thumb aims most (B-1620).
static func buttons_right(screen_width: float, button_width: float) -> float:
	return screen_width - CORNER - button_width


## The shots released since the last call, oldest first: a direction, or zero for a tap.
func take_released() -> Array[Vector2]:
	var shots: Array[Vector2] = []
	shots.assign(_released)
	_released.clear()
	return shots


## Lets go of the stick without firing (the level paused or ended).
func release() -> void:
	_finger = -1
	vector = Vector2.ZERO
