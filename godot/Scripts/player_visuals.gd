extends Node3D

const SurfaceMaterials = preload("res://Scripts/surface_materials.gd")

var _time: float = 0.0
var _left_leg: Node3D
var _right_leg: Node3D
var _left_arm: Node3D
var _right_arm: Node3D
var _torso: MeshInstance3D
var _head: MeshInstance3D
var _torso_scale: Vector3 = Vector3.ONE
var _walk_blend: float = 0.0
var _action_timer: float = 0.0
var _action_duration: float = 0.42
var _action_kind: String = ""
var _hurt_timer: float = 0.0
var _dead: bool = false
var _was_airborne: bool = false
var _death_rotation: float = 0.0

func _ready() -> void:
    visible = true
    process_mode = Node.PROCESS_MODE_INHERIT
    _make_survivor()
    if _torso == null:
        push_warning("SURVIVAK: survivor torso was not created; fallback capsule should remain visible.")

func set_equipped_item(item_id: String) -> void:
    if not is_instance_valid(_right_arm):
        return
    var old_item := _right_arm.get_node_or_null("HeldItem")
    if old_item != null:
        old_item.queue_free()
    if item_id.is_empty():
        return
    var prop_script = load("res://Scripts/prop_visuals.gd")
    var held: Node3D
    if item_id in ["pickaxe", "hatchet"]:
        held = prop_script.create_tool(item_id)
    else:
        held = prop_script.create_weapon(item_id)
    held.name = "HeldItem"
    held.position = Vector3(0.0, -0.66, -0.13)
    held.rotation = Vector3(0.0, deg_to_rad(90.0), deg_to_rad(8.0))
    held.scale = Vector3.ONE * 0.48
    _right_arm.add_child(held)

func play_action(action: String = "attack") -> void:
    _action_kind = action
    _action_duration = 0.58 if action == "jump" else (0.72 if action == "hurt" else 0.42)
    _action_timer = _action_duration
    if action == "hurt":
        _hurt_timer = 0.42
    elif action == "death":
        _dead = true
    elif action == "revive":
        _dead = false
        _death_rotation = 0.0
        rotation = Vector3.ZERO
        position.y = 0.0

func set_dead(is_dead: bool) -> void:
    if is_dead and not _dead:
        play_action("death")
    elif not is_dead and _dead:
        play_action("revive")

func _process(delta: float) -> void:
    _time += delta
    _action_timer = maxf(0.0, _action_timer - delta)
    _hurt_timer = maxf(0.0, _hurt_timer - delta)
    var player := get_parent() as CharacterBody3D
    if player == null:
        return
    if _dead:
        _death_rotation = move_toward(_death_rotation, deg_to_rad(82.0), delta * 2.2)
        rotation.z = _death_rotation
        position.y = move_toward(position.y, -0.62, delta * 0.9)
        return
    var horizontal_speed: float = Vector2(player.velocity.x, player.velocity.z).length()
    var moving: bool = horizontal_speed > 0.25
    var running: bool = horizontal_speed > 3.8
    var target_blend: float = 1.0 if moving else 0.0
    _walk_blend = move_toward(_walk_blend, target_blend, delta * 5.5)
    var gait_speed: float = clampf(horizontal_speed * 2.8, 5.0, 12.5)
    var gait_phase: float = _time * gait_speed
    var stride: float = sin(gait_phase) * (0.50 if running else 0.40) * _walk_blend
    var idle_breath: float = sin(_time * 1.85)
    var airborne: bool = not player.is_on_floor()
    var vertical_motion: float = clampf(player.velocity.y, -8.0, 8.0)
    var jump_pose: float = clampf(vertical_motion / 5.0, -1.0, 1.0) if airborne else 0.0
    if airborne and not _was_airborne:
        play_action("jump")
    _was_airborne = airborne
    var action_strength: float = 0.0
    var action_swing: float = 0.0
    if _action_timer > 0.0:
        var action_progress: float = 1.0 - (_action_timer / _action_duration)
        action_swing = sin(action_progress * PI)
    # Каждый кадр задаём позу целиком: так углы не накапливаются и конечности
    # действительно анимируются при ходьбе/беге, а не только при ударе.
    if is_instance_valid(_left_leg):
        _left_leg.rotation = Vector3(stride * 0.78, 0.0, 0.0)
    if is_instance_valid(_right_leg):
        _right_leg.rotation = Vector3(-stride * 0.78, 0.0, 0.0)
    var left_arm_swing := -stride * 0.48
    var right_arm_swing := stride * 0.48
    var right_arm_action := 0.0
    var right_arm_twist := 0.0
    var left_arm_action := 0.0
    if _action_kind == "harvest":
        right_arm_action = action_swing * 1.75
        right_arm_twist = -action_swing * 0.28
    elif _action_kind == "attack":
        right_arm_action = action_swing * 1.35
        right_arm_twist = action_swing * 0.18
        left_arm_action = action_swing * 0.22
    if is_instance_valid(_left_arm):
        _left_arm.rotation = Vector3(left_arm_swing - left_arm_action, 0.0, 0.0)
    if is_instance_valid(_right_arm):
        _right_arm.rotation = Vector3(right_arm_swing - right_arm_action, 0.0, right_arm_twist)
    var hurt_strength: float = sin((_hurt_timer / 0.42) * PI) if _hurt_timer > 0.0 else 0.0
    if is_instance_valid(_left_arm):
        _left_arm.rotation.x -= hurt_strength * 0.45
    if is_instance_valid(_right_arm):
        _right_arm.rotation.x -= hurt_strength * 0.45
    if is_instance_valid(_torso):
        var breath: float = 1.0 + idle_breath * (0.014 if not moving else 0.007)
        _torso.scale = Vector3(_torso_scale.x * breath, _torso_scale.y * (2.0 - breath), _torso_scale.z * breath)
        var local_velocity: Vector3 = player.global_transform.basis.inverse() * player.velocity
        _torso.rotation.z = clampf(-local_velocity.x * 0.018, -0.10, 0.10) + hurt_strength * 0.20
        _torso.rotation.x = -0.035 * _walk_blend - action_swing * (0.10 if _action_kind == "harvest" else 0.0)
    if is_instance_valid(_head):
        _head.rotation = Vector3(hurt_strength * 0.18, sin(_time * 0.82) * 0.03, 0.0)
    var bob_amount: float = 0.035 if running else 0.022
    position.y = sin(gait_phase * 2.0) * bob_amount * _walk_blend + idle_breath * 0.009 * (1.0 - _walk_blend)

