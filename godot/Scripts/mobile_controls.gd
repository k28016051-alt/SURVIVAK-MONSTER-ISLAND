extends Control
## Простое сенсорное управление: виртуальный джойстик, камера и кнопки.
signal jump_pressed
signal attack_pressed
signal interact_pressed
signal build_pressed
signal craft_pressed
signal inventory_pressed

var movement := Vector2.ZERO
var look_delta := Vector2.ZERO
var _joystick_finger := -1
var _look_finger := -1
var _look_last := Vector2.ZERO
var _jump_fingers: Array[int] = []
var _attack_fingers: Array[int] = []
var _interact_fingers: Array[int] = []
var _build_fingers: Array[int] = []
var _craft_fingers: Array[int] = []
var _inventory_fingers: Array[int] = []
var _screen_size := Vector2(1280, 720)
var _button_radius := 48.0
var _joystick_radius := 80.0
const DEAD_ZONE := 12.0
const CAMERA_DRAG_MIN_X_RATIO := 0.52

func _ready() -> void:
    _update_layout()
    get_viewport().size_changed.connect(_on_size_changed)

func _on_size_changed() -> void:
    _update_layout()
    queue_redraw()

func _update_layout() -> void:
    _screen_size = get_viewport().get_visible_rect().size
    _button_radius = clampf(_screen_size.y * 0.09, 34.0, 49.0)
    _joystick_radius = clampf(_screen_size.y * 0.12, 50.0, 88.0)

func _joystick_center() -> Vector2:
    return Vector2(minf(150.0, _screen_size.x * 0.2), _screen_size.y - maxf(82.0, _screen_size.y * 0.19))

func _button_centers() -> Array[Vector2]:
    var radius := _button_radius
    var row_gap := minf(radius * 1.72, _screen_size.y * 0.23)
    var bottom := radius * 1.38
    var right_x := _screen_size.x - radius * 1.5
    var left_x := _screen_size.x - radius * 4.1
    var bottom_y := _screen_size.y - bottom
    var centers: Array[Vector2] = [
        Vector2(right_x, bottom_y),
        Vector2(left_x, bottom_y),
        Vector2(right_x, bottom_y - row_gap),
        Vector2(left_x, bottom_y - row_gap),
        Vector2(right_x, bottom_y - row_gap * 2.0),
        Vector2(left_x, bottom_y - row_gap * 2.0)
    ]
    return centers

func consume_look_delta() -> Vector2:
    var result := look_delta
    look_delta = Vector2.ZERO
    return result

func _input(event: InputEvent) -> void:
    if event is InputEventScreenTouch:
        _handle_touch(event.index, event.position, event.pressed)
    elif event is InputEventScreenDrag:
        _handle_drag(event.index, event.position)

func _handle_touch(index: int, pos: Vector2, pressed: bool) -> void:
    var joy_center := _joystick_center()
    if pressed:
        if pos.distance_to(joy_center) <= _joystick_radius * 1.65 and _joystick_finger == -1:
            _joystick_finger = index
            _update_joystick(pos, joy_center)
            get_viewport().set_input_as_handled()
            return
        if pos.x > _screen_size.x * CAMERA_DRAG_MIN_X_RATIO:
            if _inside_button(pos, 0):
                _jump_fingers.append(index)
                jump_pressed.emit()
            elif _inside_button(pos, 1):
                _attack_fingers.append(index)
                attack_pressed.emit()
            elif _inside_button(pos, 2):
                _interact_fingers.append(index)
                interact_pressed.emit()
            elif _inside_button(pos, 3):
                _build_fingers.append(index)
                build_pressed.emit()
            elif _inside_button(pos, 4):
                _craft_fingers.append(index)
                craft_pressed.emit()
            elif _inside_button(pos, 5):
                _inventory_fingers.append(index)
                inventory_pressed.emit()
            elif _look_finger == -1:
                # Второй палец может вращать камеру, пока первый удерживает джойстик.
                _look_finger = index
                _look_last = pos
            get_viewport().set_input_as_handled()
    else:
        if index == _joystick_finger:
            _joystick_finger = -1
            movement = Vector2.ZERO
            queue_redraw()
        if index == _look_finger:
            _look_finger = -1
        _jump_fingers.erase(index)
        _attack_fingers.erase(index)
        _interact_fingers.erase(index)
        _build_fingers.erase(index)
        _craft_fingers.erase(index)
        _inventory_fingers.erase(index)

func _handle_drag(index: int, pos: Vector2) -> void:
    if index == _joystick_finger:
        _update_joystick(pos, _joystick_center())
        get_viewport().set_input_as_handled()
    elif index == _look_finger:
        var drag_delta := pos - _look_last
        # Не теряем управление камерой при одновременном удержании джойстика.
        look_delta += drag_delta.limit_length(90.0)
        _look_last = pos
        get_viewport().set_input_as_handled()

func _update_joystick(pos: Vector2, center: Vector2) -> void:
    var offset := (pos - center).limit_length(_joystick_radius)
    movement = Vector2(offset.x, offset.y) / _joystick_radius
    if offset.length() < DEAD_ZONE:
        movement = Vector2.ZERO
    queue_redraw()

func _inside_button(pos: Vector2, which: int) -> bool:
    return pos.distance_to(_button_centers()[which]) <= _button_radius * 1.2

func _draw() -> void:
    if not OS.has_feature("mobile") and not DisplayServer.is_touchscreen_available():
        return
    var joy_center := _joystick_center()
    draw_circle(joy_center, _joystick_radius, Color(0.025, 0.055, 0.065, 0.42))
    draw_arc(joy_center, _joystick_radius, 0.0, TAU, 48, Color(0.34, 0.86, 0.67, 0.72), 2.5)
    draw_circle(joy_center + movement * _joystick_radius, _joystick_radius * 0.38, Color(0.53, 0.91, 0.75, 0.62))
    var centers := _button_centers()
    var captions := ["ПРЫЖОК", "УДАР", "ЕДА", "СТРОЙКА", "КРАФТ", "СУМКА"]
    for index in centers.size():
        _draw_button(centers[index], captions[index], index)

func _draw_button(center: Vector2, caption: String, index: int) -> void:
    var radius := _button_radius
    var accent := Color(0.34, 0.86, 0.67, 0.88) if index == 0 else Color(0.79, 0.87, 0.87, 0.65)
    draw_circle(center, radius, Color(0.025, 0.055, 0.065, 0.66))
    draw_arc(center, radius, 0.0, TAU, 40, accent, 2.5)
    draw_string(ThemeDB.fallback_font, center + Vector2(-radius, 4.0), caption, HORIZONTAL_ALIGNMENT_CENTER, radius * 2.0, 10, Color(0.95, 0.98, 0.96))
