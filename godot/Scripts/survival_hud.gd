extends CanvasLayer
## Локальные показатели выживания для игрового прототипа.
signal stats_changed(health: float, hunger: float, thirst: float)
var health := 100.0
var hunger := 100.0
var thirst := 100.0
var _elapsed := 0.0
var _label: Label

func _ready() -> void:
    _label = Label.new()
    _label.position = Vector2(18, 18)
    _label.add_theme_font_size_override("font_size", 22)
    _label.add_theme_color_override("font_color", Color.WHITE)
    _label.add_theme_color_override("font_shadow_color", Color.BLACK)
    _label.add_theme_constant_override("shadow_offset_x", 2)
    _label.add_theme_constant_override("shadow_offset_y", 2)
    add_child(_label)
    _refresh()

func _process(delta: float) -> void:
    _elapsed += delta
    if _elapsed < 1.0:
        return
    _elapsed = 0.0
    hunger = maxf(0.0, hunger - 0.12)
    thirst = maxf(0.0, thirst - 0.20)
    if hunger <= 0.0 or thirst <= 0.0:
        health = maxf(0.0, health - 0.8)
    _refresh()
    stats_changed.emit(health, hunger, thirst)

func restore_food(amount: float) -> void:
    hunger = minf(100.0, hunger + maxf(0.0, amount))
    _refresh()

func restore_water(amount: float) -> void:
    thirst = minf(100.0, thirst + maxf(0.0, amount))
    _refresh()

func apply_damage(amount: float) -> void:
    health = maxf(0.0, health - maxf(0.0, amount))
    _refresh()

func _refresh() -> void:
    if is_instance_valid(_label):
        _label.text = "Здоровье: %d   Еда: %d   Вода: %d" % [roundi(health), roundi(hunger), roundi(thirst)]

func set_stats(next_health: float, next_hunger: float, next_thirst: float) -> void:
    health = clampf(next_health, 0.0, 100.0)
    hunger = clampf(next_hunger, 0.0, 100.0)
    thirst = clampf(next_thirst, 0.0, 100.0)
    _refresh()
