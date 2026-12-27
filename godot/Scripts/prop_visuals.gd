extends RefCounted

const SurfaceMaterials = preload("res://Scripts/surface_materials.gd")
const RockVisuals = preload("res://Scripts/rock_visuals.gd")
## Набор процедурных низкополигональных моделей ресурсов, оружия и построек.

static func _mat(color: Color, metallic: float = 0.0) -> StandardMaterial3D:
    return SurfaceMaterials.make(color, 0.72, metallic, Vector3(3.0, 3.0, 3.0))

static func _cone_mesh(parent: Node3D, pos: Vector3, color: Color, scale: Vector3, rot: Vector3 = Vector3.ZERO) -> MeshInstance3D:
    var cone := CylinderMesh.new()
    cone.top_radius = 0.0
    cone.radial_segments = 10
    return _mesh(parent, cone, pos, color, scale, rot)

static func _mesh(parent: Node3D, shape: Mesh, pos: Vector3, color: Color, scale_value: Vector3 = Vector3.ONE, rot: Vector3 = Vector3.ZERO) -> MeshInstance3D:
    var n := MeshInstance3D.new()
    n.mesh = shape
    n.position = pos
    n.scale = scale_value
    n.rotation = rot
    n.material_override = _mat(color)
    parent.add_child(n)
    return n

static func _box(parent: Node3D, pos: Vector3, size: Vector3, color: Color, rot: Vector3 = Vector3.ZERO) -> void:
    var m := BoxMesh.new()
    m.size = size
    _mesh(parent, m, pos, color, Vector3.ONE, rot)

static func _sphere(parent: Node3D, pos: Vector3, scale_value: Vector3, color: Color) -> void:
    var m := SphereMesh.new()
    m.radial_segments = 20
    m.rings = 14
    _mesh(parent, m, pos, color, scale_value)

static func _cylinder(parent: Node3D, pos: Vector3, height: float, top: float, bottom: float, color: Color, rot: Vector3 = Vector3.ZERO) -> void:
    var m := CylinderMesh.new()
    m.height = height
    m.top_radius = top
    m.bottom_radius = bottom
    m.radial_segments = 8
    _mesh(parent, m, pos, color, Vector3.ONE, rot)

