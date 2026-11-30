class_name PositionList
extends Object
## The word choice of the tower game, grouped by subject. The server lists every plan position, and one exercise often
## hangs in two of them (a daily goal and a make-up, or the same unit in two plans): word for word the same line twice,
## and the child cannot tell them apart (B-1048). The game books the learning state per word across plans, so one of
## them is enough: the first in the server's order, which is by plan and its order.

## The heading for positions without a subject.
const NO_SUBJECT: String = "Weitere Wörter"


## The positions as groups in the server's order: [{"subject": String, "entries": Array[Dictionary]}], each exercise
## (subject and title) once.
static func grouped(positions: Array) -> Array[Dictionary]:
	var groups: Array[Dictionary] = []
	var by_subject: Dictionary[String, Dictionary] = {}
	var seen: Dictionary[String, bool] = {}
	for entry: Variant in positions:
		if not entry is Dictionary:
			continue
		var position := entry as Dictionary
		# The subject is optional in the contract; JSON null must not show up as text.
		var raw: Variant = position.get("subjectName")
		var subject := str(raw) if raw is String and str(raw) != "" else NO_SUBJECT
		var key := "%s\n%s" % [subject, position.get("exerciseTitle", "")]
		if seen.has(key):
			continue
		seen[key] = true
		if not by_subject.has(subject):
			var group: Dictionary = {"subject": subject, "entries": [] as Array[Dictionary]}
			by_subject[subject] = group
			groups.append(group)
		(by_subject[subject]["entries"] as Array[Dictionary]).append(position)
	return groups
