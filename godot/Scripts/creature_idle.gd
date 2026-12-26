extends Node3D
## Лёгкая процедурная idle-анимация для моделей существ.
## Не использует скелет и дополнительные физические тела — подходит мобильному Compatibility renderer.

var _clock: float = 0.0
var _home_position: Vector3
var _tail_parts: Array[MeshInstance3D] = []
var _tail_rotations: Array[Vector3] = []
var _wing_parts: Array[MeshInstance3D] = []
var _wing_rotations: Array[Vector3] = []
var _breathing_part: MeshInstance3D
var _breathing_scale: Vector3 = Vector3.ONE

func _ready() -> void:
    _home_position = position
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

func _process(delta: float) -> void:
    _clock += delta
    position = _home_position + Vector3(0.0, sin(_clock * 2.0) * 0.025, 0.0)
    if _breathing_part != null:
        var breath: float = 1.0 + sin(_clock * 1.8) * 0.012
        _breathing_part.scale = Vector3(_breathing_scale.x * breath, _breathing_scale.y * (2.0 - breath), _breathing_scale.z * breath)
    for i in _tail_parts.size():
        var part := _tail_parts[i]
        part.rotation = _tail_rotations[i] + Vector3(0.0, sin(_clock * 1.7 - float(i) * 0.22) * 0.10, sin(_clock * 1.25 - float(i) * 0.18) * 0.035)
    for i in _wing_parts.size():
        var part := _wing_parts[i]
        part.rotation = _wing_rotations[i] + Vector3(0.0, 0.0, sin(_clock * 2.4 + float(i) * 0.3) * 0.035)
