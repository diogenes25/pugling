extends TestSuite
## The run's words between queue, field and hand (B-822 E2), and their order in an endless run.


func _ids(count: int) -> Array[String]:
	var ids: Array[String] = []
	for i: int in count:
		ids.append("t%02d" % i)
	return ids


func test_every_token_drops_once_until_it_comes_back() -> void:
	var random := RandomNumberGenerator.new()
	random.seed = 1
	var pool := TokenPool.new(["a", "b"] as Array[String], random)
	var first := pool.draw()
	var second := pool.draw()
	var both: Array[String] = [first, second]
	both.sort()
	equal(["a", "b"] as Array[String], both)
	equal("", pool.draw())
	pool.give_back(first)
	equal(first, pool.draw())


func test_returning_a_token_twice_does_not_double_it() -> void:
	var pool := TokenPool.new(["a"] as Array[String])
	var id := pool.draw()
	pool.give_back(id)
	pool.give_back(id)
	equal(id, pool.draw())
	equal("", pool.draw())


func test_drops_come_from_the_first_eight_of_the_queue() -> void:
	var random := RandomNumberGenerator.new()
	random.seed = 7
	var pool := TokenPool.new(_ids(40), random)
	for i: int in 30:
		var id := pool.draw()
		check(id <= "t07", "draw %d to come from the first eight, got %s" % [i, id])
		pool.give_back(id)


func test_a_wrongly_given_token_goes_back_to_its_old_place() -> void:
	var pool := TokenPool.new(["a", "b", "c"] as Array[String])
	for i: int in 3:
		pool.draw()
	pool.give_back("b")
	pool.give_back("c")
	pool.give_back("a")
	equal(["a", "b", "c"] as Array[String], pool.order())


func test_a_correctly_given_token_queues_up_again_behind_all_others() -> void:
	var pool := TokenPool.new(["a", "b", "c"] as Array[String])
	for i: int in 3:
		pool.draw()
	pool.consume("a")
	pool.give_back("c")
	pool.give_back("b")
	equal(["b", "c", "a"] as Array[String], pool.order())


func test_a_drop_comes_from_the_groups_the_towers_ask_for() -> void:
	var random := RandomNumberGenerator.new()
	random.seed = 7
	var pool := TokenPool.new(_ids(40), random, 6)
	var asked: Array[int] = [2, 5]
	for i: int in 30:
		var id := pool.draw(asked)
		check((id >= "t12" and id <= "t17") or (id >= "t30" and id <= "t35"), "draw %d to come from group 2 or 5, got %s" % [i, id])
		pool.give_back(id)


func test_without_a_waiting_word_of_the_asked_groups_the_drop_comes_from_the_front() -> void:
	var random := RandomNumberGenerator.new()
	random.seed = 3
	var pool := TokenPool.new(_ids(20), random, 6)
	var asked: Array[int] = [3]
	# Group 3 is the last two tokens; once both are out, the queue's front is next.
	var out: Array[String] = [pool.draw(asked), pool.draw(asked)]
	out.sort()
	equal(["t18", "t19"] as Array[String], out)
	for i: int in 20:
		var id := pool.draw(asked)
		check(id <= "t07", "draw %d to come from the first eight, got %s" % [i, id])
		pool.give_back(id)


func test_a_run_names_the_group_of_every_meaning() -> void:
	var towers: Array[Dictionary] = []
	for i: int in 5:
		towers.append({"towerId": "T%d" % i, "prompt": "p%d" % i, "value": 2.0})
	var grouped := TowerRun.from_json({"towers": towers, "tokens": [], "tokenGroup": 2.0})
	var groups: Array[int] = []
	for target: TowerTarget in grouped.towers:
		groups.append(target.group)
	equal([0, 0, 1, 1, 2] as Array[int], groups)
	equal(2, grouped.token_group)
	# A server that does not name the size (the home server on main) still shuffles in groups of six: the client
	# assumes them, or its drops ignore what the towers ask for and the child hoards words that fit nowhere.
	for i: int in range(5, 8):
		towers.append({"towerId": "T%d" % i, "prompt": "p%d" % i, "value": 2.0})
	var older := TowerRun.from_json({"towers": towers, "tokens": []})
	groups.clear()
	for target: TowerTarget in older.towers:
		groups.append(target.group)
	equal([0, 0, 0, 0, 0, 0, 1, 1] as Array[int], groups)
	equal(Balance.DEFAULT_TOKEN_GROUP, older.token_group)


