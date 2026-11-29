extends TestSuite
## Which voice reads a correct word aloud, and what it reads.

const VOICES: Array[Dictionary] = [
	{"id": "de-1", "name": "Anna", "language": "de-DE"},
	{"id": "en-1", "name": "Daniel", "language": "en_GB"},
	{"id": "en-2", "name": "Samantha", "language": "en-US"},
	{"id": "fr-1", "name": "Thomas", "language": "fr"},
]


func test_a_language_takes_its_first_voice_whatever_the_region() -> void:
	equal("en-1", VoicePick.voice_for(VOICES, "en"))
	equal("fr-1", VoicePick.voice_for(VOICES, "FR "))
	equal("de-1", VoicePick.voice_for(VOICES, "de"))


func test_no_voice_of_the_language_reads_nothing() -> void:
	equal("", VoicePick.voice_for(VOICES, "la"))
	equal("", VoicePick.voice_for(VOICES, ""))
	# A code that merely starts with the same letters is another language.
	equal("", VoicePick.voice_for(VOICES, "e"))


func test_notes_in_brackets_are_not_read() -> void:
	equal("run", VoicePick.spoken_text("(to) run"))
	equal("folk", VoicePick.spoken_text("folk (pl) (infml)"))
	equal("give up", VoicePick.spoken_text("give (sth.) up"))
	equal("la gare", VoicePick.spoken_text(" la gare "))
	equal("(pl)", VoicePick.spoken_text("(pl)"))