static func create_resource_node(kind: String) -> Node3D:
    var root := Node3D.new()
    root.name = "Harvestable_" + kind
    if kind == "resource_tree":
        _cylinder(root, Vector3(0.0, 1.65, 0.0), 3.3, 0.18, 0.34, Color(0.25, 0.13, 0.065))
        _cylinder(root, Vector3(0.0, 2.45, 0.0), 1.55, 0.07, 0.15, Color(0.30, 0.17, 0.08), Vector3(0.0, 0.0, 0.65))
        _cylinder(root, Vector3(-0.45, 2.7, 0.12), 1.35, 0.06, 0.13, Color(0.30, 0.17, 0.08), Vector3(0.0, 0.0, -0.55))
        for index in 7:
            var angle := TAU * float(index) / 7.0
            var crown_color := Color(0.055, 0.25, 0.075).lightened(float(index % 3) * 0.055)
            _sphere(root, Vector3(cos(angle) * 0.68, 3.65 + float(index % 2) * 0.28, sin(angle) * 0.62), Vector3(0.92, 0.82, 0.88), crown_color)
        _sphere(root, Vector3(0.0, 4.1, 0.0), Vector3(0.82, 0.75, 0.82), Color(0.09, 0.32, 0.09))
        # Неровные корни и кольца коры делают добываемое дерево объёмнее.
        for root_index in 4:
            var root_angle := TAU * float(root_index) / 4.0
            _cylinder(root, Vector3(cos(root_angle) * 0.34, 0.20, sin(root_angle) * 0.34), 0.78, 0.055, 0.12, Color(0.22, 0.115, 0.055), Vector3(0.0, 0.0, root_angle))
        for bark_ring in 5:
            _cylinder(root, Vector3(0.0, 0.55 + float(bark_ring) * 0.43, 0.0), 0.07, 0.185, 0.185, Color(0.18, 0.095, 0.045))
        for branch_index in 3:
            var branch_angle := TAU * float(branch_index) / 3.0 + 0.4
            _cylinder(root, Vector3(cos(branch_angle) * 0.34, 2.85, sin(branch_angle) * 0.34), 0.92, 0.055, 0.11, Color(0.27, 0.14, 0.065), Vector3(sin(branch_angle) * 0.7, 0.0, cos(branch_angle) * -0.7))
    else:
        var ore_base := Color(0.25, 0.28, 0.28)
        var ore_shard := Color(0.48, 0.55, 0.57)
        if kind == "ore_crystal":
            ore_base = Color(0.12, 0.22, 0.27)
            ore_shard = Color(0.10, 0.72, 0.95)
        elif kind == "ore_sulfur":
            ore_base = Color(0.27, 0.22, 0.12)
            ore_shard = Color(0.95, 0.65, 0.12)
        elif kind == "ore_gold":
            ore_base = Color(0.28, 0.22, 0.12)
            ore_shard = Color(1.0, 0.72, 0.12)
        elif kind == "ore_coal":
            ore_base = Color(0.075, 0.085, 0.09)
            ore_shard = Color(0.18, 0.16, 0.14)
        var rock_visuals = load("res://Scripts/rock_visuals.gd")
        var main_rock := MeshInstance3D.new()
        main_rock.mesh = rock_visuals.create_rock_mesh(0.92, 1.12, abs(kind.hash()) + 17)
        main_rock.position = Vector3(0.0, 0.50, 0.0)
        main_rock.material_override = rock_visuals.make_rock_material(ore_base)
        root.add_child(main_rock)
        for cluster_index in 3:
            var cluster_rock := MeshInstance3D.new()
            var cluster_radius := 0.34 + float(cluster_index % 2) * 0.10
            cluster_rock.mesh = RockVisuals.create_rock_mesh(cluster_radius, cluster_radius * 1.25, cluster_index + 31)
            cluster_rock.position = Vector3(-0.62 + float(cluster_index) * 0.60, 0.22 + float(cluster_index % 2) * 0.10, 0.24 if cluster_index % 2 == 0 else -0.22)
            cluster_rock.material_override = RockVisuals.make_rock_material(ore_base.lightened(0.12))
            root.add_child(cluster_rock)
        # Surface seams make the vein look embedded in rock rather than pasted onto it.
        for vein_index in 5:
            var vein_angle := TAU * float(vein_index) / 5.0 + 0.22
            _cylinder(root, Vector3(cos(vein_angle) * 0.72, 0.48 + float(vein_index % 2) * 0.18, sin(vein_angle) * 0.56), 0.075, 0.035, 0.045, ore_shard, Vector3(0.45 * cos(vein_angle), vein_angle * 0.12, 0.45 * sin(vein_angle)))
        for pebble_index in 8:
            var pebble_angle := TAU * float(pebble_index) / 8.0
            var pebble_size := 0.06 + float(pebble_index % 3) * 0.018
            _sphere(root, Vector3(cos(pebble_angle) * 0.82, 0.20 + float(pebble_index % 4) * 0.09, sin(pebble_angle) * 0.72), Vector3(pebble_size, pebble_size * 0.72, pebble_size), ore_base.darkened(0.12))
        for index in 7:
            var angle := TAU * float(index) / 5.0
            var crystal := PrismMesh.new()
            crystal.size = Vector3(0.18 + float(index % 3) * 0.035, 0.72 + float(index % 2) * 0.25, 0.22)
            _mesh(root, crystal, Vector3(cos(angle) * 0.48, 0.84 + float(index % 2) * 0.08, sin(angle) * 0.48), ore_shard)
    return root

