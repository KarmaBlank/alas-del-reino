extends SceneTree
var DIR := ProjectSettings.globalize_path("res://") + "../../assets/materials"
# Carga cada shader en Godot y muestra sus errores.
#   $GD --path tools/ver_shaders -s ver.gd --position X,Y --resolution 320x180
func _init():
	var types := {"vec4": RenderingServer.GLOBAL_VAR_TYPE_VEC4, "mat3": RenderingServer.GLOBAL_VAR_TYPE_MAT3, "float": RenderingServer.GLOBAL_VAR_TYPE_FLOAT}
	var re := RegEx.create_from_string("global uniform (\\w+) (\\w+)")
	for f in DirAccess.get_files_at(DIR):
		if f.ends_with("inc"):
			for m in re.search_all(FileAccess.get_file_as_string(DIR + "/" + f)):
				var v: Variant = 0.0
				if m.get_string(1) == "vec4": v = Vector4()
				if m.get_string(1) == "mat3": v = Basis()
				RenderingServer.global_shader_parameter_add(m.get_string(2), types[m.get_string(1)], v)
	for f in DirAccess.get_files_at(DIR):
		if not f.ends_with(".gdshader"): continue
		print("== ", f)
		var s := Shader.new()
		s.code = expand(FileAccess.get_file_as_string(DIR + "/" + f))
		var n := MeshInstance3D.new()
		n.mesh = BoxMesh.new()
		var m := ShaderMaterial.new()
		m.shader = s
		n.material_override = m
		root.add_child(n)
		print("   parametros: ", s.get_shader_uniform_list().size())
	var c := Camera3D.new()
	c.position = Vector3(0, 0, 4)
	root.add_child(c)
	create_timer(6).timeout.connect(quit)


# Pega los `#include` (esta herramienta corre en otra carpeta).
func expand(t: String) -> String:
	for m in RegEx.create_from_string("#include \"(\\w+\\.gdshaderinc)\"").search_all(t):
		t = t.replace(m.get_string(0), FileAccess.get_file_as_string(DIR + "/" + m.get_string(1)))
	return t
