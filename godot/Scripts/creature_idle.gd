extends Node3D
## Лёгкая процедурная idle-анимация для моделей существ.
## Не использует скелет и дополнительные физические тела — подходит мобильному Compatibility renderer.

var _clock: float = 0.0
var _tail_parts: Array[MeshInstance3D] = []
var _tail_rotations: Array[Vector3] = []
var _wing_parts: Array[MeshInstance3D] = []
var _wing_rotations: Array[Vector3] = []
var _breathing_part: MeshInstance3D
var _breathing_scale: Vector3 = Vector3.ONE
var _animation_player: AnimationPlayer
var _last_position := Vector3.ZERO
var _movement_check_elapsed := 0.0

func _ready() -> void:
    _last_position = global_position
    var animation_nodes := find_children("*", "AnimationPlayer", true, false)
    if animation_nodes.size() > 0:
        _animation_player = animation_nodes[0] as AnimationPlayer
        if _animation_player != null:
            _animation_player.animation_finished.connect(_on_animation_finished)
            if _animation_player.has_animation("Idle"):
                _animation_player.play("Idle")
    var largest_body: float = 0.0
    for child in get_children():
        if not child is MeshInstance3D:
            continue
        var part := child as MeshInstance3D
        var p: Vector3 = part.position
        if p.z > 0.78:
            _tail_parts.append(part)
            _tail_rotations.append(part.rotation)
        if absf(p.x) > 1.2 and p.y > 1.25:
            _wing_parts.append(part)
            _wing_rotations.append(part.rotation)
        if p.y > 0.75 and p.y < 2.8 and absf(p.x) < 0.16 and absf(p.z) < 0.7:
            var volume: float = part.scale.x * part.scale.y * part.scale.z
            if volume > largest_body:
                largest_body = volume
                _breathing_part = part
    if _breathing_part != null:
        _breathing_scale = _breathing_part.scale

func play_ability(ability_name: String) -> void:
    _spawn_ability_pulse(ability_name)
    if _animation_player == null:
        return
    var normalized := ability_name.to_lower()
    var preferred := "Attack"
    if "breath" in normalized or "roar" in normalized or "seismic" in normalized or "tidal" in normalized:
        preferred = "Roar"
    elif "bite" in normalized:
        preferred = "Bite"
    elif "sky_dive" in normalized or "bank" in normalized:
        preferred = "Bank"
    elif "call" in normalized:
        preferred = "Call"
    if _animation_player.has_animation(preferred):
        _animation_player.play(preferred)
        return
    for animation_name in ["Attack", "Bite", "Roar", "Call", "Bank"]:
        if _animation_player.has_animation(animation_name):
            _animation_player.play(animation_name)
            return

func _spawn_ability_pulse(ability_name: String) -> void:
    var normalized := ability_name.to_lower()
    var pulse_color := Color(0.35, 0.82, 1.0, 0.82)
    if "breath" in normalized or "inferno" in normalized:
        pulse_color = Color(1.0, 0.24, 0.045, 0.88)
    elif "atomic" in normalized or "seismic" in normalized:
        pulse_color = Color(0.10, 0.78, 1.0, 0.9)
    elif "tidal" in normalized:
        pulse_color = Color(0.12, 0.52, 1.0, 0.85)
    elif "horn" in normalized or "charge" in normalized:
        pulse_color = Color(1.0, 0.72, 0.20, 0.85)
    elif "pounce" in normalized or "dive" in normalized:
        pulse_color = Color(0.55, 1.0, 0.32, 0.85)
    var pulse := MeshInstance3D.new()
    pulse.name = "AbilityPulse"
    var ring := TorusMesh.new()
    ring.inner_radius = 0.62
    ring.outer_radius = 0.82
    ring.rings = 8
    ring.ring_segments = 20
    pulse.mesh = ring
    pulse.position = Vector3(0.0, 0.35, -1.15)
    pulse.rotation.x = deg_to_rad(90.0)
    pulse.scale = Vector3.ONE * 0.55
    var material := StandardMaterial3D.new()
    material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    material.albedo_color = pulse_color
    material.emission_enabled = true
    material.emission = pulse_color
    material.emission_energy_multiplier = 1.8
    pulse.material_override = material
    add_child(pulse)
    var tween := create_tween()
    tween.set_parallel(true)
    tween.tween_property(pulse, "scale", Vector3.ONE * 3.6, 0.38)
    tween.tween_property(material, "albedo_color", Color(pulse_color.r, pulse_color.g, pulse_color.b, 0.0), 0.38)
    tween.tween_callback(pulse.queue_free).set_delay(0.4)

func _on_animation_finished(animation_name: StringName) -> void:
    if _animation_player == null:
        return
    if str(animation_name) in ["Roar", "Attack", "Bite", "Call", "Bank"]:
        if _animation_player.has_animation("Idle"):
            _animation_player.play("Idle")

func _process(delta: float) -> void:
    _clock += delta
    _movement_check_elapsed += delta
    if _animation_player != null and _movement_check_elapsed >= 0.4:
        var moved_distance := global_position.distance_to(_last_position)
        var movement_speed := moved_distance / maxf(_movement_check_elapsed, 0.001)
        var next_animation := ("Flap" if movement_speed > 0.15 else "Glide") if _animation_player.has_animation("Flap") and _animation_player.has_animation("Glide") else ("Run" if movement_speed > 2.7 else ("Walk" if movement_speed > 0.15 else "Idle"))
        var ability_animation_active := str(_animation_player.current_animation) in ["Roar", "Attack", "Bite", "Call", "Bank"]
        if not ability_animation_active and _animation_player.has_animation(next_animation) and _animation_player.current_animation != next_animation:
            _animation_player.play(next_animation)
        _last_position = global_position
        _movement_check_elapsed = 0.0
    if _breathing_part != null:
        var breath: float = 1.0 + sin(_clock * 1.8) * 0.012
        _breathing_part.scale = Vector3(_breathing_scale.x * breath, _breathing_scale.y * (2.0 - breath), _breathing_scale.z * breath)
    for i in _tail_parts.size():
        var part := _tail_parts[i]
        part.rotation = _tail_rotations[i] + Vector3(0.0, sin(_clock * 1.7 - float(i) * 0.22) * 0.12, sin(_clock * 1.25 - float(i) * 0.18) * 0.035)
    for i in _wing_parts.size():
        var part := _wing_parts[i]
        part.rotation = _wing_rotations[i] + Vector3(0.0, 0.0, sin(_clock * 2.1 + float(i) * 0.3) * 0.055)
