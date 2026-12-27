extends RefCounted

const SurfaceMaterials = preload("res://Scripts/surface_materials.gd")
## Детализированные процедурные 3D-модели существ для мобильного рендерера.
static var _reptile_skin_shader: Shader

static func create(kind: String) -> Node3D:
    var imported_model := _create_imported_model(kind)
    if imported_model != null:
        return imported_model
    var root := Node3D.new()
    root.name = kind.capitalize() + "Model"
    root.set_meta("creature_kind", kind)
    root.set_meta("procedural_detail_level", "mobile")
    root.set_script(preload("res://Scripts/creature_idle.gd"))
    match kind:
        "raptor":
            _build_species(root, Color(0.20, 0.43, 0.18), 0.72, true)
        "triceratops":
            _build_species(root, Color(0.46, 0.34, 0.19), 1.05, false)
            _build_triceratops_details(root)
        "stegosaurus":
            _build_species(root, Color(0.28, 0.39, 0.22), 1.12, false)
            _build_stegosaurus_details(root)
        "brachiosaurus":
            _build_species(root, Color(0.36, 0.48, 0.29), 1.12, false)
            _build_brachiosaurus_details(root)
        "ankylosaurus":
            _build_species(root, Color(0.31, 0.38, 0.24), 1.12, false)
            _build_ankylosaurus_details(root)
        "parasaurolophus":
            _build_species(root, Color(0.34, 0.46, 0.28), 1.08, false)
            _build_parasaurolophus_details(root)
        "dilophosaurus":
            _build_species(root, Color(0.16, 0.40, 0.28), 0.86, true)
            _build_dilophosaurus_details(root)
        "spinosaurus":
            _build_species(root, Color(0.18, 0.34, 0.42), 1.25, true)
            _build_spino_sail(root)
        "pteranodon":
            _build_species(root, Color(0.38, 0.29, 0.20), 0.82, false)
            _build_wings(root)
        "boss_dragon":
            _build_species(root, Color(0.34, 0.12, 0.10), 1.85, true)
            _build_dragon_details(root)
        "boss_titan":
            _build_godzilla(root, false)
            _build_titan_details(root)
            root.scale = Vector3.ONE * 1.7
        "bear":
            _build_bear(root)
        "lion":
            _build_lion(root)
        "leviathan":
            _build_leviathan(root)
        "dinosaur":
            _build_dinosaur(root, false)
        "godzilla":
            _build_godzilla(root, false)
        "baby_godzilla":
            _build_godzilla(root, true)
        "godzilla_egg":
            _build_egg(root)
    if kind in ["raptor", "triceratops", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "spinosaurus", "pteranodon", "boss_dragon", "dinosaur", "godzilla", "baby_godzilla", "boss_titan"]:
        _apply_reptile_skin(root, kind)
    return root

static func _create_imported_model(kind: String) -> Node3D:
    var model_paths := {
        "dinosaur": "res://Assets/Imported/tyrannosaurus-rex.glb",
        "raptor": "res://Assets/Imported/velociraptor.glb",
        "triceratops": "res://Assets/Imported/triceratops.glb",
        "stegosaurus": "res://Assets/Imported/stegosaurus.glb",
        "brachiosaurus": "res://Assets/Imported/brachiosaurus.glb",
        "ankylosaurus": "res://Assets/Imported/ankylosaurus.glb",
        "pteranodon": "res://Assets/Imported/pteranodon.glb",
        "spinosaurus": "res://Assets/Imported/spinosaurus.glb",
        "parasaurolophus": "res://Assets/Imported/parasaurolophus.glb",
        "dilophosaurus": "res://Assets/Imported/dilophosaurus.glb",
        "lion": "res://Assets/Imported/lion.glb",
    }
    if not model_paths.has(kind):
        return null
    var model_path := str(model_paths[kind])
    if not ResourceLoader.exists(model_path):
        return null
    var packed_model := load(model_path) as PackedScene
    if packed_model == null:
        push_warning("SURVIVAK: imported creature model could not be loaded: " + model_path)
        return null
    var root := Node3D.new()
    root.name = kind.capitalize() + "ImportedModel"
    root.set_meta("creature_kind", kind)
    root.set_meta("imported_licensed_model", true)
    root.set_script(preload("res://Scripts/creature_idle.gd"))
    var model := packed_model.instantiate() as Node3D
    if model == null:
        root.queue_free()
        return null
    root.add_child(model)
    _apply_imported_model_quality(model)
    root.rotation.y = PI
    # Источники моделей задают реальные размеры в метрах; сохраняем крупный масштаб динозавров.
    var model_scales := {
        "dinosaur": 0.88,
        "raptor": 1.0,
        "triceratops": 0.92,
        "stegosaurus": 0.92,
        "brachiosaurus": 0.88,
        "ankylosaurus": 0.92,
        "pteranodon": 0.92,
        "spinosaurus": 0.88,
        "parasaurolophus": 0.92,
        "dilophosaurus": 0.92,
        "lion": 1.0,
    }
    root.scale = Vector3.ONE * float(model_scales.get(kind, 1.0))
    var animation_players := model.find_children("*", "AnimationPlayer", true, false)
    for animation_node in animation_players:
        var animation_player := animation_node as AnimationPlayer
        if animation_player == null:
            continue
        if animation_player.has_animation("Idle"):
            animation_player.play("Idle")
        elif animation_player.get_animation_list().size() > 0:
            animation_player.play(animation_player.get_animation_list()[0])
    return root

