extends SceneTree

func _initialize() -> void:
    call_deferred("_capture_preview")

func _capture_preview() -> void:
    var main_scene: PackedScene = load("res://Scenes/Main.tscn")
    if main_scene == null:
        push_error("Could not load main scene for preview.")
        quit(1)
        return
    var scene_instance := main_scene.instantiate()
    scene_instance.set_meta("preview_mode", true)
    root.add_child(scene_instance)
    # Mark the manually attached root as the active scene. Runtime scripts use
    # SceneTree.current_scene to find WorldAuthority and the world root.
    current_scene = scene_instance
    # Give the procedural island, player, lighting and UI time to initialize.
    for frame_index in 30:
        await process_frame
    var player := scene_instance.get_node_or_null("World/Players/LocalPlayer") as CharacterBody3D
    if player != null:
        # Keep the preview survivor in the open starter clearing and bypass the
        # spring-arm collision camera for a deterministic full-body screenshot.
        var world := scene_instance.get_node_or_null("World")
        if world != null and world.has_method("get_terrain_height"):
            player.global_position = Vector3(0.0, float(world.call("get_terrain_height", 0.0, 30.0)) + 0.18, 30.0)
        var camera := player.get_node_or_null("CameraPivot/SpringArm3D/Camera3D") as Camera3D
        if camera != null:
            camera.top_level = true
            camera.global_position = player.global_position + Vector3(0.0, 3.0, 7.8)
            camera.look_at(player.global_position + Vector3(0.0, 1.05, 0.0), Vector3.UP)
            camera.current = true
            for frame_index in 4:
                await process_frame
        print("PREVIEW PLAYER POSITION: ", player.global_position)
        if camera != null:
            print("PREVIEW CAMERA POSITION: ", camera.global_position, " current=", camera.current)
    var image := root.get_viewport().get_texture().get_image()
    if image.is_empty():
        push_error("Rendered preview image is empty.")
        quit(1)
        return
    var output_dir := ProjectSettings.globalize_path("res://../preview")
    DirAccess.make_dir_recursive_absolute(output_dir)
    var output_path := output_dir.path_join("survivak-current.png")
    var error := image.save_png(output_path)
    if error != OK:
        push_error("Could not save preview image: %s" % error)
        quit(1)
        return
    print("SURVIVAK_PREVIEW_SAVED: ", output_path, " ", image.get_width(), "x", image.get_height())
    quit()
