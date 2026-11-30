extends TestSuite
## The word choice: one line per exercise, grouped by subject (B-1048).


func _entry(id: int, subject: Variant, title: String) -> Dictionary:
	return {"planPositionId": float(id), "subjectName": subject, "exerciseTitle": title, "wordCount": 12.0}


func _ids(group: Dictionary) -> Array[int]:
	var ids: Array[int] = []
	for entry: Dictionary in group["entries"]:
		ids.append(int(entry["planPositionId"]))
	return ids


func test_the_same_exercise_in_two_positions_is_listed_once_by_the_first() -> void:
	var groups := PositionList.grouped([
		_entry(133, "Englisch", "Unit 1 · Part A"),
		_entry(218, "Englisch", "Unit 1 · Part A"),
		_entry(140, "Englisch", "Unit 1 · Part B"),
	])
	equal(1, groups.size())
	equal([133, 140] as Array[int], _ids(groups[0]))


func test_positions_are_grouped_by_subject_in_the_servers_order() -> void:
	var groups := PositionList.grouped([
		_entry(1, "Englisch", "Unit 1"),
		_entry(2, "Französisch", "Unité 5"),
		_entry(3, "Englisch", "Unit 2"),
		_entry(4, null, "Grammatik"),
	])
	equal(3, groups.size())
	equal("Englisch", groups[0]["subject"])
	equal([1, 3] as Array[int], _ids(groups[0]))
	equal("Französisch", groups[1]["subject"])
	equal(PositionList.NO_SUBJECT, groups[2]["subject"])


func test_the_same_title_in_another_subject_stays_its_own_line() -> void:
	var groups := PositionList.grouped([_entry(1, "Englisch", "Unit 1"), _entry(2, "Latein", "Unit 1")])
	equal(2, groups.size())
	equal([1] as Array[int], _ids(groups[0]))
	equal([2] as Array[int], _ids(groups[1]))
