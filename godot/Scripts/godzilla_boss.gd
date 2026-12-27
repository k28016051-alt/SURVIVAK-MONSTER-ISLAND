extends CharacterBody3D
## Самостоятельный босс: фазы боя, хвостовая зона, атомное дыхание и UI здоровья.
signal boss_defeated
@export var max_health := 12000.0
@export var walk_speed := 3.2
@export var detection_range := 65.0
@export var tail_damage := 95.0
@export var atomic_damage := 150.0
@export var tail_radius := 9.0
@export var breath_range := 48.0
@export var phase_two_ratio := 0.55
@onready var agent: NavigationAgent3D = get_node_or_null("NavigationAgent3D")
var health := 12000.0
var phase := 1
var _target: Node3D
var _cooldown := 0.0
var _phase_time := 0.0
var _state := "Awake"
var _breath_ray: RayCast3D
var _breath_particles: GPUParticles3D
var _health_fill: ProgressBar
var _health_label: Label
var _camera_shake_time := 0.0

func _ready() -> void:
    add_to_group("boss")
    health = max_health
    if agent == null:
        agent = NavigationAgent3D.new()
        agent.name = "NavigationAgent3D"
        add_child(agent)
    agent.path_desired_distance = 1.5
    agent.target_desired_distance = 7.0
    agent.avoidance_enabled = true
    _build_atomic_breath()
    _build_health_ui()
    _find_target()

func _physics_process(delta: float) -> void:
    _cooldown = maxf(0.0, _cooldown - delta)
    _phase_time += delta
    _camera_shake_time = maxf(0.0, _camera_shake_time - delta)
    if health <= 0.0:
        return
    if health <= max_health * phase_two_ratio and phase == 1:
        phase = 2
        _state = "Enraged"
        _cooldown = 1.0
    if not is_instance_valid(_target):
        _find_target()
    if not is_instance_valid(_target):
        _set_state("Guard")
        return
    var distance := global_position.distance_to(_target.global_position)
    if distance > detection_range:
        _set_state("Guard")
        return
    _face_target(delta)
    if _cooldown <= 0.0:
        if distance <= tail_radius and (phase == 2 or randf() < 0.62):
            _tail_slam()
            _cooldown = 5.0 if phase == 1 else 3.5
        else:
            _atomic_breath()
            _cooldown = 9.0 if phase == 1 else 6.0
    if distance > 8.0:
        agent.target_position = _target.global_position
        var direction := global_position.direction_to(agent.get_next_path_position())
        direction.y = 0.0
        velocity.x = move_toward(velocity.x, direction.x * walk_speed * (1.25 if phase == 2 else 1.0), delta * 4.0)
        velocity.z = move_toward(velocity.z, direction.z * walk_speed * (1.25 if phase == 2 else 1.0), delta * 4.0)
    else:
        velocity.x = move_toward(velocity.x, 0.0, delta * 7.0)
        velocity.z = move_toward(velocity.z, 0.0, delta * 7.0)
    var gravity := float(ProjectSettings.get_setting("physics/3d/default_gravity"))
    if not is_on_floor():
        velocity.y -= gravity * delta
    else:
        velocity.y = 0.0
    move_and_slide()
    _update_health_ui()

func _find_target() -> void:
    var nearest := INF
    for candidate in get_tree().get_nodes_in_group("player"):
        if candidate is Node3D:
            var d := global_position.distance_squared_to(candidate.global_position)
            if d < nearest:
                nearest = d
                _target = candidate

func _face_target(delta: float) -> void:
    var direction := _target.global_position - global_position
    direction.y = 0.0
    if direction.length_squared() > 0.01:
        rotation.y = lerp_angle(rotation.y, atan2(-direction.x, -direction.z), delta * 2.8)

func _tail_slam() -> void:
    _set_state("TailSlam")
    _camera_shake(0.75)
    for player in get_tree().get_nodes_in_group("player"):
        if player is Node3D and global_position.distance_to(player.global_position) <= tail_radius:
            _damage_target(player, tail_damage * (1.35 if phase == 2 else 1.0))

func _atomic_breath() -> void:
    if not is_instance_valid(_target):
        return
    _set_state("AtomicBreath")
    _breath_ray.target_position = Vector3(0.0, 0.0, -breath_range)
    _breath_ray.force_raycast_update()
    _breath_particles.emitting = true
    _breath_particles.restart()
    _camera_shake(0.22)
    if _breath_ray.is_colliding():
        var hit := _breath_ray.get_collider()
        if hit is Node:
            _damage_target(hit, atomic_damage * (1.5 if phase == 2 else 1.0))
    elif global_position.distance_to(_target.global_position) <= breath_range:
        _damage_target(_target, atomic_damage * (1.5 if phase == 2 else 1.0))
    get_tree().create_timer(1.25).timeout.connect(func(): _breath_particles.emitting = false)

