class_name TokenPool
extends RefCounted
## Bookkeeping of a run's vocabulary tokens: which are waiting in the queue, lying on the field or carried. The
## client cannot know which token fits which tower - the server keeps that - but the server shuffles the tokens only
## within groups along the order of its towers and says how big a group is. So a drop comes from the groups the towers
## ask for right now: only those words can fit, and the order of the queue and of the towers may drift apart over a
## long run. Without a group (an older server) drops come from the front of the queue. A wrongly assigned token goes
## back to its old place (B-822 E2); a correctly assigned one goes to the very end, because an endless run asks for
## every word again once all are through.

var _queue: Array[String] = []
var _rank: Dictionary[String, int] = {}
var _group: Dictionary[String, int] = {}
var _out: Dictionary[String, bool] = {}
var _next_rank: int = 0
var _random: RandomNumberGenerator


## [param token_ids] are the run's tokens in the server's order; a seeded [param random] makes the draws repeatable.
## [param group_size] is the server's token group (0: none known).
func _init(token_ids: Array[String], random: RandomNumberGenerator = null, group_size: int = 0) -> void:
	for id: String in token_ids:
		@warning_ignore("integer_division")
		_group[id] = _next_rank / group_size if group_size > 0 else -1
		_queue.append(id)
		_rank[id] = _next_rank
		_next_rank += 1
	_random = random if random != null else RandomNumberGenerator.new()


## Takes a token for a drop, or "" when every token is out: a random one of the first
## [constant Balance.DROP_WINDOW] waiting tokens of the [param asked] groups, and only when none of them is waiting
## one of the first of the whole queue.
func draw(asked: Array[int] = []) -> String:
	if _queue.is_empty():
		return ""
	var fitting: Array[int] = []
	for at: int in _queue.size():
		if asked.has(_group[_queue[at]]):
			fitting.append(at)
	var index := _random.randi_range(0, mini(Balance.DROP_WINDOW, _queue.size()) - 1)
	if not fitting.is_empty():
		index = fitting[_random.randi_range(0, mini(Balance.DROP_WINDOW, fitting.size()) - 1)]
	var id: String = _queue.pop_at(index)
	_out[id] = true
	return id


## Puts a token back where it stood (it expired on the field, or was assigned wrongly).
func give_back(id: String) -> void:
	if not _out.erase(id):
		return
	var at := 0
	while at < _queue.size() and _rank[_queue[at]] < _rank[id]:
		at += 1
	_queue.insert(at, id)


## A correct assignment used the token: it queues up again behind all others.
func consume(id: String) -> void:
	if not _out.erase(id):
		return
	_rank[id] = _next_rank
	_next_rank += 1
	_queue.append(id)


## The waiting tokens, front first.
func order() -> Array[String]:
	return _queue.duplicate()
