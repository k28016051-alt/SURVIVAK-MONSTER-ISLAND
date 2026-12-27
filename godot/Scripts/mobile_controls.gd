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
const JOYSTICK_RADIUS := 88.0
const DEAD_ZONE := 12.0
const CAMERA_DRAG_MIN_X_RATIO := 0.52

func _ready() -> void:
    _screen_size = get_viewport().get_visible_rect().size
    get_viewport().size_changed.connect(_on_size_changed)

func _on_size_changed() -> void:
    _screen_size = get_viewport().get_visible_rect().size
    queue_redraw()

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
    var joy_center := Vector2(150.0, _screen_size.y - 155.0)
    if pressed:
        if pos.distance_to(joy_center) <= JOYSTICK_RADIUS * 1.65 and _joystick_finger == -1:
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
        _update_joystick(pos, Vector2(150.0, _screen_size.y - 155.0))
        get_viewport().set_input_as_handled()
    elif index == _look_finger:
        var drag_delta := pos - _look_last
        # Не теряем управление камерой при одновременном удержании джойстика.
        look_delta += drag_delta.limit_length(90.0)
        _look_last = pos
        get_viewport().set_input_as_handled()

func _update_joystick(pos: Vector2, center: Vector2) -> void:
    var offset := (pos - center).limit_length(JOYSTICK_RADIUS)
    movement = Vector2(offset.x, offset.y) / JOYSTICK_RADIUS
    if offset.length() < DEAD_ZONE:
        movement = Vector2.ZERO
    queue_redraw()

func _inside_button(pos: Vector2, which: int) -> bool:
    var centers := [
        Vector2(_screen_size.x - 112.0, _screen_size.y - 178.0),
        Vector2(_screen_size.x - 235.0, _screen_size.y - 118.0),
        Vector2(_screen_size.x - 112.0, _screen_size.y - 305.0),
        Vector2(_screen_size.x - 245.0, _screen_size.y - 285.0),
        Vector2(_screen_size.x - 112.0, _screen_size.y - 430.0),
        Vector2(_screen_size.x - 245.0, _screen_size.y - 430.0)
    ]
    return pos.distance_to(centers[which]) <= 55.0

func _draw() -> void:
    if not OS.has_feature("mobile") and not DisplayServer.is_touchscreen_available():
        return
    var joy_center := Vector2(150.0, _screen_size.y - 155.0)
    draw_circle(joy_center, JOYSTICK_RADIUS, Color(0.08, 0.10, 0.13, 0.28))
    draw_arc(joy_center, JOYSTICK_RADIUS, 0.0, TAU, 48, Color(0.8, 0.85, 0.9, 0.55), 3.0)
    draw_circle(joy_center + movement * JOYSTICK_RADIUS, 32.0, Color(0.75, 0.82, 0.9, 0.55))
    _draw_button(Vector2(_screen_size.x - 112.0, _screen_size.y - 178.0), "ПРЫЖОК")
    _draw_button(Vector2(_screen_size.x - 235.0, _screen_size.y - 118.0), "УДАР")
    _draw_button(Vector2(_screen_size.x - 112.0, _screen_size.y - 305.0), "ЕДА/ВОДА")
    _draw_button(Vector2(_screen_size.x - 245.0, _screen_size.y - 285.0), "СТРОИТЬ")
    _draw_button(Vector2(_screen_size.x - 112.0, _screen_size.y - 430.0), "КРАФТ")
    _draw_button(Vector2(_screen_size.x - 245.0, _screen_size.y - 430.0), "СУМКА")

func _draw_button(center: Vector2, caption: String) -> void:
    draw_circle(center, 49.0, Color(0.12, 0.15, 0.19, 0.38))
    draw_arc(center, 49.0, 0.0, TAU, 40, Color(0.85, 0.9, 0.95, 0.65), 3.0)
    draw_string(ThemeDB.fallback_font, center + Vector2(-34.0, 5.0), caption, HORIZONTAL_ALIGNMENT_CENTER, 68.0, 12, Color.WHITE)