func _build_atomic_breath() -> void:
    _breath_ray = RayCast3D.new()
    _breath_ray.name = "AtomicBreathRay"
    _breath_ray.position = Vector3(0.0, 4.0, -1.7)
    _breath_ray.target_position = Vector3(0.0, 0.0, -breath_range)
    _breath_ray.enabled = true
    add_child(_breath_ray)
    _breath_particles = GPUParticles3D.new()
    _breath_particles.name = "AtomicBreathParticles"
    _breath_particles.position = Vector3(0.0, 4.0, -2.0)
    _breath_particles.amount = 72
    _breath_particles.lifetime = 0.8
    _breath_particles.emitting = false
    var process := ParticleProcessMaterial.new()
    process.direction = Vector3(0.0, 0.0, -1.0)
    process.spread = 5.0
    process.initial_velocity_min = 18.0
    process.initial_velocity_max = 34.0
    process.gravity = Vector3.ZERO
    process.scale_min = 0.12
    process.scale_max = 0.42
    _breath_particles.process_material = process
    var mesh := SphereMesh.new()
    mesh.radius = 0.16
    mesh.height = 0.32
    var material := StandardMaterial3D.new()
    material.albedo_color = Color(0.1, 0.85, 1.0, 0.9)
    material.emission_enabled = true
    material.emission = Color(0.05, 0.8, 1.0)
    material.emission_energy_multiplier = 5.0
    material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    mesh.material = material
    _breath_particles.draw_pass_1 = mesh
    add_child(_breath_particles)

func _build_health_ui() -> void:
    var layer := CanvasLayer.new()
    layer.name = "BossHealthUI"
    layer.layer = 12
    add_child(layer)

    var safe_area := MarginContainer.new()
    safe_area.set_anchors_preset(Control.PRESET_TOP_WIDE)
    safe_area.offset_left = 18.0
    safe_area.offset_top = 16.0
    safe_area.offset_right = -18.0
    safe_area.add_child(_make_boss_panel())
    layer.add_child(safe_area)

func _make_boss_panel() -> Control:
    var panel := PanelContainer.new()
    panel.name = "BossHealthPanel"
    panel.custom_minimum_size = Vector2(0.0, 68.0)
    var panel_style := StyleBoxFlat.new()
    panel_style.bg_color = Color(0.025, 0.035, 0.045, 0.90)
    panel_style.border_color = Color(0.22, 0.52, 0.62, 0.95)
    panel_style.set_border_width_all(2)
    panel_style.set_corner_radius_all(8)
    panel_style.content_margin_left = 14.0
    panel_style.content_margin_right = 14.0
    panel_style.content_margin_top = 7.0
    panel_style.content_margin_bottom = 7.0
    panel.add_theme_stylebox_override("panel", panel_style)

    var column := VBoxContainer.new()
    column.add_theme_constant_override("separation", 4)
    panel.add_child(column)

    _health_label = Label.new()
    _health_label.text = "ГОДЗИЛЛА  •  БОСС"
    _health_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    _health_label.add_theme_font_size_override("font_size", 17)
    _health_label.add_theme_color_override("font_color", Color(0.78, 0.94, 1.0))
    column.add_child(_health_label)

    _health_fill = ProgressBar.new()
    _health_fill.custom_minimum_size = Vector2(0.0, 19.0)
    _health_fill.min_value = 0.0
    _health_fill.max_value = max_health
    _health_fill.value = health
    _health_fill.show_percentage = true
    _health_fill.add_theme_stylebox_override("background", _boss_bar_style(Color(0.08, 0.10, 0.12)))
    _health_fill.add_theme_stylebox_override("fill", _boss_bar_style(Color(0.08, 0.72, 0.86)))
    _health_fill.add_theme_font_size_override("font_size", 12)
    _health_fill.add_theme_color_override("font_color", Color.WHITE)
    column.add_child(_health_fill)
    return panel

func _boss_bar_style(fill_color: Color) -> StyleBoxFlat:
    var style := StyleBoxFlat.new()
    style.bg_color = fill_color
    style.set_corner_radius_all(5)
    return style

func _update_health_ui() -> void:
    if _health_fill != null:
        _health_fill.max_value = max_health
        _health_fill.value = health
        var phase_name := "ЯРОСТЬ" if phase == 2 else "ФАЗА 1"
        _health_label.text = "ГОДЗИЛЛА  •  %s" % phase_name
        var fill_color := Color(1.0, 0.25, 0.10) if phase == 2 else Color(0.08, 0.72, 0.86)
        _health_fill.add_theme_stylebox_override("fill", _boss_bar_style(fill_color))

func take_damage(amount: float) -> void:
    if amount <= 0.0 or health <= 0.0:
        return
    health = maxf(0.0, health - amount)
    _update_health_ui()
    if health <= 0.0:
        _set_state("Defeated")
        boss_defeated.emit()
        queue_free()

func _damage_target(target: Node, amount: float) -> void:
    if target.has_method("take_damage"):
        target.call("take_damage", amount)
    elif target.has_method("receive_creature_attack"):
        target.call("receive_creature_attack", amount)
    elif target.has_method("apply_damage"):
        target.call("apply_damage", amount)

func _camera_shake(duration: float) -> void:
    for player in get_tree().get_nodes_in_group("player"):
        var camera := player.get_node_or_null("CameraPivot/SpringArm3D/Camera3D") as Camera3D
        if camera != null:
            var tween := create_tween()
            var original := camera.position
            for i in 5:
                tween.tween_property(camera, "position", original + Vector3(randf_range(-0.13, 0.13), randf_range(-0.12, 0.12), 0.0), duration / 10.0)
            tween.tween_property(camera, "position", original, duration / 2.0)

func _set_state(next_state: String) -> void:
    if _state == next_state:
        return
    _state = next_state
    var tree := get_node_or_null("AnimationTree") as AnimationTree
    if tree != null and tree.active:
        var playback := tree.get("parameters/playback") as AnimationNodeStateMachinePlayback
        if playback != null:
            playback.travel(next_state)
