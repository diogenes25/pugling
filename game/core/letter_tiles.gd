class_name LetterTiles
extends RefCounted
## The scramble help of the writing mask (B-1159): the word's letters as tiles in the server's shuffled order. A tap
## puts a tile into the next box, backspace takes the last one back; every tile is used at most once.

## The letters, as the server shuffled them.
var tiles: PackedStringArray = PackedStringArray()

## Indices of the tiles placed so far, in the order they were placed.
var placed: Array[int] = []


func _init(letters: PackedStringArray = PackedStringArray()) -> void:
	tiles = letters


## Places tile [param index]; a tile already placed or an index outside the tray does nothing.
func take(index: int) -> void:
	if index < 0 or index >= tiles.size() or placed.has(index):
		return
	placed.append(index)


## Takes the last placed tile back.
func undo() -> void:
	if not placed.is_empty():
		placed.pop_back()


## Whether tile [param index] is placed already.
func used(index: int) -> bool:
	return placed.has(index)


## The letters placed so far, in order.
func text() -> String:
	var written := ""
	for index: int in placed:
		written += tiles[index]
	return written
