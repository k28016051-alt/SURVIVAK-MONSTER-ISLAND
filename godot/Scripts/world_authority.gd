extends Node
## Server-authoritative building, storage, door and creature interaction rules.
## Player positions/inventories are written only by trusted server gameplay code.

const INTERACTION_RANGE := 4.0
const PET_COMMAND_RANGE := 18.0
const ACTION_COOLDOWN := 0.25
const RESOURCE_IDS := ["wood", "stone", "fiber", "metal", "hq_metal"]

signal structure_snapshot_received(structure_id: String, state: Dictionary)
signal inventory_snapshot_received(inventory: Dictionary)
signal player_position_snapshot_received(account_id: String, position: Vector3)
signal monthly_wipe_received

var structures: Dictionary = {}
var player_positions: Dictionary = {}
var player_inventories: Dictionary = {}
var action_times: Dictionary = {}
var movement_inputs: Dictionary = {}
var movement_input_times: Dictionary = {}
var _save_elapsed := 0.0
const PLAYER_MOVE_SPEED := 5.5
const PLAYER_INPUT_TIMEOUT := 0.35

func _ready() -> void:
    if multiplayer.is_server():
        _load_world()

func initialize_server() -> void:
    if multiplayer.is_server():
        _load_world()

func _process(delta: float) -> void:
    if not multiplayer.is_server():
        return
    _process_server_movement(delta)
    _save_elapsed += delta
    if _save_elapsed >= 30.0:
        _save_elapsed = 0.0
        _save_world()

func _process_server_movement(delta: float) -> void:
    var now := Time.get_ticks_msec() / 1000.0
    for account_id in movement_inputs.keys():
        var last_input := float(movement_input_times.get(account_id, 0.0))
        var direction: Vector2 = movement_inputs[account_id]
        if now - last_input > PLAYER_INPUT_TIMEOUT:
            direction = Vector2.ZERO
        if not player_positions.has(account_id):
            continue
        var position := _to_vector3(player_positions[account_id])
        position.x += direction.x * PLAYER_MOVE_SPEED * delta
        position.z += direction.y * PLAYER_MOVE_SPEED * delta
        player_positions[account_id] = [position.x, position.y, position.z]
        player_state_changed.rpc(account_id, position)

@rpc("any_peer", "call_remote", "unreliable")
func submit_movement_input(direction: Vector2) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if account_id.is_empty() or not player_positions.has(account_id):
        return
    if direction.length() > 1.05:
        direction = direction.normalized()
    movement_inputs[account_id] = direction.limit_length(1.0)
    movement_input_times[account_id] = Time.get_ticks_msec() / 1000.0

@rpc("authority", "call_remote", "unreliable")
func player_state_changed(account_id: String, position: Vector3) -> void:
    player_position_snapshot_received.emit(account_id, position)

func register_player_server(account_id: String) -> void:
    if not multiplayer.is_server() or account_id.is_empty():
        return
    if not player_positions.has(account_id):
        player_positions[account_id] = [0.0, 0.0, 0.0]
    if not player_inventories.has(account_id):
        player_inventories[account_id] = {}

func update_player_state_server(account_id: String, position: Vector3, inventory: Dictionary) -> void:
    if not multiplayer.is_server() or account_id.is_empty():
        return
    player_positions[account_id] = [position.x, position.y, position.z]
    player_inventories[account_id] = inventory.duplicate(true)

func register_structure_server(structure_id: String, kind: String, position: Vector3,
        owner_account_id: String, lock_code: String = "") -> void:
    if not multiplayer.is_server() or structure_id.is_empty() or structure_id.length() > 80:
        return
    var entry := {
        "kind": kind,
        "position": [position.x, position.y, position.z],
        "owner": owner_account_id,
        "authorized": [],
        "contents": {},
        "capacity": 500,
        "lock_hash": lock_code.sha256_text() if not lock_code.is_empty() else "",
        "unlocked": false,
        "is_open": false,
        "tamed": false,
        "food_id": "meat",
        "food_required": 5,
        "food_given": 0,
        "pet_command": "follow"
    }
    structures[structure_id] = entry
    _publish_structure(structure_id)

func authorize_structure_player_server(structure_id: String, owner_account_id: String,
        invited_account_id: String, allow: bool) -> bool:
    if not multiplayer.is_server() or not structures.has(structure_id):
        return false
    var entry: Dictionary = structures[structure_id]
    if str(entry.get("owner", "")) != owner_account_id or invited_account_id.is_empty():
        return false
    var invited: Array = entry.get("authorized", [])
    if allow and not invited.has(invited_account_id):
        invited.append(invited_account_id)
    elif not allow:
        invited.erase(invited_account_id)
    entry["authorized"] = invited
    structures[structure_id] = entry
    _publish_structure(structure_id)
    return true

