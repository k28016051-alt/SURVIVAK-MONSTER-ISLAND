extends Area3D
## Яйцо динозавра: инкубация рядом с источниками тепла и рост детёныша.
signal hatched(baby: Node3D)
@export var creature_kind := "godzilla"
@export var incubation_seconds := 180.0
@export var required_temperature := 1.0
@export var heat_group := "egg_heat_source"
@export var hatch_scale := 0.22
@export var adult_scale := 1.0
@export var growth_seconds := 240.0
var incubation_progress := 0.0
var _ui_layer: CanvasLayer
var _progress: ProgressBar
var _label: Label
var _nearby_player := false
var _hatched := false
var _egg_visual: Node3D

func _ready() -> void:
    add_to_group("dinosaur_eggs")
    monitoring = true
    monitorable = true
    body_entered.connect(_on_body_entered)
    body_exited.connect(_on_body_exited)
    _create_visual()
    _create_ui()

func _process(delta: float) -> void:
    if _hatched:
        return
    var temperature := _get_temperature()
    if temperature >= required_temperature:
        incubation_progress = minf(incubation_seconds, incubation_progress + delta)
    if _progress != null:
        _progress.value = incubation_progress
        _label.text = "ИНКУБАЦИЯ  %d%%  •  %s" % [int(incubation_progress / incubation_seconds * 100.0), "ТЕПЛО" if temperature >= required_temperature else "НУЖЕН КОСТЁР"]
        _ui_layer.visible = _nearby_player
    if incubation_progress >= incubation_seconds:
        _hatch()

func _get_temperature() -> float:
    var warmth := 0.0
    for source in get_tree().get_nodes_in_group(heat_group):
        if source is Node3D:
            var distance := global_position.distance_to(source.global_position)
            var radius := float(source.get("heat_radius")) if source.get("heat_radius") != null else 8.0
            if distance <= radius:
                warmth = maxf(warmth, 1.0 - distance / maxf(radius, 0.1))
    return warmth

func _create_visual() -> void:
    var visuals = load("res://Scripts/creature_visuals.gd")
    _egg_visual = visuals.create("godzilla_egg")
    add_child(_egg_visual)
    if get_node_or_null("CollisionShape3D") == null:
        var shape := CollisionShape3D.new()
        var sphere := SphereShape3D.new()
        sphere.radius = 0.85
        shape.shape = sphere
        shape.position.y = 1.0
        add_child(shape)

func _create_ui() -> void:
    _ui_layer = CanvasLayer.new()
    _ui_layer.name = "EggIncubationUI"
    _ui_layer.visible = false
    add_child(_ui_layer)
    var panel := PanelContainer.new()
    panel.set_anchors_preset(Control.PRESET_CENTER_TOP)
    panel.position = Vector2(-145.0, 90.0)
    panel.custom_minimum_size = Vector2(290.0, 56.0)
    _ui_layer.add_child(panel)
    var column := VBoxContainer.new()
    panel.add_child(column)
    _label = Label.new()
    _label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    column.add_child(_label)
    _progress = ProgressBar.new()
    _progress.min_value = 0.0
    _progress.max_value = incubation_seconds
    column.add_child(_progress)

func _on_body_entered(body: Node3D) -> void:
    if body.is_in_group("player"):
        _nearby_player = true

func _on_body_exited(body: Node3D) -> void:
    if body.is_in_group("player"):
        _nearby_player = false

func _hatch() -> void:
    if _hatched:
        return
    _hatched = true
    var visuals = load("res://Scripts/creature_visuals.gd")
    var baby := Node3D.new()
    baby.name = "Hatched_" + creature_kind
    baby.add_to_group("baby_creatures")
    baby.add_child(visuals.create(creature_kind))
    get_tree().current_scene.add_child(baby)
    baby.global_position = global_position + Vector3(1.4, 0.0, 0.0)
    baby.scale = Vector3.ONE * hatch_scale
    var tween := baby.create_tween()
    tween.set_trans(Tween.TRANS_SINE)
    tween.set_ease(Tween.EASE_IN_OUT)
    tween.tween_property(baby, "scale", Vector3.ONE * adult_scale, growth_seconds)
    hatched.emit(baby)
    queue_free()

func lay_egg(at_position: Vector3, kind: String = "baby_godzilla") -> Node3D:
    creature_kind = kind
    global_position = at_position
    return self
