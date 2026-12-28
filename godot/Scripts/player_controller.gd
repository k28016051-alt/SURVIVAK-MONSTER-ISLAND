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
var _inventory_layer: CanvasLayer
var _inventory_panel: PanelContainer
var _inventory_grid: GridContainer
var _inventory_detail: Label
var _inventory_preview_root: Node3D
var _inventory_preview_mesh: MeshInstance3D
var _inventory_selected := "pickaxe"
var _survival_hud: CanvasLayer
var _remote_avatars: Dictionary = {}
var equipped_weapon := "club"
var _ability_hud: CanvasLayer
var _ability_status: Label
var _dash_cooldown := 0.0
var _last_known_health: float = 100.0
var _has_health_snapshot: bool = false

func _ready() -> void:
    add_to_group("player")
    _ensure_player_visual()
    camera.current = true
    # Start with a slight downward third-person angle so the survivor and terrain stay in frame.
    camera_pivot.rotation.x = deg_to_rad(-18.0)

func _ensure_player_visual() -> void:
    # Не оставляем игрока невидимым, даже если сцена была собрана без PlayerModel.
    var model := get_node_or_null("PlayerModel") as Node3D
    if model == null:
        model = Node3D.new()
        model.name = "PlayerModel"
        model.set_script(load("res://Scripts/player_visuals.gd"))
        add_child(model)
    model.visible = true
    model.top_level = false
    model.position = Vector3.ZERO
    model.scale = Vector3.ONE * 1.12
    model.process_mode = Node.PROCESS_MODE_INHERIT
    # Capsule — резервный видимый силуэт, если процедурная модель не создала детали.
    var fallback := get_node_or_null("BodyMesh") as MeshInstance3D
    if fallback != null:
        fallback.visible = model.get_node_or_null("SurvivorTorso") == null
        if fallback.visible:
            push_warning("SURVIVAK: showing emergency player capsule because the survivor torso is missing.")
    print("SURVIVAK PLAYER VISUAL: model=%s parts=%d fallback=%s" % [
        model.name, model.get_child_count(), str(fallback != null and fallback.visible)
    ])
    _create_inventory_hud()
    _create_ability_hud()
    _survival_hud = CanvasLayer.new()
    _survival_hud.set_script(load("res://Scripts/survival_hud.gd"))
    add_child(_survival_hud)
    _authority = _get_scene_root().get_node_or_null("WorldAuthority")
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
    mobile_controls.attack_pressed.connect(_on_attack_pressed)
    mobile_controls.interact_pressed.connect(_on_interact_pressed)
    mobile_controls.build_pressed.connect(_place_local_building)
    mobile_controls.craft_pressed.connect(_craft_available_item)
    mobile_controls.inventory_pressed.connect(_toggle_inventory)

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
    if event is InputEventKey and event.pressed and event.keycode == KEY_I:
        _toggle_inventory()
    if event is InputEventKey and event.pressed:
        if event.keycode == KEY_Q:
            _use_player_ability("heal")
        elif event.keycode == KEY_E:
            _use_player_ability("shockwave")
        elif event.keycode == KEY_R:
            _use_player_ability("dash")
        elif event.keycode == KEY_P:
            _cycle_nearest_pet_command()
    if event is InputEventKey and event.pressed:
        var weapon_keys := {KEY_1: "club", KEY_2: "spear", KEY_3: "bow", KEY_4: "pistol", KEY_5: "shotgun", KEY_6: "rifle", KEY_7: "rpg"}
        if weapon_keys.has(event.keycode):
            equipped_weapon = weapon_keys[event.keycode]
            _update_weapon_visual()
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
    _dash_cooldown = maxf(0.0, _dash_cooldown - delta)
    if direction:
        velocity.x = direction.x * walk_speed
        velocity.z = direction.z * walk_speed
        var movement_yaw := atan2(-direction.x, -direction.z)
        rotation.y = lerp_angle(rotation.y, movement_yaw, minf(delta * 8.0, 1.0))
    else:
        velocity.x = move_toward(velocity.x, 0.0, walk_speed * 7.0 * delta)
        velocity.z = move_toward(velocity.z, 0.0, walk_speed * 7.0 * delta)
    if not is_on_floor():
        velocity.y -= _gravity * delta
    elif velocity.y < 0.0:
        velocity.y = 0.0
    move_and_slide()
    _snap_to_procedural_terrain()
    if multiplayer.multiplayer_peer == null and _authority != null:
        _authority.update_player_state_server("offline_player", global_position, inventory)
    _network_send_elapsed += delta
    if _network_send_elapsed >= 0.05:
        _network_send_elapsed = 0.0
        _send_movement_to_server(input_vector)

