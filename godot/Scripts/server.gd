extends Node
## Dedicated-server bootstrap, account verification and monthly world wipe.
## Run headless with: godot --headless --path godot -- --server
## Account API URL is configured with SURVIVAK_AUTH_URL.

const MAX_PLAYERS := 30
const WIPE_META := "user://wipe_state.json"
const WORLD_DIR := "user://world"
const PROFILE_DIR := "user://profiles"
const PLAYER_SCENE: PackedScene = preload("res://Scenes/Player.tscn")

var authenticated: Dictionary = {}
var local_account_id := ""
var auth_url := "http://127.0.0.1:8080/auth/verify"
var server_mode := false
var _pending_token := ""
var _wipe_check_elapsed := 0.0
var _profile_save_elapsed := 0.0
var _local_player_spawned := false

func _process(delta: float) -> void:
    if server_mode:
        _wipe_check_elapsed += delta
        if _wipe_check_elapsed >= 60.0:
            _wipe_check_elapsed = 0.0
            _apply_monthly_wipe()
        _profile_save_elapsed += delta
        if _profile_save_elapsed >= 30.0:
            _profile_save_elapsed = 0.0
            for account_id in authenticated.values():
                _save_profile_for_account(str(account_id))

func _ready() -> void:
    auth_url = OS.get_environment("SURVIVAK_AUTH_URL")
    if auth_url.is_empty():
        auth_url = "http://127.0.0.1:8080/auth/verify"
    server_mode = OS.get_cmdline_user_args().has("--server")
    multiplayer.peer_connected.connect(_on_peer_connected)
    multiplayer.peer_disconnected.connect(_on_peer_disconnected)
    if server_mode:
        _start_dedicated_server()
        _apply_monthly_wipe()
        var world_authority := get_node_or_null("WorldAuthority")
        if world_authority != null:
            world_authority.initialize_server()
    else:
        call_deferred("_spawn_local_player")

func connect_and_authenticate(address: String, port: int, token: String) -> Error:
    if token.is_empty() or token.length() > 4096:
        return ERR_INVALID_PARAMETER
    _pending_token = token
    var peer := ENetMultiplayerPeer.new()
    var err := peer.create_client(address, port)
    if err != OK:
        return err
    multiplayer.multiplayer_peer = peer
    if not multiplayer.connected_to_server.is_connected(_on_connected_to_server):
        multiplayer.connected_to_server.connect(_on_connected_to_server)
    return OK

func _on_connected_to_server() -> void:
    if not _pending_token.is_empty():
        submit_auth_token.rpc_id(1, _pending_token)
        _pending_token = ""

func _start_dedicated_server() -> void:
    var peer := ENetMultiplayerPeer.new()
    var err := peer.create_server(7777, MAX_PLAYERS)
    if err != OK:
        push_error("SURVIVAK: ENet server start failed: %s" % error_string(err))
        return
    multiplayer.multiplayer_peer = peer
    print("SURVIVAK Godot dedicated server listening on UDP 7777 (max %d)" % MAX_PLAYERS)

func _on_peer_connected(peer_id: int) -> void:
    authenticated.erase(peer_id)
    get_tree().create_timer(12.0).timeout.connect(_kick_if_unauthenticated.bind(peer_id))
    print("Peer %d connected; waiting for account token." % peer_id)

func _kick_if_unauthenticated(peer_id: int) -> void:
    if multiplayer.is_server() and multiplayer.get_peers().has(peer_id) and not authenticated.has(peer_id):
        multiplayer.multiplayer_peer.disconnect_peer(peer_id)

func _on_peer_disconnected(peer_id: int) -> void:
    var account_id := str(authenticated.get(peer_id, ""))
    var world_authority := get_node_or_null("WorldAuthority")
    if world_authority != null:
        world_authority.save_now()
    authenticated.erase(peer_id)
    if not account_id.is_empty():
        _save_profile_for_account(account_id)

@rpc("any_peer", "call_remote", "reliable")
func submit_auth_token(token: String) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    if token.is_empty() or token.length() > 4096 or authenticated.has(peer_id):
        multiplayer.multiplayer_peer.disconnect_peer(peer_id)
        return
    var request := HTTPRequest.new()
    request.timeout = 8.0
    add_child(request)
    request.request_completed.connect(_on_auth_verified.bind(peer_id, request))
    var headers := PackedStringArray(["Content-Type: application/json"])
    var body := JSON.stringify({"token": token})
    var err := request.request(auth_url, headers, HTTPClient.METHOD_POST, body)
    if err != OK:
        request.queue_free()
        multiplayer.multiplayer_peer.disconnect_peer(peer_id)

