extends CanvasLayer
## Локальные показатели выживания для игрового прототипа.
signal stats_changed(health: float, hunger: float, thirst: float)
var health := 100.0
var hunger := 100.0
var thirst := 100.0
var _elapsed := 0.0
var _panel: PanelContainer
var _bars: Dictionary = {}
var _labels: Dictionary = {}

func _ready() -> void:
    _panel = PanelContainer.new()
    _panel.anchor_left = 0.5
    _panel.anchor_right = 0.5
    _panel.offset_left = -174.0
    _panel.offset_right = 174.0
    _panel.offset_top = 14.0
    _panel.offset_bottom = 84.0
    var panel_style := StyleBoxFlat.new()
    panel_style.bg_color = Color(0.025, 0.055, 0.065, 0.76)
    panel_style.border_color = Color(0.34, 0.86, 0.67, 0.64)
    panel_style.set_border_width_all(1)
    panel_style.set_corner_radius_all(10)
    panel_style.content_margin_left = 10
    panel_style.content_margin_right = 10
    panel_style.content_margin_top = 6
    panel_style.content_margin_bottom = 6
    _panel.add_theme_stylebox_override("panel", panel_style)
    add_child(_panel)
    var row := HBoxContainer.new()
    row.add_theme_constant_override("separation", 10)
    _panel.add_child(row)
    _add_stat(row, "health", "ЗДОРОВЬЕ", Color(0.91, 0.3, 0.25))
    _add_stat(row, "hunger", "ГОЛОД", Color(0.91, 0.66, 0.28))
    _add_stat(row, "thirst", "ЖАЖДА", Color(0.28, 0.67, 0.95))
    _refresh()

func _add_stat(row: HBoxContainer, stat: String, caption: String, color: Color) -> void:
    var column := VBoxContainer.new()
    column.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    column.add_theme_constant_override("separation", 2)
    row.add_child(column)
    var label := Label.new()
    label.text = "%s  100" % caption
    label.add_theme_font_size_override("font_size", 10)
    label.add_theme_color_override("font_color", Color(0.9, 0.95, 0.93))
    column.add_child(label)
    var bar := ProgressBar.new()
    bar.custom_minimum_size = Vector2(88, 12)
    bar.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    bar.max_value = 100.0
    bar.show_percentage = false
    var background := StyleBoxFlat.new()
    background.bg_color = Color(0.13, 0.19, 0.2, 0.95)
    background.set_corner_radius_all(6)
    bar.add_theme_stylebox_override("background", background)
    var fill := StyleBoxFlat.new()
    fill.bg_color = color
    fill.set_corner_radius_all(6)
    bar.add_theme_stylebox_override("fill", fill)
    column.add_child(bar)
    _bars[stat] = bar
    _labels[stat] = label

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
    _set_stat("health", "ЗДОРОВЬЕ", health)
    _set_stat("hunger", "ГОЛОД", hunger)
    _set_stat("thirst", "ЖАЖДА", thirst)

func _set_stat(stat: String, caption: String, value: float) -> void:
    if _bars.has(stat) and is_instance_valid(_bars[stat]):
        _bars[stat].value = value
    if _labels.has(stat) and is_instance_valid(_labels[stat]):
        _labels[stat].text = "%s  %d" % [caption, roundi(value)]

func set_stats(next_health: float, next_hunger: float, next_thirst: float) -> void:
    health = clampf(next_health, 0.0, 100.0)
    hunger = clampf(next_hunger, 0.0, 100.0)
    thirst = clampf(next_thirst, 0.0, 100.0)
    _refresh()
