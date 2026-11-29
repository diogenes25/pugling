class_name TowerToken
extends RefCounted
## A vocabulary word of the run that drops as a book.

## The server's id of the token.
var token_id: String

## The word on the book.
var word: String

## The language the word is read aloud in once it was assigned correctly ("en"); empty when the server named none.
var speech_lang: String


func _init(id: String, written: String, lang: String = "") -> void:
	token_id = id
	word = written
	speech_lang = lang