func _snap_to_procedural_terrain() -> void:
    # Fallback grounding for mobile/Compatibility drivers if the generated trimesh
    # collision is skipped during the first physics frames. Keeps the survivor above
    # the real heightfield instead of letting the camera fall beneath the island.
    var scene_root := get_tree().current_scene
    if scene_root == null and get_parent() != null and get_parent().get_parent() != null:
        scene_root = get_parent().get_parent().get_parent()
    if scene_root == null:
        return
    var world := scene_root.get_node_or_null("World")
    if world == null or not world.has_method("get_terrain_height"):
        return
    if Vector2(global_position.x, global_position.z).length() > 96.0:
        return
    var ground_y: float = float(world.call("get_terrain_height", global_position.x, global_position.z))
    if velocity.y <= 0.0 and global_position.y < ground_y + 0.10:
        global_position.y = ground_y + 0.10
        velocity.y = 0.0


func _send_movement_to_server(direction: Vector2) -> void:
    if multiplayer.multiplayer_peer == null or multiplayer.is_server() or _authority == null:
        return
    _authority.submit_movement_input.rpc_id(1, direction.limit_length(1.0))

func _jump() -> void:
    if is_on_floor():
        velocity.y = jump_velocity
        _play_player_action("jump")

func receive_pickup(resource_id: String, amount: int) -> void:
    if resource_id.is_empty() or amount < 1:
        return
    inventory[resource_id] = int(inventory.get(resource_id, 0)) + amount
    _refresh_inventory()

