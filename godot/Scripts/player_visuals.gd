extends Node3D
## Низкополигональный 3D-персонаж выжившего с простой процедурной ходьбой.
var _time := 0.0
var _left_leg: Node3D
var _right_leg: Node3D
var _left_arm: Node3D
var _right_arm: Node3D

func _ready() -> void:
    _make_survivor()

func _process(delta: float) -> void:
    _time += delta
    var player := get_parent() as CharacterBody3D
    if player == null:
        return
    var moving := Vector2(player.velocity.x, player.velocity.z).length() > 0.25
    var swing := sin(_time * 9.0) * 0.48 if moving else 0.0
    _left_leg.rotation.x = swing
    _right_leg.rotation.x = -swing
    _left_arm.rotation.x = -swing * 0.75
    _right_arm.rotation.x = swing * 0.75

func _part(parent: Node3D, mesh: Mesh, pos: Vector3, scale_value: Vector3, color: Color) -> MeshInstance3D:
    var node := MeshInstance3D.new()
    node.mesh = mesh
    node.position = pos
    node.scale = scale_value
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mat.roughness = 0.9
    node.material_override = mat
    parent.add_child(node)
    return node

func _capsule(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
    var mesh := CapsuleMesh.new()
    mesh.radial_segments = 8
    mesh.rings = 4
    return _part(parent, mesh, pos, size, color)

func _sphere(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
    var mesh := SphereMesh.new()
    mesh.radial_segments = 10
    mesh.rings = 6
    return _part(parent, mesh, pos, size, color)

func _make_survivor() -> void:
    var shirt := Color(0.20, 0.34, 0.28)
    var pants := Color(0.16, 0.20, 0.22)
    var skin := Color(0.72, 0.49, 0.34)
    var boots := Color(0.12, 0.09, 0.07)
    _capsule(self, Vector3(0, 1.12, 0), Vector3(0.82, 0.78, 0.48), shirt)
    _sphere(self, Vector3(0, 1.72, 0), Vector3(0.30, 0.34, 0.30), skin)
    _sphere(self, Vector3(0, 1.91, 0.015), Vector3(0.32, 0.16, 0.32), Color(0.16, 0.11, 0.075))
    _sphere(self, Vector3(0, 1.68, -0.035), Vector3(0.29, 0.10, 0.29), skin)
    # Рюкзак
    var pack := BoxMesh.new()
    pack.size = Vector3(0.42, 0.56, 0.22)
    _part(self, pack, Vector3(0, 1.20, 0.30), Vector3.ONE, Color(0.34, 0.25, 0.12))
    # Ремень и нагрудный карман
    var pocket := BoxMesh.new()
    pocket.size = Vector3(0.24, 0.22, 0.08)
    _part(self, pocket, Vector3(0, 1.20, -0.245), Vector3.ONE, Color(0.12, 0.22, 0.17))
    _left_leg = Node3D.new()
    _left_leg.position = Vector3(-0.20, 0.78, 0)
    add_child(_left_leg)
    _right_leg = Node3D.new()
    _right_leg.position = Vector3(0.20, 0.78, 0)
    add_child(_right_leg)
    for leg in [_left_leg, _right_leg]:
        _capsule(leg, Vector3(0, -0.22, 0), Vector3(0.27, 0.55, 0.28), pants)
        _sphere(leg, Vector3(0, -0.52, -0.07), Vector3(0.29, 0.16, 0.40), boots)
    _left_arm = Node3D.new()
    _left_arm.position = Vector3(-0.48, 1.36, 0)
    add_child(_left_arm)
    _right_arm = Node3D.new()
    _right_arm.position = Vector3(0.48, 1.36, 0)
    add_child(_right_arm)
    for arm in [_left_arm, _right_arm]:
        _capsule(arm, Vector3(0, -0.25, 0), Vector3(0.23, 0.46, 0.23), shirt)
        _capsule(arm, Vector3(0, -0.57, -0.015), Vector3(0.18, 0.30, 0.18), skin)
