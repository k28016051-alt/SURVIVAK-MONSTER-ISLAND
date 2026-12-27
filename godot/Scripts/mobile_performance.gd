extends Node
## Автонастройка производительности для Android, особенно устройств начального и среднего уровня.

@export var mobile_target_fps := 30
@export var mobile_tree_count := 42
@export var mobile_rock_count := 26
@export var mobile_rock_scatter_count := 92
@export var mobile_coastal_boulder_count := 24
@export var mobile_grass_instance_count := 384
@export var mobile_hill_count := 13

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
            sun.directional_shadow_max_distance = 66.0
            sun.shadow_bias = 0.05
            sun.shadow_normal_bias = 1.0
        var world_environment := world.get_node_or_null("WorldEnvironment") as WorldEnvironment
        if world_environment != null and world_environment.environment != null:
            world_environment.environment.volumetric_fog_enabled = false
    print("SURVIVAK mobile profile: %d FPS cap, compact foliage and short-range sun shadows" % mobile_target_fps)