@rpc("any_peer", "call_remote", "reliable")
func request_chest_transfer(structure_id: String, resource_id: String, amount: int, deposit: bool) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if not _can_interact(peer_id, account_id, structure_id, INTERACTION_RANGE):
        return
    if not RESOURCE_IDS.has(resource_id) or amount < 1 or amount > 10000:
        return
    var entry: Dictionary = structures[structure_id]
    if str(entry.get("kind", "")) != "chest" or not _has_territory_access(account_id, entry):
        return
    var inventory: Dictionary = player_inventories.get(account_id, {})
    var contents: Dictionary = entry.get("contents", {})
    var carried := int(inventory.get(resource_id, 0))
    var stored := int(contents.get(resource_id, 0))
    var moved := 0
    if deposit:
        moved = mini(amount, mini(carried, maxi(0, int(entry.get("capacity", 500)) - _sum_values(contents))))
        if moved > 0:
            inventory[resource_id] = carried - moved
            contents[resource_id] = stored + moved
    else:
        moved = mini(amount, stored)
        if moved > 0:
            inventory[resource_id] = carried + moved
            contents[resource_id] = stored - moved
    if moved == 0:
        return
    player_inventories[account_id] = inventory
    inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    entry["contents"] = contents
    structures[structure_id] = entry
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_cupboard_transfer(structure_id: String, resource_id: String, amount: int, deposit: bool) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if not _can_interact(peer_id, account_id, structure_id, INTERACTION_RANGE):
        return
    if not ["wood", "stone", "metal"].has(resource_id) or amount < 1 or amount > 10000:
        return
    var entry: Dictionary = structures[structure_id]
    if str(entry.get("kind", "")) != "cupboard" or not _has_access(account_id, entry):
        return
    var inventory: Dictionary = player_inventories.get(account_id, {})
    var contents: Dictionary = entry.get("contents", {})
    var carried := int(inventory.get(resource_id, 0))
    var stored := int(contents.get(resource_id, 0))
    var moved := 0
    if deposit:
        moved = mini(amount, mini(carried, maxi(0, 100000 - stored)))
        if moved > 0:
            inventory[resource_id] = carried - moved
            contents[resource_id] = stored + moved
    else:
        moved = mini(amount, stored)
        if moved > 0:
            inventory[resource_id] = carried + moved
            contents[resource_id] = stored - moved
    if moved == 0:
        return
    player_inventories[account_id] = inventory
    inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    entry["contents"] = contents
    structures[structure_id] = entry
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_door_unlock(structure_id: String, code: String) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if not _can_interact(peer_id, account_id, structure_id, INTERACTION_RANGE):
        return
    var entry: Dictionary = structures[structure_id]
    if str(entry.get("kind", "")) != "door" or not _has_territory_access(account_id, entry):
        return
    if code.length() != 4 or not code.is_valid_int() or str(entry.get("lock_hash", "")) != code.sha256_text():
        return
    entry["unlocked"] = true
    entry["is_open"] = true
    structures[structure_id] = entry
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_door_toggle(structure_id: String) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if not _can_interact(peer_id, account_id, structure_id, INTERACTION_RANGE):
        return
    var entry: Dictionary = structures[structure_id]
    if str(entry.get("kind", "")) != "door" or not bool(entry.get("unlocked", false)):
        return
    if not _has_territory_access(account_id, entry):
        return
    entry["is_open"] = not bool(entry.get("is_open", false))
    structures[structure_id] = entry
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_dinosaur_feed(structure_id: String) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if not _can_interact(peer_id, account_id, structure_id, INTERACTION_RANGE):
        return
    var entry: Dictionary = structures[structure_id]
    if str(entry.get("kind", "")) != "dinosaur" or bool(entry.get("tamed", false)):
        return
    var food_id := str(entry.get("food_id", "meat"))
    var inventory: Dictionary = player_inventories.get(account_id, {})
    var food_count := int(inventory.get(food_id, 0))
    if food_count < 1:
        return
    inventory[food_id] = food_count - 1
    player_inventories[account_id] = inventory
    inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    entry["food_given"] = int(entry.get("food_given", 0)) + 1
    if int(entry["food_given"]) >= maxi(1, int(entry.get("food_required", 5))):
        entry["tamed"] = true
        entry["owner"] = account_id
    structures[structure_id] = entry
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_pet_command(structure_id: String, command: String) -> void:
    if not multiplayer.is_server():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if not _can_interact(peer_id, account_id, structure_id, PET_COMMAND_RANGE):
        return
    if not ["follow", "stay", "defend", "gather", "attack"].has(command):
        return
    var entry: Dictionary = structures[structure_id]
    if not bool(entry.get("tamed", false)) or str(entry.get("owner", "")) != account_id:
        return
    entry["pet_command"] = command
    structures[structure_id] = entry
    _publish_structure(structure_id)