func _on_auth_verified(result: int, response_code: int, _headers: PackedStringArray,
        body: PackedByteArray, peer_id: int, request: HTTPRequest) -> void:
    request.queue_free()
    if not multiplayer.is_server() or not multiplayer.multiplayer_peer:
        return
    if not multiplayer.get_peers().has(peer_id):
        return
    if result != HTTPRequest.RESULT_SUCCESS or response_code != 200:
        multiplayer.multiplayer_peer.disconnect_peer(peer_id)
        return
    var parsed = JSON.parse_string(body.get_string_from_utf8())
    if typeof(parsed) != TYPE_DICTIONARY:
        multiplayer.multiplayer_peer.disconnect_peer(peer_id)
        return
    var account_id := str(parsed.get("accountId", ""))
    var display_name := str(parsed.get("displayName", ""))
    if account_id.is_empty() or authenticated.values().has(account_id):
        multiplayer.multiplayer_peer.disconnect_peer(peer_id)
        return
    authenticated[peer_id] = account_id
    var world_authority := get_node_or_null("WorldAuthority")
    if world_authority != null:
        world_authority.register_player_server(account_id)
    _load_profile(account_id)
    if world_authority != null:
        world_authority.send_world_snapshot(peer_id)
        world_authority.inventory_snapshot.rpc_id(peer_id, world_authority.player_inventories.get(account_id, {}).duplicate(true))
        world_authority.survival_snapshot.rpc_id(peer_id, world_authority.survival_stats.get(account_id, {}).duplicate(true))
    print("Authenticated account %s (%s)" % [account_id, display_name])
    auth_result.rpc_id(peer_id, true, display_name, account_id)

@rpc("authority", "call_remote", "reliable")
func auth_result(accepted: bool, display_name: String, account_id: String) -> void:
    if accepted:
        local_account_id = account_id
        print("SURVIVAK account authenticated: %s" % display_name)
        _spawn_local_player()
    else:
        push_warning("SURVIVAK account authentication failed.")
        multiplayer.multiplayer_peer = null

func is_peer_authenticated(peer_id: int) -> bool:
    return authenticated.has(peer_id)

func get_account_id(peer_id: int) -> String:
    return str(authenticated.get(peer_id, ""))

func _apply_monthly_wipe() -> void:
    var now := Time.get_datetime_dict_from_system(true)
    var period := "%04d-%02d" % [now.year, now.month]
    var previous := ""
    if FileAccess.file_exists(WIPE_META):
        var parsed = JSON.parse_string(FileAccess.get_file_as_string(WIPE_META))
        if typeof(parsed) == TYPE_DICTIONARY:
            previous = str(parsed.get("period", ""))
    if previous.is_empty():
        # First installation: initialize the month marker without deleting any data.
        var initial_meta := FileAccess.open(WIPE_META, FileAccess.WRITE)
        if initial_meta:
            initial_meta.store_string(JSON.stringify({"period": period, "initialized_at_utc": Time.get_datetime_string_from_system(true)}))
            initial_meta.close()
        DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(WORLD_DIR))
        DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(PROFILE_DIR))
        print("SURVIVAK monthly wipe schedule initialized for %s; existing data preserved." % period)
        return
    if previous.length() != 7 or previous.substr(4, 1) != "-" or not previous.substr(0, 4).is_valid_int() or not previous.substr(5, 2).is_valid_int():
        push_error("SURVIVAK wipe marker is invalid; preserving world and profiles.")
        return
    if previous == period:
        return
    _remove_tree(WORLD_DIR)
    _remove_tree(PROFILE_DIR)
    DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(WORLD_DIR))
    DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(PROFILE_DIR))
    var world_authority := get_node_or_null("WorldAuthority")
    if world_authority != null:
        world_authority.reset_for_monthly_wipe()
        for peer_id in authenticated.keys():
            world_authority.register_player_server(str(authenticated[peer_id]))
    var meta := FileAccess.open(WIPE_META, FileAccess.WRITE)
    if meta:
        meta.store_string(JSON.stringify({"period": period, "wiped_at_utc": Time.get_datetime_string_from_system(true)}))
        meta.close()
    print("SURVIVAK monthly wipe applied for %s. Accounts are preserved." % period)

func _remove_tree(path: String) -> void:
    var absolute := ProjectSettings.globalize_path(path)
    if not DirAccess.dir_exists_absolute(absolute):
        return
    var dir := DirAccess.open(absolute)
    if dir == null:
        return
    dir.list_dir_begin()
    var entry := dir.get_next()
    while not entry.is_empty():
        if entry != "." and entry != "..":
            var child := absolute.path_join(entry)
            if dir.current_is_dir():
                _remove_tree(path.path_join(entry))
            else:
                DirAccess.remove_absolute(child)
        entry = dir.get_next()
    dir.list_dir_end()
    DirAccess.remove_absolute(absolute)