static func create_resource(kind: String) -> Node3D:
    var root := Node3D.new()
    root.name = "Resource_" + kind
    match kind:
        "wood":
            _box(root, Vector3(0, 0.12, 0), Vector3(0.9, 0.24, 0.24), Color(0.42, 0.23, 0.10), Vector3(0, 0, 0.12))
            _box(root, Vector3(0, 0.34, 0), Vector3(0.72, 0.18, 0.18), Color(0.56, 0.34, 0.16), Vector3(0, 0, -0.12))
            _cylinder(root, Vector3(-0.47, 0.12, 0), 0.25, 0.12, 0.12, Color(0.72, 0.53, 0.31), Vector3(0, 0, PI * 0.5))
        "stone":
            _sphere(root, Vector3(0, 0.23, 0), Vector3(0.55, 0.42, 0.48), Color(0.40, 0.43, 0.44))
            _sphere(root, Vector3(0.25, 0.16, 0.12), Vector3(0.25, 0.22, 0.28), Color(0.53, 0.55, 0.54))
        "fiber":
            for i in 5:
                _cylinder(root, Vector3((float(i) - 2.0) * 0.09, 0.27, 0), 0.58, 0.025, 0.045, Color(0.55, 0.43, 0.20), Vector3(0, 0, (float(i) - 2.0) * 0.12))
        "metal", "hq_metal":
            var metal_color := Color(0.46, 0.53, 0.57) if kind == "metal" else Color(0.25, 0.68, 0.76)
            _box(root, Vector3(0, 0.22, 0), Vector3(0.56, 0.38, 0.48), metal_color)
            _box(root, Vector3(0, 0.44, 0), Vector3(0.38, 0.12, 0.34), metal_color.lightened(0.18))
        "meat":
            _sphere(root, Vector3(0, 0.20, 0), Vector3(0.48, 0.30, 0.36), Color(0.62, 0.17, 0.15))
            _sphere(root, Vector3(0.31, 0.18, 0), Vector3(0.15, 0.13, 0.14), Color(0.82, 0.65, 0.55))
        "water":
            var bottle := CylinderMesh.new()
            bottle.height = 0.62
            bottle.top_radius = 0.16
            bottle.bottom_radius = 0.20
            _mesh(root, bottle, Vector3(0, 0.32, 0), Color(0.10, 0.48, 0.76, 0.82))
            _cylinder(root, Vector3(0, 0.68, 0), 0.10, 0.09, 0.09, Color(0.85, 0.78, 0.30))
        _:
            _box(root, Vector3(0, 0.2, 0), Vector3(0.5, 0.4, 0.5), Color(0.7, 0.2, 0.7))
    return root

