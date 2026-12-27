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
    root.add_child(scene_instance)
    # Give the procedural island, player, lighting and UI time to initialize.
    for frame_index in 180:
        await process_frame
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
