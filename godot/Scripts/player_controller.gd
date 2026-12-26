extends CharacterBody3D
## Тестовый 3D-контроллер. Локальное движение + отправка направления серверу.
@export var walk_speed := 5.5
@export var jump_velocity := 4.5
@export var mouse_sensitivity := 0.0025
@export var touch_sensitivity := 0.004
@onready var camera_pivot: Node3D = $CameraPivot
@onready var camera: Camera3D = $CameraPivot/SpringArm3D/Camera3D
@onready var mobile_controls = $MobileControls

var _gravity: float = ProjectSettings.get_setting("physics/3d/default_gravity")
var _authority: Node
var _network_send_elapsed := 0.0

func _ready() -> void:
    camera.current = true
    _authority = get_tree().current_scene.get_node_or_null("WorldAuthority")
    if not OS.has_feature("mobile"):
        Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
    mobile_controls.jump_pressed.connect(_jump)
    mobile_controls.attack_pressed.connect(_attack_placeholder)
    mobile_controls.interact_pressed.connect(_interact_placeholder)

func _unhandled_input(event: InputEvent) -> void:
    if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
        rotate_y(-event.relative.x * mouse_sensitivity)
        camera_pivot.rotate_x(-event.relative.y * mouse_sensitivity)
        camera_pivot.rotation.x = clampf(camera_pivot.rotation.x, deg_to_rad(-65), deg_to_rad(35))
    if event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE:
        Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    if event is InputEventKey and event.pressed and event.keycode == KEY_SPACE:
        _jump()
    if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
        Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _physics_process(delta: float) -> void:
    var input_vector := Vector2.ZERO
    if OS.has_feature("mobile") or DisplayServer.is_touchscreen_available():
        input_vector = mobile_controls.movement
        var look: Vector2 = mobile_controls.consume_look_delta()
        rotate_y(-look.x * touch_sensitivity)
        camera_pivot.rotate_x(-look.y * touch_sensitivity)
        camera_pivot.rotation.x = clampf(camera_pivot.rotation.x, deg_to_rad(-65), deg_to_rad(35))
    else:
        input_vector = Input.get_vector("move_left", "move_right", "move_forward", "move_back")
    var direction := (transform.basis * Vector3(input_vector.x, 0.0, input_vector.y)).normalized()
    if direction:
        velocity.x = direction.x * walk_speed
        velocity.z = direction.z * walk_speed
    else:
        velocity.x = move_toward(velocity.x, 0.0, walk_speed * 7.0 * delta)
        velocity.z = move_toward(velocity.z, 0.0, walk_speed * 7.0 * delta)
    if not is_on_floor():
        velocity.y -= _gravity * delta
    elif velocity.y < 0.0:
        velocity.y = 0.0
    move_and_slide()
    _network_send_elapsed += delta
    if _network_send_elapsed >= 0.05:
        _network_send_elapsed = 0.0
        _send_movement_to_server(input_vector)

func _send_movement_to_server(direction: Vector2) -> void:
    if multiplayer.multiplayer_peer == null or multiplayer.is_server() or _authority == null:
        return
    _authority.submit_movement_input.rpc_id(1, direction.limit_length(1.0))

func _jump() -> void:
    if is_on_floor():
        velocity.y = jump_velocity

func _attack_placeholder() -> void:
    print("SURVIVAK: attack input received; weapon combat is not connected yet.")

func _interact_placeholder() -> void:
    print("SURVIVAK: interact input received; world interaction UI is not connected yet.")
