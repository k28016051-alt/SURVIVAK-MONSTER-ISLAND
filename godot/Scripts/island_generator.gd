extends Node3D
## Лёгкий процедурный блок-аут острова: холмы, деревья, камни и вода.
@export var island_radius := 92.0
@export var hill_count := 18
@export var tree_count := 72
@export var rock_count := 42
var _rng := RandomNumberGenerator.new()

func _ready() -> void:
    _rng.seed = 734921
    _create_ocean()
    _create_hills()
    _create_trees()
    _create_rocks()

func _create_ocean() -> void:
    var water := MeshInstance3D.new()
    var mesh := PlaneMesh.new()
    mesh.size = Vector2(260, 260)
    water.mesh = mesh
    water.position.y = -1.7
    var material := StandardMaterial3D.new()
    material.albedo_color = Color(0.035, 0.24, 0.34, 0.82)
    material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    material.roughness = 0.28
    water.material_override = material
    add_child(water)

func _create_hills() -> void:
    for i in hill_count:
        var hill := MeshInstance3D.new()
        var mesh := SphereMesh.new()
        var radius := _rng.randf_range(5.0, 15.0)
        mesh.radius = radius
        mesh.height = radius * 1.5
        hill.mesh = mesh
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(8.0, island_radius * 0.72)
        hill.position = Vector3(cos(angle) * distance, radius * 0.36 - 0.2, sin(angle) * distance)
        hill.scale = Vector3(1.0, _rng.randf_range(0.45, 0.9), _rng.randf_range(0.8, 1.4))
        hill.material_override = _material(Color(0.20, _rng.randf_range(0.30, 0.42), 0.17))
        add_child(hill)

func _create_trees() -> void:
    for i in tree_count:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := sqrt(_rng.randf()) * island_radius * 0.83
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var height := _rng.randf_range(2.4, 3.8)
        var trunk := MeshInstance3D.new()
        var trunk_mesh := CylinderMesh.new()
        trunk_mesh.top_radius = 0.13
        trunk_mesh.bottom_radius = 0.28
        trunk_mesh.height = height
        trunk_mesh.radial_segments = 7
        trunk.mesh = trunk_mesh
        trunk.position = Vector3(x, height * 0.5, z)
        trunk.material_override = _material(Color(0.25, 0.13, 0.07))
        add_child(trunk)
        var foliage_color := Color(0.10, _rng.randf_range(0.27, 0.39), 0.13)
        for tier in 3:
            var crown := MeshInstance3D.new()
            var crown_mesh := ConeMesh.new()
            crown_mesh.radial_segments = 7
            crown_mesh.height = _rng.randf_range(2.0, 2.7)
            crown_mesh.bottom_radius = _rng.randf_range(1.05, 1.55) * (1.0 - float(tier) * 0.13)
            crown.mesh = crown_mesh
            crown.position = Vector3(x, height * 0.62 + float(tier) * 0.72, z)
            crown.material_override = _material(foliage_color.lightened(float(tier) * 0.035))
            add_child(crown)

func _create_rocks() -> void:
    for i in rock_count:
        var rock := MeshInstance3D.new()
        var mesh := SphereMesh.new()
        mesh.radius = _rng.randf_range(0.45, 1.7)
        mesh.height = mesh.radius * 1.2
        rock.mesh = mesh
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(5.0, island_radius * 0.8)
        rock.position = Vector3(cos(angle) * distance, mesh.radius * 0.42, sin(angle) * distance)
        rock.scale = Vector3(_rng.randf_range(0.8, 1.5), 0.7, _rng.randf_range(0.8, 1.4))
        rock.material_override = _material(Color(0.30, 0.32, 0.31))
        add_child(rock)

func _material(color: Color) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    material.roughness = 1.0
    return material
