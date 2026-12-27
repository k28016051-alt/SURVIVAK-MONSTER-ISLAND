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
var inventory: Dictionary = {"wood": 80, "stone": 50, "fiber": 30, "metal": 10, "meat": 5, "water": 3}
var _inventory_label: Label
var _survival_hud: CanvasLayer
var _remote_avatars: Dictionary = {}
var equipped_weapon := "club"

func _ready() -> void:
    add_to_group("player")
    camera.current = true
    _create_inventory_hud()
    _survival_hud = CanvasLayer.new()
    _survival_hud.set_script(load("res://Scripts/survival_hud.gd"))
    add_child(_survival_hud)
    _authority = get_tree().current_scene.get_node_or_null("WorldAuthority")
    if _authority != null and multiplayer.multiplayer_peer == null and _authority.has_method("register_offline_player"):
        _authority.register_offline_player()
        inventory = _authority.player_inventories.get("offline_player", inventory).duplicate(true)
        _refresh_inventory()
    if _authority != null:
        if _authority.has_signal("player_position_snapshot_received"):
            _authority.player_position_snapshot_received.connect(_on_remote_player_position)
        if _authority.has_signal("inventory_snapshot_received"):
            _authority.inventory_snapshot_received.connect(_on_inventory_snapshot)
        if _authority.has_signal("survival_snapshot_received"):
            _authority.survival_snapshot_received.connect(_on_survival_snapshot)
        if _authority.has_signal("structure_snapshot_received"):
            _authority.structure_snapshot_received.connect(_on_structure_snapshot)
        if _authority.has_signal("structure_removed_received"):
            _authority.structure_removed_received.connect(_on_structure_removed)
        for structure_id in _authority.structures.keys():
            _on_structure_snapshot(str(structure_id), _authority.structures[structure_id])
        if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
            _authority.request_initial_snapshot.rpc_id(1)
    if not OS.has_feature("mobile"):
        Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
    _update_weapon_visual()
    mobile_controls.jump_pressed.connect(_jump)
    mobile_controls.attack_pressed.connect(_attack_placeholder)
    mobile_controls.interact_pressed.connect(_interact_placeholder)
    mobile_controls.build_pressed.connect(_place_local_building)
    mobile_controls.craft_pressed.connect(_craft_available_item)

func _unhandled_input(event: InputEvent) -> void:
    if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
        rotate_y(-event.relative.x * mouse_sensitivity)
        camera_pivot.rotate_x(-event.relative.y * mouse_sensitivity)
        camera_pivot.rotation.x = clampf(camera_pivot.rotation.x, deg_to_rad(-65), deg_to_rad(35))
    if event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE:
        Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    if event is InputEventKey and event.pressed and event.keycode == KEY_SPACE:
        _jump()
    if event is InputEventKey and event.pressed and event.keycode == KEY_C:
        _craft_available_item()
    if event is InputEventKey and event.pressed:
        var weapon_keys := {KEY_1: "club", KEY_2: "spear", KEY_3: "bow", KEY_4: "pistol", KEY_5: "shotgun", KEY_6: "rifle", KEY_7: "rpg"}
        if weapon_keys.has(event.keycode):
            equipped_weapon = weapon_keys[event.keycode]
            print("SURVIVAK equipped: %s" % equipped_weapon)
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
    if multiplayer.multiplayer_peer == null and _authority != null:
        _authority.update_player_state_server("offline_player", global_position, inventory)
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

func receive_pickup(resource_id: String, amount: int) -> void:
    if resource_id.is_empty() or amount < 1:
        return
    inventory[resource_id] = int(inventory.get(resource_id, 0)) + amount
    _refresh_inventory()

func _create_inventory_hud() -> void:
    var layer := CanvasLayer.new()
    add_child(layer)
    _inventory_label = Label.new()
    _inventory_label.position = Vector2(18, 54)
    _inventory_label.add_theme_font_size_override("font_size", 17)
    _inventory_label.add_theme_color_override("font_color", Color.WHITE)
    layer.add_child(_inventory_label)
    _create_weapon_hud()
    _refresh_inventory()

