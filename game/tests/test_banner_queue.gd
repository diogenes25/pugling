extends TestSuite
## The banners waiting behind the one on the screen (B-1812): in order, and never more than three.


func test_banners_come_out_in_the_order_they_went_in() -> void:
	var queue := BannerQueue.new()
	queue.push("Welle 2 geschafft!", "+50 Punkte", Color.GOLD)
	queue.push("Tragkraft 2!", "", Color.WHITE)
	equal("Welle 2 geschafft!", queue.pop()["headline"])
	equal("Tragkraft 2!", queue.pop()["headline"])


func test_an_empty_queue_gives_an_empty_dictionary() -> void:
	var queue := BannerQueue.new()
	check(queue.pop().is_empty(), "nothing to pop from an empty queue")
	equal(0, queue.size())


func test_the_banner_keeps_its_note_and_colour() -> void:
	var queue := BannerQueue.new()
	queue.push("Steinturm!", "Der Turm schießt weiter.", Color.GOLD)
	var next := queue.pop()
	equal("Der Turm schießt weiter.", next["note"])
	equal(Color.GOLD, next["color"])


func test_a_fourth_waiting_banner_pushes_the_oldest_out() -> void:
	var queue := BannerQueue.new()
	for number: int in range(1, 6):
		queue.push("B%d" % number, "", Color.WHITE)
	equal(3, queue.size())
	equal("B3", queue.pop()["headline"])
