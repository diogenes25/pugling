class_name WordStore
extends RefCounted
## The store in the middle of the map (B-1621): a word laid down within [constant Balance.STORE_RADIUS] of its centre
## takes a free place on a ring around the tent and never expires there. The number of places is a value of the run,
## not a constant spread through the code, so a later extension (B-1624) can raise it.

## The ring never comes closer to the centre than this: the tent blocks 1.1 around it, and the hero must reach a book.
const RING_MIN: float = 2.0

## The middle of the store, where the tent stands.
var center: Vector2

## How many words the store holds.
var places: int

var _held: Array[WordBook] = []


func _init(at: Vector2, slots: int) -> void:
	center = at
	places = slots
	_held.resize(slots)


## The radius of the ring the places stand on: wide enough that neighbouring books keep [param gap] apart (their labels
## must not cover each other), never closer to the tent than [constant RING_MIN].
static func ring_radius(slots: int, gap: float) -> float:
	if slots <= 1:
		return RING_MIN
	return maxf(RING_MIN, gap / (2.0 * sin(PI / slots)))


## Where place [param index] is: evenly around the tent, the first one to the front right, so no place hides straight
## behind the tent from the camera.
func position(index: int, gap: float) -> Vector2:
	var angle := PI / 4.0 + TAU * index / places
	return center + Vector2(cos(angle), sin(angle)) * ring_radius(places, gap)


## Whether a word laid down at [param at] goes into the store: within its radius and with a free place.
func takes(at: Vector2) -> bool:
	return at.distance_to(center) <= Balance.STORE_RADIUS and _held.has(null)


## Whether a purchase may still add a place.
func can_grow() -> bool:
	return places < Balance.STORE_MAX_SLOTS


## Adds one free place at the end: every held book keeps its place number.
func grow() -> void:
	places += 1
	_held.append(null)


## The first free place, -1 when the store is full.
func free_place() -> int:
	return _held.find(null)


## Puts [param book] on place [param index].
func hold(book: WordBook, index: int) -> void:
	_held[index] = book
	book.slot = index


## Frees the place of [param book], if it has one.
func release(book: WordBook) -> void:
	if book.slot >= 0 and book.slot < places and _held[book.slot] == book:
		_held[book.slot] = null


## Words in the store.
func count() -> int:
	return _held.filter(func(book: WordBook) -> bool: return book != null).size()


## The store's line in the HUD: taken places of all places.
func label() -> String:
	return "Lager %d/%d" % [count(), places]