static func create_building(kind: String, building_level: int = 1) -> Node3D:
    var root := Node3D.new()
    root.name = "Building_" + kind
    var wood := Color(0.39, 0.23, 0.12)
    var plank := Color(0.53, 0.34, 0.19)
    var stone := Color(0.38, 0.40, 0.40)
    match kind:
        "foundation":
            for x in 3:
                for z in 3:
                    _box(root, Vector3((float(x) - 1.0) * 0.95, 0.18, (float(z) - 1.0) * 0.95), Vector3(0.88, 0.32, 0.88), plank)
            _box(root, Vector3(0, 0.36, 0), Vector3(3.0, 0.12, 3.0), wood)
            for x in [-1.0, 0.0, 1.0]:
                _box(root, Vector3(x, 0.46, 0), Vector3(0.055, 0.08, 2.85), Color(0.25, 0.15, 0.08))
            # Торцевые балки, металлические крепления и видимые гвозди.
            for z in [-1.38, 1.38]:
                _box(root, Vector3(0, 0.49, z), Vector3(2.9, 0.10, 0.12), wood)
            for x in [-1.35, 1.35]:
                for z in [-1.35, 1.35]:
                    _box(root, Vector3(x, 0.55, z), Vector3(0.16, 0.12, 0.16), Color(0.24, 0.27, 0.28))
                    _sphere(root, Vector3(x, 0.62, z), Vector3(0.035, 0.025, 0.035), Color(0.72, 0.72, 0.68))
        "wall":
            for i in 5:
                _box(root, Vector3(0, 0.25 + float(i) * 0.48, 0), Vector3(3.0, 0.44, 0.22), plank)
            for x in [-0.95, 0.0, 0.95]:
                _box(root, Vector3(x, 1.2, -0.13), Vector3(0.055, 2.35, 0.035), wood)
            for x in [-1.35, 1.35]:
                _box(root, Vector3(x, 1.2, 0), Vector3(0.18, 2.5, 0.32), wood)
            # Диагональные распорки придают стене конструктивную жёсткость.
            _box(root, Vector3(-0.68, 1.20, -0.15), Vector3(0.12, 2.05, 0.10), wood, Vector3(0, 0, -0.55))
            _box(root, Vector3(0.68, 1.20, -0.15), Vector3(0.12, 2.05, 0.10), wood, Vector3(0, 0, 0.55))
            for x in [-1.25, 1.25]:
                for y in [0.48, 0.96, 1.44, 1.92]:
                    _sphere(root, Vector3(x, y, -0.18), Vector3(0.035, 0.035, 0.025), Color(0.72, 0.68, 0.55))
        "door":
            for i in 5:
                _box(root, Vector3(0, 0.25 + float(i) * 0.48, 0), Vector3(1.35, 0.44, 0.20), plank)
            _box(root, Vector3(-0.72, 1.2, 0), Vector3(0.16, 2.5, 0.3), wood)
            _box(root, Vector3(0.72, 1.2, 0), Vector3(0.16, 2.5, 0.3), wood)
            _sphere(root, Vector3(0.48, 1.2, -0.16), Vector3(0.08, 0.08, 0.08), Color(0.85, 0.68, 0.25))
            _box(root, Vector3(0, 2.43, -0.14), Vector3(1.55, 0.14, 0.12), wood)
            for y in [0.38, 2.0]:
                for x in [-0.55, 0.55]:
                    _box(root, Vector3(x, y, -0.17), Vector3(0.10, 0.28, 0.055), Color(0.25, 0.28, 0.29))
            _sphere(root, Vector3(0.48, 1.2, -0.23), Vector3(0.045, 0.045, 0.035), Color(0.96, 0.82, 0.42))
        "chest":
            _box(root, Vector3(0, 0.42, 0), Vector3(1.4, 0.8, 0.9), wood)
            _box(root, Vector3(0, 0.86, 0), Vector3(1.45, 0.18, 0.96), plank)
            _box(root, Vector3(0, 0.53, -0.47), Vector3(0.20, 0.34, 0.06), Color(0.75, 0.59, 0.22))
            # Металлические углы, обручи и замочная скважина.
            for x in [-0.62, 0.62]:
                _box(root, Vector3(x, 0.44, -0.465), Vector3(0.10, 0.78, 0.055), Color(0.30, 0.34, 0.36))
                _box(root, Vector3(x, 0.87, 0), Vector3(0.10, 0.12, 0.92), Color(0.30, 0.34, 0.36))
            _sphere(root, Vector3(0, 0.55, -0.52), Vector3(0.055, 0.07, 0.025), Color(0.12, 0.13, 0.14))
            for x in [-0.45, 0.45]:
                _sphere(root, Vector3(x, 0.87, -0.50), Vector3(0.035, 0.035, 0.025), Color(0.82, 0.76, 0.58))
        "workbench":
            _box(root, Vector3(0, 0.88, 0), Vector3(2.0, 0.16, 1.15), wood)
            for x in [-0.78, 0.78]:
                for z in [-0.40, 0.40]:
                    _box(root, Vector3(x, 0.43, z), Vector3(0.13, 0.86, 0.13), plank)
            _box(root, Vector3(0, 1.02, -0.28), Vector3(0.72, 0.08, 0.38), Color(0.24, 0.27, 0.27))
            _box(root, Vector3(0.0, 1.12, -0.28), Vector3(0.46, 0.10, 0.22), Color(0.62, 0.65, 0.64))
            _cylinder(root, Vector3(0.58, 1.12, 0.20), 0.52, 0.08, 0.08, Color(0.55, 0.58, 0.60), Vector3(0, 0, PI * 0.5))
            _box(root, Vector3(-0.45, 1.02, 0.18), Vector3(0.30, 0.16, 0.30), Color(0.35, 0.22, 0.12))
        "road":
            # Утрамбованная грунтовая дорога с гравием, колеями и деревянными ограничителями.
            var road_base := BoxMesh.new()
            road_base.size = Vector3(3.2, 0.16, 5.0)
            _mesh(root, road_base, Vector3(0, 0.08, 0), Color(0.34, 0.27, 0.18))
            for i in 38:
                var px := sin(float(i) * 12.73) * 1.35
                var pz := -2.35 + float(i) * 0.125
                var pebble := SphereMesh.new()
                pebble.radial_segments = 6
                pebble.rings = 4
                var pebble_color := Color(0.43, 0.40, 0.32) if i % 3 == 0 else Color(0.27, 0.25, 0.21)
                _mesh(root, pebble, Vector3(px, 0.17, pz), pebble_color, Vector3(0.12, 0.035, 0.16))
            for side in [-1.0, 1.0]:
                for i in 5:
                    var edge_stone := SphereMesh.new()
                    edge_stone.radial_segments = 7
                    edge_stone.rings = 4
                    _mesh(root, edge_stone, Vector3(side * 1.48, 0.16, -2.0 + float(i) * 0.95), Color(0.36, 0.35, 0.30), Vector3(0.20, 0.10, 0.24))
        "barrel":
            _cylinder(root, Vector3(0, 0.58, 0), 1.12, 0.42, 0.42, Color(0.34, 0.20, 0.11))
            for y in [0.18, 0.48, 0.82, 1.02]:
                _cylinder(root, Vector3(0, y, 0), 0.075, 0.445, 0.445, Color(0.28, 0.31, 0.31))
            _cylinder(root, Vector3(0, 1.15, 0), 0.10, 0.39, 0.39, Color(0.40, 0.25, 0.14))
            _cylinder(root, Vector3(0.16, 1.205, 0.06), 0.025, 0.065, 0.065, Color(0.18, 0.20, 0.20))
        "campfire":
            root.add_to_group("egg_heat_source")
            root.set_meta("heat_radius", 10.0)
            for i in 8:
                var a := TAU * float(i) / 8.0
                _cylinder(root, Vector3(cos(a) * 0.62, 0.12, sin(a) * 0.62), 0.28, 0.15, 0.15, stone, Vector3(0, 0, PI * 0.5))
            _cylinder(root, Vector3(0, 0.24, 0), 0.48, 0.13, 0.20, Color(0.30, 0.13, 0.06), Vector3(0, 0, PI * 0.5))
            var flame := CylinderMesh.new()
            flame.top_radius = 0.0
            flame.radial_segments = 8
            var flame_node := _mesh(root, flame, Vector3(0, 0.65, 0), Color(1.0, 0.32, 0.04), Vector3(0.48, 0.95, 0.48))
            var flame_material := flame_node.material_override as StandardMaterial3D
            flame_material.emission_enabled = true
            flame_material.emission = Color(1.0, 0.18, 0.025)
            flame_material.emission_energy_multiplier = 1.4
            for i in 5:
                var a := TAU * float(i) / 5.0
                var ember_node := _mesh(root, SphereMesh.new(), Vector3(cos(a) * 0.20, 0.38, sin(a) * 0.20), Color(1.0, 0.32, 0.035), Vector3(0.08, 0.05, 0.08))
                var ember_mat := ember_node.material_override as StandardMaterial3D
                ember_mat.emission_enabled = true
                ember_mat.emission = Color(1.0, 0.22, 0.025)
                ember_mat.emission_energy_multiplier = 0.8
        _:
            _box(root, Vector3(0, 0.5, 0), Vector3(2.0, 1.0, 0.3), wood)
    # Дополнительная фактура: торцы досок, стыки, крепёж и каменная кладка.
    if kind in ["foundation", "wall", "door"]:
        for board_index in 5:
            var board_y := 0.28 + float(board_index) * 0.47
            for side in [-1.0, 1.0]:
                _box(root, Vector3(side * 1.05, board_y, -0.125), Vector3(0.42, 0.025, 0.018), wood.lightened(0.12))
        for bolt_x in [-1.30, 1.30]:
            for bolt_y in [0.42, 0.92, 1.42, 1.92]:
                _sphere(root, Vector3(bolt_x, bolt_y, -0.205), Vector3(0.035, 0.035, 0.025), Color(0.20, 0.23, 0.24))
    if kind == "foundation" or kind == "wall":
        for course in 4:
            var course_y := 0.22 + float(course) * 0.18
            for block_index in 5:
                var block_x := -1.20 + float(block_index) * 0.60
                if (course + block_index) % 2 == 0:
                    _box(root, Vector3(block_x, course_y, 0.16), Vector3(0.54, 0.14, 0.20), stone.darkened(0.08))
    # Visible upgrade tiers: wood -> stone -> metal.
    var tier := clampi(building_level, 1, 3)
    if tier >= 2 and kind in ["foundation", "wall", "door", "chest"]:
        var tier_stone := Color(0.39, 0.43, 0.43) if tier == 2 else Color(0.22, 0.28, 0.31)
        var metal := Color(0.62, 0.69, 0.72) if tier == 3 else Color(0.27, 0.31, 0.32)
        match kind:
            "foundation":
                for x in [-1.0, 0.0, 1.0]:
                    _box(root, Vector3(x, 0.56, 0.0), Vector3(0.18, 0.18, 2.85), tier_stone)
                if tier == 3:
                    for x in [-1.32, 1.32]:
                        _box(root, Vector3(x, 0.58, 0.0), Vector3(0.10, 0.20, 2.9), metal)
            "wall":
                for x in [-1.22, 0.0, 1.22]:
                    _box(root, Vector3(x, 1.20, -0.22), Vector3(0.16, 2.45, 0.16), tier_stone)
                if tier == 3:
                    for y in [0.35, 2.05]:
                        _box(root, Vector3(0.0, y, -0.25), Vector3(2.85, 0.12, 0.12), metal)
            "door":
                for x in [-0.62, 0.62]:
                    _box(root, Vector3(x, 1.20, -0.19), Vector3(0.12, 2.35, 0.10), tier_stone)
                if tier == 3:
                    _box(root, Vector3(0.0, 1.20, -0.24), Vector3(1.42, 0.12, 0.08), metal)
            "chest":
                for x in [-0.62, 0.62]:
                    _box(root, Vector3(x, 0.58, -0.51), Vector3(0.12, 0.72, 0.07), tier_stone)
                if tier == 3:
                    _box(root, Vector3(0.0, 0.88, -0.53), Vector3(1.25, 0.10, 0.06), metal)
    return root

