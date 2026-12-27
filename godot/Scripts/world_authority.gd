extends Node
## Server-authoritative building, storage, door and creature interaction rules.
## Player positions/inventories are written only by trusted server gameplay code.

const INTERACTION_RANGE := 4.0
const PET_COMMAND_RANGE := 18.0
const ACTION_COOLDOWN := 0.25
const RESOURCE_IDS := ["wood", "stone", "fiber", "metal", "hq_metal", "crystal", "sulfur", "gold", "coal"]

signal structure_snapshot_received(structure_id: String, state: Dictionary)
signal inventory_snapshot_received(inventory: Dictionary)
signal player_position_snapshot_received(account_id: String, position: Vector3)
signal monthly_wipe_received

var structures: Dictionary = {}
var player_positions: Dictionary = {}
var player_inventories: Dictionary = {}
var action_times: Dictionary = {}
var player_ability_times: Dictionary = {}
var movement_inputs: Dictionary = {}
var movement_input_times: Dictionary = {}
var survival_stats: Dictionary = {}
var world_pickups: Dictionary = {}
var _survival_elapsed := 0.0
var _save_elapsed := 0.0
var _creature_elapsed := 0.0
const PLAYER_MOVE_SPEED := 5.5
const PLAYER_INPUT_TIMEOUT := 0.35

func _is_authority() -> bool:
    if multiplayer == null:
        return true
    var peer := multiplayer.multiplayer_peer
    return peer == null or multiplayer.is_server()

func _ready() -> void:
    if _is_authority():
        _load_world()
        initialize_server()

func initialize_server() -> void:
    if _is_authority():
        _load_world()
        if not structures.has("training_dinosaur"):
            register_structure_server("training_dinosaur", "dinosaur", Vector3(2.0, 0.0, 48.0), "wild")
            structures["training_dinosaur"]["health"] = 180.0
        if not structures.has("wild_bear"):
            register_structure_server("wild_bear", "bear", Vector3(17.0, 0.0, 31.0), "wild")
            structures["wild_bear"]["health"] = 260.0
            structures["wild_bear"]["food_id"] = "meat"
            structures["wild_bear"]["food_required"] = 3
        if not structures.has("godzilla"):
            register_structure_server("godzilla", "godzilla", Vector3(34.0, 0.0, -28.0), "wild")
            structures["godzilla"]["health"] = 5000.0
        if not structures.has("godzilla_egg"):
            register_structure_server("godzilla_egg", "godzilla_egg", Vector3(28.0, 0.0, -22.0), "wild")
            structures["godzilla_egg"]["health"] = 1000.0
            structures["godzilla_egg"]["hatch_progress"] = 0
        if not structures.has("wild_lion"):
            register_structure_server("wild_lion", "lion", Vector3(-19.0, 0.0, 34.0), "wild")
            structures["wild_lion"]["health"] = 220.0
            structures["wild_lion"]["food_required"] = 4
        if not structures.has("wild_leviathan"):
            register_structure_server("wild_leviathan", "leviathan", Vector3(91.0, -2.0, 4.0), "wild")
            structures["wild_leviathan"]["health"] = 1800.0
            structures["wild_leviathan"]["food_required"] = 8
        var extra_creatures := [
            ["wild_raptor", "raptor", Vector3(15.0, 0.0, 44.0), 1500.0],
            ["wild_triceratops", "triceratops", Vector3(-25.0, 0.0, 43.0), 2400.0],
            ["wild_spinosaurus", "spinosaurus", Vector3(38.0, 0.0, 38.0), 3600.0],
            ["wild_pteranodon", "pteranodon", Vector3(-42.0, 8.0, -30.0), 1100.0],
            ["wild_stegosaurus", "stegosaurus", Vector3(-12.0, 0.0, 50.0), 2100.0],
            ["wild_brachiosaurus", "brachiosaurus", Vector3(48.0, 0.0, 52.0), 3200.0],
            ["wild_ankylosaurus", "ankylosaurus", Vector3(-42.0, 0.0, 48.0), 2600.0],
            ["wild_parasaurolophus", "parasaurolophus", Vector3(22.0, 0.0, 57.0), 1800.0],
            ["wild_dilophosaurus", "dilophosaurus", Vector3(-30.0, 0.0, 58.0), 1250.0],
            ["wild_parasaurolophus_east", "parasaurolophus", Vector3(62.0, 0.0, 38.0), 2300.0],
            ["wild_dilophosaurus_north", "dilophosaurus", Vector3(-55.0, 0.0, 28.0), 1900.0],
            ["wild_raptor_young", "raptor", Vector3(8.0, 0.0, 56.0), 720.0],
            ["wild_triceratops_grove", "triceratops", Vector3(-34.0, 0.0, 54.0), 1900.0],
            ["wild_stegosaurus_valley", "stegosaurus", Vector3(32.0, 0.0, 57.0), 1850.0],
            ["boss_dragon", "boss_dragon", Vector3(58.0, 0.0, -48.0), 9000.0],
            ["boss_titan", "boss_titan", Vector3(-58.0, 0.0, -48.0), 14000.0]
        ]
        for creature in extra_creatures:
            var creature_id := str(creature[0])
            if not structures.has(creature_id):
                register_structure_server(creature_id, str(creature[1]), creature[2], "wild")
                structures[creature_id]["health"] = float(creature[3])
                structures[creature_id]["food_required"] = 8 if str(creature[1]).begins_with("boss_") else 4
        var world_machines := [
            ["buggy_display", "buggy", Vector3(9.0, 0.0, 14.0)],
            ["copters_display", "helicopter", Vector3(-12.0, 0.0, 15.0)],
            ["stone_crusher_display", "crusher", Vector3(14.0, 0.0, -12.0)],
            ["survivor_workbench", "workbench", Vector3(-8.0, 0.0, 54.0)]
        ]
        for machine in world_machines:
            var machine_id := str(machine[0])
            if not structures.has(machine_id):
                register_structure_server(machine_id, str(machine[1]), machine[2], "world")
        var ore_deposits := [
            ["ore_iron_a", "ore_iron", Vector3(18.0, 0.0, 14.0)],
            ["ore_iron_b", "ore_iron", Vector3(-18.0, 0.0, 8.0)],
            ["ore_iron_c", "ore_iron", Vector3(42.0, 0.0, 10.0)],
            ["ore_iron_d", "ore_iron", Vector3(-46.0, 0.0, -12.0)],
            ["ore_crystal_a", "ore_crystal", Vector3(8.0, 0.0, -42.0)],
            ["ore_crystal_b", "ore_crystal", Vector3(-12.0, 0.0, 43.0)],
            ["ore_sulfur_a", "ore_sulfur", Vector3(53.0, 0.0, -32.0)],
            ["ore_sulfur_b", "ore_sulfur", Vector3(-55.0, 0.0, 34.0)],
            ["ore_gold_a", "ore_gold", Vector3(64.0, 0.0, 18.0)],
            ["ore_gold_b", "ore_gold", Vector3(-36.0, 0.0, -38.0)],
            ["ore_coal_a", "ore_coal", Vector3(-62.0, 0.0, 8.0)],
            ["ore_coal_b", "ore_coal", Vector3(36.0, 0.0, -62.0)]
        ]
        for deposit in ore_deposits:
            var ore_id := str(deposit[0])
            if not structures.has(ore_id):
                register_structure_server(ore_id, str(deposit[1]), deposit[2], "world")
                structures[ore_id]["health"] = 100.0
            structures[ore_id]["max_health"] = 100.0
        # Nearby trees and stone outcrops are real harvest targets, not only scenery.
        var harvest_nodes := [
            ["harvest_tree_a", "resource_tree", Vector3(-15.0, 0.0, 48.0), 96.0],
            ["harvest_tree_b", "resource_tree", Vector3(12.0, 0.0, 42.0), 96.0],
            ["harvest_tree_c", "resource_tree", Vector3(-23.0, 0.0, 24.0), 96.0],
            ["harvest_tree_d", "resource_tree", Vector3(17.0, 0.0, 24.0), 96.0],
            ["harvest_tree_e", "resource_tree", Vector3(0.0, 0.0, 7.0), 96.0],
            ["harvest_tree_f", "resource_tree", Vector3(36.0, 0.0, -4.0), 96.0],
            ["harvest_rock_a", "resource_rock", Vector3(-22.0, 0.0, 5.0), 112.0],
            ["harvest_rock_b", "resource_rock", Vector3(26.0, 0.0, -18.0), 112.0],
            ["harvest_rock_c", "resource_rock", Vector3(-41.0, 0.0, -2.0), 112.0],
            ["harvest_rock_d", "resource_rock", Vector3(44.0, 0.0, 18.0), 112.0]
        ]
        for node_data in harvest_nodes:
            var node_id := str(node_data[0])
            if not structures.has(node_id):
                register_structure_server(node_id, str(node_data[1]), node_data[2], "world")
                structures[node_id]["health"] = float(node_data[3])
            structures[node_id]["max_health"] = float(node_data[3])
        if world_pickups.is_empty():
            world_pickups = {"wood_a": {"item": "wood", "amount": 15, "position": [3.0, 0.6, 2.0]}, "stone_a": {"item": "stone", "amount": 10, "position": [-4.0, 0.6, 3.0]}, "wood_b": {"item": "wood", "amount": 20, "position": [7.0, 0.6, -5.0]}, "meat_a": {"item": "meat", "amount": 3, "position": [-7.0, 0.6, -4.0]}, "water_a": {"item": "water", "amount": 3, "position": [5.0, 0.6, 8.0]}}

