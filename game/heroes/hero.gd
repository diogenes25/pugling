class_name Hero
extends Node3D
## The hero in the world: where he stands, how he walks around obstacles, the words he carries and his crossbow's
## shots. How he looks is the business of a [HeroLook]. The camera follows this node.

## His place on the ground.
var ground: Vector2

## The words he carries, oldest first - as many as his carrying strength in this run allows (B-1623).
var carried: Array[TowerToken] = []

## How many words he can carry in this run; his own kills raise it.
var strength: CarryStrength = CarryStrength.new()

## His crossbow's shots.
var quiver: Quiver = Quiver.new()

## How he is shown.
var look: HeroLook

## Where the right thumb aims (ground plane), or zero while it does not: he turns that way instead of where he walks.
var aiming: Vector2 = Vector2.ZERO

var _map: MapInfo
## One book over his head for every word in his hands.
var _books: Array[Node3D] = []
var _yaw: float = 0.0


## Puts the hero on the map with the given look.
func setup(map: MapInfo, hero_look: HeroLook, start: Vector2) -> void:
	_map = map
	look = hero_look
	ground = start
	add_child(look)
	add_child(Fx.ring(Vector3(0, 0.07, 0), Balance.PICKUP_RADIUS, Color(1.0, 0.9, 0.4, 0.35)))
	for i: int in CarryStrength.most():
		var book := Models.character("spellbook_closed.gltf").instantiate() as Node3D
		book.scale = Vector3.ONE * 1.4
		book.visible = false
		add_child(book)
		_books.append(book)
	_place(0.0)


## Walks by the joystick vector ([param direction], length up to 1) and slides along obstacles; turns the look.
func move(dt: float, direction: Vector2, clock: float) -> void:
	var moving := direction.length() > 0.05
	if moving:
		ground = _map.slide(ground, direction * Balance.HERO_SPEED * dt, Balance.HERO_RADIUS)
	# He turns smoothly towards where a thumb points: the aim first, otherwise the direction of travel.
	var facing := aiming if aiming != Vector2.ZERO else direction if moving else Vector2.ZERO
	if facing != Vector2.ZERO:
		_yaw = lerp_angle(_yaw, atan2(facing.x, facing.y), 1 - exp(-14 * dt))
	look.aim(aiming != Vector2.ZERO)
	look.update(dt, moving, _yaw)
	_place(clock)


## Turns him towards a direction on the ground (where he shoots); he keeps facing it until he walks again.
func face(direction: Vector2) -> void:
	if direction.length() > 0.01:
		_yaw = atan2(direction.x, direction.y)


## The oldest word in his hands, or null - with one word in hand simply the word he carries.
func first() -> TowerToken:
	return null if carried.is_empty() else carried[0]


## Whether his hands are full: a further word needs the oldest one put down first.
func full() -> bool:
	return carried.size() >= strength.words()


## Takes a word into the hand; the level makes room first (see [method full]).
func carry(token: TowerToken) -> void:
	carried.append(token)
	_show_books()


## Lets go of [param token]; false when he did not carry it.
func take_out(token: TowerToken) -> bool:
	var index := carried.find(token)
	if index < 0:
		return false
	carried.remove_at(index)
	_show_books()
	return true


## Empties the hands; returns the oldest word that was in them, or null.
func release() -> TowerToken:
	var token := first()
	carried.clear()
	_show_books()
	return token


func _show_books() -> void:
	for i: int in _books.size():
		_books[i].visible = i < carried.size()


func _place(clock: float) -> void:
	position = Geo.to3(ground)
	# Side by side over his head, so every word in hand is seen.
	for i: int in _books.size():
		var spread := (i - (carried.size() - 1) / 2.0) * 0.75
		_books[i].position = Vector3(spread, 2.5 + 0.12 * sin(clock * 4 + i), 0)
		_books[i].rotation = Vector3(0, clock * 1.5 + i, 0)