func _create_inventory_hud() -> void:
    var layer := CanvasLayer.new()
    layer.name = "InventoryHUD"
    add_child(layer)
    _inventory_layer = layer
    _inventory_label = Label.new()
    _inventory_label.position = Vector2(18, 54)
    _inventory_label.size = Vector2(minf(300.0, get_viewport().get_visible_rect().size.x * 0.48), 48.0)
    _inventory_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    _inventory_label.add_theme_font_size_override("font_size", 13)
    _inventory_label.add_theme_color_override("font_color", Color.WHITE)
    _inventory_label.add_theme_color_override("font_shadow_color", Color(0.02, 0.04, 0.045, 0.9))
    _inventory_label.add_theme_constant_override("shadow_offset_x", 1)
    _inventory_label.add_theme_constant_override("shadow_offset_y", 1)
    layer.add_child(_inventory_label)
    var toggle := Button.new()
    toggle.text = "РЮКЗАК  [I]"
    toggle.position = Vector2(18, 12)
    toggle.custom_minimum_size = Vector2(142, 36)
    toggle.pressed.connect(_toggle_inventory)
    layer.add_child(toggle)
    _inventory_panel = PanelContainer.new()
    _inventory_panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    _inventory_panel.offset_left = 10.0
    _inventory_panel.offset_top = 58.0
    _inventory_panel.offset_right = -10.0
    _inventory_panel.offset_bottom = -58.0
    _inventory_panel.visible = false
    var panel_style := StyleBoxFlat.new()
    panel_style.bg_color = Color(0.035, 0.055, 0.065, 0.96)
    panel_style.border_color = Color(0.25, 0.72, 0.58, 0.9)
    panel_style.set_border_width_all(2)
    panel_style.set_corner_radius_all(12)
    panel_style.content_margin_left = 14
    panel_style.content_margin_right = 14
    panel_style.content_margin_top = 12
    panel_style.content_margin_bottom = 12
    _inventory_panel.add_theme_stylebox_override("panel", panel_style)
    layer.add_child(_inventory_panel)
    var root := VBoxContainer.new()
    root.add_theme_constant_override("separation", 8)
    _inventory_panel.add_child(root)
    var header := HBoxContainer.new()
    root.add_child(header)
    var title := Label.new()
    title.text = "SURVIVAK  /  ИНВЕНТАРЬ"
    title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    title.add_theme_font_size_override("font_size", 20)
    title.add_theme_color_override("font_color", Color(0.45, 0.95, 0.76))
    header.add_child(title)
    var close := Button.new()
    close.text = "✕"
    close.pressed.connect(_toggle_inventory)
    header.add_child(close)
    var credits := Label.new()
    credits.text = "3D-модели динозавров и животных: vinish.dev — CC BY 4.0"
    credits.add_theme_font_size_override("font_size", 10)
    credits.add_theme_color_override("font_color", Color(0.62, 0.72, 0.75))
    credits.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    root.add_child(credits)
    var body := HBoxContainer.new()
    body.size_flags_vertical = Control.SIZE_EXPAND_FILL
    body.add_theme_constant_override("separation", 12)
    root.add_child(body)
    var left := VBoxContainer.new()
    left.custom_minimum_size = Vector2(0, 0)
    left.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    body.add_child(left)
    var section := Label.new()
    section.text = "ПРЕДМЕТЫ  •  СЛОТЫ"
    section.add_theme_font_size_override("font_size", 13)
    section.add_theme_color_override("font_color", Color(0.65, 0.78, 0.82))
    left.add_child(section)
    var scroll := ScrollContainer.new()
    scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
    left.add_child(scroll)
    _inventory_grid = GridContainer.new()
    _inventory_grid.columns = 2 if get_viewport().get_visible_rect().size.x < 650.0 else 4
    _inventory_grid.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    _inventory_grid.add_theme_constant_override("h_separation", 6)
    _inventory_grid.add_theme_constant_override("v_separation", 6)
    scroll.add_child(_inventory_grid)
    var right := VBoxContainer.new()
    right.custom_minimum_size = Vector2(0, 0)
    right.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    right.add_theme_constant_override("separation", 8)
    body.add_child(right)
    var preview_frame := PanelContainer.new()
    preview_frame.custom_minimum_size = Vector2(140, 190)
    preview_frame.size_flags_vertical = Control.SIZE_EXPAND_FILL
    right.add_child(preview_frame)
    var preview_style := StyleBoxFlat.new()
    preview_style.bg_color = Color(0.07, 0.11, 0.13, 1.0)
    preview_style.set_corner_radius_all(8)
    preview_frame.add_theme_stylebox_override("panel", preview_style)
    var viewport_box := SubViewportContainer.new()
    viewport_box.stretch = true
    viewport_box.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    viewport_box.size_flags_vertical = Control.SIZE_EXPAND_FILL
    preview_frame.add_child(viewport_box)
    var sub_view := SubViewport.new()
    sub_view.size = Vector2i(256, 256)
    sub_view.transparent_bg = false
    sub_view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    sub_view.own_world_3d = true
    viewport_box.add_child(sub_view)
    var preview_world := Node3D.new()
    preview_world.name = "PreviewWorld"
    sub_view.add_child(preview_world)
    var preview_camera := Camera3D.new()
    preview_camera.position = Vector3(0.0, 0.5, 3.2)
    preview_camera.current = true
    preview_world.add_child(preview_camera)
    var preview_light := DirectionalLight3D.new()
    preview_light.rotation_degrees = Vector3(-35.0, -25.0, 0.0)
    preview_light.light_energy = 1.4
    preview_world.add_child(preview_light)
    var fill_light := OmniLight3D.new()
    fill_light.position = Vector3(-1.5, 1.0, 1.5)
    fill_light.light_energy = 0.55
    preview_world.add_child(fill_light)
    _inventory_preview_root = preview_world
    _inventory_preview_mesh = MeshInstance3D.new()
    _inventory_preview_mesh.name = "ItemPreview"
    preview_world.add_child(_inventory_preview_mesh)
    _inventory_detail = Label.new()
    _inventory_detail.text = "Выбери предмет"
    _inventory_detail.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    _inventory_detail.custom_minimum_size = Vector2(230, 48)
    _inventory_detail.add_theme_color_override("font_color", Color(0.9, 0.95, 0.94))
    right.add_child(_inventory_detail)
    var actions := HBoxContainer.new()
    right.add_child(actions)
    var equip := Button.new()
    equip.text = "ЭКИПИРОВАТЬ"
    equip.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    equip.pressed.connect(_equip_selected_inventory_item)
    actions.add_child(equip)
    var craft := Button.new()
    craft.text = "СОЗДАТЬ"
    craft.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    craft.pressed.connect(_craft_selected_inventory_item)
    actions.add_child(craft)
    _refresh_inventory()
    _refresh_inventory_grid()

func _toggle_inventory() -> void:
    if not is_instance_valid(_inventory_panel):
        return
    _inventory_panel.visible = not _inventory_panel.visible
    if _inventory_panel.visible:
        _refresh_inventory_grid()
        if not OS.has_feature("mobile"):
            Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

