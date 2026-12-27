extends Node
## Автонастройка производительности для Android, особенно устройств начального и среднего уровня.

@export var mobile_target_fps := 30
@export var mobile_tree_count := 88
@export var mobile_rock_count := 52
@export var mobile_rock_scatter_count := 220
@export var mobile_coastal_boulder_count := 64
@export var mobile_grass_instance_count := 1200
@export var mobile_hill_count := 24

func _ready() -> void:
    var platform := OS.get_name()
    var is_mobile := OS.has_feature("mobile") or platform == "Android" or platform == "iOS"
    if not is_mobile:
        return
    Engine.max_fps = mobile_target_fps
    RenderingServer.set_default_clear_color(Color(0.025, 0.045, 0.075))
    var world := get_parent()
    if world != null:
        if world.get("tree_count") != null:
            world.set("tree_count", mobile_tree_count)
        if world.get("rock_count") != null:
            world.set("rock_count", mobile_rock_count)
        if world.get("rock_scatter_count") != null:
            world.set("rock_scatter_count", mobile_rock_scatter_count)
        if world.get("coastal_boulder_count") != null:
            world.set("coastal_boulder_count", mobile_coastal_boulder_count)
        if world.get("grass_instance_count") != null:
            world.set("grass_instance_count", mobile_grass_instance_count)
        if world.get("hill_count") != null:
            world.set("hill_count", mobile_hill_count)
        var sun := world.get_node_or_null("Sun") as DirectionalLight3D
        if sun != null:
            sun.shadow_enabled = true
            sun.directional_shadow_max_distance = 76.0
            sun.shadow_bias = 0.035
            sun.shadow_normal_bias = 0.72
        var world_environment := world.get_node_or_null("WorldEnvironment") as WorldEnvironment
        if world_environment != null and world_environment.environment != null:
            var mobile_environment := world_environment.environment
            mobile_environment.volumetric_fog_enabled = false
            # Сохраняем мягкий блум, но уменьшаем его цену на мобильном GPU.
            if mobile_environment.glow_enabled:
                mobile_environment.glow_intensity = minf(mobile_environment.glow_intensity, 0.34)
                mobile_environment.glow_bloom = minf(mobile_environment.glow_bloom, 0.10)
            mobile_environment.tonemap_exposure = 1.0
        var tropical_rain := world.get_node_or_null("TropicalRain") as GPUParticles3D
        if tropical_rain != null:
            tropical_rain.amount = 96
            tropical_rain.visibility_aabb = AABB(Vector3(-44.0, -8.0, -44.0), Vector3(88.0, 26.0, 88.0))
    print("SURVIVAK mobile profile: %d FPS cap, compact foliage and short-range sun shadows" % mobile_target_fps)