func _part(parent: Node3D, mesh: Mesh, pos: Vector3, scale_value: Vector3, color: Color) -> MeshInstance3D:
    var node := MeshInstance3D.new()
    node.mesh = mesh
    node.position = pos
    node.scale = scale_value
    node.material_override = SurfaceMaterials.make(color, 0.72, 0.0, Vector3(3.0, 3.0, 3.0))
    parent.add_child(node)
    return node

func _capsule(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
    var mesh := CapsuleMesh.new()
    mesh.radial_segments = 24
    mesh.rings = 18
    return _part(parent, mesh, pos, size, color)

func _sphere(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
    var mesh := SphereMesh.new()
    mesh.radial_segments = 22
    mesh.rings = 14
    return _part(parent, mesh, pos, size, color)

func _box_detail(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> void:
    var mesh := BoxMesh.new()
    mesh.size = size
    _part(parent, mesh, pos, Vector3.ONE, color)

func _make_survivor() -> void:
    var shirt := Color(0.24, 0.36, 0.25)
    var pants := Color(0.095, 0.12, 0.14)
    var skin := Color(0.72, 0.49, 0.34)
    var boots := Color(0.12, 0.09, 0.07)
    _torso = _capsule(self, Vector3(0, 1.12, 0), Vector3(0.82, 0.78, 0.48), shirt)
    _torso.name = "SurvivorTorso"
    _torso_scale = _torso.scale
    var neck := _capsule(self, Vector3(0, 1.49, 0), Vector3(0.20, 0.20, 0.20), skin)
    neck.name = "SurvivorNeck"
    var collar := MeshInstance3D.new()
    var collar_mesh := TorusMesh.new()
    collar_mesh.inner_radius = 0.15
    collar_mesh.outer_radius = 0.205
    collar_mesh.rings = 6
    collar_mesh.ring_segments = 12
    collar.mesh = collar_mesh
    collar.position = Vector3(0, 1.43, 0)
    collar.material_override = SurfaceMaterials.make(Color(0.12, 0.20, 0.16), 0.9)
    add_child(collar)
    _head = _sphere(self, Vector3(0, 1.72, 0), Vector3(0.30, 0.34, 0.30), skin)
    _sphere(self, Vector3(0, 1.91, 0.015), Vector3(0.32, 0.16, 0.32), Color(0.16, 0.11, 0.075))
    _sphere(self, Vector3(0, 1.68, -0.035), Vector3(0.29, 0.10, 0.29), skin)
    # Лицо, глаза и детали одежды.
    for side in [-1.0, 1.0]:
        _sphere(self, Vector3(side * 0.105, 1.76, -0.275), Vector3(0.045, 0.055, 0.025), Color(0.94, 0.88, 0.70))
        _sphere(self, Vector3(side * 0.105, 1.76, -0.296), Vector3(0.021, 0.035, 0.014), Color(0.12, 0.075, 0.045))
        _sphere(self, Vector3(side * 0.19, 1.34, -0.17), Vector3(0.10, 0.14, 0.12), Color(0.15, 0.25, 0.20))
        _box_detail(self, Vector3(side * 0.105, 1.835, -0.282), Vector3(0.095, 0.018, 0.018), Color(0.24, 0.13, 0.075))
    _sphere(self, Vector3(0, 1.66, -0.31), Vector3(0.055, 0.045, 0.07), skin)
    # Дополнительная форма лица и походный шлем с креплением фонаря.
    for cheek_side in [-1.0, 1.0]:
        _sphere(self, Vector3(cheek_side * 0.105, 1.665, -0.265), Vector3(0.075, 0.065, 0.035), Color(0.66, 0.43, 0.30))
    _box_detail(self, Vector3(0, 1.845, -0.292), Vector3(0.22, 0.025, 0.018), Color(0.19, 0.13, 0.09))
    _box_detail(self, Vector3(0, 1.945, -0.015), Vector3(0.20, 0.045, 0.22), Color(0.12, 0.18, 0.15))
    _sphere(self, Vector3(0, 1.955, -0.13), Vector3(0.075, 0.055, 0.045), Color(0.78, 0.69, 0.42))
    # Рация на плече и маленькая антенна.
    var radio := BoxMesh.new()
    radio.size = Vector3(0.13, 0.20, 0.09)
    _part(self, radio, Vector3(-0.39, 1.48, 0.16), Vector3.ONE, Color(0.10, 0.14, 0.12))
    _box_detail(self, Vector3(-0.39, 1.59, 0.16), Vector3(0.025, 0.16, 0.025), Color(0.16, 0.18, 0.15))
    _sphere(self, Vector3(-0.39, 1.47, 0.108), Vector3(0.035, 0.035, 0.018), Color(0.72, 0.20, 0.12))
    _box_detail(self, Vector3(0, 1.58, -0.305), Vector3(0.13, 0.018, 0.018), Color(0.43, 0.23, 0.17))
    _box_detail(self, Vector3(0, 1.50, -0.29), Vector3(0.19, 0.035, 0.018), Color(0.22, 0.15, 0.10))
    # Уши и аккуратные детали экипировки.
    for side in [-1.0, 1.0]:
        _sphere(self, Vector3(side * 0.29, 1.70, 0.0), Vector3(0.07, 0.10, 0.075), skin)
        _sphere(self, Vector3(side * 0.31, 1.70, -0.015), Vector3(0.025, 0.045, 0.025), Color(0.48, 0.27, 0.20))
        _box_detail(self, Vector3(side * 0.25, 1.12, -0.255), Vector3(0.12, 0.16, 0.035), Color(0.30, 0.38, 0.30))

    # Рюкзак
    var pack := BoxMesh.new()
    pack.size = Vector3(0.42, 0.56, 0.22)
    _part(self, pack, Vector3(0, 1.20, 0.30), Vector3.ONE, Color(0.34, 0.25, 0.12))
    for pack_seam in 3:
        var seam_height := 1.02 + float(pack_seam) * 0.17
        _box_detail(self, Vector3(0, seam_height, 0.418), Vector3(0.34, 0.025, 0.018), Color(0.48, 0.36, 0.20))
    for side in [-1.0, 1.0]:
        _box_detail(self, Vector3(side * 0.235, 1.17, 0.36), Vector3(0.045, 0.12, 0.10), Color(0.16, 0.13, 0.08))
        _sphere(self, Vector3(side * 0.235, 1.17, 0.414), Vector3(0.025, 0.025, 0.015), Color(0.68, 0.55, 0.29))
    # Ремень и нагрудный карман
    var pocket := BoxMesh.new()
    pocket.size = Vector3(0.24, 0.22, 0.08)
    _part(self, pocket, Vector3(0, 1.20, -0.245), Vector3.ONE, Color(0.12, 0.22, 0.17))
    # Светлая полевая разгрузка отделяет силуэт от тёмной листвы и читается с камеры.
    var vest_front := BoxMesh.new()
    vest_front.size = Vector3(0.52, 0.48, 0.075)
    _part(self, vest_front, Vector3(0, 1.25, -0.285), Vector3.ONE, Color(0.48, 0.39, 0.23))
    for vest_side in [-1.0, 1.0]:
        _box_detail(self, Vector3(vest_side * 0.29, 1.25, -0.255), Vector3(0.12, 0.36, 0.075), Color(0.34, 0.30, 0.19))
        _box_detail(self, Vector3(vest_side * 0.19, 1.42, -0.33), Vector3(0.12, 0.11, 0.025), Color(0.72, 0.57, 0.28))
    _box_detail(self, Vector3(0, 1.02, -0.285), Vector3(0.20, 0.09, 0.035), Color(0.68, 0.52, 0.25))
    # Сегментированная нагрудная броня, крепления и плечевые пластины.
    for plate_index in 3:
        var plate_y := 1.17 + float(plate_index) * 0.16
        _box_detail(self, Vector3(0, plate_y, -0.338), Vector3(0.42, 0.12, 0.035), Color(0.25, 0.30, 0.27) if plate_index != 1 else Color(0.34, 0.37, 0.30))
        for plate_side in [-1.0, 1.0]:
            _sphere(self, Vector3(plate_side * 0.17, plate_y, -0.365), Vector3(0.018, 0.018, 0.012), Color(0.72, 0.62, 0.36))
    for shoulder_side in [-1.0, 1.0]:
        var shoulder := SphereMesh.new()
        shoulder.radial_segments = 12
        shoulder.rings = 8
        _part(self, shoulder, Vector3(shoulder_side * 0.48, 1.52, -0.015), Vector3(0.30, 0.20, 0.29), Color(0.30, 0.34, 0.28))
        _box_detail(self, Vector3(shoulder_side * 0.49, 1.43, -0.19), Vector3(0.18, 0.055, 0.035), Color(0.56, 0.44, 0.23))
    # Усиленная каска с боковыми защитными чашками и креплением фонаря.
    _sphere(self, Vector3(0, 1.94, 0.015), Vector3(0.36, 0.20, 0.34), Color(0.20, 0.27, 0.22))
    _box_detail(self, Vector3(0, 1.84, -0.30), Vector3(0.34, 0.055, 0.045), Color(0.13, 0.17, 0.15))
    for helmet_side in [-1.0, 1.0]:
        _box_detail(self, Vector3(helmet_side * 0.29, 1.72, 0.0), Vector3(0.075, 0.20, 0.20), Color(0.19, 0.25, 0.21))
        _sphere(self, Vector3(helmet_side * 0.31, 1.72, -0.06), Vector3(0.04, 0.07, 0.035), Color(0.42, 0.45, 0.38))
    var belt := BoxMesh.new()
    belt.size = Vector3(0.70, 0.10, 0.50)
    _part(self, belt, Vector3(0, 0.88, -0.01), Vector3.ONE, Color(0.12, 0.10, 0.075))
    var buckle := BoxMesh.new()
    buckle.size = Vector3(0.13, 0.13, 0.045)
    _part(self, buckle, Vector3(0, 0.88, -0.27), Vector3.ONE, Color(0.68, 0.52, 0.20))
    var strap := BoxMesh.new()
    strap.size = Vector3(0.10, 0.64, 0.07)
    _part(self, strap, Vector3(0.28, 1.42, -0.22), Vector3.ONE, Color(0.40, 0.29, 0.14))
    # Походные подсумки, плечевые накладки и крепления снаряжения.
    for side in [-1.0, 1.0]:
        _box_detail(self, Vector3(side * 0.30, 0.91, -0.20), Vector3(0.18, 0.24, 0.16), Color(0.28, 0.25, 0.15))
        _box_detail(self, Vector3(side * 0.43, 1.53, 0.0), Vector3(0.24, 0.20, 0.28), Color(0.16, 0.23, 0.19))
        _box_detail(self, Vector3(side * 0.43, 1.38, -0.015), Vector3(0.22, 0.07, 0.25), Color(0.38, 0.31, 0.19))
    _box_detail(self, Vector3(0, 1.06, 0.43), Vector3(0.32, 0.30, 0.12), Color(0.22, 0.18, 0.11))
    # Швы, стяжки и крепления рюкзака делают экипировку менее игрушечной.
    for seam_index in 4:
        var seam_y := 0.98 + float(seam_index) * 0.13
        _box_detail(self, Vector3(-0.355, seam_y, -0.12), Vector3(0.035, 0.025, 0.22), Color(0.38, 0.36, 0.27))
        _box_detail(self, Vector3(0.355, seam_y, -0.12), Vector3(0.035, 0.025, 0.22), Color(0.38, 0.36, 0.27))
    for strap_index in 3:
        var strap_y := 1.02 + float(strap_index) * 0.16
        _box_detail(self, Vector3(0.0, strap_y, 0.265), Vector3(0.46, 0.035, 0.035), Color(0.46, 0.34, 0.18))
    for side in [-1.0, 1.0]:
        _box_detail(self, Vector3(side * 0.34, 0.98, -0.29), Vector3(0.16, 0.045, 0.035), Color(0.52, 0.42, 0.25))
        _box_detail(self, Vector3(side * 0.29, 1.48, 0.18), Vector3(0.12, 0.20, 0.045), Color(0.11, 0.16, 0.14))
    _left_leg = Node3D.new()
    _left_leg.position = Vector3(-0.20, 0.78, 0)
    add_child(_left_leg)
    _right_leg = Node3D.new()
    _right_leg.position = Vector3(0.20, 0.78, 0)
    add_child(_right_leg)
    for leg in [_left_leg, _right_leg]:
        _capsule(leg, Vector3(0, -0.22, 0), Vector3(0.27, 0.55, 0.28), pants)
        _sphere(leg, Vector3(0, -0.52, -0.07), Vector3(0.29, 0.16, 0.40), boots)
        _box_detail(leg, Vector3(0, -0.59, -0.08), Vector3(0.30, 0.055, 0.37), Color(0.24, 0.20, 0.14))
        _box_detail(leg, Vector3(0, -0.39, -0.205), Vector3(0.22, 0.10, 0.045), Color(0.32, 0.27, 0.17))
        var knee := SphereMesh.new()
        knee.radial_segments = 12
        knee.rings = 8
        _part(leg, knee, Vector3(0, -0.18, -0.14), Vector3(0.16, 0.15, 0.06), Color(0.23, 0.27, 0.26))
        _box_detail(leg, Vector3(0, -0.35, -0.19), Vector3(0.23, 0.045, 0.045), Color(0.42, 0.34, 0.21))
        _box_detail(leg, Vector3(0, -0.43, -0.19), Vector3(0.20, 0.035, 0.045), Color(0.12, 0.15, 0.13))
        for boot_eyelet in 3:
            _sphere(leg, Vector3((float(boot_eyelet) - 1.0) * 0.065, -0.48, -0.235), Vector3(0.018, 0.018, 0.012), Color(0.58, 0.49, 0.31))
    _left_arm = Node3D.new()
    _left_arm.position = Vector3(-0.48, 1.36, 0)
    add_child(_left_arm)
    _right_arm = Node3D.new()
    _right_arm.position = Vector3(0.48, 1.36, 0)
    add_child(_right_arm)
    for arm in [_left_arm, _right_arm]:
        _capsule(arm, Vector3(0, -0.25, 0), Vector3(0.23, 0.46, 0.23), shirt)
        _capsule(arm, Vector3(0, -0.57, -0.015), Vector3(0.18, 0.30, 0.18), skin)
        _sphere(arm, Vector3(0, -0.65, -0.02), Vector3(0.18, 0.14, 0.18), Color(0.13, 0.15, 0.13))
        _capsule(arm, Vector3(0, -0.48, -0.015), Vector3(0.19, 0.09, 0.19), Color(0.30, 0.25, 0.16))
        _box_detail(arm, Vector3(0, -0.68, -0.15), Vector3(0.10, 0.055, 0.035), Color(0.42, 0.34, 0.20))
        _box_detail(arm, Vector3(0, -0.40, -0.17), Vector3(0.20, 0.17, 0.08), Color(0.27, 0.25, 0.18))
        _box_detail(arm, Vector3(0, -0.57, -0.13), Vector3(0.19, 0.055, 0.06), Color(0.48, 0.36, 0.20))
        _box_detail(arm, Vector3(0, -0.30, -0.17), Vector3(0.20, 0.12, 0.07), Color(0.18, 0.23, 0.19))
        for glove_seam in 3:
            _box_detail(arm, Vector3((float(glove_seam) - 1.0) * 0.055, -0.66, -0.19), Vector3(0.025, 0.075, 0.025), Color(0.32, 0.34, 0.29))