func _refresh_inventory_grid() -> void:
    if not is_instance_valid(_inventory_grid):
        return
    for child in _inventory_grid.get_children():
        child.queue_free()
    var item_names := {
        "wood":"Дерево", "stone":"Камень", "fiber":"Волокно", "metal":"Металл",
        "hq_metal":"Сплав", "crystal":"Кристалл", "sulfur":"Сера", "gold":"Золото", "coal":"Уголь", "meat":"Мясо",
        "cooked_meat":"Жареное мясо", "steel_armor":"Стальная броня", "advanced_spear":"Усиленное копьё", "repair_kit":"Ремкомплект",
        "water":"Вода", "pickaxe":"Кирка", "hatchet":"Топор", "spear":"Копьё",
        "arrow":"Стрелы", "campfire":"Костёр", "wood_armor":"Деревянная броня",
        "metal_armor":"Металлическая броня", "club":"Дубина", "bow":"Лук",
        "workbench":"Верстак", "barrel":"Бочка", "road":"Дорожная секция",
        "pistol":"Пистолет", "shotgun":"Дробовик", "rifle":"Винтовка",
        "rpg":"РПГ", "grenade":"Граната", "c4":"Заряд C4"
    }
    for item_id in item_names.keys():
        var amount := int(inventory.get(item_id, 0))
        var slot := Button.new()
        var slot_width := 72.0 if get_viewport().get_visible_rect().size.x < 650.0 else 82.0
        slot.custom_minimum_size = Vector2(slot_width, 62)
        slot.text = "%s\n× %d" % [item_names[item_id], amount]
        slot.add_theme_font_size_override("font_size", 11)
        slot.modulate = Color(1.0, 1.0, 1.0, 1.0) if amount > 0 else Color(0.55, 0.6, 0.62, 0.7)
        slot.pressed.connect(_select_inventory_item.bind(item_id, item_names[item_id]))
        _inventory_grid.add_child(slot)
    _select_inventory_item(_inventory_selected, str(item_names.get(_inventory_selected, _inventory_selected)))

func _select_inventory_item(item_id: String, display_name: String) -> void:
    _inventory_selected = item_id
    if is_instance_valid(_inventory_detail):
        _inventory_detail.text = "%s\\nВ наличии: %d" % [display_name, int(inventory.get(item_id, 0))]
    if not is_instance_valid(_inventory_preview_mesh):
        return
    if is_instance_valid(_inventory_preview_root):
        _inventory_preview_root.queue_free()
    _inventory_preview_root = Node3D.new()
    _inventory_preview_root.name = "DetailedItemPreview"
    var prop_script = load("res://Scripts/prop_visuals.gd")
    var preview: Node3D
    if item_id in ["pickaxe", "hatchet"]:
        preview = prop_script.create_tool(item_id)
    elif item_id in ["spear", "club", "bow", "pistol", "shotgun", "rifle", "rpg", "grenade", "c4"]:
        preview = prop_script.create_weapon(item_id)
    elif item_id in ["wood_armor", "metal_armor"]:
        preview = prop_script.create_armor("metal" if item_id == "metal_armor" else "wood")
    elif item_id in ["workbench", "barrel", "road"]:
        preview = prop_script.create_building(item_id)
    else:
        preview = prop_script.create_resource(item_id)
    _inventory_preview_root.add_child(preview)
    var preview_world := _inventory_preview_mesh.get_parent()
    if preview_world != null:
        preview_world.add_child(_inventory_preview_root)
    _inventory_preview_mesh.visible = false
    _inventory_preview_root.scale = Vector3.ONE * 0.82
    _inventory_preview_root.position = Vector3(0.0, -0.05, 0.0)
    _inventory_preview_root.rotation = Vector3(deg_to_rad(15.0), 0.0, deg_to_rad(-12.0))

func _equip_selected_inventory_item() -> void:
    var item_id := _inventory_selected
    if int(inventory.get(item_id, 0)) < 1:
        return
    if item_id in ["club", "spear", "advanced_spear", "bow", "pistol", "shotgun", "rifle", "rpg", "grenade", "c4", "pickaxe", "hatchet"]:
        _equip_weapon(item_id)
    elif item_id in ["wood_armor", "metal_armor", "steel_armor"]:
        _equip_armor("steel" if item_id == "steel_armor" else ("metal" if item_id == "metal_armor" else "wood"))

func _craft_selected_inventory_item() -> void:
    if _authority == null:
        return
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
        _authority.request_craft_item.rpc_id(1, _inventory_selected)
    else:
        _authority.request_craft_item(_inventory_selected)

func _process(delta: float) -> void:
    if is_instance_valid(_inventory_preview_root) and is_instance_valid(_inventory_panel) and _inventory_panel.visible:
        _inventory_preview_root.rotate_y(delta * 0.7)


