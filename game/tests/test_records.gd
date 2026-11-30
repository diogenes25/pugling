extends TestSuite
## The best scores on the device, one list per child (B-1044).

const FILE: String = "user://records-test.cfg"


func _fresh() -> void:
	Records.file = FILE
	DirAccess.remove_absolute(ProjectSettings.globalize_path(FILE))


func test_a_brothers_record_is_not_the_other_brothers() -> void:
	_fresh()
	check(Records.submit(3, "Lichtung", 1125), "the first score on a map is a record")
	equal(1125, Records.best(3, "Lichtung"))
	equal(0, Records.best(1, "Lichtung"))
	check(Records.submit(1, "Lichtung", 400), "the brother's first run is his own record")
	equal(1125, Records.best(3, "Lichtung"))


func test_only_a_higher_score_replaces_the_record() -> void:
	_fresh()
	Records.submit(3, "Lichtung", 500)
	check(not Records.submit(3, "Lichtung", 500), "an equal score is no new record")
	check(not Records.submit(3, "Lichtung", 300), "a lower score is no new record")
	check(Records.submit(3, "Lichtung", 501), "a higher score is")
	equal(501, Records.best(3, "Lichtung"))
	equal(0, Records.best(3, "Schlucht"))
