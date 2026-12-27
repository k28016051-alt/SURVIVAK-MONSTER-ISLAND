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
var _head_part: MeshInstance3D
var _head_rotation := Vector3.ZERO
var _leg_parts: Array[MeshInstance3D] = []
var _leg_rotations: Array[Vector3] = []
var _movement_speed: float = 0.0
var _animation_player: AnimationPlayer
var _last_position := Vector3.ZERO
var _movement_check_elapsed := 0.0
var _creature_state := "Idle"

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
    var largest_head: float = 0.0
    for child in get_children():
        if not child is MeshInstance3D:
            continue
        var part := child as MeshInstance3D
        var p: Vector3 = part.position
        if p.z > 0.78:
            _tail_parts.append(part)
            _tail_rotations.append(part.rotation)
        if absf(p.x) > 0.30 and absf(p.x) < 0.75 and p.y < 0.85 and p.y > 0.18:
            _leg_parts.append(part)
            _leg_rotations.append(part.rotation)
        if p.z < -0.78 and p.y > 1.45 and absf(p.x) < 0.22:
            var head_volume: float = part.scale.x * part.scale.y * part.scale.z
            if head_volume > largest_head:
                largest_head = head_volume
                _head_part = part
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
    if _head_part != null:
        _head_rotation = _head_part.rotation

func play_ability(ability_name: String) -> void:
    _spawn_ability_pulse(ability_name)
    var normalized := ability_name.to_lower()
    if _animation_player == null:
        _play_procedural_windup(normalized)
        return
    var preferred := "Attack"
    if "breath" in normalized or "roar" in normalized or "seismic" in normalized or "tidal" in normalized or "sonic_call" in normalized:
        preferred = "Roar"
    elif "bite" in normalized or "venom_spit" in normalized:
        preferred = "Bite"
    elif "sky_dive" in normalized or "bank" in normalized:
        preferred = "Bank"
    elif "stomp" in normalized or "tail" in normalized or "swing" in normalized or "charge" in normalized:
        preferred = "Attack"
    elif "call" in normalized:
        preferred = "Call"
    if _animation_player.has_animation(preferred):
        _animation_player.play(preferred)
        return
    for animation_name in ["Attack", "Bite", "Roar", "Call", "Bank"]:
        if _animation_player.has_animation(animation_name):
            _animation_player.play(animation_name)
            return

func set_creature_state(next_state: String) -> void:
    _creature_state = next_state
    if _animation_player == null:
        return
    var mapped := next_state
    if mapped == "Walk":
        mapped = "Walk"
    elif mapped == "Run":
        mapped = "Run"
    elif mapped == "Attack":
        mapped = "Attack"
    elif mapped == "Hit":
        mapped = "Hit"
    elif mapped == "Death":
        mapped = "Death"
    else:
        mapped = "Idle"
    if _animation_player.has_animation(mapped):
        if mapped == "Idle" or mapped == "Walk" or mapped == "Run":
            _animation_player.play(mapped)
        elif not _animation_player.is_playing() or _animation_player.current_animation != mapped:
            _animation_player.play(mapped)

func _play_procedural_windup(normalized: String) -> void:
    # Procedural creatures still show a readable anticipation and strike without a rig.
    var is_heavy := "stomp" in normalized or "tail" in normalized or "seismic" in normalized or "horn" in normalized or "charge" in normalized
    var is_breath := "breath" in normalized or "atomic" in normalized or "inferno" in normalized or "venom" in normalized or "tidal" in normalized
    var head_target := _head_rotation + Vector3(-0.18 if is_breath else 0.12, 0.0, 0.0)
    if _head_part != null:
        var head_tween := create_tween()
        head_tween.tween_property(_head_part, "rotation", head_target, 0.16)
        head_tween.tween_property(_head_part, "rotation", _head_rotation + Vector3(0.10, 0.0, 0.0), 0.12)
        head_tween.tween_property(_head_part, "rotation", _head_rotation, 0.20)
    if _breathing_part != null:
        var base_scale := _breathing_scale
        var windup_scale := Vector3(base_scale.x * 0.96, base_scale.y * 1.035, base_scale.z * 0.96)
        var strike_scale := Vector3(base_scale.x * (1.07 if is_heavy else 1.035), base_scale.y * 0.96, base_scale.z * 1.06)
        var body_tween := create_tween()
        body_tween.tween_property(_breathing_part, "scale", windup_scale, 0.16)
        body_tween.tween_property(_breathing_part, "scale", strike_scale, 0.12)
        body_tween.tween_property(_breathing_part, "scale", base_scale, 0.24)