static func create_weapon(kind: String) -> Node3D:
    var root := Node3D.new()
    root.name = "Weapon_" + kind
    var wood := Color(0.38, 0.22, 0.11)
    var steel := Color(0.55, 0.62, 0.66)
    match kind:
        "grenade", "bomb", "c4":
            _cylinder(root, Vector3.ZERO, 0.34, 0.17, 0.17, Color(0.20, 0.27, 0.16))
            _sphere(root, Vector3(0, 0.22, 0), Vector3(0.09, 0.12, 0.09), Color(0.72, 0.62, 0.28))
            _box(root, Vector3(0, -0.22, 0), Vector3(0.12, 0.08, 0.12), Color(0.16, 0.18, 0.16))
        "club":
            _cylinder(root, Vector3(0, 0, 0), 0.95, 0.09, 0.14, wood, Vector3(0, 0, PI * 0.5))
            _sphere(root, Vector3(0.46, 0, 0), Vector3(0.20, 0.16, 0.18), wood)
        "spear":
            _cylinder(root, Vector3(0, 0, 0), 1.5, 0.045, 0.06, wood, Vector3(0, 0, PI * 0.5))
            _cone_mesh(root, Vector3(0.82, 0, 0), steel, Vector3(0.28, 0.16, 0.16), Vector3(0, 0, -PI * 0.5))
        "advanced_spear":
            _cylinder(root, Vector3(0, 0, 0), 1.85, 0.052, 0.070, wood, Vector3(0, 0, PI * 0.5))
            _cone_mesh(root, Vector3(1.02, 0, 0), Color(0.72, 0.82, 0.86), Vector3(0.34, 0.20, 0.20), Vector3(0, 0, -PI * 0.5))
        "bow":
            _cylinder(root, Vector3(0, 0, 0), 1.0, 0.035, 0.035, wood, Vector3(0, 0, PI * 0.5))
            _cylinder(root, Vector3(0, 0, 0), 0.92, 0.012, 0.012, Color(0.83, 0.75, 0.58), Vector3(0, 0, PI * 0.5))
        "pistol", "shotgun", "rifle", "rpg":
            var length := 1.0 if kind == "pistol" else (1.65 if kind == "rpg" else 1.45)
            _box(root, Vector3(0, 0, 0), Vector3(length, 0.22, 0.20), Color(0.18, 0.21, 0.22))
            _box(root, Vector3(-0.05, -0.19, 0), Vector3(0.25, 0.34, 0.18), wood)
            _cylinder(root, Vector3(length * 0.55, 0.02, 0), length * 0.42, 0.055, 0.07, steel, Vector3(0, 0, PI * 0.5))
            # Прицельные элементы, магазин, спусковая скоба и насадки ствола.
            _box(root, Vector3(-0.08, -0.15, 0), Vector3(0.22, 0.24, 0.16), Color(0.12, 0.14, 0.15))
            _box(root, Vector3(length * 0.12, 0.16, 0), Vector3(0.28, 0.10, 0.16), Color(0.10, 0.12, 0.13))
            _box(root, Vector3(length * 0.12, 0.23, 0), Vector3(0.10, 0.08, 0.10), steel)
            _cylinder(root, Vector3(length * 0.82, 0.02, 0), 0.08, 0.085, 0.085, Color(0.12, 0.13, 0.14), Vector3(0, 0, PI * 0.5))
            if kind in ["rifle", "shotgun"]:
                _box(root, Vector3(-0.18, -0.32, 0), Vector3(0.30, 0.40, 0.16), Color(0.16, 0.18, 0.17))
                _box(root, Vector3(length * 0.28, 0.14, 0), Vector3(0.32, 0.06, 0.10), Color(0.24, 0.27, 0.25))
            if kind == "pistol":
                _box(root, Vector3(0.02, 0.15, 0), Vector3(0.10, 0.07, 0.08), steel)
            if kind == "rpg":
                _cylinder(root, Vector3(0.12, 0.02, 0), 1.7, 0.18, 0.18, Color(0.30, 0.37, 0.20), Vector3(0, 0, PI * 0.5))
                _cylinder(root, Vector3(0.84, 0.02, 0), 0.12, 0.22, 0.22, Color(0.18, 0.22, 0.16), Vector3(0, 0, PI * 0.5))
    return root

