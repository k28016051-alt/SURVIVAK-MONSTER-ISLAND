extends Node
## Лёгкий цикл дня/ночи и смена погодной дымки без тяжёлых частиц.
@export var day_length_seconds := 720.0
@export var weather_change_seconds := 180.0
var _time_of_day := 0.28
var _weather_elapsed := 0.0
var _weather_index := 0
var _sun: DirectionalLight3D
var _environment: Environment
var _world_environment: WorldEnvironment

func _ready() -> void:
    var world := get_parent()
    _sun = world.get_node_or_null("Sun") as DirectionalLight3D
    _world_environment = world.get_node_or_null("WorldEnvironment") as WorldEnvironment
    if _world_environment != null:
        _environment = _world_environment.environment
    _apply_cycle()

func _process(delta: float) -> void:
    _time_of_day = fposmod(_time_of_day + delta / maxf(120.0, day_length_seconds), 1.0)
    _weather_elapsed += delta
    if _weather_elapsed >= weather_change_seconds:
        _weather_elapsed = 0.0
        _weather_index = (_weather_index + 1) % 3
    _apply_cycle()

func _apply_cycle() -> void:
    var daylight := clampf(sin((_time_of_day - 0.25) * TAU) * 0.5 + 0.5, 0.045, 1.0)
    if is_instance_valid(_sun):
        _sun.rotation_degrees.x = -90.0 * daylight + 8.0
        _sun.rotation_degrees.y = -32.0 + _time_of_day * 360.0
        _sun.light_energy = lerpf(0.08, 1.38, daylight)
        _sun.light_color = Color(0.42, 0.52, 0.78).lerp(Color(1.0, 0.82, 0.60), daylight)
    if _environment == null:
        return
    _environment.ambient_light_energy = lerpf(0.16, 0.92, daylight)
    _environment.background_color = Color(0.018, 0.032, 0.082).lerp(Color(0.52, 0.72, 0.86), daylight)
    # Обновляем реальный купол неба, чтобы рассвет и ночь меняли весь горизонт.
    if _environment.sky != null:
        var sky_material := _environment.sky.sky_material as ProceduralSkyMaterial
        if sky_material != null:
            sky_material.sky_top_color = Color(0.006, 0.012, 0.038).lerp(Color(0.045, 0.17, 0.32), daylight)
            sky_material.sky_horizon_color = Color(0.025, 0.045, 0.09).lerp(Color(0.66, 0.78, 0.84), daylight)
            sky_material.ground_bottom_color = Color(0.008, 0.012, 0.022).lerp(Color(0.055, 0.075, 0.075), daylight)
            sky_material.ground_horizon_color = Color(0.025, 0.04, 0.07).lerp(Color(0.42, 0.52, 0.50), daylight)
    _environment.fog_enabled = _weather_index != 0
    if _weather_index == 1:
        _environment.fog_light_color = Color(0.58, 0.66, 0.68)
        _environment.fog_density = 0.0035
    elif _weather_index == 2:
        _environment.fog_light_color = Color(0.24, 0.29, 0.34)
        _environment.fog_density = 0.0075
    else:
        _environment.fog_density = 0.0