func _spawn_ability_pulse(ability_name: String) -> void:
    var normalized := ability_name.to_lower()
    var effect_color := Color(0.35, 0.82, 1.0, 0.88)
    if "inferno" in normalized or "breath" in normalized:
        effect_color = Color(1.0, 0.22, 0.035, 0.92)
    elif "atomic" in normalized or "seismic" in normalized:
        effect_color = Color(0.08, 0.78, 1.0, 0.92)
    elif "tidal" in normalized:
        effect_color = Color(0.08, 0.42, 1.0, 0.9)
    elif "venom" in normalized:
        effect_color = Color(0.28, 1.0, 0.12, 0.92)
    elif "sonic" in normalized:
        effect_color = Color(0.18, 0.86, 1.0, 0.92)
    elif "horn" in normalized or "charge" in normalized:
        effect_color = Color(1.0, 0.70, 0.16, 0.9)
    elif "pounce" in normalized or "dive" in normalized:
        effect_color = Color(0.48, 1.0, 0.28, 0.9)
    var effect := MeshInstance3D.new()
    effect.name = "AbilityEffect"
    var material := StandardMaterial3D.new()
    material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    material.albedo_color = effect_color
    material.emission_enabled = true
    material.emission = Color(effect_color.r, effect_color.g, effect_color.b)
    material.emission_energy_multiplier = 2.2
    material.no_depth_test = false
    var is_breath := "breath" in normalized or "atomic" in normalized or "tidal" in normalized or "venom_spit" in normalized
    var is_wave := "seismic" in normalized or "tail_slam" in normalized or "tail_sweep" in normalized or "sonic_call" in normalized or "tail_swing" in normalized or "club_tail" in normalized or "stomp" in normalized or "horn_charge" in normalized
    if is_breath:
        var beam := CylinderMesh.new()
        beam.top_radius = 0.08
        beam.bottom_radius = 0.62 if "inferno" in normalized else 0.48
        beam.height = 4.8
        beam.radial_segments = 12
        effect.mesh = beam
        effect.position = Vector3(0.0, 1.15, -2.55)
        effect.rotation.x = deg_to_rad(90.0)
        effect.scale = Vector3(0.72, 1.0, 0.72)
    elif is_wave:
        var ring := TorusMesh.new()
        ring.inner_radius = 0.68
        ring.outer_radius = 0.92
        ring.rings = 12
        ring.ring_segments = 28
        effect.mesh = ring
        effect.position = Vector3(0.0, 0.12, 0.0)
        effect.rotation.x = deg_to_rad(90.0)
        effect.scale = Vector3.ONE * 0.55
    else:
        var arc := SphereMesh.new()
        arc.radius = 0.62
        arc.height = 1.24
        arc.radial_segments = 12
        arc.rings = 8
        effect.mesh = arc
        effect.position = Vector3(0.0, 1.0, -1.35)
        effect.scale = Vector3(1.0, 0.8, 0.55)
    effect.material_override = material
    add_child(effect)
    var tween := create_tween()
    tween.set_parallel(true)
    if is_breath:
        tween.tween_property(effect, "scale", Vector3(1.12, 1.0, 1.12), 0.34)
    elif is_wave:
        tween.tween_property(effect, "scale", Vector3.ONE * 4.2, 0.48)
    else:
        tween.tween_property(effect, "scale", Vector3(1.9, 1.45, 0.8), 0.28)
    tween.tween_property(material, "albedo_color", Color(effect_color.r, effect_color.g, effect_color.b, 0.0), 0.42)
    tween.tween_callback(effect.queue_free).set_delay(0.46)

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
        _movement_speed = moved_distance / maxf(_movement_check_elapsed, 0.001)
        var movement_speed := _movement_speed
        var next_animation := ("Flap" if movement_speed > 0.15 else "Glide") if _animation_player.has_animation("Flap") and _animation_player.has_animation("Glide") else ("Run" if movement_speed > 2.7 else ("Walk" if movement_speed > 0.15 else "Idle"))
        var ability_animation_active := str(_animation_player.current_animation) in ["Roar", "Attack", "Bite", "Call", "Bank"]
        if not ability_animation_active and _animation_player.has_animation(next_animation) and _animation_player.current_animation != next_animation:
            _animation_player.play(next_animation)
        _last_position = global_position
        _movement_check_elapsed = 0.0
    if _breathing_part != null:
        var breath: float = 1.0 + sin(_clock * 1.8) * 0.012
        _breathing_part.scale = Vector3(_breathing_scale.x * breath, _breathing_scale.y * (2.0 - breath), _breathing_scale.z * breath)
    var activity := clampf(_movement_speed / 3.5, 0.0, 1.0)
    if _head_part != null:
        _head_part.rotation = _head_rotation + Vector3(sin(_clock * 0.72) * 0.018, sin(_clock * 0.58) * 0.035, sin(_clock * 0.9) * 0.012)
    for i in _tail_parts.size():
        var part := _tail_parts[i]
        var tail_sway := 0.12 + activity * 0.09
        part.rotation = _tail_rotations[i] + Vector3(0.0, sin(_clock * (1.7 + activity) - float(i) * 0.22) * tail_sway, sin(_clock * 1.25 - float(i) * 0.18) * (0.035 + activity * 0.025))
    for i in _leg_parts.size():
        var leg := _leg_parts[i]
        var side_phase := 0.0 if leg.position.x < 0.0 else PI
        var stride := sin(_clock * 7.0 + side_phase) * 0.24 * activity
        leg.rotation = _leg_rotations[i] + Vector3(stride, 0.0, 0.0)
    for i in _wing_parts.size():
        var part := _wing_parts[i]
        part.rotation = _wing_rotations[i] + Vector3(0.0, 0.0, sin(_clock * 2.1 + float(i) * 0.3) * 0.055)


