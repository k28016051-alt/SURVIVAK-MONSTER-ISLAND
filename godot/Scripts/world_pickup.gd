extends Area3D
## Подбираемый ресурс. Для сетевой игры выдачу предмета подтверждает сервер.
@export var resource_id := "wood"
@export var amount := 5
@export var pickup_id := ""
var _taken := false
var _base_height: float = 0.6

func _ready() -> void:
    body_entered.connect(_on_body_entered)
    call_deferred("_align_to_terrain")
    var authority := _get_scene_root().get_node_or_null("WorldAuthority")
    if authority != null and authority.has_signal("pickup_removed_received"):
        authority.pickup_removed_received.connect(_on_pickup_removed)
    var prop_script = load("res://Scripts/prop_visuals.gd")
    var mesh: Node3D = prop_script.create_resource(resource_id)
    add_child(mesh)
    var collision := CollisionShape3D.new()
    var shape := SphereShape3D.new()
    shape.radius = 1.1
    collision.shape = shape
    add_child(collision)

func _align_to_terrain() -> void:
    var world := get_parent()
    if world != null and world.has_method("get_terrain_height"):
        _base_height = float(world.call("get_terrain_height", position.x, position.z)) + 0.6
        position.y = _base_height

func _process(delta: float) -> void:
    if not _taken:
        rotation.y += delta * 0.8
        position.y = _base_height + sin(float(Time.get_ticks_msec()) * 0.002) * 0.10

func _on_body_entered(body: Node3D) -> void:
    if _taken or not body.is_in_group("player"):
        return
    _taken = true
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
        var authority := _get_scene_root().get_node_or_null("WorldAuthority")
        if authority != null and not pickup_id.is_empty():
            authority.request_pickup.rpc_id(1, pickup_id)
        else:
            _taken = false
        return
    if body.has_method("receive_pickup"):
        body.receive_pickup(resource_id, amount)
    queue_free()

func _on_pickup_removed(removed_id: String) -> void:
    if removed_id == pickup_id:
        queue_free()

func _get_scene_root() -> Node:
    var scene_root := get_tree().current_scene
    if scene_root == null:
        scene_root = get_tree().root.get_node_or_null("SURVIVAK")
    return scene_root