static func create_tool(kind: String) -> Node3D:
    var root := Node3D.new()
    root.name = "Tool_" + kind
    var wood := Color(0.38, 0.22, 0.11)
    var steel := Color(0.55, 0.61, 0.64)
    _cylinder(root, Vector3(0, 0, 0), 1.15, 0.055, 0.07, wood, Vector3(0, 0, PI * 0.5))
    var wrap := Color(0.22, 0.14, 0.085)
    for band_index in 3:
        _cylinder(root, Vector3(-0.27 + float(band_index) * 0.12, 0.0, 0.0), 0.075, 0.068, 0.068, wrap, Vector3(0, 0, PI * 0.5))
    match kind:
        "pickaxe":
            var pick_head := BoxMesh.new()
            pick_head.size = Vector3(0.88, 0.13, 0.16)
            var head := _mesh(root, pick_head, Vector3(0.47, 0.14, 0.0), steel)
            head.material_override = _mat(steel, 0.72)
            for side in [-1.0, 1.0]:
                _cone_mesh(root, Vector3(0.47 + side * 0.52, 0.14, 0.0), steel, Vector3(0.29, 0.09, 0.09), Vector3(0, 0, -PI * 0.5 * side))
            _cylinder(root, Vector3(0.04, 0.0, 0.0), 0.18, 0.092, 0.092, Color(0.28, 0.30, 0.29), Vector3(0, 0, PI * 0.5))
        "hatchet":
            var axe_head := PrismMesh.new()
            axe_head.size = Vector3(0.52, 0.62, 0.13)
            var blade := _mesh(root, axe_head, Vector3(0.48, 0.16, 0.0), steel)
            blade.material_override = _mat(steel, 0.72)
            var blade_edge := PrismMesh.new()
            blade_edge.size = Vector3(0.12, 0.55, 0.15)
            var edge := _mesh(root, blade_edge, Vector3(0.76, 0.16, 0.0), Color(0.78, 0.82, 0.82))
            edge.material_override = _mat(Color(0.78, 0.82, 0.82), 0.78)
            _cylinder(root, Vector3(0.12, 0.13, 0.0), 0.16, 0.10, 0.10, Color(0.30, 0.32, 0.31), Vector3(0, 0, PI * 0.5))
        "sickle":
            _cone_mesh(root, Vector3(0.55, 0.22, 0), steel, Vector3(0.45, 0.12, 0.10), Vector3(0, 0, -0.7))
        _:
            _box(root, Vector3(0.52, 0.12, 0), Vector3(0.28, 0.30, 0.12), steel)
    return root