func _process(delta: float) -> void:
    if not _is_authority():
        return
    _process_server_movement(delta)
    _creature_elapsed += delta
    if _creature_elapsed >= 0.4:
        _creature_elapsed = 0.0
        _tick_creatures()
    _survival_elapsed += delta
    if _survival_elapsed >= 1.0:
        _survival_elapsed = 0.0
        _tick_survival()
        _tick_resource_respawns()
    _save_elapsed += delta
    if _save_elapsed >= 30.0:
        _save_elapsed = 0.0
        _save_world()


func _tick_resource_respawns() -> void:
    var now := Time.get_unix_time_from_system()
    for resource_id in structures.keys():
        var entry: Dictionary = structures[resource_id]
        if not bool(entry.get("depleted", false)):
            continue
        if now < float(entry.get("respawn_at", now + 1.0)):
            continue
        entry["health"] = float(entry.get("max_health", 100.0))
        entry.erase("depleted")
        entry.erase("respawn_at")
        entry.erase("last_damage")
        entry.erase("last_weapon")
        structures[resource_id] = entry
        _publish_structure(str(resource_id))

func _tick_creatures() -> void:
    var player_ids := player_positions.keys()
    for creature_id in structures.keys():
        var entry: Dictionary = structures[creature_id]
        var kind := str(entry.get("kind", ""))
        if not ["bear", "dinosaur", "lion", "leviathan", "godzilla", "baby_godzilla", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan"].has(kind):
            continue
        if bool(entry.get("dead", false)):
            continue
        var position := _to_vector3(entry.get("position", [0.0, 0.0, 0.0]))
        var owner := str(entry.get("owner", "wild"))
        var tamed := bool(entry.get("tamed", false))
        var target_id := ""
        var target_distance := 99999.0
        for account_id in player_ids:
            var candidate := _to_vector3(player_positions[account_id])
            var distance := position.distance_to(candidate)
            if distance < target_distance:
                target_distance = distance
                target_id = str(account_id)
        var target_position := Vector3.ZERO
        if not target_id.is_empty():
            target_position = _to_vector3(player_positions[target_id])
        var command := str(entry.get("pet_command", "follow"))
        var should_move := false
        var speed := 1.8
        var desired_position := position
        var patrol_home := _to_vector3(entry.get("patrol_home", [position.x, position.y, position.z]))
        if patrol_home.length_squared() < 0.01:
            patrol_home = position
            entry["patrol_home"] = [position.x, position.y, position.z]
        if tamed:
            if owner == target_id and command == "follow" and target_distance > 3.2:
                should_move = true
                speed = 3.0
            elif owner == target_id and command == "defend" and target_distance > 5.0:
                should_move = true
                speed = 2.8
        elif not target_id.is_empty():
            var herbivore := kind in ["triceratops", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus"]
            var predator := kind in ["dinosaur", "raptor", "spinosaurus", "dilophosaurus", "lion", "bear", "godzilla", "leviathan", "boss_dragon", "boss_titan"]
            if herbivore and target_distance < 7.0:
                # Herbivores inspect, then flee a nearby player instead of standing in place.
                desired_position = position + (position - target_position).normalized() * 1.4
                should_move = true
                speed = 4.1
            elif predator:
                var detection_range := 16.0
                if kind in ["boss_dragon", "boss_titan", "godzilla", "leviathan"]:
                    detection_range = 24.0
                elif kind in ["raptor", "dilophosaurus"]:
                    detection_range = 12.0
                if target_distance < detection_range:
                    desired_position = target_position
                    should_move = true
                    speed = 3.8 if kind in ["raptor", "dilophosaurus", "lion"] else 3.1
        if not tamed:
            if kind == "pteranodon":
                var patrol_target := _to_vector3(entry.get("patrol_target", [patrol_home.x + 8.0, patrol_home.y + 8.0, patrol_home.z]))
                if patrol_target.distance_squared_to(position) < 12.0:
                    var patrol_angle := Time.get_ticks_msec() * 0.00018 + hash(creature_id) * 0.001
                    patrol_target = patrol_home + Vector3(cos(patrol_angle) * 14.0, 7.0 + sin(patrol_angle * 0.7) * 3.0, sin(patrol_angle) * 14.0)
                    entry["patrol_target"] = [patrol_target.x, patrol_home.y + 7.0, patrol_target.z]
                if not target_id.is_empty() and target_distance < 14.0:
                    desired_position = target_position + Vector3(0.0, 5.0, 0.0)
                    should_move = true
                    speed = 5.2
                elif not should_move:
                    desired_position = patrol_target
                    should_move = true
                    speed = 3.2
            elif not should_move:
                var patrol_target := _to_vector3(entry.get("patrol_target", [patrol_home.x, patrol_home.y, patrol_home.z]))
                if patrol_target.distance_squared_to(position) < 9.0:
                    var seed: float = float(hash(creature_id)) * 0.0001
                    var patrol_angle := Time.get_ticks_msec() * 0.00008 + seed
                    patrol_target = patrol_home + Vector3(cos(patrol_angle) * 7.5, 0.0, sin(patrol_angle) * 7.5)
                    entry["patrol_target"] = [patrol_target.x, patrol_target.y, patrol_target.z]
                desired_position = patrol_target
                should_move = true
                speed = 1.35
        if should_move:
            var direction := desired_position - position
            direction.y = 0.0
            if kind == "pteranodon":
                direction = desired_position - position
            if direction.length() > 0.1:
                position += direction.normalized() * speed * 0.4
                entry["rotation_y"] = atan2(-direction.x, -direction.z)
            if kind != "pteranodon" and kind != "leviathan":
                position.y = _terrain_surface_height(position.x, position.z)
            if position.distance_squared_to(patrol_home) > 900.0:
                position = patrol_home
        if not tamed and target_distance < (5.0 if kind == "godzilla" else 2.2):
            var now := Time.get_ticks_msec() / 1000.0
            var last_attack := float(entry.get("last_attack", 0.0))
            if now - last_attack >= 1.8:
                var stats: Dictionary = survival_stats.get(target_id, {})
                stats["health"] = maxf(0.0, float(stats.get("health", 100.0)) - (18.0 if kind == "godzilla" else 8.0))
                survival_stats[target_id] = stats
                entry["last_attack"] = now
                var peer_id := _peer_for_account(target_id)
                if peer_id > 0:
                    survival_snapshot.rpc_id(peer_id, stats.duplicate(true))
                elif multiplayer.multiplayer_peer == null and target_id == "offline_player":
                    survival_snapshot_received.emit(stats.duplicate(true))
        # У каждого вида своя особая атака; боссы дополнительно бьют по площади.
        if not tamed:
            var ability_range := 0.0
            var ability_damage := 0.0
            var ability_cooldown := 5.0
            var ability_radius := 0.0
            var ability_name := ""
            match kind:
                "godzilla":
                    ability_range = 18.0
                    ability_damage = 34.0
                    ability_cooldown = 8.0
                    ability_radius = 7.0
                    ability_name = "atomic_breath"
                "leviathan":
                    ability_range = 11.0
                    ability_damage = 28.0
                    ability_cooldown = 6.5
                    ability_radius = 4.5
                    ability_name = "tidal_crush"
                "lion":
                    ability_range = 7.0
                    ability_damage = 22.0
                    ability_cooldown = 5.0
                    ability_name = "predator_pounce"
                "bear":
                    ability_range = 5.0
                    ability_damage = 24.0
                    ability_cooldown = 4.5
                    ability_name = "heavy_swipe"
                "dinosaur":
                    ability_range = 5.0
                    ability_damage = 19.0
                    ability_cooldown = 3.5
                    ability_name = "ferocious_bite"
                "raptor":
                    ability_range = 8.0
                    ability_damage = 25.0
                    ability_cooldown = 4.2
                    ability_name = "raptor_pounce"
                "triceratops":
                    ability_range = 9.0
                    ability_damage = 31.0
                    ability_cooldown = 6.0
                    ability_radius = 3.2
                    ability_name = "horn_charge"
                "spinosaurus":
                    ability_range = 8.0
                    ability_damage = 32.0
                    ability_cooldown = 5.8
                    ability_radius = 4.0
                    ability_name = "sail_tail_sweep"
                "pteranodon":
                    ability_range = 12.0
                    ability_damage = 23.0
                    ability_cooldown = 5.2
                    ability_radius = 2.5
                    ability_name = "sky_dive"
                "stegosaurus":
                    ability_range = 7.0
                    ability_damage = 29.0
                    ability_cooldown = 5.0
                    ability_radius = 3.8
                    ability_name = "tail_swing"
                "brachiosaurus":
                    ability_range = 6.5
                    ability_damage = 36.0
                    ability_cooldown = 6.0
                    ability_radius = 4.5
                    ability_name = "stomp"
                "ankylosaurus":
                    ability_range = 6.0
                    ability_damage = 38.0
                    ability_cooldown = 5.5
                    ability_radius = 3.5
                    ability_name = "club_tail"
                "parasaurolophus":
                    ability_range = 13.0
                    ability_damage = 24.0
                    ability_cooldown = 6.5
                    ability_radius = 6.0
                    ability_name = "sonic_call"
                "dilophosaurus":
                    ability_range = 12.0
                    ability_damage = 27.0
                    ability_cooldown = 5.0
                    ability_radius = 2.8
                    ability_name = "venom_spit"
                "parasaurolophus":
                    ability_range = 12.0
                    ability_damage = 27.0
                    ability_cooldown = 6.0
                    ability_radius = 4.5
                    ability_name = "sonic_call"
                "dilophosaurus":
                    ability_range = 13.0
                    ability_damage = 30.0
                    ability_cooldown = 6.5
                    ability_radius = 3.2
                    ability_name = "venom_spit"
                "baby_godzilla":
                    ability_range = 4.5
                    ability_damage = 13.0
                    ability_cooldown = 4.8
                    ability_name = "tail_slam"
                "boss_dragon":
                    ability_range = 18.0
                    ability_damage = 48.0
                    ability_cooldown = 7.0
                    ability_radius = 6.5
                    ability_name = "inferno_breath"
                "boss_titan":
                    ability_range = 20.0
                    ability_damage = 58.0
                    ability_cooldown = 10.0
                    ability_radius = 12.0
                    ability_name = "seismic_roar"
            var now_ability := Time.get_ticks_msec() / 1000.0
            var ability_ready := float(entry.get("ability_ready_at", 0.0))
            if ability_range > 0.0 and target_distance <= ability_range and now_ability >= ability_ready:
                var victims: Array[String] = []
                if ability_radius > 0.0:
                    # Area damage is centered on the selected target, so the primary victim is always hit.
                    for candidate_id in player_ids:
                        var candidate_position := _to_vector3(player_positions[candidate_id])
                        if target_position.distance_to(candidate_position) <= ability_radius:
                            victims.append(str(candidate_id))
                else:
                    victims.append(target_id)
                if not victims.is_empty():
                    entry["ability_ready_at"] = now_ability + ability_cooldown
                    entry["last_ability"] = ability_name
                    entry["ability_count"] = int(entry.get("ability_count", 0)) + 1
                    for victim_id in victims:
                        var ability_stats: Dictionary = survival_stats.get(victim_id, {})
                        ability_stats["health"] = maxf(0.0, float(ability_stats.get("health", 100.0)) - ability_damage)
                        survival_stats[victim_id] = ability_stats
                        var ability_peer := _peer_for_account(victim_id)
                        if ability_peer > 0:
                            survival_snapshot.rpc_id(ability_peer, ability_stats.duplicate(true))
                        elif multiplayer.multiplayer_peer == null and victim_id == "offline_player":
                            survival_snapshot_received.emit(ability_stats.duplicate(true))
        # Приручённые хищники получают отдельный боевой ИИ по команде «Атаковать» или «Защищать».
        if tamed and command in ["attack", "defend"] and player_positions.has(owner):
            var pet_target_id := ""
            var pet_target_distance := 99999.0
            var pet_attack_range := 4.0
            var pet_damage := 24.0
            var pet_cooldown := 3.0
            var pet_radius := 0.0
            var pet_ability_name := "ferocious_bite"
            match kind:
                "raptor":
                    pet_attack_range = 7.0
                    pet_damage = 34.0
                    pet_cooldown = 2.4
                    pet_ability_name = "raptor_pounce"
                "triceratops":
                    pet_attack_range = 7.5
                    pet_damage = 46.0
                    pet_cooldown = 4.0
                    pet_radius = 3.5
                    pet_ability_name = "horn_charge"
                "spinosaurus":
                    pet_attack_range = 8.0
                    pet_damage = 52.0
                    pet_cooldown = 4.0
                    pet_radius = 4.0
                    pet_ability_name = "sail_tail_sweep"
                "pteranodon":
                    pet_attack_range = 10.0
                    pet_damage = 30.0
                    pet_cooldown = 3.2
                    pet_radius = 2.5
                    pet_ability_name = "sky_dive"
                "stegosaurus":
                    pet_attack_range = 7.0
                    pet_damage = 42.0
                    pet_cooldown = 4.0
                    pet_radius = 3.8
                    pet_ability_name = "tail_swing"
                "brachiosaurus":
                    pet_attack_range = 6.5
                    pet_damage = 48.0
                    pet_cooldown = 5.0
                    pet_radius = 4.5
                    pet_ability_name = "stomp"
                "ankylosaurus":
                    pet_attack_range = 6.0
                    pet_damage = 50.0
                    pet_cooldown = 4.5
                    pet_radius = 3.5
                    pet_ability_name = "club_tail"
                "parasaurolophus":
                    pet_attack_range = 13.0
                    pet_damage = 32.0
                    pet_cooldown = 5.5
                    pet_radius = 6.0
                    pet_ability_name = "sonic_call"
                "dilophosaurus":
                    pet_attack_range = 12.0
                    pet_damage = 36.0
                    pet_cooldown = 4.2
                    pet_radius = 2.8
                    pet_ability_name = "venom_spit"
                "parasaurolophus":
                    pet_attack_range = 12.0
                    pet_damage = 38.0
                    pet_cooldown = 5.0
                    pet_radius = 4.5
                    pet_ability_name = "sonic_call"
                "dilophosaurus":
                    pet_attack_range = 13.0
                    pet_damage = 42.0
                    pet_cooldown = 5.5
                    pet_radius = 3.2
                    pet_ability_name = "venom_spit"
                "godzilla":
                    pet_attack_range = 15.0
                    pet_damage = 95.0
                    pet_cooldown = 5.5
                    pet_radius = 7.0
                    pet_ability_name = "atomic_breath"
                "boss_titan":
                    pet_attack_range = 18.0
                    pet_damage = 125.0
                    pet_cooldown = 7.0
                    pet_radius = 12.0
                    pet_ability_name = "seismic_roar"
                "boss_dragon":
                    pet_attack_range = 16.0
                    pet_damage = 105.0
                    pet_cooldown = 6.0
                    pet_radius = 7.0
                    pet_ability_name = "inferno_breath"
                "leviathan":
                    pet_attack_range = 9.0
                    pet_damage = 62.0
                    pet_cooldown = 4.2
                    pet_radius = 4.5
                    pet_ability_name = "tidal_crush"
                "bear":
                    pet_attack_range = 5.0
                    pet_damage = 38.0
                    pet_cooldown = 3.0
                    pet_ability_name = "heavy_swipe"
                "lion":
                    pet_attack_range = 6.5
                    pet_damage = 34.0
                    pet_cooldown = 2.8
                    pet_ability_name = "predator_pounce"
                "baby_godzilla":
                    pet_attack_range = 5.0
                    pet_damage = 22.0
                    pet_cooldown = 3.0
                    pet_ability_name = "tail_slam"
            var pet_now := Time.get_ticks_msec() / 1000.0
            var owner_position := _to_vector3(player_positions[owner])
            for enemy_id in structures.keys():
                if str(enemy_id) == str(creature_id):
                    continue
                var enemy: Dictionary = structures[enemy_id]
                var enemy_kind := str(enemy.get("kind", ""))
                if not ["dinosaur", "bear", "lion", "leviathan", "godzilla", "baby_godzilla", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan"].has(enemy_kind):
                    continue
                if bool(enemy.get("tamed", false)) or str(enemy.get("owner", "wild")) != "wild":
                    continue
                var enemy_position := _to_vector3(enemy.get("position", [0.0, 0.0, 0.0]))
                if command == "defend" and owner_position.distance_to(enemy_position) > 14.0:
                    continue
                var enemy_distance := position.distance_to(enemy_position)
                if enemy_distance < pet_target_distance:
                    pet_target_distance = enemy_distance
                    pet_target_id = str(enemy_id)
            if not pet_target_id.is_empty() and command in ["attack", "defend"] and pet_target_distance > pet_attack_range and pet_target_distance < 22.0:
                var chase_position := _to_vector3(structures[pet_target_id].get("position", [0.0, 0.0, 0.0]))
                var chase_direction := chase_position - position
                chase_direction.y = 0.0
                if chase_direction.length() > 0.1:
                    position += chase_direction.normalized() * 4.6 * 0.4
                    entry["rotation_y"] = atan2(-chase_direction.x, -chase_direction.z)
            if not pet_target_id.is_empty() and pet_target_distance <= pet_attack_range:
                if pet_now >= float(entry.get("pet_attack_ready_at", 0.0)):
                    var target_position_for_ability := _to_vector3(structures[pet_target_id].get("position", [0.0, 0.0, 0.0]))
                    var victims: Array[String] = []
                    if pet_radius > 0.0:
                        for candidate_id in structures.keys():
                            var candidate: Dictionary = structures[candidate_id]
                            if bool(candidate.get("tamed", false)) or str(candidate.get("owner", "wild")) != "wild":
                                continue
                            var candidate_kind := str(candidate.get("kind", ""))
                            if not ["dinosaur", "bear", "lion", "leviathan", "godzilla", "baby_godzilla", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan"].has(candidate_kind):
                                continue
                            if target_position_for_ability.distance_to(_to_vector3(candidate.get("position", [0.0, 0.0, 0.0]))) <= pet_radius:
                                victims.append(str(candidate_id))
                    else:
                        victims.append(pet_target_id)
                    entry["pet_attack_ready_at"] = pet_now + pet_cooldown
                    entry["last_ability"] = pet_ability_name
                    entry["ability_count"] = int(entry.get("ability_count", 0)) + 1
                    for victim_id in victims:
                        if not structures.has(victim_id):
                            continue
                        var enemy_entry: Dictionary = structures[victim_id]
                        enemy_entry["health"] = float(enemy_entry.get("health", 100.0)) - pet_damage
                        if float(enemy_entry["health"]) <= 0.0:
                            structures.erase(victim_id)
                            if multiplayer.multiplayer_peer != null and multiplayer.is_server():
                                structure_removed.rpc(victim_id)
                            elif multiplayer.multiplayer_peer == null:
                                structure_removed_received.emit(victim_id)
                        else:
                            structures[victim_id] = enemy_entry
                            _publish_structure(victim_id)
                    entry["rotation_y"] = atan2(
                        -(target_position_for_ability.x - position.x),
                        -(target_position_for_ability.z - position.z)
                    )
        entry["position"] = [position.x, position.y, position.z]
        structures[creature_id] = entry
        if multiplayer.multiplayer_peer != null and multiplayer.is_server():
            structure_state_changed.rpc(str(creature_id), entry.duplicate(true))
        elif multiplayer.multiplayer_peer == null:
            structure_snapshot_received.emit(str(creature_id), entry.duplicate(true))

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
    if not _is_authority():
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
    if not _is_authority() or account_id.is_empty():
        return
    if not player_positions.has(account_id):
        player_positions[account_id] = [0.0, 0.0, 0.0]
    if not player_inventories.has(account_id):
        player_inventories[account_id] = {"wood": 80, "stone": 50, "fiber": 30, "metal": 10, "meat": 5, "water": 3, "club": 1, "spear": 1, "bow": 1, "arrow": 20, "pistol": 1, "light_ammo": 30, "shotgun": 1, "shell": 12, "rifle": 1, "heavy_ammo": 30, "rpg": 1, "rocket": 3, "grenade": 3, "grenade_ammo": 3, "c4": 2, "c4_charge": 2, "pickaxe": 1, "hatchet": 1, "wood_armor": 1, "metal_armor": 1}
    if not survival_stats.has(account_id):
        survival_stats[account_id] = {"health": 100.0, "hunger": 100.0, "thirst": 100.0}

func update_player_state_server(account_id: String, position: Vector3, inventory: Dictionary) -> void:
    if not _is_authority() or account_id.is_empty():
        return
    player_positions[account_id] = [position.x, position.y, position.z]
    player_inventories[account_id] = inventory.duplicate(true)

func _terrain_surface_height(x: float, z: float) -> float:
    var scene := get_tree().current_scene
    if scene == null:
        return 0.0
    var world := scene.get_node_or_null("World")
    if world != null and world.has_method("get_terrain_height"):
        return float(world.call("get_terrain_height", x, z))
    return 0.0

func register_structure_server(structure_id: String, kind: String, position: Vector3,
        owner_account_id: String, lock_code: String = "") -> void:
    if not _is_authority() or structure_id.is_empty() or structure_id.length() > 80:
        return
    var ground_aligned_kinds := ["dinosaur", "bear", "lion", "godzilla", "baby_godzilla", "godzilla_egg", "raptor", "triceratops", "spinosaurus", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan", "foundation", "wall", "door", "chest", "campfire", "workbench", "barrel", "road", "ore_iron", "ore_crystal", "ore_sulfur", "ore_gold", "ore_coal", "resource_tree", "resource_rock"]
    if ground_aligned_kinds.has(kind):
        position.y = _terrain_surface_height(position.x, position.z)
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
    if not _is_authority() or not structures.has(structure_id):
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
    if not _is_authority():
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
    if not _is_authority():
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
    if not _is_authority():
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
    if not _is_authority():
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
    if not _is_authority() or not structures.has(structure_id):
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := "offline_player" if peer_id == 0 and multiplayer.multiplayer_peer == null else _account_for_peer(peer_id)
    if account_id.is_empty() or not player_positions.has(account_id):
        return
    var entry: Dictionary = structures[structure_id]
    if not ["dinosaur", "bear", "lion", "leviathan", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus"].has(str(entry.get("kind", ""))) or bool(entry.get("tamed", false)):
        return
    if _to_vector3(player_positions[account_id]).distance_to(_to_vector3(entry.get("position", []))) > INTERACTION_RANGE:
        return
    var food_id := str(entry.get("food_id", "meat"))
    var inventory: Dictionary = player_inventories.get(account_id, {})
    var food_count := int(inventory.get(food_id, 0))
    if food_count < 1:
        return
    inventory[food_id] = food_count - 1
    player_inventories[account_id] = inventory
    if peer_id > 0:
        inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    else:
        inventory_snapshot_received.emit(inventory.duplicate(true))
    entry["food_given"] = int(entry.get("food_given", 0)) + 1
    if int(entry["food_given"]) >= maxi(1, int(entry.get("food_required", 5))):
        entry["tamed"] = true
        entry["owner"] = account_id
    structures[structure_id] = entry
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_hatch_godzilla_egg() -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := "offline_player" if peer_id == 0 and multiplayer.multiplayer_peer == null else _account_for_peer(peer_id)
    if account_id.is_empty() or not structures.has("godzilla_egg") or not player_positions.has(account_id):
        return
    var egg: Dictionary = structures["godzilla_egg"]
    if _to_vector3(player_positions[account_id]).distance_to(_to_vector3(egg.get("position", []))) > 4.0:
        return
    var inventory: Dictionary = player_inventories.get(account_id, {})
    if int(inventory.get("meat", 0)) < 1:
        return
    inventory["meat"] = int(inventory["meat"]) - 1
    player_inventories[account_id] = inventory
    egg["hatch_progress"] = int(egg.get("hatch_progress", 0)) + 1
    if peer_id > 0:
        inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    else:
        inventory_snapshot_received.emit(inventory.duplicate(true))
    if int(egg["hatch_progress"]) >= 10:
        structures.erase("godzilla_egg")
        if peer_id > 0:
            structure_removed.rpc("godzilla_egg")
        else:
            structure_removed_received.emit("godzilla_egg")
        register_structure_server("baby_godzilla_%s" % account_id.validate_filename(), "baby_godzilla", _to_vector3(egg.get("position", [])) + Vector3(2.0, 0.0, 0.0), account_id)
        var baby_id := "baby_godzilla_%s" % account_id.validate_filename()
        structures[baby_id]["health"] = 1200.0
        structures[baby_id]["tamed"] = true
        structures[baby_id]["food_id"] = "meat"
        _publish_structure(baby_id)
    else:
        structures["godzilla_egg"] = egg
        _publish_structure("godzilla_egg")

@rpc("any_peer", "call_remote", "reliable")
func request_pet_command(structure_id: String, command: String) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := "offline_player" if peer_id == 0 and multiplayer.multiplayer_peer == null else _account_for_peer(peer_id)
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



@rpc("any_peer", "call_remote", "reliable")
func request_initial_snapshot() -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if account_id.is_empty():
        return
    send_world_snapshot(peer_id)
    inventory_snapshot.rpc_id(peer_id, player_inventories.get(account_id, {}).duplicate(true))
    survival_snapshot.rpc_id(peer_id, survival_stats.get(account_id, {}).duplicate(true))

func send_world_snapshot(peer_id: int) -> void:
    if not _is_authority() or peer_id <= 0:
        return
    for structure_id in structures.keys():
        structure_state_changed.rpc_id(peer_id, str(structure_id), structures[structure_id].duplicate(true))
    for account_id in player_positions.keys():
        player_state_changed.rpc_id(peer_id, str(account_id), _to_vector3(player_positions[account_id]))

func _account_for_peer(peer_id: int) -> String:
    if peer_id == 0 and multiplayer.multiplayer_peer == null:
        return "offline_player"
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


func _is_creature_kind(kind: String) -> bool:
    return kind in ["dinosaur", "bear", "lion", "leviathan", "godzilla", "baby_godzilla", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan"]

func _publish_structure(structure_id: String) -> void:
    if structures.has(structure_id):
        if multiplayer.multiplayer_peer != null and multiplayer.is_server():
            structure_state_changed.rpc(structure_id, structures[structure_id].duplicate(true))
        elif multiplayer.multiplayer_peer == null:
            structure_snapshot_received.emit(structure_id, structures[structure_id].duplicate(true))
        _save_world()

func reset_for_monthly_wipe() -> void:
    if not _is_authority():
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

func _notification(what: int) -> void:
    if what == NOTIFICATION_WM_CLOSE_REQUEST or what == NOTIFICATION_PREDELETE:
        if _is_authority():
            _save_world()

func save_now() -> void:
    if _is_authority():
        _save_world()

func _save_world() -> void:
    var world_absolute := ProjectSettings.globalize_path("user://world")
    var profiles_absolute := ProjectSettings.globalize_path("user://profiles")
    DirAccess.make_dir_recursive_absolute(world_absolute)
    DirAccess.make_dir_recursive_absolute(profiles_absolute)
    var world_file := FileAccess.open("user://world/world_state.json", FileAccess.WRITE)
    if world_file:
        world_file.store_string(JSON.stringify({"structures": structures, "pickups": world_pickups}))
        world_file.close()
    var profiles_file := FileAccess.open("user://profiles/profiles.json", FileAccess.WRITE)
    if profiles_file:
        profiles_file.store_string(JSON.stringify({"inventories": player_inventories, "survival": survival_stats}))
        profiles_file.close()

func _align_saved_structure_positions() -> void:
    var ground_aligned_kinds := ["dinosaur", "bear", "lion", "godzilla", "baby_godzilla", "godzilla_egg", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan", "foundation", "wall", "door", "chest", "campfire", "workbench", "barrel", "road", "ore_iron", "ore_crystal", "ore_sulfur", "ore_gold", "ore_coal", "resource_tree", "resource_rock"]
    # Starter wildlife was previously placed behind the central ridge, outside the
    # player's first view. Move only the untouched wild starter set into the visible
    # coastal valley; player-owned/tamed creatures and player buildings are preserved.
    var starter_positions := {
        "training_dinosaur": Vector2(2.0, 48.0),
        "wild_bear": Vector2(17.0, 31.0),
        "wild_lion": Vector2(-19.0, 34.0),
        "wild_raptor": Vector2(15.0, 44.0),
        "wild_triceratops": Vector2(-25.0, 43.0),
        "wild_spinosaurus": Vector2(38.0, 38.0),
        "wild_pteranodon": Vector2(-42.0, -30.0),
        "wild_stegosaurus": Vector2(-12.0, 50.0),
        "wild_brachiosaurus": Vector2(48.0, 52.0),
        "wild_ankylosaurus": Vector2(-42.0, 48.0),
        "wild_parasaurolophus": Vector2(22.0, 57.0),
        "wild_dilophosaurus": Vector2(-30.0, 58.0),
        "wild_parasaurolophus_east": Vector2(62.0, 38.0),
        "wild_dilophosaurus_north": Vector2(-55.0, 28.0),
        "wild_raptor_young": Vector2(8.0, 56.0),
        "wild_triceratops_grove": Vector2(-34.0, 54.0),
        "wild_stegosaurus_valley": Vector2(32.0, 57.0)
    }
    for structure_id in structures.keys():
        var entry: Dictionary = structures[structure_id]
        var kind := str(entry.get("kind", ""))
        if not ground_aligned_kinds.has(kind):
            continue
        var position := _to_vector3(entry.get("position", [0.0, 0.0, 0.0]))
        if starter_positions.has(str(structure_id)) and str(entry.get("owner", "wild")) == "wild" and not bool(entry.get("tamed", false)):
            var starter_xz: Vector2 = starter_positions[str(structure_id)]
            position.x = starter_xz.x
            position.z = starter_xz.y
        position.y = _terrain_surface_height(position.x, position.z)
        entry["position"] = [position.x, position.y, position.z]
        structures[structure_id] = entry

func _load_world() -> void:
    var path := "user://world/world_state.json"
    if FileAccess.file_exists(path):
        var parsed = JSON.parse_string(FileAccess.get_file_as_string(path))
        if typeof(parsed) == TYPE_DICTIONARY:
            var loaded = parsed.get("structures", {})
            if typeof(loaded) == TYPE_DICTIONARY:
                structures = loaded
                _align_saved_structure_positions()
            var loaded_pickups = parsed.get("pickups", {})
            if typeof(loaded_pickups) == TYPE_DICTIONARY:
                world_pickups = loaded_pickups
    var profiles_path := "user://profiles/profiles.json"
    if FileAccess.file_exists(profiles_path):
        var profiles = JSON.parse_string(FileAccess.get_file_as_string(profiles_path))
        if typeof(profiles) == TYPE_DICTIONARY:
            var inventories = profiles.get("inventories", {})
            if typeof(inventories) == TYPE_DICTIONARY:
                player_inventories = inventories
            var loaded_survival = profiles.get("survival", {})
            if typeof(loaded_survival) == TYPE_DICTIONARY:
                survival_stats = loaded_survival


signal survival_snapshot_received(stats: Dictionary)
signal pickup_removed_received(pickup_id: String)
signal structure_removed_received(structure_id: String)

func _tick_survival() -> void:
    for account_id in survival_stats.keys():
        var stats: Dictionary = survival_stats[account_id]
        stats["hunger"] = maxf(0.0, float(stats.get("hunger", 100.0)) - 0.12)
        stats["thirst"] = maxf(0.0, float(stats.get("thirst", 100.0)) - 0.20)
        if float(stats["hunger"]) <= 0.0 or float(stats["thirst"]) <= 0.0:
            stats["health"] = maxf(0.0, float(stats.get("health", 100.0)) - 0.8)
        survival_stats[account_id] = stats
        var peer_id := _peer_for_account(account_id)
        if peer_id > 0:
            survival_snapshot.rpc_id(peer_id, stats.duplicate(true))
        elif multiplayer.multiplayer_peer == null and account_id == "offline_player":
            survival_snapshot_received.emit(stats.duplicate(true))

func _peer_for_account(account_id: String) -> int:
    var root := get_parent()
    if root == null or not root.has_method("get_account_id"):
        return 0
    for peer_id in multiplayer.get_peers():
        if str(root.get_account_id(peer_id)) == account_id:
            return peer_id
    return 0

func register_offline_player() -> void:
    if multiplayer.multiplayer_peer != null:
        return
    register_player_server("offline_player")

@rpc("any_peer", "call_remote", "reliable")
func request_pickup(pickup_id: String) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if account_id.is_empty() or not world_pickups.has(pickup_id):
        return
    var pickup: Dictionary = world_pickups[pickup_id]
    var player_position := _to_vector3(player_positions.get(account_id, [0.0, 0.0, 0.0]))
    if player_position.distance_to(_to_vector3(pickup.get("position", [0.0, 0.0, 0.0]))) > 3.0:
        return
    var inventory: Dictionary = player_inventories.get(account_id, {})
    var item_id := str(pickup.get("item", "wood"))
    inventory[item_id] = int(inventory.get(item_id, 0)) + int(pickup.get("amount", 1))
    player_inventories[account_id] = inventory
    world_pickups.erase(pickup_id)
    inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    pickup_removed.rpc(pickup_id)

@rpc("any_peer", "call_remote", "reliable")
func request_use_consumable(item_id: String) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := "offline_player" if peer_id == 0 and multiplayer.multiplayer_peer == null else _account_for_peer(peer_id)
    if account_id.is_empty():
        return
    var inventory: Dictionary = player_inventories.get(account_id, {})
    if int(inventory.get(item_id, 0)) < 1 or not ["meat", "water", "cooked_meat"].has(item_id):
        return
    inventory[item_id] = int(inventory[item_id]) - 1
    player_inventories[account_id] = inventory
    var stats: Dictionary = survival_stats.get(account_id, {})
    if item_id == "meat":
        stats["hunger"] = minf(100.0, float(stats.get("hunger", 100.0)) + 35.0)
    elif item_id == "cooked_meat":
        stats["hunger"] = minf(100.0, float(stats.get("hunger", 100.0)) + 55.0)
        stats["health"] = minf(100.0, float(stats.get("health", 100.0)) + 8.0)
    else:
        stats["thirst"] = minf(100.0, float(stats.get("thirst", 100.0)) + 45.0)
    survival_stats[account_id] = stats
    if peer_id > 0:
        inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
        survival_snapshot.rpc_id(peer_id, stats.duplicate(true))
    else:
        inventory_snapshot_received.emit(inventory.duplicate(true))
        survival_snapshot_received.emit(stats.duplicate(true))

@rpc("any_peer", "call_remote", "reliable")
func request_craft_item(item_id: String) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := "offline_player" if peer_id == 0 and multiplayer.multiplayer_peer == null else _account_for_peer(peer_id)
    if account_id.is_empty():
        return
    var recipes := {
        "spear": {"cost": {"wood": 12, "fiber": 8}, "amount": 1},
        "arrow": {"cost": {"wood": 2, "fiber": 1}, "amount": 5},
        "pickaxe": {"cost": {"wood": 8, "stone": 12, "metal": 3}, "amount": 1},
        "hatchet": {"cost": {"wood": 10, "stone": 8, "metal": 2}, "amount": 1},
        "campfire": {"cost": {"wood": 18, "stone": 12}, "amount": 1},
        "wood_armor": {"cost": {"wood": 15, "fiber": 20}, "amount": 1},
        "metal_armor": {"cost": {"metal": 25, "fiber": 10}, "amount": 1},
        "bow": {"cost": {"wood": 18, "fiber": 14}, "amount": 1},
        "club": {"cost": {"wood": 14, "fiber": 4}, "amount": 1},
        "workbench": {"cost": {"wood": 35, "stone": 12, "fiber": 10}, "amount": 1},
        "barrel": {"cost": {"wood": 18, "metal": 2}, "amount": 1},
        "road": {"cost": {"wood": 6, "stone": 10}, "amount": 1},
        "cooked_meat": {"cost": {"meat": 2, "coal": 1}, "amount": 1},
        "steel_armor": {"cost": {"metal": 35, "gold": 2, "crystal": 2}, "amount": 1},
        "advanced_spear": {"cost": {"wood": 18, "metal": 12, "sulfur": 4}, "amount": 1},
        "repair_kit": {"cost": {"wood": 8, "stone": 10, "metal": 8}, "amount": 3}
    }
    if not recipes.has(item_id):
        return
    var recipe: Dictionary = recipes[item_id]
    var inventory: Dictionary = player_inventories.get(account_id, {})
    var costs: Dictionary = recipe["cost"]
    for resource_id in costs.keys():
        if int(inventory.get(resource_id, 0)) < int(costs[resource_id]):
            return
    for resource_id in costs.keys():
        inventory[resource_id] = int(inventory.get(resource_id, 0)) - int(costs[resource_id])
    inventory[item_id] = int(inventory.get(item_id, 0)) + int(recipe["amount"])
    player_inventories[account_id] = inventory
    if peer_id > 0:
        inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    else:
        inventory_snapshot_received.emit(inventory.duplicate(true))
    _save_world()

@rpc("any_peer", "call_remote", "reliable")
func request_place_building(kind: String, position: Vector3) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if account_id.is_empty() or not ["foundation", "wall", "door", "chest", "campfire", "workbench", "barrel", "road"].has(kind):
        return
    if not player_positions.has(account_id):
        return
    var player_position := _to_vector3(player_positions[account_id])
    if player_position.distance_to(position) > 8.0 or position.y < -2.0 or position.y > 20.0:
        return
    var build_costs := {
        "foundation": {"wood": 40, "fiber": 10},
        "wall": {"wood": 20, "fiber": 5},
        "door": {"wood": 25, "fiber": 8},
        "chest": {"wood": 30, "fiber": 10},
        "campfire": {"wood": 18, "stone": 12},
        "workbench": {"wood": 35, "stone": 12, "fiber": 10},
        "barrel": {"wood": 18, "metal": 2},
        "road": {"wood": 6, "stone": 10}
    }
    var inventory: Dictionary = player_inventories.get(account_id, {})
    var cost: Dictionary = build_costs[kind]
    for resource_id in cost.keys():
        if int(inventory.get(resource_id, 0)) < int(cost[resource_id]):
            return
    for resource_id in cost.keys():
        inventory[resource_id] = int(inventory.get(resource_id, 0)) - int(cost[resource_id])
    player_inventories[account_id] = inventory
    var structure_id := "build_%s_%d" % [account_id.validate_filename(), Time.get_ticks_msec()]
    register_structure_server(structure_id, kind, position, account_id)
    var entry: Dictionary = structures[structure_id]
    entry["health"] = 500.0
    entry["building_level"] = 1
    structures[structure_id] = entry
    if peer_id > 0:
        inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    else:
        inventory_snapshot_received.emit(inventory.duplicate(true))
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_upgrade_building(structure_id: String) -> void:
    if not _is_authority() or not structures.has(structure_id):
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if account_id.is_empty() or not player_positions.has(account_id):
        return
    var entry: Dictionary = structures[structure_id]
    if str(entry.get("owner", "")) != account_id:
        return
    var kind := str(entry.get("kind", ""))
    if not ["foundation", "wall", "door", "chest"].has(kind):
        return
    var player_position := _to_vector3(player_positions[account_id])
    var structure_position := _to_vector3(entry.get("position", [0.0, 0.0, 0.0]))
    if player_position.distance_to(structure_position) > 6.0:
        return
    var current_level := int(entry.get("building_level", 1))
    if current_level >= 3:
        return
    var upgrade_costs := {
        1: {"wood": 30, "stone": 20},
        2: {"wood": 50, "stone": 40, "metal": 10}
    }
    var cost: Dictionary = upgrade_costs[current_level]
    var inventory: Dictionary = player_inventories.get(account_id, {})
    for resource_id in cost.keys():
        if int(inventory.get(resource_id, 0)) < int(cost[resource_id]):
            return
    for resource_id in cost.keys():
        inventory[resource_id] = int(inventory.get(resource_id, 0)) - int(cost[resource_id])
    entry["building_level"] = current_level + 1
    entry["health"] = float(entry.get("health", 500.0)) + 500.0 * float(current_level)
    structures[structure_id] = entry
    player_inventories[account_id] = inventory
    inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
    _publish_structure(structure_id)

@rpc("any_peer", "call_remote", "reliable")
func request_player_ability(ability_id: String) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := "offline_player" if peer_id == 0 and multiplayer.multiplayer_peer == null else _account_for_peer(peer_id)
    if account_id.is_empty() or not player_positions.has(account_id):
        return
    var cooldowns := {"heal": 22.0, "shockwave": 14.0, "dash": 9.0}
    if not cooldowns.has(ability_id):
        return
    var now := Time.get_ticks_msec() / 1000.0
    var cooldown_key := account_id + ":" + ability_id
    if now < float(player_ability_times.get(cooldown_key, 0.0)):
        return
    var stats: Dictionary = survival_stats.get(account_id, {"health": 100.0, "hunger": 100.0, "thirst": 100.0})
    var player_position := _to_vector3(player_positions[account_id])
    if ability_id == "heal":
        if float(stats.get("health", 100.0)) >= 100.0:
            return
        stats["health"] = minf(100.0, float(stats.get("health", 100.0)) + 35.0)
    elif ability_id == "shockwave":
        var hit_count := 0
        for creature_id in structures.keys():
            var entry: Dictionary = structures[creature_id]
            var kind := str(entry.get("kind", ""))
            if not ["dinosaur", "bear", "lion", "leviathan", "godzilla", "baby_godzilla", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan"].has(kind):
                continue
            if str(entry.get("owner", "wild")) != "wild":
                continue
            var target_position := _to_vector3(entry.get("position", [0.0, 0.0, 0.0]))
            if player_position.distance_to(target_position) > 8.0:
                continue
            entry["health"] = float(entry.get("health", 100.0)) - 65.0
            if float(entry["health"]) <= 0.0:
                structures.erase(creature_id)
                if peer_id > 0:
                    structure_removed.rpc(str(creature_id))
                else:
                    structure_removed_received.emit(str(creature_id))
            else:
                structures[creature_id] = entry
                _publish_structure(str(creature_id))
            hit_count += 1
        if hit_count == 0:
            return
    elif ability_id == "dash":
        # Cooldown is server-controlled; the local controller applies the forward impulse.
        pass
    survival_stats[account_id] = stats
    player_ability_times[cooldown_key] = now + float(cooldowns[ability_id])
    if peer_id > 0:
        survival_snapshot.rpc_id(peer_id, stats.duplicate(true))
    else:
        survival_snapshot_received.emit(stats.duplicate(true))
    _save_world()

@rpc("any_peer", "call_remote", "reliable")
func request_weapon_attack(target_id: String, weapon_id: String) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := "offline_player" if peer_id == 0 and multiplayer.multiplayer_peer == null else _account_for_peer(peer_id)
    if account_id.is_empty() or not structures.has(target_id) or not player_positions.has(account_id):
        return
    var weapon_data := {
        "club": {"damage": 35.0, "range": 3.5, "ammo": ""},
        "spear": {"damage": 55.0, "range": 4.5, "ammo": ""},
        "advanced_spear": {"damage": 82.0, "range": 5.2, "ammo": ""},
        "bow": {"damage": 45.0, "range": 28.0, "ammo": "arrow"},
        "pistol": {"damage": 30.0, "range": 22.0, "ammo": "light_ammo"},
        "shotgun": {"damage": 85.0, "range": 9.0, "ammo": "shell"},
        "rifle": {"damage": 65.0, "range": 45.0, "ammo": "heavy_ammo"},
        "rpg": {"damage": 220.0, "range": 55.0, "ammo": "rocket"},
        "grenade": {"damage": 125.0, "range": 18.0, "ammo": "grenade_ammo"},
        "c4": {"damage": 400.0, "range": 5.0, "ammo": "c4_charge"},
        "pickaxe": {"damage": 28.0, "range": 3.2, "ammo": ""},
        "hatchet": {"damage": 32.0, "range": 3.2, "ammo": ""}
    }
    if not weapon_data.has(weapon_id):
        return
    var entry: Dictionary = structures[target_id]
    var target_kind := str(entry.get("kind", ""))
    var is_ore := target_kind in ["ore_iron", "ore_crystal", "ore_sulfur", "ore_gold", "ore_coal"]
    var is_tree := target_kind == "resource_tree"
    var is_rock := target_kind == "resource_rock"
    if is_ore or is_rock:
        if weapon_id != "pickaxe":
            return
    elif is_tree:
        if weapon_id != "hatchet":
            return
    elif not ["dinosaur", "bear", "lion", "leviathan", "godzilla", "baby_godzilla", "raptor", "triceratops", "spinosaurus", "pteranodon", "stegosaurus", "brachiosaurus", "ankylosaurus", "parasaurolophus", "dilophosaurus", "boss_dragon", "boss_titan", "wall", "door", "godzilla_egg"].has(target_kind):
        return
    var spec: Dictionary = weapon_data[weapon_id]
    var distance := _to_vector3(player_positions[account_id]).distance_to(_to_vector3(entry.get("position", [])))
    if distance > float(spec["range"]):
        return
    var now := Time.get_ticks_msec() / 1000.0
    var cooldown := 0.9 if weapon_id in ["rpg", "shotgun", "rifle"] else 0.55
    if now - float(action_times.get(peer_id, 0.0)) < cooldown:
        return
    var ammo_id := str(spec["ammo"])
    var inventory: Dictionary = player_inventories.get(account_id, {})
    if not ammo_id.is_empty():
        if int(inventory.get(ammo_id, 0)) < 1:
            return
        inventory[ammo_id] = int(inventory[ammo_id]) - 1
        player_inventories[account_id] = inventory
        if peer_id > 0:
            inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
        else:
            inventory_snapshot_received.emit(inventory.duplicate(true))
    action_times[peer_id] = now
    var damage := float(spec["damage"])
    if str(entry.get("kind", "")) == "godzilla" and weapon_id not in ["rpg", "rifle"]:
        damage *= 0.25
    entry["last_damage"] = damage
    entry["last_weapon"] = weapon_id
    entry["health"] = float(entry.get("health", 100.0)) - damage
    if float(entry["health"]) <= 0.0:
        if is_ore or is_tree or is_rock:
            var loot_id := "wood"
            var loot_amount := 14
            if is_tree:
                inventory["fiber"] = int(inventory.get("fiber", 0)) + 6
            elif is_rock:
                loot_id = "stone"
                loot_amount = 10
            elif target_kind == "ore_iron":
                loot_id = "metal"
                loot_amount = 5
            elif target_kind == "ore_crystal":
                loot_id = "crystal"
                loot_amount = 3
            elif target_kind == "ore_sulfur":
                loot_id = "sulfur"
                loot_amount = 4
            elif target_kind == "ore_gold":
                loot_id = "gold"
                loot_amount = 3
            elif target_kind == "ore_coal":
                loot_id = "coal"
                loot_amount = 6
            inventory[loot_id] = int(inventory.get(loot_id, 0)) + loot_amount
            player_inventories[account_id] = inventory
            if peer_id > 0:
                inventory_snapshot.rpc_id(peer_id, inventory.duplicate(true))
            else:
                inventory_snapshot_received.emit(inventory.duplicate(true))
            entry["health"] = 0.0
            entry["depleted"] = true
            entry["respawn_at"] = Time.get_unix_time_from_system() + 180.0
            structures[target_id] = entry
            _publish_structure(target_id)
        if _is_creature_kind(target_kind):
            entry["health"] = 0.0
            entry["dead"] = true
            entry["dead_at"] = Time.get_unix_time_from_system()
            entry["last_damage"] = damage
            entry["last_weapon"] = weapon_id
            structures[target_id] = entry
            _publish_structure(target_id)
        else:
            structures.erase(target_id)
            if peer_id > 0:
                structure_removed.rpc(target_id)
            else:
                structure_removed_received.emit(target_id)
    else:
        structures[target_id] = entry
        _publish_structure(target_id)

@rpc("any_peer", "call_remote", "reliable")
func request_melee_attack(target_id: String) -> void:
    if not _is_authority():
        return
    var peer_id := multiplayer.get_remote_sender_id()
    var account_id := _account_for_peer(peer_id)
    if account_id.is_empty() or not structures.has(target_id) or not player_positions.has(account_id):
        return
    var entry: Dictionary = structures[target_id]
    var target_kind := str(entry.get("kind", ""))
    if not (_is_creature_kind(target_kind) or target_kind in ["wall", "door", "godzilla_egg"]):
        return
    if bool(entry.get("dead", false)):
        return
    if _to_vector3(player_positions[account_id]).distance_to(_to_vector3(entry.get("position", []))) > 3.2:
        return
    var now := Time.get_ticks_msec() / 1000.0
    if now - float(action_times.get(peer_id, 0.0)) < 0.65:
        return
    action_times[peer_id] = now
    var damage := 25.0
    if target_kind == "godzilla":
        damage = 8.0
    elif target_kind == "godzilla_egg":
        damage = 35.0
    elif target_kind in ["bear", "dinosaur", "leviathan"]:
        damage = 40.0
    entry["last_damage"] = damage
    entry["last_weapon"] = "melee"
    entry["health"] = maxf(0.0, float(entry.get("health", 100.0)) - damage)
    if float(entry["health"]) <= 0.0 and _is_creature_kind(target_kind):
        entry["dead"] = true
        entry["dead_at"] = Time.get_unix_time_from_system()
    elif float(entry["health"]) <= 0.0:
        structures.erase(target_id)
        structure_removed.rpc(target_id)
        return
    structures[target_id] = entry
    _publish_structure(target_id)

@rpc("authority", "call_remote", "reliable")
func survival_snapshot(stats: Dictionary) -> void:
    survival_snapshot_received.emit(stats)

@rpc("authority", "call_remote", "reliable")
func pickup_removed(pickup_id: String) -> void:
    pickup_removed_received.emit(pickup_id)

@rpc("authority", "call_remote", "reliable")
func structure_removed(structure_id: String) -> void:
    structure_removed_received.emit(structure_id)