## Реакция существа на попадание и лёгкий мобильный эффект удара.
func play_hit(damage: float = 0.0) -> void:
    var hit_root := Node3D.new()
    hit_root.name = "HitFeedback"
    hit_root.position = Vector3(0.0, 1.15, -0.72)
    add_child(hit_root)
    var particle_color := Color(0.82, 0.16, 0.10, 0.95)
    var count := 7 if damage >= 60.0 else 5
    for index in count:
        var particle := MeshInstance3D.new()
        var sphere := SphereMesh.new()
        sphere.radius = 0.045 if index % 2 == 0 else 0.032
        sphere.height = sphere.radius * 2.0
        sphere.radial_segments = 8
        sphere.rings = 5
        particle.mesh = sphere
        var material := StandardMaterial3D.new()
        material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
        material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
        material.albedo_color = particle_color if index % 3 != 0 else Color(1.0, 0.58, 0.18, 0.95)
        material.emission_enabled = true
        material.emission = material.albedo_color
        material.emission_energy_multiplier = 0.7
        particle.material_override = material
        particle.position = Vector3(randf_range(-0.22, 0.22), randf_range(-0.12, 0.22), randf_range(-0.12, 0.12))
        hit_root.add_child(particle)
        var destination := particle.position + Vector3(randf_range(-0.48, 0.48), randf_range(0.18, 0.62), randf_range(-0.25, 0.25))
        var tween := create_tween()
        tween.set_parallel(true)
        tween.tween_property(particle, "position", destination, 0.28)
        tween.tween_property(material, "albedo_color", Color(particle_color.r, particle_color.g, particle_color.b, 0.0), 0.28)
        tween.tween_callback(particle.queue_free).set_delay(0.30)
    var impact_ring := MeshInstance3D.new()
    var ring_mesh := TorusMesh.new()
    ring_mesh.inner_radius = 0.12
    ring_mesh.outer_radius = 0.18
    ring_mesh.ring_segments = 12
    ring_mesh.rings = 6
    impact_ring.mesh = ring_mesh
    impact_ring.rotation.x = deg_to_rad(90.0)
    impact_ring.scale = Vector3.ONE * 0.45
    var ring_material := StandardMaterial3D.new()
    ring_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    ring_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    ring_material.albedo_color = Color(1.0, 0.48, 0.16, 0.82)
    ring_material.emission_enabled = true
    ring_material.emission = Color(1.0, 0.22, 0.06)
    ring_material.emission_energy_multiplier = 1.1
    impact_ring.material_override = ring_material
    hit_root.add_child(impact_ring)
    var ring_tween := create_tween()
    ring_tween.set_parallel(true)
    ring_tween.tween_property(impact_ring, "scale", Vector3.ONE * 2.0, 0.24)
    ring_tween.tween_property(ring_material, "albedo_color", Color(1.0, 0.48, 0.16, 0.0), 0.24)
    ring_tween.tween_callback(hit_root.queue_free).set_delay(0.30)
    if _breathing_part != null:
        var base_scale := _breathing_scale
        var hit_scale := Vector3(base_scale.x * 1.07, base_scale.y * 0.94, base_scale.z * 1.07)
        var body_tween := create_tween()
        body_tween.tween_property(_breathing_part, "scale", hit_scale, 0.055)
        body_tween.tween_property(_breathing_part, "scale", base_scale, 0.18)
    if _head_part != null:
        var base_rotation := _head_rotation
        var head_tween := create_tween()
        head_tween.tween_property(_head_part, "rotation", base_rotation + Vector3(0.10, 0.0, 0.08), 0.06)
        head_tween.tween_property(_head_part, "rotation", base_rotation, 0.20)
