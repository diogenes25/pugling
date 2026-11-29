class_name ConfirmDialog
extends ColorRect
## A question over a dark veil with a red "yes" and a green "no", built in code so any screen can ask before it does
## something it cannot take back. It starts hidden; [method ask] shows it, and either answer hides it again.

## "Ja" was pressed.
signal confirmed

## "Nein" was pressed, or the dialog was closed another way (the back button).
signal cancelled

const YES := Color(0.7, 0.25, 0.2)

var _title: Label = Label.new()
var _yes: Button
var _no: Button


## A hidden dialog asking [param question]; add it as the last child, so it lies over everything else.
static func make(question: String, yes_text: String = "Ja", no_text: String = "Nein") -> ConfirmDialog:
	var dialog := ConfirmDialog.new()
	dialog._build(question, yes_text, no_text)
	return dialog


func _build(question: String, yes_text: String, no_text: String) -> void:
	visible = false
	color = Color(0, 0, 0, 0.6)
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP
	var menu := VBoxContainer.new()
	menu.set_anchors_preset(Control.PRESET_FULL_RECT)
	menu.alignment = BoxContainer.ALIGNMENT_CENTER
	menu.add_theme_constant_override("separation", 30)
	add_child(menu)
	_title.text = question
	_title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_title.add_theme_font_size_override("font_size", 44)
	_title.add_theme_color_override("font_outline_color", Color.BLACK)
	_title.add_theme_constant_override("outline_size", 8)
	menu.add_child(_title)
	var row := HBoxContainer.new()
	row.alignment = BoxContainer.ALIGNMENT_CENTER
	row.add_theme_constant_override("separation", 40)
	menu.add_child(row)
	_yes = UiKit.button(yes_text, YES)
	_yes.pressed.connect(_answer.bind(true))
	row.add_child(_yes)
	_no = UiKit.button(no_text, UiKit.GO)
	_no.pressed.connect(_answer.bind(false))
	row.add_child(_no)


## Shows the question.
func ask() -> void:
	visible = true


## Closes the question as if "Nein" had been pressed.
func cancel() -> void:
	_answer(false)


func _answer(yes: bool) -> void:
	visible = false
	if yes:
		confirmed.emit()
	else:
		cancelled.emit()
