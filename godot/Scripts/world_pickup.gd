extends Area3D
## Подбираемый ресурс. Для сетевой игры выдачу предмета подтверждает сервер.
@export var resource_id := "wood"
@export var amount := 5
var _taken := false

func _ready() -> void:
    body_entered.connect(_on_body_entered)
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
    if body.has_method("receive_pickup"):
        body.receive_pickup(resource_id, amount)
    queue_free()
