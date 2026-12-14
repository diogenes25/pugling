class_name WordBooks
extends Node3D
## The words of a run on the field: books drop where skeletons fall, the hero lays words down to sort them or stores
## them in the store in the middle of the map; a dropped book expires soon, a laid one later, a stored one never (see
## [method WordBook.lifetime_of]). Which word is in the pool, out or used is the business of the
## [TokenPool].

## Books lie at least this far apart, so their labels on screen do not cover each other.
const GAP: float = 2.4

## The books on the field.
var all: Array[WordBook] = []

## The run's token bookkeeping.
var pool: TokenPool

## The store and its places.
var store: WordStore

var _def: LevelDef
var _map: MapInfo
var _by_id: Dictionary[String, TowerToken] = {}


## Binds the books to a map and the run's words; [param group_size] is the server's token group (0: none known),
## [param store_places] the number of places in the store.
func setup(def: LevelDef, map: MapInfo, tokens: Array[TowerToken], group_size: int = 0,
		store_places: int = Balance.STORE_SLOTS) -> void:
	_def = def
	_map = map
	store = WordStore.new(def.store_spot, store_places)
	var ids: Array[String] = []
	for token: TowerToken in tokens:
		_by_id[token.token_id] = token
		ids.append(token.token_id)
	pool = TokenPool.new(ids, null, group_size)


## Words on the field that count against [constant Balance.MAX_LOOSE_WORDS]; the store is where collecting is
## allowed, so its words do not count.
func loose() -> int:
	return all.filter(func(book: WordBook) -> bool: return book.keep != WordBook.Keep.STORED).size()


## Words in the store.
func stored() -> int:
	return all.size() - loose()


## Where the store's place [param index] is: on a ring around the tent, the books [constant GAP] apart.
func slot_position(index: int) -> Vector2:
	return store.position(index, GAP)


## Adds a place to the store (B-1624) and sets every stored book on its place of the wider ring, so the ring stays even.
func grow_store() -> void:
	store.grow()
	for book: WordBook in all:
		if book.keep == WordBook.Keep.STORED:
			book.pos = slot_position(book.slot)


## A word laid down at [param at] goes into the store: within its radius and with a free place.
func can_store(at: Vector2) -> bool:
	return store.takes(at)


## Drops a word of the pool beside the road at a path point, preferably one of the [param asked] token groups; null
## when the pool is empty.
func drop_beside(at: Vector2, dir: Vector2, asked: Array[int] = [], asked_targets: Array[String] = []) -> WordBook:
	var id := pool.draw(asked, asked_targets)
	if id == "":
		return null
	# The book lands beside the road, inside the map, where the hero can reach it.
	var side := dir.orthogonal() * (1.6 if randf() < 0.5 else -1.6)
	return _drop(_by_id[id], _free_spot(at + side), WordBook.Keep.LOOSE)


## Puts a word down at a point: into the store when [method can_store] says so, otherwise laid down beside it.
func put_down(token: TowerToken, at: Vector2) -> WordBook:
	if can_store(at):
		var index := store.free_place()
		var book := _drop(token, slot_position(index), WordBook.Keep.STORED)
		store.hold(book, index)
		return book
	return lay_down(token, at)


## Lays a word down near a point, outside the store.
func lay_down(token: TowerToken, near_to: Vector2) -> WordBook:
	return _drop(token, _free_spot(near_to), WordBook.Keep.LAID)


## Takes a book off the field; false when it is no longer there.
func take(book: WordBook) -> bool:
	var index := all.find(book)
	if index < 0:
		return false
	_remove(index)
	return true


## The books within reach of a point, nearest first, at most [param limit].
func near(from: Vector2, radius: float, limit: int) -> Array[WordBook]:
	var found: Array[WordBook] = []
	for book: WordBook in all:
		if book.pos.distance_to(from) <= radius:
			found.append(book)
	found.sort_custom(func(a: WordBook, b: WordBook) -> bool: return a.pos.distance_to(from) < b.pos.distance_to(from))
	return found.slice(0, limit)


## Ages and animates the books; books whose time is up go back into the pool. A frozen field (level over) only
## animates.
func animate(dt: float, clock: float, frozen: bool) -> void:
	for i: int in range(all.size() - 1, -1, -1):
		var book := all[i]
		# Expired books go back to the pool, so the field never fills up with words nobody picks.
		if not frozen:
			book.age += dt
			if book.expired():
				pool.give_back(book.data.token_id)
				_remove(i)
				continue
		var blink := book.expiring() and fposmod(clock, 0.5) < 0.2
		book.node.visible = not blink
		book.node.position = Geo.to3(book.pos, 0.6 + 0.15 * sin(clock * 3 + i))
		book.node.rotation = Vector3(0, clock * 1.2 + i, 0)


func _drop(data: TowerToken, at: Vector2, kind: WordBook.Keep) -> WordBook:
	var book := WordBook.new()
	book.data = data
	book.pos = at
	book.keep = kind
	book.node = Models.character("spellbook_closed.gltf").instantiate() as Node3D
	book.node.scale = Vector3.ONE * 1.6
	add_child(book.node)
	# A gold ring marks a dropped word (it goes soon), a white one a word the hero laid down (it stays longer); a
	# stored word stands in the store without a ring.
	if kind != WordBook.Keep.STORED:
		book.node.add_child(Fx.ring(Vector3(0, -0.3, 0), 0.55, Color(1, 1, 1, 0.85) if kind == WordBook.Keep.LAID else Color(UiKit.GOLD, 0.7)))
	all.append(book)
	return book


func _remove(index: int) -> void:
	var book := all[index]
	store.release(book)
	all.remove_at(index)
	book.node.queue_free()


## A walkable spot near a point that keeps [constant GAP] to every book.
func _free_spot(near_to: Vector2) -> Vector2:
	var lo := Vector2(1, 1)
	var hi := _def.size - Vector2(1, 1)
	for ring: int in range(0, 7):
		var steps := 1 if ring == 0 else ring * 8
		for k: int in steps:
			var angle := TAU * k / steps
			var spot := (near_to + Vector2(cos(angle), sin(angle)) * ring * 1.1).clamp(lo, hi)
			if _map.walkable(spot, 0.3) and _keeps_gap(spot):
				return spot
	return near_to.clamp(lo, hi)


func _keeps_gap(spot: Vector2) -> bool:
	for book: WordBook in all:
		if book.pos.distance_to(spot) < GAP:
			return false
	return true
