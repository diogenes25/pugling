extends TestSuite
## How long a word lies on the field, by how it got there (decision of the father, 2026-11-28).


func _aged(kind: WordBook.Keep, seconds: float) -> WordBook:
	var book := WordBook.new()
	book.keep = kind
	book.age = seconds
	return book


func test_a_dropped_word_lasts_thirty_seconds() -> void:
	check(not _aged(WordBook.Keep.LOOSE, 29.9).expired(), "a dropped word to lie for 29.9 s")
	check(_aged(WordBook.Keep.LOOSE, 30.0).expired(), "a dropped word to go after 30 s")


func test_a_laid_word_lasts_ninety_seconds() -> void:
	check(not _aged(WordBook.Keep.LAID, 89.9).expired(), "a laid word to lie for 89.9 s")
	check(_aged(WordBook.Keep.LAID, 90.0).expired(), "a laid word to go after 90 s")


func test_a_stored_word_lasts_five_minutes() -> void:
	check(not _aged(WordBook.Keep.STORED, 299.9).expired(), "a stored word to lie for 299.9 s")
	check(_aged(WordBook.Keep.STORED, 300.0).expired(), "a stored word to go after 300 s")


func test_every_kind_blinks_during_its_last_five_seconds() -> void:
	for kind: WordBook.Keep in [WordBook.Keep.LOOSE, WordBook.Keep.LAID, WordBook.Keep.STORED]:
		var lifetime := WordBook.lifetime_of(kind)
		check(not _aged(kind, lifetime - 5.1).expiring(), "kind %d not to blink 5.1 s before its end" % kind)
		check(_aged(kind, lifetime - 4.9).expiring(), "kind %d to blink 4.9 s before its end" % kind)


func test_the_store_has_eight_places() -> void:
	equal(8, Balance.STORE_SLOTS)