func _load_profile(account_id: String) -> void:
    var safe_id := account_id.validate_filename()
    if safe_id.is_empty():
        return
    var path := PROFILE_DIR.path_join(safe_id + ".json")
    if not FileAccess.file_exists(path):
        return
    var data = JSON.parse_string(FileAccess.get_file_as_string(path))
    if typeof(data) != TYPE_DICTIONARY:
        push_warning("SURVIVAK: invalid profile data; defaults retained.")
        return
    var world_authority := get_node_or_null("WorldAuthority")
    if world_authority == null:
        return
    if data.get("inventory", null) is Dictionary:
        world_authority.player_inventories[account_id] = data["inventory"].duplicate(true)
    if data.get("survival", null) is Dictionary:
        world_authority.survival_stats[account_id] = data["survival"].duplicate(true)
    if data.get("position", null) is Array and data["position"].size() >= 3:
        world_authority.player_positions[account_id] = data["position"].duplicate()
    print("Loaded server profile for account %s" % account_id)

func _save_profile_for_account(account_id: String) -> void:
    if account_id.is_empty():
        return
    var world_authority := get_node_or_null("WorldAuthority")
    if world_authority == null:
        return
    DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(PROFILE_DIR))
    var profile := {
        "account_id": account_id,
        "inventory": world_authority.player_inventories.get(account_id, {}).duplicate(true),
        "survival": world_authority.survival_stats.get(account_id, {}).duplicate(true),
        "position": world_authority.player_positions.get(account_id, [0.0, 0.0, 0.0]).duplicate(),
        "saved_at_utc": Time.get_datetime_string_from_system(true)
    }
    var file := FileAccess.open(PROFILE_DIR.path_join(account_id.validate_filename() + ".json"), FileAccess.WRITE)
    if file:
        file.store_string(JSON.stringify(profile))
        file.close()

func _spawn_local_player() -> void:
    if server_mode or _local_player_spawned:
        return
    var players := get_node_or_null("World/Players")
    if players == null:
        push_error("SURVIVAK: World/Players container is missing.")
        return
    var player := PLAYER_SCENE.instantiate()
    player.name = "LocalPlayer"
    players.add_child(player)
    # Спавним не на вершине центральной горы, а на более пологом участке.
    # Корень CharacterBody3D находится на уровне ступней, поэтому большой
    # вертикальный отступ здесь не нужен.
    # Стартовая площадка находится глубже на острове, а не у кромки океана.
    # Так камера сразу показывает сушу и игрока, а не одну водную плоскость.
    # Стартовая площадка вынесена на пологую южную террасу острова.
    # Центральная вершина остаётся частью пейзажа, а не закрывает игрока и камеру.
    var spawn_x: float = 0.0
    var spawn_z: float = 30.0
    var spawn_height: float = 0.28
    var island := get_node_or_null("World")
    if island != null and island.has_method("get_terrain_height"):
        spawn_height += float(island.call("get_terrain_height", spawn_x, spawn_z))
    player.global_position = Vector3(spawn_x, spawn_height, spawn_z)
    player.velocity = Vector3.ZERO
    var camera_pivot := player.get_node_or_null("CameraPivot") as Node3D
    if camera_pivot != null:
        camera_pivot.rotation.x = deg_to_rad(-18.0)
    _local_player_spawned = true
    if OS.get_environment("SURVIVAK_CAPTURE_SCREENSHOTS") == "1" and not OS.has_feature("mobile"):
        _schedule_game_screenshots(player)
    print("SURVIVAK: local 3D player spawned.")

func _schedule_game_screenshots(player: CharacterBody3D) -> void:
    _capture_game_screenshots(player)

func _capture_game_screenshots(player: CharacterBody3D) -> void:
    var screenshot_dir := ProjectSettings.globalize_path("res://../build/screenshots")
    DirAccess.make_dir_recursive_absolute(screenshot_dir)
    await get_tree().create_timer(2.0).timeout
    await RenderingServer.frame_post_draw
    var image := get_viewport().get_texture().get_image()
    var result := image.save_png(screenshot_dir.path_join("01-third-person-spawn.png"))
    print("SURVIVAK screenshot spawn: %s" % error_string(result))
    var camera_pivot: Node3D = player.get_node_or_null("CameraPivot")
    if camera_pivot != null:
        camera_pivot.rotation.x = deg_to_rad(-20.0)
        player.rotate_y(deg_to_rad(34.0))
    await RenderingServer.frame_post_draw
    image = get_viewport().get_texture().get_image()
    result = image.save_png(screenshot_dir.path_join("02-island-view.png"))
    print("SURVIVAK screenshot island: %s" % error_string(result))
