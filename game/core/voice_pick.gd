class_name VoicePick
extends Object
## Which of the device's voices reads a word aloud, and what exactly it reads. Rules only, no engine calls, so the
## tests can run them.


## The id of the first voice that speaks [param lang] ("en" takes "en", "en-GB" and "en_US"), or "" when the device
## has none: a German voice reading "la gare" would teach a wrong pronunciation, so then nothing is read.
## [param voices] are the entries of [method DisplayServer.tts_get_voices].
static func voice_for(voices: Array[Dictionary], lang: String) -> String:
	var wanted := lang.strip_edges().to_lower()
	if wanted.is_empty():
		return ""
	for voice: Dictionary in voices:
		var spoken := str(voice.get("language", "")).to_lower()
		if spoken == wanted or spoken.begins_with(wanted + "-") or spoken.begins_with(wanted + "_"):
			return str(voice.get("id", ""))
	return ""


## The word as it is read: without the notes in brackets a word list carries ("(to) run", "folk (pl)"), which a
## voice would read out as words. A text of nothing but brackets is read as it is.
static func spoken_text(word: String) -> String:
	var regex := RegEx.create_from_string("\\([^)]*\\)")
	var plain := regex.sub(word, "", true).strip_edges()
	while plain.contains("  "):
		plain = plain.replace("  ", " ")
	return word.strip_edges() if plain.is_empty() else plain
