class_name WordBook
extends RefCounted
## A vocabulary word lying on the field as a book.

## How the book got where it lies; it decides how long it stays.
enum Keep {
	## A carrier dropped it and nobody touched it.
	LOOSE,
	## The hero laid it down somewhere.
	LAID,
	## The hero stored it in the store.
	STORED,
}

## The word.
var data: TowerToken

## Its place on the ground.
var pos: Vector2

## The book's model.
var node: Node3D

## How it got there.
var keep: Keep = Keep.LOOSE

## Its place in the store (0 to [constant Balance.STORE_SLOTS] - 1), or -1 outside it.
var slot: int = -1

## Seconds on the field since it was dropped, laid down or stored.
var age: float = 0.0


## Seconds a book of that kind lies on the field before it goes back into the pool.
static func lifetime_of(kind: Keep) -> float:
	match kind:
		Keep.LAID:
			return Balance.LAID_LIFETIME
		Keep.STORED:
			return Balance.STORED_LIFETIME
	return Balance.TOKEN_LIFETIME


## The book's time is up.
func expired() -> bool:
	return age >= lifetime_of(keep)


## The book is in its last seconds and blinks.
func expiring() -> bool:
	return age > lifetime_of(keep) - Balance.TOKEN_BLINK_WARNING