func _create_weapon_hud() -> void:
    var layer := get_node_or_null("WeaponHUD")
    if layer != null:
        layer.queue_free()
    layer = CanvasLayer.new()
    layer.name = "WeaponHUD"
    add_child(layer)
    var row := HBoxContainer.new()
    row.position = Vector2(18, 92)
    row.add_theme_constant_override("separation", 5)
    layer.add_child(row)
    var weapons := ["club", "spear", "bow", "pistol", "shotgun", "rifle", "rpg", "grenade", "c4", "pickaxe", "hatchet"]
    var labels := ["Дуб", "Коп", "Лук", "Пист", "Дроб", "Винт", "РПГ", "Гран", "C4", "Кирка", "Топор"]
    for i in weapons.size():
        var button := Button.new()
        button.text = labels[i]
        button.custom_minimum_size = Vector2(58, 42)
        button.add_theme_font_size_override("font_size", 12)
        button.pressed.connect(_equip_weapon.bind(weapons[i]))
        row.add_child(button)
    var armor_button := Button.new()
    armor_button.text = "Броня"
    armor_button.position = Vector2(18, 142)
    armor_button.custom_minimum_size = Vector2(84, 40)
    armor_button.pressed.connect(_equip_armor.bind("metal"))
    layer.add_child(armor_button)
    var shop_button := Button.new()
    shop_button.text = "Магазин"
    shop_button.position = Vector2(18, 188)
    shop_button.custom_minimum_size = Vector2(104, 40)
    shop_button.pressed.connect(_open_shop)
    layer.add_child(shop_button)

func _equip_weapon(weapon_id: String) -> void:
    if int(inventory.get(weapon_id, 0)) < 1:
        print("SURVIVAK: этого оружия нет в инвентаре.")
        return
    equipped_weapon = weapon_id
    _update_weapon_visual()
    print("SURVIVAK: выбрано оружие %s" % weapon_id)

func _open_shop() -> void:
    var layer := get_node_or_null("ShopHUD")
    if layer != null:
        layer.queue_free()
        return
    layer = CanvasLayer.new()
    layer.name = "ShopHUD"
    add_child(layer)
    var panel := PanelContainer.new()
    panel.position = Vector2(18, 238)
    panel.custom_minimum_size = Vector2(300, 260)
    layer.add_child(panel)
    var column := VBoxContainer.new()
    panel.add_child(column)
    var heading := Label.new()
    heading.text = "МАГАЗИН SURVIVAK"
    column.add_child(heading)
    for item_name in ["Багги — транспорт", "Коптер — транспорт", "Камнедробилка", "Слоты питомцев", "Скин Годзиллы"]:
        var entry := Label.new()
        entry.text = item_name + " — скоро"
        column.add_child(entry)
    var notice := Label.new()
    notice.text = "Оплата Google Play ещё не подключена."
    notice.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    column.add_child(notice)
    var close_button := Button.new()
    close_button.text = "Закрыть"
    close_button.pressed.connect(func(): layer.queue_free())
    column.add_child(close_button)

func _equip_armor(kind: String) -> void:
    var item_id := "metal_armor" if kind == "metal" else "wood_armor"
    if int(inventory.get(item_id, 0)) < 1:
        print("SURVIVAK: такой брони нет в инвентаре.")
        return
    var model := get_node_or_null("PlayerModel")
    if model == null:
        return
    var old := model.get_node_or_null("EquippedArmor")
    if old != null:
        old.queue_free()
    var prop_script = load("res://Scripts/prop_visuals.gd")
    var armor: Node3D = prop_script.create_armor(kind)
    armor.name = "EquippedArmor"
    model.add_child(armor)
    print("SURVIVAK: экипирована броня %s" % kind)

func _update_weapon_visual() -> void:
    var old := camera.get_node_or_null("HeldWeapon")
    if old != null:
        old.queue_free()
    var prop_script = load("res://Scripts/prop_visuals.gd")
    var held: Node3D = prop_script.create_tool(equipped_weapon) if equipped_weapon in ["pickaxe", "hatchet"] else prop_script.create_weapon(equipped_weapon)
    held.name = "HeldWeapon"
    held.position = Vector3(0.48, -0.38, -0.78)
    held.rotation = Vector3(0.0, deg_to_rad(-8.0), deg_to_rad(-5.0))
    held.scale = Vector3.ONE * 0.48
    camera.add_child(held)

func _refresh_inventory() -> void:
    if is_instance_valid(_inventory_label):
        _inventory_label.text = "Дерево %d | Камень %d | Металл %d | Кристалл %d | Сера %d | Мясо %d | Вода %d | %s" % [int(inventory.get("wood", 0)), int(inventory.get("stone", 0)), int(inventory.get("metal", 0)), int(inventory.get("crystal", 0)), int(inventory.get("sulfur", 0)), int(inventory.get("meat", 0)), int(inventory.get("water", 0)), equipped_weapon]