func _create_ability_hud() -> void:
    _ability_hud = CanvasLayer.new()
    _ability_hud.name = "AbilityHUD"
    _ability_hud.layer = 8
    add_child(_ability_hud)
    var panel := VBoxContainer.new()
    panel.name = "AbilityButtons"
    panel.anchor_left = 1.0
    panel.anchor_right = 1.0
    panel.offset_left = -158.0
    panel.offset_right = -12.0
    panel.offset_top = 18.0
    panel.offset_bottom = 230.0
    panel.add_theme_constant_override("separation", 6)
    _ability_hud.add_child(panel)
    var ability_data := [
        ["heal", "Q  ЛЕЧЕНИЕ"],
        ["shockwave", "E  УДАРНАЯ ВОЛНА"],
        ["dash", "R  РЫВОК"]
    ]
    for item in ability_data:
        var button := Button.new()
        button.text = str(item[1])
        button.custom_minimum_size = Vector2(146.0, 44.0)
        button.add_theme_font_size_override("font_size", 13)
        var ability_id := str(item[0])
        button.pressed.connect(func(): _use_player_ability(ability_id))
        panel.add_child(button)
    var pet_button := Button.new()
    pet_button.text = "P  КОМАНДА ПИТОМЦУ"
    pet_button.custom_minimum_size = Vector2(146.0, 44.0)
    pet_button.add_theme_font_size_override("font_size", 12)
    pet_button.pressed.connect(_cycle_nearest_pet_command)
    panel.add_child(pet_button)
    _ability_status = Label.new()
    _ability_status.text = "СПОСОБНОСТИ"
    _ability_status.add_theme_font_size_override("font_size", 11)
    panel.add_child(_ability_status)

func _cycle_nearest_pet_command() -> void:
    if _authority == null:
        return
    var nearest_id := ""
    var nearest_distance := 18.0
    var nearest_state: Dictionary = {}
    var local_owner := "offline_player" if multiplayer.multiplayer_peer == null else str(_get_scene_root().get("local_account_id"))
    for structure_id in _authority.structures.keys():
        var state: Dictionary = _authority.structures[structure_id]
        if not bool(state.get("tamed", false)):
            continue
        if str(state.get("owner", "")) != local_owner:
            continue
        var position_data = state.get("position", [0.0, 0.0, 0.0])
        if not position_data is Array or position_data.size() < 3:
            continue
        var pet_position := Vector3(float(position_data[0]), float(position_data[1]), float(position_data[2]))
        var distance := global_position.distance_to(pet_position)
        if distance < nearest_distance:
            nearest_distance = distance
            nearest_id = str(structure_id)
            nearest_state = state
    if nearest_id.is_empty():
        if is_instance_valid(_ability_status):
            _ability_status.text = "Рядом нет приручённого питомца"
        return
    var commands := ["follow", "defend", "attack"]
    var current := str(nearest_state.get("pet_command", "follow"))
    var next_index := (commands.find(current) + 1) % commands.size()
    var next_command: String = str(commands[next_index])
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
        _authority.request_pet_command.rpc_id(1, nearest_id, next_command)
    else:
        _authority.request_pet_command(nearest_id, next_command)
    if is_instance_valid(_ability_status):
        _ability_status.text = "Питомец: " + {"follow": "Следовать", "defend": "Защищать", "attack": "Атаковать"}[next_command]

func _use_player_ability(ability_id: String) -> void:
    if _authority == null:
        return
    if ability_id == "dash":
        if _dash_cooldown > 0.0:
            return
        _dash_cooldown = 9.0
        velocity += -global_transform.basis.z * 13.0
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
        _authority.request_player_ability.rpc_id(1, ability_id)
    else:
        _authority.request_player_ability(ability_id)
    if is_instance_valid(_ability_status):
        var names := {"heal": "Лечение +35 HP", "shockwave": "Ударная волна: 65 урона в радиусе 8 м", "dash": "Рывок вперёд"}
        _ability_status.text = str(names.get(ability_id, ability_id))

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
    var item_id := "steel_armor" if kind == "steel" else ("metal_armor" if kind == "metal" else "wood_armor")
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
    var player_model := get_node_or_null("PlayerModel")
    if player_model != null and player_model.has_method("set_equipped_item"):
        player_model.call("set_equipped_item", equipped_weapon)

func _refresh_inventory() -> void:
    if is_instance_valid(_inventory_label):
        _inventory_label.text = "ДЕРЕВО %d  КАМЕНЬ %d  МЕТАЛЛ %d\nМЯСО %d  ВОДА %d  •  %s" % [int(inventory.get("wood", 0)), int(inventory.get("stone", 0)), int(inventory.get("metal", 0)), int(inventory.get("meat", 0)), int(inventory.get("water", 0)), equipped_weapon.to_upper()]
    if is_instance_valid(_inventory_panel) and _inventory_panel.visible:
        _refresh_inventory_grid()