static func _apply_imported_model_quality(node: Node) -> void:
    var is_mobile := OS.has_feature("mobile") or OS.get_name() == "Android"
    for child in node.get_children():
        if child is GeometryInstance3D:
            var geometry := child as GeometryInstance3D
            geometry.lod_bias = 1.25 if is_mobile else 1.0
            geometry.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
        _apply_imported_model_quality(child)

static func _add(parent: Node3D, mesh: Mesh, pos: Vector3, size: Vector3, color: Color, rot: Vector3 = Vector3.ZERO) -> MeshInstance3D:
    var part := MeshInstance3D.new()
    part.mesh = mesh
    part.position = pos
    part.scale = size
    part.rotation = rot
    part.material_override = SurfaceMaterials.make(color, 0.68, 0.015, Vector3(4.5, 4.5, 4.5))
    part.set_meta("surface_tint", color)
    parent.add_child(part)
    return part

static func _apply_reptile_skin(root: Node3D, kind: String) -> void:
    if _reptile_skin_shader == null:
        _reptile_skin_shader = Shader.new()
        _reptile_skin_shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform vec4 skin_tint : source_color;
float scale_hash(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 19.19);
    return fract(p.x * p.y);
}
void fragment() {
    vec2 grid = UV * vec2(74.0, 38.0);
    grid.x += mod(floor(grid.y), 2.0) * 0.5;
    vec2 cell = fract(grid) - vec2(0.5);
    float edge = smoothstep(0.27, 0.48, length(cell));
    float scale_tone = scale_hash(floor(grid));
    float pore = 1.0 - smoothstep(0.02, 0.22, length(cell - vec2(0.12, -0.10)));
    float variation = mix(0.86, 1.12, scale_tone);
    vec3 scale_color = skin_tint.rgb * variation;
    scale_color *= mix(0.80, 1.04, edge);
    scale_color *= 1.0 - pore * 0.10;
    ALBEDO = scale_color;
    ROUGHNESS = mix(0.72, 0.91, edge);
    SPECULAR = 0.24;
}
"""
    var skin_tints := {
        "raptor": Color(0.20, 0.43, 0.18),
        "triceratops": Color(0.46, 0.34, 0.19),
        "stegosaurus": Color(0.28, 0.39, 0.22),
        "brachiosaurus": Color(0.36, 0.48, 0.29),
        "ankylosaurus": Color(0.31, 0.38, 0.24),
        "parasaurolophus": Color(0.34, 0.46, 0.28),
        "dilophosaurus": Color(0.16, 0.40, 0.28),
        "spinosaurus": Color(0.18, 0.34, 0.42),
        "pteranodon": Color(0.38, 0.29, 0.20),
        "boss_dragon": Color(0.34, 0.12, 0.10),
        "dinosaur": Color(0.20, 0.43, 0.19),
        "godzilla": Color(0.10, 0.23, 0.20),
        "baby_godzilla": Color(0.10, 0.23, 0.20),
        "boss_titan": Color(0.10, 0.23, 0.20),
    }
    var base_tint: Color = skin_tints[kind]
    var pending: Array[Node] = root.get_children()
    while not pending.is_empty():
        var node: Node = pending.pop_back()
        pending.append_array(node.get_children())
        if not node is MeshInstance3D or not node.has_meta("surface_tint"):
            continue
        var instance := node as MeshInstance3D
        var material := instance.material_override as StandardMaterial3D
        if material == null or not material.albedo_color.is_equal_approx(base_tint):
            continue
        var skin := ShaderMaterial.new()
        skin.shader = _reptile_skin_shader
        skin.set_shader_parameter("skin_tint", material.albedo_color)
        instance.material_override = skin

static func _sphere(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> void:
    var mesh := SphereMesh.new()
    mesh.radial_segments = 36
    mesh.rings = 24
    _add(parent, mesh, pos, size, color)

static func _capsule(parent: Node3D, pos: Vector3, size: Vector3, color: Color, rot: Vector3 = Vector3.ZERO) -> void:
    var mesh := CapsuleMesh.new()
    mesh.radial_segments = 24
    mesh.rings = 16
    _add(parent, mesh, pos, size, color, rot)

static func _cone(parent: Node3D, pos: Vector3, size: Vector3, color: Color, rot: Vector3 = Vector3.ZERO) -> void:
    var mesh := CylinderMesh.new()
    mesh.top_radius = 0.0
    mesh.radial_segments = 16
    _add(parent, mesh, pos, size, color, rot)

static func _build_species(root: Node3D, skin: Color, size: float, spiked: bool) -> void:
    var belly := skin.lightened(0.34)
    _sphere(root, Vector3(0, 1.25, 0.05), Vector3(0.72, 0.78, 1.18) * size, skin)
    _sphere(root, Vector3(0, 1.78, -0.78) * size, Vector3(0.42, 0.48, 0.62) * size, skin)
    _sphere(root, Vector3(0, 1.48, -0.03) * size, Vector3(0.54, 0.35, 0.92) * size, belly)
    _sphere(root, Vector3(0, 1.54, -1.02) * size, Vector3(0.31, 0.13, 0.48) * size, belly)
    # Отдельные брюшные щитки создают слоистый силуэт кожи и живота.
    for plate_index in 7:
        var plate_z := -0.72 + float(plate_index) * 0.25
        var plate_y := 1.22 + sin(float(plate_index) * 0.42) * 0.035
        _sphere(root, Vector3(0.0, plate_y * size, plate_z * size), Vector3(0.37, 0.055, 0.14) * size, belly.lightened(float(plate_index % 2) * 0.045))
    _capsule(root, Vector3(0, 1.10, 1.0) * size, Vector3(0.25, 1.18, 0.26) * size, skin, Vector3(PI * 0.5, 0, 0))
    for side in [-1.0, 1.0]:
        _capsule(root, Vector3(side * 0.46, 0.52, 0.20) * size, Vector3(0.30, 0.60, 0.32) * size, skin)
        _capsule(root, Vector3(side * 0.38, 1.35, -0.52) * size, Vector3(0.18, 0.42, 0.18) * size, skin)
        _sphere(root, Vector3(side * 0.33, 1.92, -1.05) * size, Vector3(0.085, 0.09, 0.07) * size, Color(1.0, 0.76, 0.12))
        _sphere(root, Vector3(side * 0.33, 1.92, -1.10) * size, Vector3(0.032, 0.045, 0.03) * size, Color(0.02, 0.02, 0.015))
        _capsule(root, Vector3(side * 0.33, 2.015, -1.04) * size, Vector3(0.13, 0.045, 0.07) * size, skin.darkened(0.16), Vector3(0, 0, side * -0.12))
        _sphere(root, Vector3(side * 0.16, 1.62, -1.27) * size, Vector3(0.055, 0.035, 0.045) * size, skin.darkened(0.38))
        _sphere(root, Vector3(side * 0.17, 1.78, -1.28) * size, Vector3(0.035, 0.025, 0.025) * size, skin.darkened(0.55))
        for toe in 3:
            _cone(root, Vector3(side * (0.46 + float(toe - 1) * 0.12), 0.28, -0.02) * size, Vector3(0.055, 0.16, 0.055) * size, Color(0.72, 0.68, 0.55), Vector3(PI, 0, 0))
    for tooth in 5:
        var tooth_x := (float(tooth) - 2.0) * 0.105 * size
        _cone(root, Vector3(tooth_x, 1.48 * size, -1.31 * size), Vector3(0.035, 0.11, 0.035) * size, Color(0.88, 0.84, 0.70), Vector3(PI, 0, 0))
    if spiked:
        for i in 7:
            _cone(root, Vector3(0, (2.05 - float(i) * 0.08) * size, (-0.78 + float(i) * 0.34) * size), Vector3(0.16, 0.38, 0.16) * size, skin.darkened(0.22))
    # Небольшие парные спинные щитки продолжают силуэт от плеч к основанию хвоста.
    for side in [-1.0, 1.0]:
        for i in 8:
            var ridge_z: float = -0.48 + float(i) * 0.29
            var ridge_y: float = 1.88 - float(i) * 0.075
            var ridge_size: float = 0.105 - float(i) * 0.006
            _cone(root, Vector3(side * 0.29 * size, ridge_y * size, ridge_z * size), Vector3(ridge_size, ridge_size * 1.65, ridge_size) * size, skin.lightened(0.12), Vector3(0, 0, side * -0.22))
    # Небольшие костяные щитки и чешуйчатый рисунок вдоль боков.
    var scale_mesh := SphereMesh.new()
    scale_mesh.radial_segments = 12
    scale_mesh.rings = 7
    for side in [-1.0, 1.0]:
        for row in 3:
            for index in 6:
                var scale_z: float = -0.62 + float(index) * 0.28
                var scale_y: float = 1.35 + float(row) * 0.25
                var scale_color := skin.lightened(0.10 + float((index + row) % 3) * 0.035)
                _add(root, scale_mesh, Vector3(side * 0.665, scale_y, scale_z) * size, Vector3(0.075, 0.065, 0.11) * size, scale_color)
    # Рельефные костяные щитки по позвоночнику и полосы на хвосте добавляют читаемый силуэт.
    for ridge_index in 9:
        var ridge_z := -0.52 + float(ridge_index) * 0.31
        var ridge_y := 1.91 - float(ridge_index) * 0.075
        var ridge_width := 0.12 - float(ridge_index) * 0.006
        _sphere(root, Vector3(0.0, ridge_y * size, ridge_z * size), Vector3(ridge_width, 0.075, 0.14) * size, skin.lightened(0.07))
    for band_index in 5:
        var band_z := 1.12 + float(band_index) * 0.27
        var band_width := 0.18 - float(band_index) * 0.018
        _sphere(root, Vector3(0.0, 1.18 - float(band_index) * 0.035, band_z) * size, Vector3(band_width, 0.095, 0.13) * size, skin.darkened(0.16))
    # Небольшие цветовые пятна разбивают слишком ровную окраску боков.
    for side in [-1.0, 1.0]:
        for mark_index in 5:
            var mark_z := -0.38 + float(mark_index) * 0.34
            var mark_y := 1.62 + float(mark_index % 2) * 0.13
            var mark_tint := skin.lightened(0.12) if mark_index % 2 == 0 else skin.darkened(0.12)
            _sphere(root, Vector3(side * 0.69, mark_y, mark_z) * size, Vector3(0.035, 0.055, 0.10) * size, mark_tint)
    if size > 1.5:
        for side in [-1.0, 1.0]:
            _sphere(root, Vector3(side * 0.25, 1.82, -1.20) * size, Vector3(0.13, 0.10, 0.12) * size, Color(0.92, 0.15, 0.04))


static func _build_stegosaurus_details(root: Node3D) -> void:
    var plate_color := Color(0.78, 0.48, 0.20)
    var plate_edge := Color(0.42, 0.24, 0.12)
    for i in 8:
        var z := -0.82 + float(i) * 0.34
        var y := 2.03 - float(i) * 0.055
        var side := -1.0 if i % 2 == 0 else 1.0
        _sphere(root, Vector3(side * 0.12, y, z), Vector3(0.12, 0.34, 0.23), plate_edge)
        _cone(root, Vector3(side * 0.12, y + 0.10, z), Vector3(0.18, 0.48, 0.20), plate_color, Vector3(0.0, 0.0, side * -0.10))
    for side in [-1.0, 1.0]:
        for i in 2:
            _cone(root, Vector3(side * 0.13, 1.42, 1.72 + float(i) * 0.28), Vector3(0.10, 0.34, 0.10), Color(0.78, 0.68, 0.48), Vector3(PI * 0.5, 0.0, side * -0.18))

static func _build_brachiosaurus_details(root: Node3D) -> void:
    var neck_color := Color(0.36, 0.48, 0.29)
    _capsule(root, Vector3(0.0, 2.48, -0.78), Vector3(0.48, 2.10, 0.48), neck_color, Vector3(0.22, 0.0, 0.0))
    _sphere(root, Vector3(0.0, 3.48, -1.18), Vector3(0.43, 0.38, 0.52), neck_color)
    _sphere(root, Vector3(0.0, 3.36, -1.58), Vector3(0.34, 0.18, 0.28), neck_color.lightened(0.08))
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.29, 3.55, -1.38), Vector3(0.065, 0.07, 0.06), Color(0.92, 0.72, 0.18))
        _sphere(root, Vector3(side * 0.29, 3.55, -1.43), Vector3(0.026, 0.04, 0.025), Color(0.025, 0.02, 0.015))

static func _build_ankylosaurus_details(root: Node3D) -> void:
    var armor := Color(0.48, 0.43, 0.29)
    for side in [-1.0, 1.0]:
        for row in 3:
            for i in 3:
                var z := -0.52 + float(i) * 0.48
                var y := 1.48 + float(row) * 0.20
                _sphere(root, Vector3(side * 0.58, y, z), Vector3(0.17, 0.15, 0.20), armor.lightened(float((i + row) % 2) * 0.08))
        _cone(root, Vector3(side * 0.62, 1.32, 0.62), Vector3(0.13, 0.34, 0.13), armor, Vector3(0.0, 0.0, side * -0.35))
    _capsule(root, Vector3(0.0, 1.12, 1.52), Vector3(0.28, 0.90, 0.28), Color(0.31, 0.35, 0.24), Vector3(PI * 0.5, 0.0, 0.0))
    _sphere(root, Vector3(0.0, 1.08, 2.02), Vector3(0.38, 0.34, 0.42), armor.darkened(0.08))

static func _build_dragon_details(root: Node3D) -> void:
    var hide := Color(0.30, 0.075, 0.055)
    var membrane := Color(0.20, 0.055, 0.045)
    var horn := Color(0.78, 0.48, 0.22)
    # Large bat-like wings with visible leading-edge spars.
    for side in [-1.0, 1.0]:
        var wing := PrismMesh.new()
        wing.size = Vector3(3.2, 0.16, 2.45)
        _add(root, wing, Vector3(side * 1.55, 1.95, 0.02), Vector3(1.0, 1.0, 1.0), membrane, Vector3(0.0, 0.0, side * -0.22))
        _capsule(root, Vector3(side * 2.55, 2.05, 0.05), Vector3(0.10, 0.10, 1.75), horn, Vector3(0.0, 0.0, PI * 0.5))
        for finger in 3:
            _capsule(root, Vector3(side * (1.35 + float(finger) * 0.48), 1.94 - float(finger) * 0.13, -0.15 - float(finger) * 0.24), Vector3(0.055, 0.055, 1.15 - float(finger) * 0.18), hide, Vector3(0.0, 0.0, side * -0.35))
        _cone(root, Vector3(side * 0.34, 2.22, -1.18), Vector3(0.13, 0.58, 0.13), horn, Vector3(PI * 0.5, 0.0, side * -0.24))
        _cone(root, Vector3(side * 0.58, 2.12, -0.88), Vector3(0.10, 0.38, 0.10), horn, Vector3(PI * 0.5, 0.0, side * -0.38))
    # Glowing throat core for the boss silhouette.
    var core := _sphere_emissive(root, Vector3(0.0, 1.48, -0.55), Vector3(0.28, 0.32, 0.20), Color(1.0, 0.20, 0.035), 1.4)
    core.name = "DragonInfernoCore"
    for i in 7:
        _cone(root, Vector3(0.0, 1.82 - float(i) * 0.06, 0.65 + float(i) * 0.26), Vector3(0.22 - float(i) * 0.018, 0.46 - float(i) * 0.035, 0.20), horn.darkened(0.12))

static func _build_titan_details(root: Node3D) -> void:
    var armor := Color(0.16, 0.34, 0.38)
    var crystal := Color(0.12, 0.72, 0.92)
    for side in [-1.0, 1.0]:
        for plate_index in 4:
            _sphere(root, Vector3(side * (0.90 + float(plate_index) * 0.035), 2.35 + float(plate_index) * 0.36, -0.58 + float(plate_index) * 0.31), Vector3(0.22, 0.28, 0.32), armor.lightened(float(plate_index) * 0.035))
        _cone(root, Vector3(side * 1.18, 2.92, -0.42), Vector3(0.18, 0.62, 0.18), crystal, Vector3(0.0, 0.0, side * -0.28))
    for i in 9:
        var z := -0.72 + float(i) * 0.43
        var y := 3.52 - absf(float(i) - 2.0) * 0.12
        _cone(root, Vector3(0.0, y, z), Vector3(0.30 - float(i) * 0.015, 0.70 - float(i) * 0.035, 0.28), crystal, Vector3(0.0, 0.0, PI * 0.5))
    _sphere_emissive(root, Vector3(0.0, 2.45, -1.02), Vector3(0.32, 0.44, 0.16), Color(0.08, 0.72, 1.0), 1.1)

static func _sphere_emissive(parent: Node3D, pos: Vector3, size: Vector3, color: Color, energy: float) -> MeshInstance3D:
    var mesh := SphereMesh.new()
    mesh.radial_segments = 24
    mesh.rings = 16
    var part := MeshInstance3D.new()
    part.mesh = mesh
    part.position = pos
    part.scale = size
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    material.emission_enabled = true
    material.emission = color
    material.emission_energy_multiplier = energy
    material.roughness = 0.28
    part.material_override = material
    parent.add_child(part)
    return part

static func _build_parasaurolophus_details(root: Node3D) -> void:
    var crest := CapsuleMesh.new()
    crest.radial_segments = 20
    crest.rings = 12
    _add(root, crest, Vector3(0.0, 2.22, -1.35), Vector3(0.13, 0.62, 0.16), Color(0.92, 0.48, 0.12), Vector3(PI * 0.5, 0.0, 0.0))
    _sphere(root, Vector3(0.0, 1.72, -1.20), Vector3(0.26, 0.12, 0.22), Color(0.28, 0.62, 0.38))

static func _build_dilophosaurus_details(root: Node3D) -> void:
    for side in [-1.0, 1.0]:
        _cone(root, Vector3(side * 0.19, 2.18, -1.02), Vector3(0.12, 0.48, 0.10), Color(0.95, 0.72, 0.20), Vector3(0.0, 0.0, side * -0.22))
        _sphere(root, Vector3(side * 0.30, 1.88, -0.82), Vector3(0.10, 0.12, 0.22), Color(0.90, 0.30, 0.12))

static func _build_triceratops_details(root: Node3D) -> void:
    var horn := Color(0.88, 0.78, 0.55)
    _cone(root, Vector3(-0.28, 2.25, -1.32), Vector3(0.10, 0.55, 0.10), horn, Vector3(PI * 0.5, 0, -0.25))
    _cone(root, Vector3(0.28, 2.25, -1.32), Vector3(0.10, 0.55, 0.10), horn, Vector3(PI * 0.5, 0, 0.25))
    _cone(root, Vector3(0, 2.02, -1.52), Vector3(0.08, 0.32, 0.08), horn, Vector3(PI * 0.5, 0, 0))
    _sphere(root, Vector3(0, 2.02, -0.78), Vector3(0.72, 0.60, 0.20), Color(0.55, 0.35, 0.20))

static func _build_spino_sail(root: Node3D) -> void:
    for i in 6:
        _cone(root, Vector3(0, 2.0 + float(i % 2) * 0.22, -0.42 + float(i) * 0.30), Vector3(0.12, 0.95, 0.12), Color(0.70, 0.32, 0.12), Vector3(0, 0, PI * 0.5))

static func _build_wings(root: Node3D) -> void:
    for side in [-1.0, 1.0]:
        var wing := PrismMesh.new()
        wing.size = Vector3(2.8, 0.10, 1.35)
        _add(root, wing, Vector3(side * 1.45, 1.72, 0.08), Vector3(1.0, 1.0, 1.0), Color(0.48, 0.30, 0.19), Vector3(0, 0, side * -0.18))
        _capsule(root, Vector3(side * 2.35, 1.65, 0.05), Vector3(0.07, 0.07, 1.05), Color(0.68, 0.51, 0.35), Vector3(0, 0, PI * 0.5))

static func _build_bear(root: Node3D) -> void:
    var fur := Color(0.30, 0.16, 0.085)
    var dark := Color(0.16, 0.085, 0.045)
    var muzzle := Color(0.48, 0.31, 0.19)
    _sphere(root, Vector3(0, 1.05, 0), Vector3(0.78, 0.92, 1.18), fur)
    _sphere(root, Vector3(0, 1.48, -0.48), Vector3(0.78, 0.78, 0.72), fur)
    _sphere(root, Vector3(0, 1.60, -0.94), Vector3(0.40, 0.30, 0.40), muzzle)
    _sphere(root, Vector3(0, 1.64, -1.18), Vector3(0.16, 0.12, 0.12), dark)
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.49, 1.98, -0.55), Vector3(0.22, 0.24, 0.18), fur)
        _sphere(root, Vector3(side * 0.49, 2.0, -0.66), Vector3(0.10, 0.12, 0.08), dark)
        _sphere(root, Vector3(side * 0.29, 1.70, -1.12), Vector3(0.075, 0.085, 0.055), Color(0.10, 0.07, 0.035))
        _capsule(root, Vector3(side * 0.48, 0.53, -0.52), Vector3(0.34, 0.58, 0.34), fur)
        _capsule(root, Vector3(side * 0.48, 0.53, 0.55), Vector3(0.34, 0.58, 0.34), fur)
        _sphere(root, Vector3(side * 0.48, 0.20, -0.57), Vector3(0.28, 0.16, 0.34), dark)
        _sphere(root, Vector3(side * 0.48, 0.20, 0.50), Vector3(0.28, 0.16, 0.34), dark)
        for claw in 3:
            _cone(root, Vector3(side * 0.48 + (float(claw) - 1.0) * 0.13, 0.12, -0.82), Vector3(0.07, 0.20, 0.07), Color(0.12, 0.10, 0.08), Vector3(PI, 0, 0))
    # Дополнительный объём шерсти на плечах и свет в глазах.
    for side in [-1.0, 1.0]:
        for i in 4:
            _sphere(root, Vector3(side * (0.48 + float(i) * 0.035), 1.35 + float(i) * 0.16, -0.22 + float(i) * 0.12), Vector3(0.13, 0.16, 0.13), fur.lightened(float(i) * 0.025))
        _sphere(root, Vector3(side * 0.29, 1.72, -1.17), Vector3(0.025, 0.025, 0.018), Color(1.0, 0.88, 0.62))
    _sphere(root, Vector3(0, 0.93, 0.95), Vector3(0.20, 0.20, 0.22), fur)

static func _build_dinosaur(root: Node3D, small: bool) -> void:
    var green := Color(0.20, 0.43, 0.19)
    var light := Color(0.48, 0.58, 0.25)
    var dark := Color(0.10, 0.25, 0.12)
    _sphere(root, Vector3(0, 1.25, 0.05), Vector3(0.70, 0.78, 1.18), green)
    _sphere(root, Vector3(0, 1.75, -0.68), Vector3(0.40, 0.78, 0.42), green)
    _sphere(root, Vector3(0, 2.18, -0.94), Vector3(0.48, 0.35, 0.68), green)
    _sphere(root, Vector3(0, 1.10, -0.04), Vector3(0.53, 0.34, 0.92), light)
    _sphere(root, Vector3(0, 1.98, -1.35), Vector3(0.36, 0.18, 0.38), dark)
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.34, 2.27, -1.12), Vector3(0.09, 0.09, 0.08), Color(1.0, 0.78, 0.12))
        _sphere(root, Vector3(side * 0.34, 2.27, -1.19), Vector3(0.035, 0.045, 0.035), Color(0.035, 0.025, 0.015))
        _capsule(root, Vector3(side * 0.48, 0.52, 0.12), Vector3(0.32, 0.62, 0.34), green)
        _capsule(root, Vector3(side * 0.40, 1.35, -0.52), Vector3(0.18, 0.40, 0.18), green, Vector3(0, 0, side * -0.35))
    for i in 5:
        _cone(root, Vector3(0, 1.95 - float(i) * 0.12, -0.25 + float(i) * 0.38), Vector3(0.18, 0.34, 0.18), dark, Vector3(PI, 0, 0))
    # Чешуя по бокам корпуса, ноздри, зубы и когти.
    for side in [-1.0, 1.0]:
        for row in 3:
            for i in 6:
                var z := -0.62 + float(i) * 0.25
                var y := 1.18 + float(row) * 0.20
                _sphere(root, Vector3(side * (0.53 + float(row) * 0.025), y, z), Vector3(0.07, 0.065, 0.09), light.darkened(float(i % 3) * 0.07))
        _sphere(root, Vector3(side * 0.20, 2.12, -1.48), Vector3(0.045, 0.035, 0.035), dark)
        for tooth in 3:
            _cone(root, Vector3(side * (0.19 + float(tooth) * 0.10), 1.88, -1.56), Vector3(0.045, 0.13, 0.045), Color(0.88, 0.84, 0.68), Vector3(PI, 0, 0))
        _cone(root, Vector3(side * 0.48, 0.24, -0.02), Vector3(0.07, 0.16, 0.07), Color(0.78, 0.76, 0.60))
    for i in 5:
        _sphere(root, Vector3(0, 1.95 - float(i) * 0.12, -0.25 + float(i) * 0.38), Vector3(0.12, 0.13, 0.13), light)
    _capsule(root, Vector3(0, 1.18, 1.05), Vector3(0.30, 1.25, 0.30), green, Vector3(PI * 0.5, 0, 0))
    if small:
        root.scale = Vector3.ONE * 0.62

static func _build_godzilla(root: Node3D, baby: bool) -> void:
    var scales := Color(0.10, 0.23, 0.20)
    var belly := Color(0.42, 0.43, 0.29)
    var plates := Color(0.20, 0.48, 0.55)
    _sphere(root, Vector3(0, 2.25, 0.12), Vector3(1.20, 1.48, 1.55), scales)
    _sphere(root, Vector3(0, 1.85, -0.38), Vector3(0.91, 1.02, 1.22), belly)
    _capsule(root, Vector3(0, 3.38, -0.83), Vector3(0.56, 1.18, 0.58), scales, Vector3(0.35, 0, 0))
    _sphere(root, Vector3(0, 4.12, -1.18), Vector3(0.72, 0.55, 0.92), scales)
    _sphere(root, Vector3(0, 3.91, -1.82), Vector3(0.53, 0.24, 0.62), scales)
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.48, 4.24, -1.50), Vector3(0.12, 0.10, 0.10), Color(1.0, 0.72, 0.08))
        _capsule(root, Vector3(side * 0.91, 1.12, -0.02), Vector3(0.48, 1.25, 0.52), scales)
        _capsule(root, Vector3(side * 1.02, 2.55, -0.55), Vector3(0.30, 0.85, 0.30), scales, Vector3(0, 0, side * 0.45))
        _sphere(root, Vector3(side * 0.91, 0.20, -0.02), Vector3(0.55, 0.24, 0.72), scales)
    for i in 6:
        var z: float = -0.82 + float(i) * 0.47
        var y: float = 3.48 - absf(float(i) - 2.0) * 0.12
        _cone(root, Vector3(0, y, z), Vector3(0.38, 0.72, 0.34), plates)
    # Мелкая чешуя на боках и дополнительные пластины на хвосте.
    for side in [-1.0, 1.0]:
        for row in 4:
            for i in 5:
                var z := -0.62 + float(i) * 0.30
                var y := 1.72 + float(row) * 0.25
                _sphere(root, Vector3(side * (0.91 + float(row) * 0.025), y, z), Vector3(0.075, 0.085, 0.10), scales.lightened(float((i + row) % 3) * 0.045))
        for claw in 3:
            _cone(root, Vector3(side * (0.92 + float(claw) * 0.12), 0.23, -0.30), Vector3(0.065, 0.19, 0.065), Color(0.72, 0.73, 0.66))
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.49, 4.25, -1.72), Vector3(0.055, 0.06, 0.045), Color(0.025, 0.018, 0.012))
        _sphere(root, Vector3(side * 0.50, 4.28, -1.75), Vector3(0.018, 0.02, 0.012), Color(1.0, 0.92, 0.72))
    _capsule(root, Vector3(0, 2.05, 1.55), Vector3(0.56, 2.0, 0.52), scales, Vector3(PI * 0.5, 0, 0))
    _sphere(root, Vector3(0, 1.86, 2.65), Vector3(0.48, 0.42, 0.65), scales)
    for i in 5:
        var tail_z := 1.1 + float(i) * 0.36
        _cone(root, Vector3(0, 2.28 - float(i) * 0.055, tail_z), Vector3(0.24 - float(i) * 0.025, 0.42 - float(i) * 0.035, 0.22), plates)
    if baby:
        root.scale = Vector3.ONE * 0.48

static func _build_egg(root: Node3D) -> void:
    var shell := Color(0.19, 0.36, 0.29)
    var egg := SphereMesh.new()
    egg.radial_segments = 12
    egg.rings = 8
    _add(root, egg, Vector3(0, 1.0, 0), Vector3(0.72, 1.05, 0.72), shell)
    for i in 7:
        var angle := TAU * float(i) / 7.0
        _sphere(root, Vector3(cos(angle) * 0.55, 0.85 + float(i % 3) * 0.38, sin(angle) * 0.55), Vector3(0.09, 0.12, 0.09), Color(0.42, 0.56, 0.34))

static func _build_lion(root: Node3D) -> void:
    var fur := Color(0.68, 0.43, 0.17)
    var mane := Color(0.38, 0.20, 0.08)
    _sphere(root, Vector3(0, 1.05, 0), Vector3(0.72, 0.78, 1.12), fur)
    _sphere(root, Vector3(0, 1.48, -0.65), Vector3(0.72, 0.78, 0.72), mane)
    _sphere(root, Vector3(0, 1.52, -1.08), Vector3(0.38, 0.28, 0.35), fur)
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.45, 1.85, -0.78), Vector3(0.16, 0.18, 0.13), fur)
        _sphere(root, Vector3(side * 0.29, 1.57, -1.31), Vector3(0.075, 0.085, 0.055), Color(0.95, 0.72, 0.16))
        _sphere(root, Vector3(side * 0.29, 1.57, -1.36), Vector3(0.03, 0.05, 0.025), Color(0.05, 0.035, 0.02))
        _capsule(root, Vector3(side * 0.45, 0.48, -0.48), Vector3(0.28, 0.58, 0.3), fur)
        _capsule(root, Vector3(side * 0.45, 0.48, 0.52), Vector3(0.28, 0.58, 0.3), fur)
    # Объёмные пряди гривы и детали морды.
    for i in 12:
        var a := TAU * float(i) / 12.0
        _sphere(root, Vector3(cos(a) * 0.58, 1.48 + sin(a) * 0.56, -0.72), Vector3(0.16, 0.22, 0.16), mane.lightened(float(i % 3) * 0.06))
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.12, 1.43, -1.37), Vector3(0.035, 0.035, 0.025), Color(0.04, 0.025, 0.015))
        _cone(root, Vector3(side * 0.23, 1.32, -1.27), Vector3(0.045, 0.12, 0.045), Color(0.92, 0.86, 0.72), Vector3(PI, 0, 0))
    _capsule(root, Vector3(0, 0.95, 1.15), Vector3(0.16, 1.0, 0.16), fur, Vector3(PI * 0.5, 0, 0))

static func _build_leviathan(root: Node3D) -> void:
    var deep := Color(0.08, 0.25, 0.34)
    var belly := Color(0.32, 0.52, 0.54)
    _sphere(root, Vector3(0, 1.2, 0), Vector3(1.0, 0.72, 2.0), deep)
    _sphere(root, Vector3(0, 1.0, -1.55), Vector3(0.72, 0.52, 0.85), deep)
    _sphere(root, Vector3(0, 0.85, -2.15), Vector3(0.58, 0.25, 0.58), belly)
    _sphere(root, Vector3(0, 1.0, -2.62), Vector3(0.43, 0.20, 0.24), deep)
    for side in [-1.0, 1.0]:
        _sphere(root, Vector3(side * 0.8, 0.9, -0.2), Vector3(0.65, 0.16, 0.85), deep)
        _sphere(root, Vector3(side * 0.22, 1.42, -1.9), Vector3(0.12, 0.12, 0.12), Color(0.95, 0.72, 0.12))
        _sphere(root, Vector3(side * 0.22, 1.42, -1.98), Vector3(0.045, 0.06, 0.04), Color(0.02, 0.03, 0.04))
        _cone(root, Vector3(side * 0.35, 0.98, -2.32), Vector3(0.12, 0.28, 0.12), Color(0.75, 0.83, 0.78))
    # Рёбра жабр, спинные плавники и хвостовой плавник.
    for side in [-1.0, 1.0]:
        for gill in 4:
            _capsule(root, Vector3(side * 0.72, 1.0, -1.20 + float(gill) * 0.18), Vector3(0.035, 0.30, 0.045), belly, Vector3(0, 0, side * 0.25))
    for fin in 5:
        var z := -0.65 + float(fin) * 0.48
        _cone(root, Vector3(0, 1.78, z), Vector3(0.18, 0.42, 0.20), belly)
    _sphere(root, Vector3(0, 1.35, 2.75), Vector3(0.18, 0.48, 0.62), belly)
    _capsule(root, Vector3(0, 1.35, 2.0), Vector3(0.42, 1.7, 0.42), deep, Vector3(PI * 0.5, 0, 0))
