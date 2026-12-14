class_name BannerQueue
extends RefCounted
## The banners waiting for their turn (B-1812): the big banner shows one at a time, so a second one must not wipe the
## first one away unread - it waits here. At most [constant WAITING] wait: a flood of moments (a wave clears, the
## hero's strength grows, a tower ranks up) would otherwise show banners long after they matter, so the oldest waiting
## one is dropped to make room for the newest.

## How many banners may wait behind the one on the screen.
const WAITING: int = 3

var _queue: Array[Dictionary] = []


## Lets a banner wait for its turn.
func push(headline: String, note: String, color: Color) -> void:
	_queue.append({"headline": headline, "note": note, "color": color})
	while _queue.size() > WAITING:
		_queue.pop_front()


## The banner that is next, or an empty dictionary when none waits.
func pop() -> Dictionary:
	return {} if _queue.is_empty() else _queue.pop_front()


## How many banners wait.
func size() -> int:
	return _queue.size()
