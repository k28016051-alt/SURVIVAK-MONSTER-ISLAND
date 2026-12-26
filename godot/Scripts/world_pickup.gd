extends Area3D
## Подбираемый ресурс. Для сетевой игры выдачу предмета подтверждает сервер.
@export var resource_id := "wood"
@export var amount := 5
@export var pickup_id := ""
var _taken := false

func _ready() -> void:
    body_entered.connect(_on_body_entered)
    var authority := get_tree().current_scene.get_node_or_null("WorldAuthority")
    if authority != null and authority.has_signal("pickup_removed_received"):
        authority.pickup_removed_received.connect(_on_pickup_removed)
    var mesh := MeshInstance3D.new()
    var visual := BoxMesh.new()
    visual.size = Vector3(0.65, 0.65, 0.65)
    mesh.mesh = visual
    var material := StandardMaterial3D.new()
    material.albedo_color = Color(0.48, 0.29, 0.12) if resource_id == "wood" else Color(0.42, 0.45, 0.48)
    mesh.material_override = material
    add_child(mesh)
    var collision := CollisionShape3D.new()
    var shape := SphereShape3D.new()
    shape.radius = 1.1
    collision.shape = shape
    add_child(collision)

func _on_body_entered(body: Node3D) -> void:
    if _taken or not body.is_in_group("player"):
        return
    _taken = true
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
        var authority := get_tree().current_scene.get_node_or_null("WorldAuthority")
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
