extends Node
## Temporary desktop input bridge. Android touch controls will call the same RPC.
@export var authority_path: NodePath = NodePath("../WorldAuthority")
@export var send_interval := 0.05

var _elapsed := 0.0
var _authority: Node

func _ready() -> void:
    _authority = get_node_or_null(authority_path)

func _process(delta: float) -> void:
    if multiplayer.multiplayer_peer == null or multiplayer.is_server():
        return
    if _authority == null:
        _authority = get_node_or_null(authority_path)
        if _authority == null:
            return
    _elapsed += delta
    if _elapsed < send_interval:
        return
    _elapsed = 0.0
    var direction := Vector2.ZERO
    direction.x = float(Input.is_key_pressed(KEY_D)) - float(Input.is_key_pressed(KEY_A))
    direction.y = float(Input.is_key_pressed(KEY_S)) - float(Input.is_key_pressed(KEY_W))
    direction = direction.limit_length(1.0)
    _authority.submit_movement_input.rpc_id(1, direction)