## A long run on five towers and forty words with a fixed seed: the share of dropped words that fit a tower asking
## right now. A fitting word goes to its tower at once (consumed, the tower asks for the next meaning); a word that
## fits none lies on the field until six more lie there, then it goes back into the pool.
func _fitting_share(grouped: bool, seed_value: int) -> float:
	var random := RandomNumberGenerator.new()
	random.seed = seed_value
	# The server's order: word "wNN" fits meaning NN; tokens are shuffled within groups of six along the meanings.
	var tokens: Array[String] = []
	for start: int in range(0, 40, 6):
		var group: Array[String] = []
		for i: int in range(start, mini(start + 6, 40)):
			group.append("w%02d" % i)
		for i: int in range(group.size() - 1, 0, -1):
			var j := random.randi_range(0, i)
			var keep := group[i]
			group[i] = group[j]
			group[j] = keep
		tokens.append_array(group)
	var pool := TokenPool.new(tokens, random, 6 if grouped else 0)
	# The meanings come round like in RunSession: the next one is taken from the front and queues up at the end.
	var meanings: Array[int] = []
	for i: int in 40:
		meanings.append(i)
	var asking: Array[int] = []
	for i: int in 5:
		asking.append(meanings[0])
		meanings.append(meanings.pop_front())
	var field: Array[String] = []
	var fits := 0
	var drops := 400
	for d: int in drops:
		var groups: Array[int] = []
		for meaning: int in asking:
			@warning_ignore("integer_division")
			var group := meaning / 6
			if not groups.has(group):
				groups.append(group)
		if not grouped:
			groups.clear()
		var id := pool.draw(groups)
		var tower := asking.find(int(id.substr(1)))
		if tower >= 0:
			fits += 1
			pool.consume(id)
			asking[tower] = meanings[0]
			meanings.append(meanings.pop_front())
		else:
			field.append(id)
			if field.size() > Balance.MAX_LOOSE_WORDS:
				pool.give_back(field.pop_front())
	return float(fits) / drops


func test_drops_from_the_asked_groups_fit_a_tower_more_often_than_drops_from_the_front() -> void:
	# Five seeds, because one run of 400 drops still scatters by a few points. Measured 2026-11-28: from the front
	# about 0.44 (never above 0.46 over five seeds), from the groups about 0.50 - a group of six holds the words of one
	# or two asking towers and four or five that fit none, which caps the share well below one.
	var front := 0.0
	var grouped := 0.0
	for seed_value: int in range(1, 6):
		front += _fitting_share(false, seed_value) / 5.0
		grouped += _fitting_share(true, seed_value) / 5.0
	check(grouped >= 0.475, "about every second drop to fit an asking tower (%.3f; from the front %.3f)" % [grouped, front])


## Draws every token once, consumes each as correct for the tower "T<id>", so the pool knows all pairs.
func _all_known(pool: TokenPool) -> void:
	var drawn: Array[String] = []
	var id := pool.draw()
	while id != "":
		drawn.append(id)
		id = pool.draw()
	for token: String in drawn:
		pool.consume(token, "T" + token)


func test_a_proven_word_drops_first_while_its_tower_asks() -> void:
	var random := RandomNumberGenerator.new()
	random.seed = 3
	var pool := TokenPool.new(_ids(12), random, 6)
	_all_known(pool)
	var asked: Array[String] = ["Tt09", "Tt02", "Tt11"]
	var drops: Array[String] = []
	for i: int in 3:
		drops.append(pool.draw([0, 1] as Array[int], asked))
	drops.sort()
	equal(["t02", "t09", "t11"] as Array[String], drops)


func test_a_proven_word_whose_tower_does_not_ask_waits_while_other_words_can_drop() -> void:
	var random := RandomNumberGenerator.new()
	random.seed = 5
	var pool := TokenPool.new(_ids(12), random, 6)
	var drawn: Array[String] = []
	for i: int in 12:
		drawn.append(pool.draw())
	# The proven word queues up first, the eleven others (given correctly before the pool knew pairs) behind it.
	var proven := drawn[0]
	pool.consume(proven, "T" + proven)
	for i: int in range(1, 12):
		pool.consume(drawn[i])
	equal(proven, pool.order()[0])
	# Nobody asks for its meaning: eleven draws give the eleven others although it stands at the front.
	for i: int in 11:
		check(pool.draw([0, 1] as Array[int], ["Tnobody"] as Array[String]) != proven, "the proven word %s to wait" % proven)
	# Only it is left: rather a word than none.
	equal(proven, pool.draw([0, 1] as Array[int], ["Tnobody"] as Array[String]))
