class_name Records
extends Object
## The best score per child and map, kept on the device (user://records.cfg). A motivation on the result screen only;
## nothing the server pays for. Brothers share a phone, so each child has a section of its own (B-1044); the scores
## of the old shared section belong to no child for sure and are left behind.

const SECTION: String = "best-%d"

## The records file; a test points this at its own file.
static var file: String = "user://records.cfg"


## The child's best score on a map so far, 0 without one.
static func best(child: int, map: String) -> int:
	var config := ConfigFile.new()
	config.load(file)
	return int(config.get_value(SECTION % child, map, 0))


## Stores a score when it beats the child's best on the map; returns whether it did.
static func submit(child: int, map: String, score: int) -> bool:
	var config := ConfigFile.new()
	config.load(file)
	if score <= int(config.get_value(SECTION % child, map, 0)):
		return false
	config.set_value(SECTION % child, map, score)
	config.save(file)
	return true