static func create_armor(kind: String) -> Node3D:
    var root := Node3D.new()
    root.name = "Armor_" + kind
    var base := Color(0.24, 0.28, 0.30)
    if kind == "steel":
        base = Color(0.42, 0.50, 0.54)
    elif kind not in ["metal", "heavy"]:
        base = Color(0.34, 0.29, 0.20)
    _box(root, Vector3(0, 0.55, 0), Vector3(0.92, 0.95, 0.38), base)
    _box(root, Vector3(-0.54, 0.88, 0), Vector3(0.34, 0.28, 0.40), base.lightened(0.12))
    _box(root, Vector3(0.54, 0.88, 0), Vector3(0.34, 0.28, 0.40), base.lightened(0.12))
    _box(root, Vector3(0, 1.16, 0), Vector3(0.72, 0.12, 0.34), base.darkened(0.12))
    return root

static func create_vehicle(kind: String) -> Node3D:
    var root := Node3D.new()
    root.name = "Vehicle_" + kind
    var body_color := Color(0.24, 0.31, 0.20)
    if kind == "buggy":
        _box(root, Vector3(0, 0.72, 0), Vector3(2.2, 0.42, 1.25), body_color)
        _box(root, Vector3(0, 1.12, 0.12), Vector3(1.35, 0.12, 0.95), Color(0.16, 0.19, 0.17))
        for x in [-0.82, 0.82]:
            for z in [-0.62, 0.62]:
                _cylinder(root, Vector3(x, 0.38, z), 0.34, 0.34, 0.34, Color(0.07, 0.075, 0.07), Vector3(PI * 0.5, 0, 0))
        for x in [-0.55, 0.55]:
            _cylinder(root, Vector3(x, 1.35, 0.1), 0.72, 0.045, 0.045, Color(0.40, 0.44, 0.43))
    elif kind == "helicopter":
        _box(root, Vector3(0, 0.85, 0), Vector3(1.5, 0.72, 2.2), Color(0.22, 0.34, 0.23))
        _sphere(root, Vector3(0, 1.0, -0.88), Vector3(0.58, 0.42, 0.52), Color(0.30, 0.43, 0.48))
        _cylinder(root, Vector3(0, 1.42, 0), 0.10, 0.08, 0.08, Color(0.16, 0.18, 0.17))
        _box(root, Vector3(0, 1.48, 0), Vector3(5.2, 0.055, 0.16), Color(0.18, 0.20, 0.18))
        _box(root, Vector3(0, 1.48, 0), Vector3(0.16, 0.055, 5.2), Color(0.18, 0.20, 0.18))
        _cylinder(root, Vector3(0, 0.25, 0), 0.08, 0.08, 0.08, Color(0.16, 0.18, 0.17))
        _box(root, Vector3(0, 0.20, 0), Vector3(2.0, 0.08, 0.08), Color(0.16, 0.18, 0.17))
    elif kind == "crusher":
        _box(root, Vector3(0, 0.8, 0), Vector3(2.0, 1.5, 1.5), Color(0.34, 0.36, 0.34))
        _box(root, Vector3(0, 1.65, 0), Vector3(1.25, 0.22, 1.25), Color(0.20, 0.23, 0.22))
        _cylinder(root, Vector3(0, 0.8, 0), 1.1, 0.55, 0.55, Color(0.18, 0.20, 0.20))
        for x in [-0.7, 0.7]:
            _cylinder(root, Vector3(x, 0.3, 0.62), 0.45, 0.24, 0.24, Color(0.11, 0.12, 0.12), Vector3(PI * 0.5, 0, 0))
    return root
