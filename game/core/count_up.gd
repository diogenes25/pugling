class_name CountUp
extends RefCounted
## A number that climbs to its end value (B-1045): the result screen counts the points up so a good run feels earned,
## and a tap shows the end value at once so nobody waits for an animation.

## Seconds the climb takes.
const DURATION := 1.2

## The value the climb ends on.
var target: int = 0

## Seconds since the climb started.
var elapsed: float = 0.0

## A tap cut the climb short.
var skipped: bool = false


func _init(end_value: int = 0) -> void:
	target = end_value


## The value to show now.
func value() -> int:
	if skipped or elapsed >= DURATION:
		return target
	# Ease-out so the last points arrive slowly and the final number is readable.
	var t := elapsed / DURATION
	return int(round(target * (1.0 - (1.0 - t) * (1.0 - t))))


## Moves the clock on.
func advance(delta: float) -> void:
	elapsed += delta


## Shows the end value at once.
func skip() -> void:
	skipped = true


## The climb is over, by time or by tap.
func done() -> bool:
	return skipped or elapsed >= DURATION