func _attack_placeholder() -> void:
    if multiplayer.multiplayer_peer == null and _authority != null:
        var offline_target := ""
        var offline_distance := 55.0 if equipped_weapon in ["bow", "pistol", "shotgun", "rifle", "rpg", "grenade", "c4"] else 4.5
        for key in _remote_avatars.keys():
            if str(key).begins_with("structure_"):
                var target: Node3D = _remote_avatars[key]
                var distance := global_position.distance_to(target.global_position)
                if distance < offline_distance:
                    offline_distance = distance
                    offline_target = str(key).trim_prefix("structure_")
        if not offline_target.is_empty():
            _authority.request_weapon_attack(offline_target, equipped_weapon)
        return
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server() and _authority != null:
        var closest_id := ""
        var max_range := 3.5
        if equipped_weapon in ["bow", "pistol", "shotgun", "rifle", "rpg"]:
            max_range = 55.0
        var closest_distance := max_range
        for key in _remote_avatars.keys():
            if str(key).begins_with("structure_"):
                var target: Node3D = _remote_avatars[key]
                var distance := global_position.distance_to(target.global_position)
                if distance < closest_distance:
                    closest_distance = distance
                    closest_id = str(key).trim_prefix("structure_")
        if not closest_id.is_empty():
            _authority.request_weapon_attack.rpc_id(1, closest_id, equipped_weapon)
        return
    print("SURVIVAK: выбрано оружие %s; для сетевого боя нужен авторизованный сервер." % equipped_weapon)

func _interact_placeholder() -> void:
    if multiplayer.multiplayer_peer == null and _authority != null:
        var offline_target := ""
        var offline_distance := 4.0
        for key in _remote_avatars.keys():
            if str(key).begins_with("structure_"):
                var target: Node3D = _remote_avatars[key]
                var distance := global_position.distance_to(target.global_position)
                if distance < offline_distance:
                    offline_distance = distance
                    offline_target = str(key).trim_prefix("structure_")
        if offline_target == "godzilla_egg":
            _authority.request_hatch_godzilla_egg()
        elif not offline_target.is_empty():
            _authority.request_dinosaur_feed(offline_target)
        else:
            _interact_local_consumable()
        return
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server() and _authority != null:
        var closest_id := ""
        var closest_distance := 4.0
        for key in _remote_avatars.keys():
            if str(key).begins_with("structure_"):
                var target: Node3D = _remote_avatars[key]
                var distance := global_position.distance_to(target.global_position)
                if distance < closest_distance:
                    closest_distance = distance
                    closest_id = str(key).trim_prefix("structure_")
        if closest_id == "godzilla_egg":
            _authority.request_hatch_godzilla_egg.rpc_id(1)
        elif not closest_id.is_empty():
            _authority.request_dinosaur_feed.rpc_id(1, closest_id)
        elif int(inventory.get("meat", 0)) > 0:
            _authority.request_use_consumable.rpc_id(1, "meat")
        elif int(inventory.get("water", 0)) > 0:
            _authority.request_use_consumable.rpc_id(1, "water")
        return
    if int(inventory.get("meat", 0)) > 0:
        inventory["meat"] = int(inventory["meat"]) - 1
        if is_instance_valid(_survival_hud):
            _survival_hud.restore_food(35.0)
    elif int(inventory.get("water", 0)) > 0:
        inventory["water"] = int(inventory["water"]) - 1
        if is_instance_valid(_survival_hud):
            _survival_hud.restore_water(45.0)
    _refresh_inventory()

func _interact_local_consumable() -> void:
    if _authority == null:
        return
    if int(inventory.get("meat", 0)) > 0:
        _authority.request_use_consumable("meat")
    elif int(inventory.get("water", 0)) > 0:
        _authority.request_use_consumable("water")

func _unhandled_key_input(event: InputEvent) -> void:
    if event is InputEventKey and event.pressed and event.keycode == KEY_B:
        _place_local_building()

func _craft_available_item() -> void:
    if _authority == null:
        return
    var item_id := "arrow"
    if int(inventory.get("pickaxe", 0)) < 1:
        item_id = "pickaxe"
    elif int(inventory.get("hatchet", 0)) < 1:
        item_id = "hatchet"
    elif int(inventory.get("campfire", 0)) < 1:
        item_id = "campfire"
    elif int(inventory.get("metal_armor", 0)) < 1 and int(inventory.get("metal", 0)) >= 25:
        item_id = "metal_armor"
    elif int(inventory.get("wood_armor", 0)) < 1:
        item_id = "wood_armor"
    elif int(inventory.get("spear", 0)) < 1:
        item_id = "spear"
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
        _authority.request_craft_item.rpc_id(1, item_id)
    else:
        _authority.request_craft_item(item_id)
    print("SURVIVAK: craft request -> %s" % item_id)

