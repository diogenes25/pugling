extends TestSuite
## How long a word lies on the field, by how it got there (decisions of the father, 2026-11-28 and 2026-12-10), and the
## store in the middle of the map (B-1621).


func _aged(kind: WordBook.Keep, seconds: float) -> WordBook:
	var book := WordBook.new()
	book.keep = kind
	book.age = seconds
	return book


func test_a_dropped_word_lasts_thirty_seconds() -> void:
	check(not _aged(WordBook.Keep.LOOSE, 29.9).expired(), "a dropped word to lie for 29.9 s")
	check(_aged(WordBook.Keep.LOOSE, 30.0).expired(), "a dropped word to go after 30 s")


func test_a_laid_word_lasts_sixty_seconds() -> void:
	check(not _aged(WordBook.Keep.LAID, 59.9).expired(), "a laid word to lie for 59.9 s")
	check(_aged(WordBook.Keep.LAID, 60.0).expired(), "a laid word to go after 60 s")


func test_a_stored_word_never_expires_and_never_blinks() -> void:
	var book := _aged(WordBook.Keep.STORED, 24.0 * 3600.0)
	check(not book.expired(), "a stored word to stay a whole day")
	check(not book.expiring(), "a stored word never to blink")


func test_dropped_and_laid_words_blink_during_their_last_five_seconds() -> void:
	for kind: WordBook.Keep in [WordBook.Keep.LOOSE, WordBook.Keep.LAID]:
		var lifetime := WordBook.lifetime_of(kind)
		check(not _aged(kind, lifetime - 5.1).expiring(), "kind %d not to blink 5.1 s before its end" % kind)
		check(_aged(kind, lifetime - 4.9).expiring(), "kind %d to blink 4.9 s before its end" % kind)


func test_a_run_starts_with_four_store_places() -> void:
	equal(4, Balance.STORE_SLOTS)


func _filled(store: WordStore) -> void:
	for i: int in store.places:
		store.hold(WordBook.new(), store.free_place())


func test_a_full_store_takes_nothing_more_and_a_freed_place_takes_again() -> void:
	var store := WordStore.new(Vector2(10, 10), 4)
	check(store.takes(Vector2(11, 10)), "an empty store to take a word laid inside it")
	_filled(store)
	equal("Lager 4/4", store.label())
	check(not store.takes(Vector2(11, 10)), "a full store to take nothing")
	equal(-1, store.free_place())
	var book := WordBook.new()
	store.hold(book, 2)
	store.release(book)
	check(store.takes(Vector2(11, 10)) and store.free_place() == 2, "the freed place 2 to take the next word")
	check(not store.takes(Vector2(10 + Balance.STORE_RADIUS + 0.1, 10)), "a word outside the radius not to be stored")


func test_the_places_stand_evenly_on_a_ring_around_the_tent_whatever_their_number() -> void:
	for places: int in [4, 8]:
		var store := WordStore.new(Vector2(10, 10), places)
		var at: Array[Vector2] = []
		for i: int in places:
			at.append(store.position(i, WordBooks.GAP))
		var radius := at[0].distance_to(store.center)
		for i: int in places:
			near(radius, at[i].distance_to(store.center))
			# Neighbours keep the gap of the books, so their labels do not cover each other.
			check(at[i].distance_to(at[(i + 1) % places]) >= WordBooks.GAP - 0.001,
					"places %d and %d of %d to keep %.1f apart" % [i, (i + 1) % places, places, WordBooks.GAP])
		# The hero stands on the ring, clear of the tent (1.1) with his own radius.
		check(radius >= 1.1 + Balance.HERO_RADIUS, "the ring of %d places clear of the tent, radius %.2f" % [places, radius])
	# Today's four places lie inside the store's circle; eight would not (radius 3.14) - a matter for B-1624.
	near(WordStore.RING_MIN, WordStore.new(Vector2.ZERO, Balance.STORE_SLOTS).position(0, WordBooks.GAP).length())
	check(WordStore.ring_radius(Balance.STORE_SLOTS, WordBooks.GAP) <= Balance.STORE_RADIUS, "the places inside the store's circle")


func test_every_map_has_its_store_on_the_free_spot_nearest_to_its_middle() -> void:
	for def: LevelDef in Catalog.LEVELS:
		var found := StorePlace.nearest_free(def)
		check(found.size() == 1, "%s: one nearest free spot, found %s" % [def.title, found])
		check(found.size() == 1 and found[0] == def.store_spot, "%s: store at %s, the rule finds %s" % [def.title,
				def.store_spot, found])


func test_no_store_lies_within_a_towers_reach() -> void:
	# The hero at the tent must not be able to give a word to a tower from the same spot (B-1628).
	for def: LevelDef in Catalog.LEVELS:
		for spot: Vector2 in def.tower_spots:
			var gap := spot.distance_to(def.store_spot)
			check(gap >= Balance.STORE_RADIUS + Balance.TOWER_REACH, "%s: the store %.1f from the tower at %s (needs %.1f)" % [
					def.title, gap, spot, Balance.STORE_RADIUS + Balance.TOWER_REACH])


func test_a_store_spot_on_or_beside_a_road_is_not_free() -> void:
	var def := Catalog.LEVELS[0]
	var road := def.paths[0][1]
	check(not StorePlace.is_free(def, road), "a spot on the road at %s not to be free" % road)
	var beside := def.store_spot + Vector2(0, -0.5)
	check(not StorePlace.is_free(def, beside), "a spot %.2f from the road (under %.1f) not to be free" % [
			Geo.dist_to_polyline(beside, def.paths[0]), Balance.STORE_RADIUS + StorePlace.ROAD_CLEARANCE])
	check(StorePlace.is_free(def, def.store_spot), "the map's own store spot to be free")


func test_a_store_grows_by_one_free_place_and_keeps_its_held_books_on_their_places() -> void:
	var store := WordStore.new(Vector2(10, 10), 4)
	var kept := WordBook.new()
	store.hold(kept, 2)
	check(store.can_grow(), "four places may grow")
	store.grow()
	equal(5, store.places)
	equal(2, kept.slot)
	equal("Lager 1/5", store.label())
	equal(0, store.free_place())
	store.hold(WordBook.new(), 0)
	store.hold(WordBook.new(), 1)
	store.hold(WordBook.new(), 3)
	equal(4, store.free_place())


func test_a_store_stops_growing_at_six_places_where_the_ring_still_fits_its_circle() -> void:
	var store := WordStore.new(Vector2(10, 10), Balance.STORE_SLOTS)
	while store.can_grow():
		store.grow()
	equal(6, store.places)
	check(not store.can_grow(), "six places are the limit")
	# Why six: the ring's radius must stay inside the circle a word is stored from; at seven it would not.
	check(WordStore.ring_radius(6, WordBooks.GAP) <= Balance.STORE_RADIUS, "six places on a ring inside the store's circle")
	check(WordStore.ring_radius(7, WordBooks.GAP) > Balance.STORE_RADIUS, "seven places would not fit")