func _play_player_action(action: String) -> void:
    var model := get_node_or_null("PlayerModel")
    if model != null and model.has_method("play_action"):
        model.call("play_action", action)

func _on_attack_pressed() -> void:
    var action_name := "harvest" if equipped_weapon in ["pickaxe", "hatchet"] else "attack"
    _play_player_action(action_name)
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

func _on_interact_pressed() -> void:
    _play_player_action("interact")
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
        elif int(inventory.get("cooked_meat", 0)) > 0:
            _authority.request_use_consumable.rpc_id(1, "cooked_meat")
        elif int(inventory.get("meat", 0)) > 0:
            _authority.request_use_consumable.rpc_id(1, "meat")
        elif int(inventory.get("water", 0)) > 0:
            _authority.request_use_consumable.rpc_id(1, "water")
        return
    if int(inventory.get("cooked_meat", 0)) > 0:
        inventory["cooked_meat"] = int(inventory["cooked_meat"]) - 1
        if is_instance_valid(_survival_hud):
            _survival_hud.restore_food(55.0)
    elif int(inventory.get("meat", 0)) > 0:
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
    if int(inventory.get("cooked_meat", 0)) > 0:
        _authority.request_use_consumable("cooked_meat")
    elif int(inventory.get("meat", 0)) > 0:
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
    if _authority == null:
        return
    var placeable_items := ["workbench", "barrel", "road", "wall", "door", "chest", "campfire"]
    var build_kind := _inventory_selected if _inventory_selected in placeable_items and int(inventory.get(_inventory_selected, 0)) > 0 else "foundation"
    var requested_position := global_position + (-global_transform.basis.z * 3.0)
    if multiplayer.multiplayer_peer != null and not multiplayer.is_server():
        _authority.request_place_building.rpc_id(1, build_kind, requested_position)
    else:
        _authority.request_place_building(build_kind, requested_position)

func _on_remote_player_position(account_id: String, remote_position: Vector3) -> void:
    var root := _get_scene_root()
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
    var current_health: float = clampf(float(stats.get("health", 100.0)), 0.0, 100.0)
    var model := get_node_or_null("PlayerModel")
    if _has_health_snapshot and current_health < _last_known_health - 0.1 and model != null and model.has_method("play_action"):
        model.call("play_action", "hurt")
    if model != null and model.has_method("set_dead"):
        model.call("set_dead", current_health <= 0.0)
    _last_known_health = current_health
    _has_health_snapshot = true
    if is_instance_valid(_survival_hud):
        _survival_hud.set_stats(current_health, float(stats.get("hunger", 100.0)), float(stats.get("thirst", 100.0)))