func _place_local_building() -> void:
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server() and _authority != null:
        var requested_position := global_position + (-global_transform.basis.z * 3.0)
        _authority.request_place_building.rpc_id(1, "foundation", requested_position)
        return
    if int(inventory.get("wood", 0)) < 20:
        return
    inventory["wood"] = int(inventory["wood"]) - 20
    var piece := StaticBody3D.new()
    piece.name = "LocalFoundation_%d" % Time.get_ticks_msec()
    var mesh := MeshInstance3D.new()
    var box := BoxMesh.new()
    box.size = Vector3(3.0, 0.35, 3.0)
    mesh.mesh = box
    var material := StandardMaterial3D.new()
    material.albedo_color = Color(0.38, 0.25, 0.14)
    mesh.material_override = material
    piece.add_child(mesh)
    var collision := CollisionShape3D.new()
    var shape := BoxShape3D.new()
    shape.size = box.size
    collision.shape = shape
    piece.add_child(collision)
    var world := get_tree().current_scene.get_node_or_null("World")
    if world != null:
        world.add_child(piece)
        piece.global_position = global_position + (-global_transform.basis.z * 3.0)
    _refresh_inventory()

func _on_remote_player_position(account_id: String, remote_position: Vector3) -> void:
    var root := get_tree().current_scene
    var local_id := str(root.get("local_account_id"))
    if account_id == local_id or account_id.is_empty():
        return
    var avatar: Node3D = _remote_avatars.get(account_id)
    if not is_instance_valid(avatar):
        avatar = Node3D.new()
        avatar.name = "Remote_" + account_id.validate_filename()
        var model := Node3D.new()
        model.name = "PlayerModel"
        model.set_script(load("res://Scripts/player_visuals.gd"))
        avatar.add_child(model)
        var world_players := root.get_node_or_null("World/Players")
        if world_players == null:
            return
        world_players.add_child(avatar)
        _remote_avatars[account_id] = avatar
    avatar.global_position = remote_position

func _on_inventory_snapshot(next_inventory: Dictionary) -> void:
    inventory = next_inventory.duplicate(true)
    _refresh_inventory()

func _on_survival_snapshot(stats: Dictionary) -> void:
    if is_instance_valid(_survival_hud):
        _survival_hud.set_stats(float(stats.get("health", 100.0)), float(stats.get("hunger", 100.0)), float(stats.get("thirst", 100.0)))

func _on_structure_snapshot(structure_id: String, state: Dictionary) -> void:
    var key := "structure_" + structure_id
    var existing: Node3D = _remote_avatars.get(key)
    var kind := str(state.get("kind", ""))
    var pos = state.get("position", [0.0, 0.0, 0.0])
    if is_instance_valid(existing) and pos is Array and pos.size() >= 3:
        existing.global_position = Vector3(float(pos[0]), float(pos[1]), float(pos[2]))
        existing.rotation.y = float(state.get("rotation_y", existing.rotation.y))
        return
    if is_instance_valid(existing):
        existing.queue_free()
    var visual: Node3D
    if kind in ["ore_iron", "ore_crystal", "ore_sulfur"]:
        # Залежи уже отрисованы генератором острова; этот невидимый узел нужен для выбора цели и сетевой синхронизации.
        visual = Node3D.new()
        visual.name = "OreTarget_" + structure_id.validate_filename()
        visual.visible = false
    elif kind in ["godzilla", "baby_godzilla", "bear", "dinosaur", "lion", "leviathan", "godzilla_egg", "raptor", "triceratops", "spinosaurus", "pteranodon", "boss_dragon", "boss_titan"]:
        var creature_script = load("res://Scripts/creature_visuals.gd")
        visual = creature_script.create(kind)
    elif kind in ["buggy", "helicopter", "crusher"]:
        var prop_script = load("res://Scripts/prop_visuals.gd")
        visual = prop_script.create_vehicle(kind)
    elif kind in ["foundation", "wall", "door", "chest", "campfire"]:
        var prop_script = load("res://Scripts/prop_visuals.gd")
        visual = prop_script.create_building(kind)
    else:
        visual = Node3D.new()
        visual.name = "WorldEntity_" + structure_id.validate_filename()
        var mesh := MeshInstance3D.new()
        var box := BoxMesh.new()
        box.size = Vector3(2.0, 2.5, 0.35)
        mesh.mesh = box
        var material := StandardMaterial3D.new()
        material.albedo_color = Color(0.40, 0.27, 0.15)
        mesh.material_override = material
        visual.add_child(mesh)
    var world := get_tree().current_scene.get_node_or_null("World")
    if world != null:
        world.add_child(visual)
        if pos is Array and pos.size() >= 3:
            visual.global_position = Vector3(float(pos[0]), float(pos[1]), float(pos[2]))
        visual.rotation.y = float(state.get("rotation_y", 0.0))
        _remote_avatars[key] = visual

func _on_structure_removed(structure_id: String) -> void:
    var key := "structure_" + structure_id
    var visual: Node3D = _remote_avatars.get(key)
    if is_instance_valid(visual):
        visual.queue_free()
    _remote_avatars.erase(key)