@rpc("authority", "call_remote", "reliable")
func structure_state_changed(structure_id: String, state: Dictionary) -> void:
    structure_snapshot_received.emit(structure_id, state)

@rpc("authority", "call_remote", "reliable")
func inventory_snapshot(inventory: Dictionary) -> void:
    inventory_snapshot_received.emit(inventory)

func _account_for_peer(peer_id: int) -> String:
    var root := get_parent()
    if root != null and root.has_method("get_account_id"):
        return str(root.get_account_id(peer_id))
    return ""

func _can_interact(peer_id: int, account_id: String, structure_id: String, max_range: float) -> bool:
    if account_id.is_empty() or not structures.has(structure_id) or not player_positions.has(account_id):
        return false
    var now := Time.get_ticks_msec() / 1000.0
    var last := float(action_times.get(peer_id, 0.0))
    if now - last < ACTION_COOLDOWN:
        return false
    var player_position := _to_vector3(player_positions[account_id])
    var structure_position := _to_vector3(structures[structure_id].get("position", [0.0, 0.0, 0.0]))
    if player_position.distance_to(structure_position) > max_range:
        return false
    action_times[peer_id] = now
    return true

func _has_access(account_id: String, entry: Dictionary) -> bool:
    if account_id.is_empty():
        return false
    return str(entry.get("owner", "")) == account_id or entry.get("authorized", []).has(account_id)

func _has_territory_access(account_id: String, target: Dictionary) -> bool:
    var target_position := _to_vector3(target.get("position", [0.0, 0.0, 0.0]))
    for value in structures.values():
        var cupboard: Dictionary = value
        if str(cupboard.get("kind", "")) != "cupboard":
            continue
        if _to_vector3(cupboard.get("position", [0.0, 0.0, 0.0])).distance_to(target_position) <= 30.0:
            if not _has_access(account_id, cupboard):
                return false
    return true

func _sum_values(values: Dictionary) -> int:
    var total := 0
    for value in values.values():
        total += int(value)
    return total

func _to_vector3(value: Variant) -> Vector3:
    if value is Array and value.size() >= 3:
        return Vector3(float(value[0]), float(value[1]), float(value[2]))
    return Vector3.ZERO

func _publish_structure(structure_id: String) -> void:
    if structures.has(structure_id):
        structure_state_changed.rpc(structure_id, structures[structure_id].duplicate(true))
        _save_world()

func reset_for_monthly_wipe() -> void:
    if not multiplayer.is_server():
        return
    structures.clear()
    player_positions.clear()
    player_inventories.clear()
    action_times.clear()
    movement_inputs.clear()
    movement_input_times.clear()
    monthly_wipe_notice.rpc()
    _save_world()

@rpc("authority", "call_remote", "reliable")
func monthly_wipe_notice() -> void:
    monthly_wipe_received.emit()

func save_now() -> void:
    if multiplayer.is_server():
        _save_world()

func _save_world() -> void:
    var world_absolute := ProjectSettings.globalize_path("user://world")
    var profiles_absolute := ProjectSettings.globalize_path("user://profiles")
    DirAccess.make_dir_recursive_absolute(world_absolute)
    DirAccess.make_dir_recursive_absolute(profiles_absolute)
    var world_file := FileAccess.open("user://world/world_state.json", FileAccess.WRITE)
    if world_file:
        world_file.store_string(JSON.stringify({"structures": structures}))
        world_file.close()
    var profiles_file := FileAccess.open("user://profiles/profiles.json", FileAccess.WRITE)
    if profiles_file:
        profiles_file.store_string(JSON.stringify({"inventories": player_inventories}))
        profiles_file.close()

func _load_world() -> void:
    var path := "user://world/world_state.json"
    if FileAccess.file_exists(path):
        var parsed = JSON.parse_string(FileAccess.get_file_as_string(path))
        if typeof(parsed) == TYPE_DICTIONARY:
            var loaded = parsed.get("structures", {})
            if typeof(loaded) == TYPE_DICTIONARY:
                structures = loaded
    var profiles_path := "user://profiles/profiles.json"
    if FileAccess.file_exists(profiles_path):
        var profiles = JSON.parse_string(FileAccess.get_file_as_string(profiles_path))
        if typeof(profiles) == TYPE_DICTIONARY:
            var inventories = profiles.get("inventories", {})
            if typeof(inventories) == TYPE_DICTIONARY:
                player_inventories = inventories
