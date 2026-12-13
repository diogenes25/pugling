extends TestSuite
## Tinting a model (skins, enemy kinds): one shared copy per material and colour, and colours stay apart exactly.


func _mesh(material: StandardMaterial3D) -> MeshInstance3D:
	var box := BoxMesh.new()
	box.material = material
	var mesh := MeshInstance3D.new()
	mesh.mesh = box
	return mesh


func _tinted(mesh: MeshInstance3D, color: Color) -> StandardMaterial3D:
	var holder := Node3D.new()
	holder.add_child(mesh)
	Models.tint(holder, color)
	var result := mesh.get_surface_override_material(0) as StandardMaterial3D
	holder.free()
	return result


func test_the_same_material_and_colour_share_one_tinted_copy() -> void:
	var base := StandardMaterial3D.new()
	var first := _tinted(_mesh(base), Color(1, 0.7, 0.66))
	var second := _tinted(_mesh(base), Color(1, 0.7, 0.66))
	check(first != null and first == second, "both heroes to wear the one copy, got %s and %s" % [first, second])
	check(first != base, "the copy not to be the model's own material")


func test_a_colour_brighter_than_white_gets_its_own_copy() -> void:
	# The gold knight multiplies red by 1.25; a key that clamps to 8 bits would hand him the plain 1.0 copy.
	var base := StandardMaterial3D.new()
	base.albedo_color = Color(0.5, 0.5, 0.5)
	var gold := _tinted(_mesh(base), Color(1.25, 1, 0.4))
	var plain := _tinted(_mesh(base), Color(1, 1, 0.4))
	check(gold != plain, "two colours to get two copies")
	check(is_equal_approx(gold.albedo_color.r, 0.625) and is_equal_approx(plain.albedo_color.r, 0.5),
			"red 0.625 and 0.5, got %s and %s" % [gold.albedo_color.r, plain.albedo_color.r])