func _on_structure_snapshot(structure_id: String, state: Dictionary) -> void:
    var key := "structure_" + structure_id
    var existing: Node3D = _remote_avatars.get(key)
    var kind := str(state.get("kind", ""))
    var pos = state.get("position", [0.0, 0.0, 0.0])
    if is_instance_valid(existing) and kind in ["foundation", "wall", "door", "chest"]:
        var replicated_level := int(state.get("building_level", 1))
        if int(existing.get_meta("building_level", 1)) != replicated_level:
            existing.queue_free()
            _remote_avatars.erase(key)
            existing = null
    if is_instance_valid(existing) and pos is Array and pos.size() >= 3:
        existing.global_position = Vector3(float(pos[0]), float(pos[1]), float(pos[2]))
        existing.rotation.y = float(state.get("rotation_y", existing.rotation.y))
        var current_health := float(state.get("health", existing.get_meta("last_health", -1.0)))
        existing.visible = not bool(state.get("depleted", false))
        var previous_health := float(existing.get_meta("last_health", current_health))
        if current_health >= 0.0 and previous_health >= 0.0 and current_health < previous_health - 0.1:
            var hit_damage := float(state.get("last_damage", previous_health - current_health))
            var hit_weapon := str(state.get("last_weapon", ""))
            if existing.has_method("play_hit"):
                existing.call("play_hit", hit_damage)
            else:
                _spawn_structure_hit_feedback(existing, hit_damage, hit_weapon)
        if current_health >= 0.0:
            existing.set_meta("last_health", current_health)
            if _is_creature_kind(kind):
                _update_creature_health_display(existing, kind, state, current_health)
                if bool(state.get("dead", false)) and not bool(existing.get_meta("death_pose_played", false)):
                    _play_creature_death_pose(existing)
        var ability_name := str(state.get("last_ability", ""))
        var ability_count := int(state.get("ability_count", 0))
        var seen_ability_count := int(existing.get_meta("ability_count_seen", 0))
        if not ability_name.is_empty() and ability_count > seen_ability_count:
            existing.set_meta("ability_count_seen", ability_count)
            existing.set_meta("last_ability", ability_name)
            if existing.has_method("play_ability"):
                existing.call("play_ability", ability_name)
        return
    if is_instance_valid(existing):
        existing.queue_free()
    var visual: Node3D
    if kind in ["ore_iron", "ore_crystal", "ore_sulfur", "ore_gold", "ore_coal"]:
        var prop_script = load("res://Scripts/prop_visuals.gd")
        visual = prop_script.create_resource_node(kind)
        visual.visible = false
    elif kind in ["resource_tree", "resource_rock"]:
        var prop_script = load("res://Scripts/prop_visuals.gd")
        visual = prop_script.create_resource_node(kind)
    elif kind in ["godzilla", "baby_godzilla", "bear", "dinosaur", "lion", "leviathan", "godzilla_egg", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan"]:
        var creature_script = load("res://Scripts/creature_visuals.gd")
        visual = creature_script.create(kind)
    elif kind in ["buggy", "helicopter", "crusher"]:
        var prop_script = load("res://Scripts/prop_visuals.gd")
        visual = prop_script.create_vehicle(kind)
    elif kind in ["foundation", "wall", "door", "chest", "campfire", "workbench", "barrel", "road"]:
        var prop_script = load("res://Scripts/prop_visuals.gd")
        visual = prop_script.create_building(kind, int(state.get("building_level", 1)))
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
    if _is_creature_kind(kind):
        visual.set_meta("ability_count_seen", int(state.get("ability_count", 0)))
        visual.set_meta("last_health", float(state.get("health", -1.0)))
        _update_creature_health_display(visual, kind, state, float(state.get("health", -1.0)))
        if bool(state.get("dead", false)):
            _play_creature_death_pose(visual)
    if kind in ["foundation", "wall", "door", "chest"]:
        visual.set_meta("building_level", int(state.get("building_level", 1)))
    var world := _get_scene_root().get_node_or_null("World")
    if world != null:
        world.add_child(visual)
        if pos is Array and pos.size() >= 3:
            visual.global_position = Vector3(float(pos[0]), float(pos[1]), float(pos[2]))
        visual.rotation.y = float(state.get("rotation_y", 0.0))
        var initial_ability := str(state.get("last_ability", ""))
        if not initial_ability.is_empty():
            visual.set_meta("last_ability", initial_ability)
        _remote_avatars[key] = visual


func _is_creature_kind(kind: String) -> bool:
    return kind in ["godzilla", "baby_godzilla", "bear", "dinosaur", "lion", "leviathan", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan"]

func _creature_default_max_health(kind: String) -> float:
    var values := {
        "dinosaur": 180.0, "bear": 260.0, "lion": 220.0, "godzilla": 5000.0,
        "baby_godzilla": 1000.0, "leviathan": 1800.0, "raptor": 1500.0,
        "triceratops": 2400.0, "spinosaurus": 3600.0, "pteranodon": 1100.0,
        "stegosaurus": 2100.0, "brachiosaurus": 3200.0, "ankylosaurus": 2600.0,
        "parasaurolophus": 1800.0, "dilophosaurus": 1250.0,
        "boss_dragon": 9000.0, "boss_titan": 14000.0
    }
    return float(values.get(kind, 100.0))

func _update_creature_health_display(creature: Node3D, kind: String, state: Dictionary, current_health: float) -> void:
    if not is_instance_valid(creature) or current_health < 0.0:
        return
    var max_health := float(state.get("max_health", creature.get_meta("max_health", _creature_default_max_health(kind))))
    max_health = maxf(maxf(max_health, current_health), 1.0)
    creature.set_meta("max_health", max_health)
    var label := creature.get_node_or_null("CreatureHealthDisplay") as Label3D
    if label == null:
        label = Label3D.new()
        label.name = "CreatureHealthDisplay"
        label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
        label.no_depth_test = true
        label.font_size = 24 if kind in ["godzilla", "boss_dragon", "boss_titan", "leviathan"] else 18
        label.pixel_size = 0.004
        label.outline_size = 9
        label.modulate = Color(0.82, 1.0, 0.82, 1.0)
        label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
        label.position = Vector3(0.0, 3.35 if not kind in ["godzilla", "boss_dragon", "boss_titan", "leviathan"] else 7.0, 0.0)
        creature.add_child(label)
    var ratio := clampf(current_health / max_health, 0.0, 1.0)
    var filled := roundi(ratio * 10.0)
    var bar := "█".repeat(filled) + "░".repeat(10 - filled)
    label.text = "%s  %s  %d/%d" % [kind.to_upper(), bar, roundi(current_health), roundi(max_health)]
    label.modulate = Color(0.45, 1.0, 0.48) if ratio > 0.55 else (Color(1.0, 0.72, 0.20) if ratio > 0.25 else Color(1.0, 0.28, 0.20))
    label.visible = ratio < 0.999 or bool(state.get("in_combat", false))


func _play_creature_death_pose(creature: Node3D) -> void:
    if not is_instance_valid(creature) or bool(creature.get_meta("death_pose_played", false)):
        return
    creature.set_meta("death_pose_played", true)
    var target_rotation := creature.rotation
    target_rotation.z += 0.95
    var fall_tween := creature.create_tween()
    fall_tween.set_trans(Tween.TRANS_QUAD)
    fall_tween.set_ease(Tween.EASE_OUT)
    fall_tween.tween_property(creature, "rotation", target_rotation, 0.48)
    var label := creature.get_node_or_null("CreatureHealthDisplay") as Label3D
    if label != null:
        label.text = "ПОБЕЖДЁН"
        label.modulate = Color(1.0, 0.28, 0.20, 1.0)

func _on_structure_removed(structure_id: String) -> void:
    var key := "structure_" + structure_id
    var visual: Node3D = _remote_avatars.get(key)
    if is_instance_valid(visual):
        visual.queue_free()
    _remote_avatars.erase(key)


func _spawn_structure_hit_feedback(target: Node3D, damage: float, weapon_id: String) -> void:
    if not is_instance_valid(target):
        return
    var colors := {
        "club": Color(1.0, 0.68, 0.25),
        "spear": Color(1.0, 0.55, 0.20),
        "advanced_spear": Color(1.0, 0.48, 0.16),
        "bow": Color(0.94, 0.20, 0.16),
        "pistol": Color(1.0, 0.78, 0.28),
        "shotgun": Color(1.0, 0.38, 0.12),
        "rifle": Color(1.0, 0.78, 0.22),
        "rpg": Color(1.0, 0.24, 0.08),
        "grenade": Color(1.0, 0.36, 0.10),
        "c4": Color(1.0, 0.22, 0.08),
        "pickaxe": Color(0.82, 0.78, 0.62),
        "hatchet": Color(0.72, 0.82, 0.55)
    }
    var tint: Color = colors.get(weapon_id, Color(1.0, 0.42, 0.16))
    var marker := Label3D.new()
    marker.name = "DamageNumber"
    marker.text = str(roundi(damage))
    marker.font_size = 48 if damage >= 100.0 else 34
    marker.pixel_size = 0.0045
    marker.billboard = BaseMaterial3D.BILLBOARD_ENABLED
    marker.no_depth_test = true
    marker.modulate = tint
    marker.outline_size = 8
    marker.position = Vector3(randf_range(-0.25, 0.25), 1.8, 0.0)
    target.add_child(marker)
    var marker_tween := target.create_tween()
    marker_tween.set_parallel(true)
    marker_tween.tween_property(marker, "position", marker.position + Vector3(0.0, 1.0, 0.0), 0.62)
    marker_tween.tween_property(marker, "modulate:a", 0.0, 0.62)
    marker_tween.tween_callback(marker.queue_free).set_delay(0.66)
    var flash := MeshInstance3D.new()
    var flash_mesh := SphereMesh.new()
    flash_mesh.radius = 0.22 if damage < 80.0 else 0.38
    flash_mesh.height = flash_mesh.radius * 2.0
    flash_mesh.radial_segments = 8
    flash_mesh.rings = 5
    flash.mesh = flash_mesh
    var flash_material := StandardMaterial3D.new()
    flash_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    flash_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    flash_material.albedo_color = Color(tint.r, tint.g, tint.b, 0.9)
    flash_material.emission_enabled = true
    flash_material.emission = tint
    flash_material.emission_energy_multiplier = 1.25
    flash.material_override = flash_material
    flash.position = Vector3(0.0, 1.25, -0.65)
    target.add_child(flash)
    var flash_tween := target.create_tween()
    flash_tween.set_parallel(true)
    flash_tween.tween_property(flash, "scale", Vector3.ONE * 2.2, 0.22)
    flash_tween.tween_property(flash_material, "albedo_color", Color(tint.r, tint.g, tint.b, 0.0), 0.22)
    flash_tween.tween_callback(flash.queue_free).set_delay(0.26)


func _get_scene_root() -> Node:
    var scene_root := get_tree().current_scene
    if scene_root == null:
        scene_root = get_tree().root.get_node_or_null("SURVIVAK")
    return scene_root
