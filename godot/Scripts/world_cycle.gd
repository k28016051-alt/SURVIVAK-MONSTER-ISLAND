extends Node
## Лёгкий цикл дня/ночи и смена погодной дымки без тяжёлых частиц.
@export var day_length_seconds := 720.0
@export var weather_change_seconds := 180.0
var _time_of_day := 0.43
var _weather_elapsed := 0.0
var _weather_index := 0
var _weather_density := 0.0
var _weather_tint := Color(0.55, 0.66, 0.69)
var _sun: DirectionalLight3D
var _environment: Environment
var _world_environment: WorldEnvironment
var _rain: GPUParticles3D
var _lightning: DirectionalLight3D
var _lightning_timer := 7.0

func _ready() -> void:
    var world := get_parent()
    _sun = world.get_node_or_null("Sun") as DirectionalLight3D
    _world_environment = world.get_node_or_null("WorldEnvironment") as WorldEnvironment
    if _world_environment != null:
        _environment = _world_environment.environment
    _setup_weather()
    _apply_cycle()

func _process(delta: float) -> void:
    _time_of_day = fposmod(_time_of_day + delta / maxf(120.0, day_length_seconds), 1.0)
    _weather_elapsed += delta
    if _weather_elapsed >= weather_change_seconds:
        _weather_elapsed = 0.0
        _weather_index = (_weather_index + 1) % 3
    var target_density := 0.0
    var target_tint := Color(0.55, 0.66, 0.69)
    if _weather_index == 1:
        target_density = 0.0035
        target_tint = Color(0.64, 0.72, 0.72)
    elif _weather_index == 2:
        target_density = 0.0075
        target_tint = Color(0.27, 0.33, 0.40)
    var weather_blend := 1.0 - exp(-delta * 0.72)
    _weather_density = lerpf(_weather_density, target_density, weather_blend)
    _weather_tint = _weather_tint.lerp(target_tint, weather_blend)
    if _weather_index == 2:
        _lightning_timer -= delta
        if _lightning_timer <= 0.0:
            _lightning_timer = _rng_lightning()
            if is_instance_valid(_lightning):
                var flash := create_tween()
                flash.tween_property(_lightning, "light_energy", 5.8, 0.035)
                flash.tween_property(_lightning, "light_energy", 0.0, 0.22)
    _apply_cycle()

func _setup_weather() -> void:
    _rain = GPUParticles3D.new()
    _rain.name = "TropicalRain"
    var is_mobile := OS.has_feature("mobile") or OS.get_name() == "Android" or OS.get_name() == "iOS"
    _rain.amount = 96 if is_mobile else 220
    _rain.lifetime = 1.8
    _rain.visibility_aabb = AABB(Vector3(-70.0, -12.0, -70.0), Vector3(140.0, 32.0, 140.0))
    _rain.emitting = false
    var process_material := ParticleProcessMaterial.new()
    process_material.direction = Vector3(0.08, -1.0, 0.03)
    process_material.spread = 3.0
    process_material.initial_velocity_min = 18.0
    process_material.initial_velocity_max = 24.0
    process_material.gravity = Vector3(0.0, -1.2, 0.0)
    process_material.scale_min = 0.018
    process_material.scale_max = 0.035
    _rain.process_material = process_material
    var rain_mesh := QuadMesh.new()
    rain_mesh.size = Vector2(0.018, 0.42)
    var rain_material := StandardMaterial3D.new()
    rain_material.albedo_color = Color(0.62, 0.78, 0.86, 0.72)
    rain_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    rain_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    rain_mesh.material = rain_material
    _rain.draw_pass_1 = rain_mesh
    _rain.position = Vector3(0.0, 14.0, 0.0)
    get_parent().call_deferred("add_child", _rain)
    _lightning = DirectionalLight3D.new()
    _lightning.name = "LightningFlash"
    _lightning.light_color = Color(0.72, 0.82, 1.0)
    _lightning.light_energy = 0.0
    _lightning.rotation_degrees = Vector3(-35.0, 48.0, 0.0)
    get_parent().call_deferred("add_child", _lightning)

func _rng_lightning() -> float:
    return randf_range(5.0, 12.0)

func _apply_cycle() -> void:
    var daylight := clampf(sin((_time_of_day - 0.25) * TAU) * 0.5 + 0.5, 0.045, 1.0)
    var weather_strength := clampf(_weather_density / 0.0075, 0.0, 1.0)
    var storm_dim := 1.0 - weather_strength * 0.28
    if is_instance_valid(_sun):
        _sun.rotation_degrees.x = -90.0 * daylight + 8.0
        _sun.rotation_degrees.y = -32.0 + _time_of_day * 360.0
        _sun.light_energy = lerpf(0.42, 1.72, daylight) * storm_dim
        var horizon_warmth := clampf(1.0 - absf(daylight - 0.42) * 2.4, 0.0, 1.0)
        var daylight_color := Color(1.0, 0.82, 0.60).lerp(Color(1.0, 0.94, 0.82), daylight)
        var base_sun_color := Color(0.42, 0.52, 0.78).lerp(daylight_color, daylight).lerp(Color(1.0, 0.49, 0.25), horizon_warmth * 0.34)
        _sun.light_color = base_sun_color.lerp(Color(0.55, 0.64, 0.78), weather_strength * 0.38)
    if _environment == null:
        return
    _environment.ambient_light_energy = lerpf(0.72, 1.38, daylight) * storm_dim
    _environment.ambient_light_color = Color(0.58, 0.66, 0.72).lerp(Color(0.38, 0.47, 0.62), weather_strength * 0.42)
    _environment.background_color = Color(0.018, 0.032, 0.082).lerp(Color(0.52, 0.72, 0.86), daylight)
    # Обновляем реальный купол неба, чтобы рассвет и ночь меняли весь горизонт.
    if _environment.sky != null:
        var sky_material := _environment.sky.sky_material as ProceduralSkyMaterial
        if sky_material != null:
            sky_material.sky_top_color = Color(0.006, 0.012, 0.038).lerp(Color(0.045, 0.17, 0.32), daylight)
            sky_material.sky_horizon_color = Color(0.025, 0.045, 0.09).lerp(Color(0.66, 0.78, 0.84), daylight)
            sky_material.ground_bottom_color = Color(0.008, 0.012, 0.022).lerp(Color(0.055, 0.075, 0.075), daylight)
            sky_material.ground_horizon_color = Color(0.025, 0.04, 0.07).lerp(Color(0.42, 0.52, 0.50), daylight)
    _environment.fog_enabled = _weather_density > 0.00008
    _environment.fog_light_color = _weather_tint
    _environment.fog_density = _weather_density
    if is_instance_valid(_rain):
        _rain.emitting = _weather_density > 0.004
