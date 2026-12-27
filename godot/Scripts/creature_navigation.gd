extends CharacterBody3D
## Навигация и плавные процедурные состояния существ. Требует NavigationRegion3D на уровне.
@export var move_speed := 3.8
@export var run_speed := 7.0
@export var acceleration := 9.0
@export var target_group := "player"
@export var detection_range := 28.0
@export var attack_range := 3.0
@export var attack_cooldown := 1.4
@export var attack_windup := 0.32
@export var attack_damage := 18.0
@export var use_run := true
@onready var agent: NavigationAgent3D = get_node_or_null("NavigationAgent3D")
var _target: Node3D
var _attack_timer := 0.0
var _attack_windup_timer := 0.0
var _state := "Idle"
var _visual: Node3D
var _target_scan_elapsed := 0.0
var _repath_elapsed := 0.0

func _ready() -> void:
    _visual = get_node_or_null("VisualRoot") as Node3D
    if agent == null:
        agent = NavigationAgent3D.new()
        agent.name = "NavigationAgent3D"
        add_child(agent)
    agent.path_desired_distance = 0.8
    agent.target_desired_distance = maxf(attack_range * 0.7, 1.2)
    agent.avoidance_enabled = true
    _setup_procedural_animation_tree()
    _find_target()

func _physics_process(delta: float) -> void:
    _attack_timer = maxf(0.0, _attack_timer - delta)
    _target_scan_elapsed += delta
    if not is_instance_valid(_target) or not _target.is_inside_tree() or _target_scan_elapsed >= 1.2:
        _find_target()
        _target_scan_elapsed = 0.0
    if not is_instance_valid(_target):
        _attack_windup_timer = 0.0
        _set_state("Idle")
        _apply_motion(Vector3.ZERO, delta)
        return
    var distance := global_position.distance_to(_target.global_position)
    if distance > detection_range:
        _attack_windup_timer = 0.0
        _target = null
        _set_state("Idle")
        _apply_motion(Vector3.ZERO, delta)
        return
    if distance <= attack_range:
        _set_state("Attack")
        _apply_motion(Vector3.ZERO, delta)
        if _attack_windup_timer > 0.0:
            _attack_windup_timer = maxf(0.0, _attack_windup_timer - delta)
            if _attack_windup_timer <= 0.0 and is_instance_valid(_target):
                var final_distance := global_position.distance_to(_target.global_position)
                if final_distance <= attack_range * 1.15:
                    if _target.has_method("receive_creature_attack"):
                        _target.call("receive_creature_attack", attack_damage)
                    elif _target.has_method("take_damage"):
                        _target.call("take_damage", attack_damage)
        elif _attack_timer <= 0.0:
            _attack_timer = attack_cooldown
            _attack_windup_timer = maxf(0.12, attack_windup)
        return
    else:
        _attack_windup_timer = 0.0
    _repath_elapsed += delta
    if _repath_elapsed >= 0.35:
        agent.target_position = _target.global_position
        _repath_elapsed = 0.0
    var next_point := agent.get_next_path_position()
    var direction := next_point - global_position
    direction.y = 0.0
    direction = direction.normalized()
    var speed := run_speed if use_run and distance > 10.0 else move_speed
    _set_state("Run" if speed == run_speed else "Walk")
    if direction.length_squared() > 0.001:
        var desired_yaw := atan2(-direction.x, -direction.z)
        rotation.y = lerp_angle(rotation.y, desired_yaw, minf(delta * 5.0, 1.0))
    _apply_motion(direction * speed, delta)

func _apply_motion(horizontal: Vector3, delta: float) -> void:
    var gravity := float(ProjectSettings.get_setting("physics/3d/default_gravity"))
    if not is_on_floor():
        velocity.y -= gravity * delta
    else:
        velocity.y = 0.0
    velocity.x = move_toward(velocity.x, horizontal.x, acceleration * delta)
    velocity.z = move_toward(velocity.z, horizontal.z, acceleration * delta)
    move_and_slide()
    if _visual != null:
        var bob := 0.025 if _state == "Walk" else (0.055 if _state == "Run" else 0.0)
        _visual.position.y = lerpf(_visual.position.y, bob, minf(delta * 7.0, 1.0))

func _find_target() -> void:
    var nearest := detection_range * detection_range
    _target = null
    for candidate in get_tree().get_nodes_in_group(target_group):
        if candidate is Node3D and candidate.is_inside_tree():
            var d := global_position.distance_squared_to(candidate.global_position)
            if d <= nearest:
                nearest = d
                _target = candidate
    _repath_elapsed = 0.35

func _set_state(next_state: String) -> void:
    if _state == next_state:
        return
    _state = next_state
    if _visual != null and _visual.has_method("set_creature_state"):
        _visual.call("set_creature_state", next_state)
    var tree := get_node_or_null("AnimationTree") as AnimationTree
    if tree != null and tree.active:
        var playback := tree.get("parameters/playback") as AnimationNodeStateMachinePlayback
        if playback != null:
            playback.travel(next_state)
    elif _visual != null:
        var target_scale := Vector3.ONE * (1.025 if next_state == "Attack" else 1.0)
        var tween := create_tween()
        tween.tween_property(_visual, "scale", target_scale, 0.18)

func _setup_procedural_animation_tree() -> void:
    if get_node_or_null("AnimationTree") != null or get_node_or_null("AnimationPlayer") != null:
        return
    var player := AnimationPlayer.new()
    player.name = "AnimationPlayer"
    add_child(player)
    var state_machine := AnimationNodeStateMachine.new()
    for state_name in ["Idle", "Walk", "Run", "Attack", "Hit", "Death"]:
        var animation := Animation.new()
        animation.resource_name = state_name
        animation.length = 1.0
        animation.loop_mode = Animation.LOOP_LINEAR if state_name in ["Idle", "Walk", "Run"] else Animation.LOOP_NONE
        if _visual != null:
            var track := animation.add_track(Animation.TYPE_VALUE)
            animation.track_set_path(track, NodePath("VisualRoot:position"))
            animation.track_insert_key(track, 0.0, _visual.position)
            var end_position := _visual.position
            if state_name == "Walk":
                end_position.y += 0.045
            elif state_name == "Run":
                end_position.y += 0.09
            elif state_name == "Attack":
                end_position.z -= 0.18
            elif state_name == "Hit":
                end_position.x += 0.12
            animation.track_insert_key(track, 0.5, end_position)
            animation.track_insert_key(track, 1.0, _visual.position)
        var animation_name: String = state_name
        player.add_animation(animation_name, animation)
        var node := AnimationNodeAnimation.new()
        node.animation = animation_name
        state_machine.add_node(state_name, node)
    var states := ["Idle", "Walk", "Run", "Attack", "Hit", "Death"]
    for source in states:
        for destination in states:
            if source != destination:
                var transition := AnimationNodeStateMachineTransition.new()
                transition.xfade_time = 0.18
                state_machine.add_transition(source, destination, transition)
    var tree := AnimationTree.new()
    tree.name = "AnimationTree"
    tree.anim_player = NodePath("../AnimationPlayer")
    tree.tree_root = state_machine
    add_child(tree)
    tree.active = true
    var playback := tree.get("parameters/playback") as AnimationNodeStateMachinePlayback
    if playback != null:
        playback.start("Idle")
