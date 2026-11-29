extends TestSuite
## The pick list on the right ("Aufheben:"): it shows the books in reach and must drop a word the moment it is taken.


func _book(id: String, word: String) -> WordBook:
	var book := WordBook.new()
	book.data = TowerToken.new(id, word)
	return book


func _controls() -> LevelControls:
	var controls := LevelControls.new()
	controls._ready()
	return controls


func test_the_only_word_in_reach_leaves_the_list_once_it_is_picked() -> void:
	var controls := _controls()
	var book := _book("t1", "cat")
	controls.show_nearby([book])
	equal(1, controls.listed_words().size())
	# The hero picks it up: the book is off the field and the next look finds nothing in reach.
	controls.refresh_nearby()
	var none: Array[WordBook] = []
	controls.show_nearby(none)
	equal(0, controls.listed_words().size())
	controls.free()


func test_an_unchanged_list_is_not_rebuilt() -> void:
	var controls := _controls()
	var book := _book("t1", "cat")
	controls.show_nearby([book])
	var panel: Control = controls.get("_pick_panel")
	var first: Node = panel.get_child(1)
	controls.show_nearby([book])
	check(panel.get_child(1) == first, "the same button to stay while nothing changed")
	controls.free()
