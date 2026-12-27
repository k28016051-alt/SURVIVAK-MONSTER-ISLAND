extends Node3D

const SurfaceMaterials = preload("res://Scripts/surface_materials.gd")
const RockVisuals = preload("res://Scripts/rock_visuals.gd")
## Мобильный процедурный остров: холмы, берег, джунгли, скалы, пещерный вход и мелководный риф.
@export var island_radius := 92.0
@export var hill_count := 24
@export var tree_count := 88
@export var rock_count := 52
@export var rock_scatter_count := 220
@export var coastal_boulder_count := 64
@export var grass_instance_count := 1200
var _rng := RandomNumberGenerator.new()
var _foliage_shader: Shader
var _bark_shader: Shader

func _ready() -> void:
    _rng.seed = 734921
    # CI screenshot mode keeps the same terrain/materials/player but trims distant props
    # so software rendering can finish quickly. Android gameplay keeps full density.
    var preview_mode: bool = bool(get_parent().get_parent().get_meta("preview_mode", false)) if get_parent().get_parent() != null else false
    if preview_mode:
        tree_count = 34
        rock_count = 24
        rock_scatter_count = 80
        coastal_boulder_count = 28
        grass_instance_count = 360
        hill_count = 16
    _create_ocean()
    _create_terrain()
    _create_beach()
    _create_river_lake_and_waterfall()
    _create_hills()
    _create_trees()
    _create_understory()
    _create_jungle_details()
    _create_fern_clusters()
    _create_fallen_logs()
    _create_grass()
    _create_palms()
    _create_rocks()
    _create_ore_deposits()
    _create_rock_scatter()
    _create_coastal_boulders()
    _create_ground_detail_pass()
    _create_cave_entrance()
    _create_underwater_reef()
    _create_imported_asset_pass()
    _create_expansion_biomes()
    _start_world_audio()
    _create_survivor_road()
    _create_starter_camp()
    print("SURVIVAK WORLD READY: terrain, ocean, forest, rocks, ore, reef, road and starter camp created.")

func _terrain_height(x: float, z: float) -> float:
    var distance := Vector2(x, z).length()
    # Берег опускается к воде, а не обрывается плоским краем сетки.
    var island_falloff := clampf(1.0 - distance / 96.0, 0.0, 1.0)
    var broad_hills := sin(x * 0.035) * 1.8 + cos(z * 0.041) * 1.6
    var warped_x := x + sin(z * 0.055) * 4.0
    var warped_z := z + cos(x * 0.052) * 4.0
    var ridge_wave: float = absf(sin((warped_x + warped_z) * 0.072) * cos((warped_x - warped_z) * 0.058))
    var sharp_ridges := pow(1.0 - ridge_wave, 3.0) * 1.9
    var fine_detail := sin(x * 0.19 + cos(z * 0.12)) * 0.28 + cos(z * 0.17 - sin(x * 0.10)) * 0.24
    var central_peak := 6.5 * exp(-distance * distance / 1450.0)
    var outer_ridges := sharp_ridges * smoothstep(18.0, 72.0, distance)
    return maxf(0.0, island_falloff * (1.7 + broad_hills + outer_ridges + fine_detail + central_peak))

func get_terrain_height(x: float, z: float) -> float:
    return _terrain_height(x, z)

func _create_terrain() -> void:
    # Полноценная треугольная 3D-поверхность острова с физической коллизией.
    var surface := SurfaceTool.new()
    surface.begin(Mesh.PRIMITIVE_TRIANGLES)
    var cells := 160
    var extent := 102.0
    var step := extent * 2.0 / float(cells)
    for z_index in cells:
        for x_index in cells:
            var x0 := -extent + float(x_index) * step
            var x1 := x0 + step
            var z0 := -extent + float(z_index) * step
            var z1 := z0 + step
            var a := Vector3(x0, _terrain_height(x0, z0), z0)
            var b := Vector3(x1, _terrain_height(x1, z0), z0)
            var c := Vector3(x0, _terrain_height(x0, z1), z1)
            var d := Vector3(x1, _terrain_height(x1, z1), z1)
            surface.set_uv(Vector2(float(x_index) / cells, float(z_index) / cells))
            # Counter-clockwise winding viewed from above; the previous order
            # pointed normals downward and back-face culling hid the entire island.
            surface.add_vertex(a)
            surface.set_uv(Vector2(float(x_index) / cells, float(z_index + 1) / cells))
            surface.add_vertex(b)
            surface.set_uv(Vector2(float(x_index + 1) / cells, float(z_index) / cells))
            surface.add_vertex(c)
            surface.set_uv(Vector2(float(x_index + 1) / cells, float(z_index) / cells))
            surface.add_vertex(c)
            surface.set_uv(Vector2(float(x_index) / cells, float(z_index + 1) / cells))
            surface.add_vertex(b)
            surface.set_uv(Vector2(float(x_index + 1) / cells, float(z_index + 1) / cells))
            surface.add_vertex(d)
    # Объединяем совпадающие вершины перед расчётом нормалей: рельеф становится гладким,
    # а индексированная сетка занимает меньше памяти на мобильных устройствах.
    surface.index()
    surface.generate_normals()
    var terrain_mesh := surface.commit()
    var terrain_shader := Shader.new()
    terrain_shader.code = """
shader_type spatial;
render_mode world_vertex_coords, diffuse_burley, specular_schlick_ggx;
varying vec2 terrain_position;
varying float terrain_height;
float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}
float noise2(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
               mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x), f.y);
}
float fbm(vec2 p) {
    float value = 0.0;
    float amplitude = 0.5;
    for (int i = 0; i < 5; i++) {
        value += noise2(p) * amplitude;
        p *= 2.11;
        amplitude *= 0.48;
    }
    return value;
}
void vertex() {
    terrain_position = VERTEX.xz;
    terrain_height = VERTEX.y;
}
void fragment() {
    float broad = fbm(terrain_position * 0.024);
    float detail = fbm(terrain_position * 0.27);
    float micro = noise2(terrain_position * 2.35);
    float grain = noise2(terrain_position * 7.2);
    float fine_grain = noise2(terrain_position * 18.0);
    float strata = sin(terrain_position.x * 0.34 + terrain_position.y * 0.21 + broad * 5.0) * 0.5 + 0.5;
    float rock_layers = sin(terrain_position.x * 0.19 + terrain_position.y * 0.31 + detail * 8.0) * 0.5 + 0.5;
    float moss_noise = fbm(terrain_position * 0.82 + vec2(31.0, 13.0));
    float pebble_noise = noise2(terrain_position * 11.5);
    float slope = 1.0 - clamp(NORMAL.y, 0.0, 1.0);
    float elevation = smoothstep(1.7, 9.2, terrain_height);
    float rock_mask = smoothstep(0.24, 0.62, slope + broad * 0.22);
    float grass_mask = smoothstep(0.20, 0.72, detail + broad * 0.20);
    vec3 deep_grass = vec3(0.025, 0.082, 0.028);
    vec3 sun_grass = vec3(0.19, 0.31, 0.085);
    vec3 dry_grass = vec3(0.29, 0.30, 0.12);
    vec3 stone_dark = vec3(0.105, 0.125, 0.13);
    vec3 stone_light = vec3(0.39, 0.40, 0.37);
    vec3 sand_dark = vec3(0.40, 0.31, 0.19);
    vec3 sand_light = vec3(0.68, 0.56, 0.36);
    vec3 grass = mix(deep_grass, sun_grass, grass_mask);
    grass = mix(grass, dry_grass, elevation * 0.34);
    float moss_breakup = smoothstep(0.34, 0.72, fbm(terrain_position * 0.63 + vec2(17.0, 9.0)));
    grass = mix(grass * 0.78, grass * 1.12, moss_breakup);
    vec3 stone = mix(stone_dark, stone_light, fbm(terrain_position * 0.42));
    stone *= mix(0.82, 1.12, strata);
    float sediment_bands = smoothstep(0.42, 0.68, rock_layers) * (1.0 - smoothstep(0.72, 0.91, rock_layers));
    stone = mix(stone, stone * vec3(0.72, 0.76, 0.73), sediment_bands * rock_mask * 0.30);
    stone = mix(stone, stone * vec3(0.72, 0.80, 0.78), smoothstep(0.52, 0.88, fine_grain) * 0.28);
    float moss_mask = smoothstep(0.52, 0.76, moss_noise) * (1.0 - smoothstep(0.48, 0.82, slope));
    stone = mix(stone, stone * vec3(0.43, 0.67, 0.34), moss_mask * 0.34);
    stone *= mix(0.94, 1.055, pebble_noise);
    vec3 ground = mix(grass, stone, rock_mask);
    float beach_mask = 1.0 - smoothstep(0.18, 1.35, terrain_height);
    vec3 sand = mix(sand_dark, sand_light, fbm(terrain_position * 0.31));
    float wet_sand = (1.0 - smoothstep(0.08, 0.85, terrain_height)) * (1.0 - smoothstep(0.0, 0.42, terrain_height));
    sand = mix(sand, sand * vec3(0.62, 0.68, 0.70), wet_sand * 0.68);
    ground = mix(ground, sand, beach_mask);
    float color_grain = mix(0.88, 1.10, micro) * mix(0.95, 1.045, grain) * mix(0.97, 1.03, fine_grain);
    ALBEDO = ground * color_grain;
    ROUGHNESS = mix(0.72, 0.99, micro);
    SPECULAR = mix(0.18, 0.34, wet_sand);
}
"""
    var terrain_material := ShaderMaterial.new()
    terrain_material.shader = terrain_shader
    terrain_mesh.surface_set_material(0, terrain_material)
    var terrain_body := StaticBody3D.new()
    terrain_body.name = "IslandTerrainCollision"
    var terrain_visual := MeshInstance3D.new()
    terrain_visual.name = "IslandTerrain"
    terrain_visual.mesh = terrain_mesh
    terrain_body.add_child(terrain_visual)
    var terrain_collision := CollisionShape3D.new()
    terrain_collision.shape = terrain_mesh.create_trimesh_shape()
    terrain_body.add_child(terrain_collision)
    add_child(terrain_body)

func _create_ocean() -> void:
    var water := MeshInstance3D.new()
    var mesh := PlaneMesh.new()
    mesh.size = Vector2(620, 620)
    mesh.subdivide_width = 64
    mesh.subdivide_depth = 64
    water.mesh = mesh
    water.position.y = -4.2
    var water_shader := Shader.new()
    water_shader.code = """
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, diffuse_burley, specular_schlick_ggx;
uniform vec4 deep_color : source_color = vec4(0.012, 0.105, 0.17, 0.94);
uniform vec4 shallow_color : source_color = vec4(0.035, 0.29, 0.34, 0.88);
varying vec3 world_position;
void vertex() {
    vec3 p = VERTEX;
    float wave_a = sin((p.x + TIME * 1.28) * 0.095) * 0.13;
    float wave_b = cos((p.z - TIME * 0.94) * 0.12) * 0.095;
    float wave_c = sin((p.x + p.z + TIME * 0.68) * 0.22) * 0.052;
    float slope_x = cos((p.x + TIME * 1.28) * 0.095) * 0.01235
        + cos((p.x + p.z + TIME * 0.68) * 0.22) * 0.01144;
    float slope_z = -sin((p.z - TIME * 0.94) * 0.12) * 0.0114
        + cos((p.x + p.z + TIME * 0.68) * 0.22) * 0.01144;
    VERTEX.y += wave_a + wave_b + wave_c;
    NORMAL = normalize(vec3(-slope_x, 1.0, -slope_z));
    world_position = VERTEX;
}
void fragment() {
    float bands = sin(world_position.x * 0.14 + world_position.z * 0.095 + TIME * 0.7) * 0.5 + 0.5;
    float radial_distance = length(world_position.xz);
    float distance_tint = smoothstep(0.0, 100.0, radial_distance);
    vec3 water_color = mix(shallow_color.rgb, deep_color.rgb, distance_tint);
    water_color += vec3(0.025, 0.052, 0.058) * bands * 0.26;
    float shore_foam = 1.0 - smoothstep(0.35, 2.4, abs(radial_distance - 93.0 + sin(TIME * 0.7 + radial_distance * 0.18) * 0.65));
    float foam_noise_a = sin(world_position.x * 0.31 + TIME * 1.4) * cos(world_position.z * 0.27 - TIME) * 0.5 + 0.5;
    float foam_noise_b = sin(world_position.x * 0.73 - TIME * 0.8) * cos(world_position.z * 0.61 + TIME * 0.9) * 0.5 + 0.5;
    float foam_pattern = foam_noise_a * 0.68 + foam_noise_b * 0.32;
    float foam = shore_foam * smoothstep(0.30, 0.76, foam_pattern);
    float caustic_a = sin(world_position.x * 0.31 + sin(world_position.z * 0.18 + TIME * 0.55) * 2.0 + TIME * 0.42);
    float caustic_b = cos(world_position.z * 0.27 - sin(world_position.x * 0.16 - TIME * 0.48) * 2.2);
    float caustics = pow(max(0.0, 0.5 + 0.25 * (caustic_a + caustic_b)), 7.0) * (1.0 - distance_tint) * 0.22;
    water_color += vec3(0.10, 0.22, 0.19) * caustics;
    water_color = mix(water_color, vec3(0.72, 0.86, 0.82), foam * 0.70);
    float fresnel = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 3.4);
    float ripple_glint = pow(max(0.0, sin(world_position.x * 0.42 + world_position.z * 0.31 + TIME * 1.7)), 12.0);
    ALBEDO = water_color + fresnel * vec3(0.10, 0.16, 0.18) + ripple_glint * vec3(0.12, 0.20, 0.21) * (1.0 - fresnel);
    ROUGHNESS = mix(0.10, 0.24, foam);
    METALLIC = 0.035;
    SPECULAR = 0.90;
    ALPHA = mix(0.82, 0.96, fresnel);
}
"""
    var water_material := ShaderMaterial.new()
    water_material.shader = water_shader
    water.material_override = water_material
    add_child(water)

func _create_river_lake_and_waterfall() -> void:
    # A real low-poly river ribbon follows the island height and reaches the ocean.
    var river_points := [
        Vector2(5.0, -68.0),
        Vector2(10.0, -48.0),
        Vector2(19.0, -27.0),
        Vector2(14.0, -8.0),
        Vector2(21.0, 17.0),
        Vector2(12.0, 36.0),
        Vector2(8.0, 58.0),
    ]
    var river_surface := SurfaceTool.new()
    river_surface.begin(Mesh.PRIMITIVE_TRIANGLES)
    for i in river_points.size() - 1:
        var start: Vector2 = river_points[i]
        var finish: Vector2 = river_points[i + 1]
        var forward := (finish - start).normalized()
        var right := Vector2(-forward.y, forward.x)
        var width := 2.1 if i < 3 else 2.8
        var y0 := maxf(0.22, _terrain_height(start.x, start.y) + 0.08)
        var y1 := maxf(0.22, _terrain_height(finish.x, finish.y) + 0.08)
        var a := Vector3(start.x - right.x * width, y0, start.y - right.y * width)
        var b := Vector3(start.x + right.x * width, y0, start.y + right.y * width)
        var c := Vector3(finish.x - right.x * width, y1, finish.y - right.y * width)
        var d := Vector3(finish.x + right.x * width, y1, finish.y + right.y * width)
        river_surface.add_vertex(a)
        river_surface.add_vertex(c)
        river_surface.add_vertex(b)
        river_surface.add_vertex(b)
        river_surface.add_vertex(c)
        river_surface.add_vertex(d)
    river_surface.generate_normals()
    var river := MeshInstance3D.new()
    river.name = "MountainRiver"
    river.mesh = river_surface.commit()
    var river_material := StandardMaterial3D.new()
    river_material.albedo_color = Color(0.055, 0.38, 0.46, 0.94)
    river_material.roughness = 0.18
    river_material.metallic = 0.08
    river_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    river.material_override = river_material
    add_child(river)

    var lake := MeshInstance3D.new()
    lake.name = "MountainLake"
    var lake_mesh := CylinderMesh.new()
    lake_mesh.top_radius = 11.0
    lake_mesh.bottom_radius = 12.0
    lake_mesh.height = 0.10
    lake_mesh.radial_segments = 32
    lake.mesh = lake_mesh
    lake.position = Vector3(15.0, maxf(0.55, _terrain_height(15.0, -27.0) + 0.12), -27.0)
    lake.material_override = river_material
    add_child(lake)

    var fall_root := Node3D.new()
    fall_root.name = "MountainWaterfall"
    fall_root.position = Vector3(12.0, maxf(2.0, _terrain_height(12.0, -20.0) + 1.2), -20.0)
    add_child(fall_root)
    var fall := MeshInstance3D.new()
    var fall_mesh := BoxMesh.new()
    fall_mesh.size = Vector3(5.2, 4.8, 0.24)
    fall.mesh = fall_mesh
    fall.material_override = river_material
    fall_root.add_child(fall)
    for foam_index in 5:
        var foam := MeshInstance3D.new()
        var foam_mesh := SphereMesh.new()
        foam_mesh.radius = 0.45
        foam_mesh.height = 0.18
        foam_mesh.radial_segments = 8
        foam_mesh.rings = 4
        foam.mesh = foam_mesh
        foam.position = Vector3((float(foam_index) - 2.0) * 0.82, -2.42, -0.05)
        foam.scale = Vector3(1.5, 0.28, 0.7)
        var foam_material := StandardMaterial3D.new()
        foam_material.albedo_color = Color(0.78, 0.90, 0.86, 0.90)
        foam_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
        foam_material.roughness = 0.35
        foam.material_override = foam_material
        fall_root.add_child(foam)

func _create_beach() -> void:
    var beach := MeshInstance3D.new()
    var ring := TorusMesh.new()
    ring.inner_radius = 87.0
    ring.outer_radius = 95.0
    ring.rings = 8
    ring.ring_segments = 48
    beach.mesh = ring
    beach.position.y = 0.025
    beach.material_override = _material(Color(0.72, 0.61, 0.39))
    add_child(beach)
    # Несколько отдельных песчаных отмелей делают берег менее ровным.
    for i in 7:
        var patch := MeshInstance3D.new()
        var patch_mesh := SphereMesh.new()
        patch_mesh.radial_segments = 8
        patch_mesh.rings = 4
        patch.mesh = patch_mesh
        var angle := TAU * float(i) / 7.0
        patch.position = Vector3(cos(angle) * 91.0, 0.035, sin(angle) * 91.0)
        patch.scale = Vector3(8.0, 0.025, 5.0)
        patch.rotation.y = angle
        patch.material_override = _material(Color(0.76, 0.67, 0.46))
        add_child(patch)

func _create_hills() -> void:
    # Скальные холмы собираются из фасеточных валунов, а не гладких сфер.
    for i in hill_count:
        var hill := MeshInstance3D.new()
        var radius := _rng.randf_range(2.8, 5.2)
        var height := radius * _rng.randf_range(0.85, 1.25)
        hill.mesh = RockVisuals.create_rock_mesh(radius, height, i + 401)
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(25.0, island_radius * 0.66)
        var hx := cos(angle) * distance
        var hz := sin(angle) * distance
        hill.position = Vector3(hx, _terrain_height(hx, hz) + height * 0.22, hz)
        hill.scale = Vector3(_rng.randf_range(0.9, 1.25), _rng.randf_range(0.8, 1.08), _rng.randf_range(0.9, 1.25))
        hill.rotation.y = _rng.randf_range(0.0, TAU)
        hill.material_override = RockVisuals.make_rock_material(Color(0.24, _rng.randf_range(0.29, 0.36), 0.31))
        add_child(hill)
        # Тонкие уступы и осыпь у основания скал.
        for ledge_index in 3:
            var ledge := MeshInstance3D.new()
            var ledge_radius := radius * (0.72 - float(ledge_index) * 0.13)
            ledge.mesh = RockVisuals.create_rock_mesh(ledge_radius, radius * 0.20, i * 13 + ledge_index + 701)
            ledge.position = Vector3(hx + _rng.randf_range(-radius * 0.24, radius * 0.24), _terrain_height(hx, hz) + radius * (0.18 + float(ledge_index) * 0.12), hz + _rng.randf_range(-radius * 0.24, radius * 0.24))
            ledge.rotation.y = _rng.randf_range(0.0, TAU)
            ledge.material_override = RockVisuals.make_rock_material(Color(0.29, 0.31, 0.30))
            add_child(ledge)
    # Дальняя горная гряда с отдельными острыми вершинами.
    for i in 5:
        var peak := MeshInstance3D.new()
        var peak_radius := _rng.randf_range(6.0, 9.0)
        var peak_height := _rng.randf_range(11.0, 17.0)
        peak.mesh = RockVisuals.create_rock_mesh(peak_radius, peak_height, i + 901)
        var angle := TAU * float(i) / 5.0
        var px := cos(angle) * 48.0
        var pz := sin(angle) * 48.0
        peak.position = Vector3(px, _terrain_height(px, pz) + peak_height * 0.34, pz)
        peak.material_override = RockVisuals.make_rock_material(Color(0.30, 0.34, 0.34))
        add_child(peak)

func _create_trees() -> void:
    for i in tree_count:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := sqrt(_rng.randf()) * island_radius * 0.72
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        # Keep a broad, unobstructed starter clearing around the player spawn.
        if Vector2(x, z - 30.0).length() < 25.0:
            continue
        var height := _rng.randf_range(3.8, 5.2)
        var trunk := MeshInstance3D.new()
        var trunk_mesh := CylinderMesh.new()
        trunk_mesh.top_radius = 0.22
        trunk_mesh.bottom_radius = 0.38
        trunk_mesh.height = height
        trunk_mesh.radial_segments = 12
        trunk.mesh = trunk_mesh
        var ground_y := _terrain_height(x, z)
        trunk.position = Vector3(x, ground_y + height * 0.5, z)
        trunk.material_override = _bark_material(Color(0.31, 0.18, 0.10))
        trunk.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
        add_child(trunk)
        # Корневые наплывы связывают ствол с землёй и убирают эффект столба.
        var root_flare := MeshInstance3D.new()
        var root_mesh := SphereMesh.new()
        root_mesh.radial_segments = 8
        root_mesh.rings = 5
        root_flare.mesh = root_mesh
        root_flare.position = Vector3(x, ground_y + 0.18, z)
        root_flare.scale = Vector3(0.62, 0.34, 0.62)
        root_flare.material_override = _material(Color(0.23, 0.12, 0.065))
        root_flare.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
        add_child(root_flare)
        # Мощные поверхностные корни расходятся по земле, как у старых лесных деревьев.
        for root_index in 4:
            var root_angle := TAU * float(root_index) / 4.0 + _rng.randf_range(-0.22, 0.22)
            var root_branch := MeshInstance3D.new()
            var root_mesh_branch := CylinderMesh.new()
            root_mesh_branch.top_radius = 0.035
            root_mesh_branch.bottom_radius = 0.16
            root_mesh_branch.height = _rng.randf_range(1.15, 1.85)
            root_mesh_branch.radial_segments = 7
            root_branch.mesh = root_mesh_branch
            root_branch.position = Vector3(x + cos(root_angle) * 0.66, ground_y + 0.10, z + sin(root_angle) * 0.66)
            root_branch.rotation = Vector3(sin(root_angle) * 0.12, -root_angle, cos(root_angle) * 0.12)
            root_branch.material_override = _bark_material(Color(0.20, 0.105, 0.055))
            root_branch.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
            add_child(root_branch)
        # Наклонные ветви соединяют ствол с кроной и ломают силуэт простого цилиндра.
        for branch_index in 5:
            var branch := MeshInstance3D.new()
            var branch_mesh := CylinderMesh.new()
            branch_mesh.top_radius = 0.052
            branch_mesh.bottom_radius = 0.12
            branch_mesh.height = _rng.randf_range(0.95, 1.50)
            branch_mesh.radial_segments = 7
            branch.mesh = branch_mesh
            var branch_side := -1.0 if branch_index % 2 == 0 else 1.0
            branch.position = Vector3(x + branch_side * 0.48, ground_y + height * (0.48 + float(branch_index) * 0.09), z + _rng.randf_range(-0.22, 0.22))
            branch.rotation.z = branch_side * _rng.randf_range(0.52, 0.90)
            branch.rotation.x = _rng.randf_range(-0.34, 0.34)
            branch.material_override = _bark_material(Color(0.22, 0.115, 0.06))
            branch.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
            add_child(branch)
        var foliage_color := Color(_rng.randf_range(0.075, 0.12), _rng.randf_range(0.25, 0.40), _rng.randf_range(0.09, 0.16))
        # У каждого дерева своя форма: широкая тропическая крона или более высокая.
        var canopy_style := _rng.randi_range(0, 2)
        for tier in 3:
            var tier_height_factor := 0.42 + float(tier) * (0.15 if canopy_style == 1 else 0.12)
            var tier_y := ground_y + height * tier_height_factor
            var tier_radius := _rng.randf_range(1.35, 1.88) * (1.0 - float(tier) * (0.10 if canopy_style == 2 else 0.15))
            # Перекрывающиеся овальные массы формируют неровный, естественный силуэт.
            for cluster_index in 5:
                var crown := MeshInstance3D.new()
                var crown_mesh := SphereMesh.new()
                crown_mesh.radial_segments = 12
                crown_mesh.rings = 7
                crown_mesh.radius = tier_radius * _rng.randf_range(0.64, 0.91)
                crown_mesh.height = crown_mesh.radius * _rng.randf_range(0.62, 0.86)
                crown.mesh = crown_mesh
                var cluster_angle := TAU * float(cluster_index) / 5.0 + _rng.randf_range(-0.30, 0.30)
                var spread := tier_radius * _rng.randf_range(0.24, 0.43)
                var cluster_offset := Vector3(cos(cluster_angle) * spread, _rng.randf_range(-0.22, 0.22), sin(cluster_angle) * spread)
                crown.position = Vector3(x, tier_y, z) + cluster_offset
                crown.scale = Vector3(_rng.randf_range(0.86, 1.28), _rng.randf_range(0.88, 1.18), _rng.randf_range(0.86, 1.28))
                crown.rotation.y = _rng.randf_range(0.0, TAU)
                crown.material_override = _foliage_material(foliage_color.lightened(float(tier) * 0.045 + float(cluster_index) * 0.012))
                crown.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
                add_child(crown)
        # Небольшие отдельные листовые массы закрывают пустоты между основными ярусами.
        for leaf_index in 7:
            var leaf := MeshInstance3D.new()
            var leaf_mesh := SphereMesh.new()
            leaf_mesh.radial_segments = 8
            leaf_mesh.rings = 5
            leaf_mesh.radius = _rng.randf_range(0.34, 0.62)
            leaf_mesh.height = leaf_mesh.radius * 0.42
            leaf.mesh = leaf_mesh
            leaf.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
            var leaf_angle := TAU * float(leaf_index) / 5.0
            leaf.position = Vector3(x + cos(leaf_angle) * _rng.randf_range(1.1, 1.8), ground_y + height * _rng.randf_range(0.75, 1.12), z + sin(leaf_angle) * _rng.randf_range(1.1, 1.8))
            leaf.rotation.y = leaf_angle
            leaf.material_override = _foliage_material(foliage_color.lightened(0.08))
            add_child(leaf)


func _bark_material(tint: Color) -> ShaderMaterial:
    if _bark_shader == null:
        _bark_shader = Shader.new()
        _bark_shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform vec4 bark_tint : source_color;
varying vec2 bark_uv;
varying vec3 bark_local;
float bark_hash(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 19.19);
    return fract(p.x * p.y);
}
void vertex() {
    bark_uv = UV;
    bark_local = VERTEX;
}
void fragment() {
    float long_grain = sin(bark_uv.y * 115.0 + sin(bark_uv.x * 23.0) * 2.8);
    float split_lines = smoothstep(0.72, 0.96, abs(long_grain));
    float knot_noise = bark_hash(floor(bark_uv * vec2(17.0, 9.0)));
    float rough_bark = 0.82 + 0.12 * sin(bark_uv.y * 43.0 + bark_uv.x * 8.0) + 0.06 * knot_noise;
    vec3 color = bark_tint.rgb * rough_bark;
    color *= mix(0.68, 1.08, split_lines);
    float moss = smoothstep(0.76, 0.96, bark_hash(floor(bark_uv * vec2(8.0, 5.0))));
    color = mix(color, color * vec3(0.62, 1.12, 0.58), moss * 0.20);
    ALBEDO = color;
    ROUGHNESS = 0.94;
    SPECULAR = 0.12;
}
"""
    var material := ShaderMaterial.new()
    material.shader = _bark_shader
    material.set_shader_parameter("bark_tint", tint)
    return material

func _foliage_material(tint: Color) -> ShaderMaterial:
    if _foliage_shader == null:
        _foliage_shader = Shader.new()
        _foliage_shader.code = """
shader_type spatial;
render_mode cull_disabled, unshaded;
uniform vec4 leaf_tint : source_color;
varying float canopy_height;
varying float leaf_phase;
void vertex() {
    canopy_height = clamp(VERTEX.y / 2.0 + 0.5, 0.0, 1.0);
    leaf_phase = VERTEX.x * 1.9 + VERTEX.z * 1.35;
    float gust = sin(TIME * 0.31 + leaf_phase * 0.12) * 0.5 + 0.5;
    float primary_wind = sin(TIME * 1.52 + leaf_phase);
    float secondary_wind = sin(TIME * 2.31 + VERTEX.x * 3.7 - VERTEX.z * 2.2);
    float bend = max(VERTEX.y, 0.0);
    VERTEX.x += (primary_wind * 0.052 + secondary_wind * 0.014) * bend * (0.72 + gust * 0.48);
    VERTEX.z += cos(TIME * 1.32 + leaf_phase * 0.82) * 0.038 * bend * (0.78 + gust * 0.38);
}
void fragment() {
    float broad_variation = 0.88 + 0.12 * sin(UV.x * 19.0 + UV.y * 13.0 + leaf_phase);
    float fine_variation = 0.94 + 0.06 * sin(UV.x * 71.0 - UV.y * 53.0);
    float leaf_vein = smoothstep(0.90, 1.0, 1.0 - abs(UV.x - 0.5) * 1.8);
    vec3 shaded_leaf = leaf_tint.rgb * COLOR.rgb * broad_variation * fine_variation;
    shaded_leaf *= mix(0.92, 1.08, canopy_height);
    shaded_leaf += leaf_tint.rgb * leaf_vein * 0.045;
    ALBEDO = shaded_leaf;
    EMISSION = vec3(0.0);
    ROUGHNESS = 0.88 + fine_variation * 0.10;
    SPECULAR = 0.18;
}
"""
    var material := ShaderMaterial.new()
    material.shader = _foliage_shader
    material.set_shader_parameter("leaf_tint", tint)
    return material


func _create_grass() -> void:
    # Единый MultiMesh держит сотни травинок с малым числом draw calls.
    var grass := MultiMeshInstance3D.new()
    grass.name = "WindGrass"
    var blade := CylinderMesh.new()
    blade.top_radius = 0.0
    blade.bottom_radius = 0.055
    blade.height = 0.52
    blade.radial_segments = 3
    grass.multimesh = MultiMesh.new()
    grass.multimesh.transform_format = MultiMesh.TRANSFORM_3D
    grass.multimesh.use_colors = true
    grass.multimesh.mesh = blade
    grass.multimesh.instance_count = maxi(0, grass_instance_count)
    grass.material_override = _foliage_material(Color(0.18, 0.34, 0.10))
    for i in grass.multimesh.instance_count:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := sqrt(_rng.randf()) * island_radius * 0.68
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var y := _terrain_height(x, z)
        var blade_height := _rng.randf_range(0.72, 1.48)
        var basis := Basis(Vector3.UP, _rng.randf_range(0.0, TAU)).scaled(Vector3(_rng.randf_range(0.65, 1.15), blade_height, _rng.randf_range(0.65, 1.15)))
        grass.multimesh.set_instance_transform(i, Transform3D(basis, Vector3(x, y + blade_height * 0.25, z)))
        var grass_tint := Color(_rng.randf_range(0.74, 1.16), _rng.randf_range(0.80, 1.15), _rng.randf_range(0.66, 0.96), 1.0)
        grass.multimesh.set_instance_color(i, grass_tint)
    add_child(grass)


func _create_understory() -> void:
    # Небольшие кусты разбивают пустые участки между деревьями.
    for i in 24:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(8.0, island_radius * 0.68)
        var bush_x := cos(angle) * distance
        var bush_z := sin(angle) * distance
        if Vector2(bush_x, bush_z - 30.0).length() < 22.0:
            continue
        var center := Vector3(bush_x, _terrain_height(bush_x, bush_z), bush_z)
        var green := Color(_rng.randf_range(0.055, 0.11), _rng.randf_range(0.21, 0.35), _rng.randf_range(0.07, 0.14))
        var bush_style := _rng.randi_range(0, 2)
        for part in 4:
            var bush := MeshInstance3D.new()
            var mesh := SphereMesh.new()
            mesh.radial_segments = 9
            mesh.rings = 5
            mesh.radius = _rng.randf_range(0.52, 0.88) * (1.12 if bush_style == 1 else 1.0)
            mesh.height = mesh.radius * _rng.randf_range(0.82, 1.28)
            bush.mesh = mesh
            var spread := (float(part) - 1.5) * _rng.randf_range(0.34, 0.55)
            bush.position = center + Vector3(spread, mesh.radius * 0.43, _rng.randf_range(-0.34, 0.34))
            bush.scale = Vector3(_rng.randf_range(0.88, 1.22), _rng.randf_range(0.86, 1.16), _rng.randf_range(0.88, 1.22))
            bush.material_override = _foliage_material(green.lightened(float(part) * 0.035))
            add_child(bush)

func _create_jungle_details() -> void:
    # Цветы, грибы и лесная подстилка разбивают большие однотонные участки травы.
    var flower_colors := [
        Color(0.92, 0.62, 0.18), Color(0.82, 0.28, 0.24),
        Color(0.72, 0.48, 0.82), Color(0.92, 0.82, 0.48)
    ]
    for flower_index in 54:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(9.0, 68.0)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var ground_y := _terrain_height(x, z) + 0.12
        var flower_color: Color = flower_colors[flower_index % flower_colors.size()]
        for petal_index in 4:
            var petal_angle := TAU * float(petal_index) / 4.0
            var petal := MeshInstance3D.new()
            var petal_mesh := SphereMesh.new()
            petal_mesh.radial_segments = 7
            petal_mesh.rings = 4
            petal_mesh.radius = 0.13
            petal_mesh.height = 0.10
            petal.mesh = petal_mesh
            petal.position = Vector3(x + cos(petal_angle) * 0.13, ground_y, z + sin(petal_angle) * 0.13)
            petal.material_override = _material(flower_color)
            add_child(petal)
        var flower_center := MeshInstance3D.new()
        var center_mesh := SphereMesh.new()
        center_mesh.radial_segments = 6
        center_mesh.rings = 4
        center_mesh.radius = 0.075
        flower_center.mesh = center_mesh
        flower_center.position = Vector3(x, ground_y + 0.025, z)
        flower_center.material_override = _material(Color(0.96, 0.78, 0.24))
        add_child(flower_center)

    # Грибные группы у деревьев: красные шляпки и небольшие светлые ножки.
    for cluster_index in 30:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(12.0, 70.0)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var ground_y := _terrain_height(x, z)
        for mushroom_index in 2:
            var offset := Vector2(_rng.randf_range(-0.65, 0.65), _rng.randf_range(-0.65, 0.65))
            var stem := MeshInstance3D.new()
            var stem_mesh := CylinderMesh.new()
            stem_mesh.top_radius = 0.055
            stem_mesh.bottom_radius = 0.075
            stem_mesh.height = 0.22
            stem_mesh.radial_segments = 6
            stem.mesh = stem_mesh
            stem.position = Vector3(x + offset.x, ground_y + 0.11, z + offset.y)
            stem.material_override = _material(Color(0.78, 0.70, 0.54))
            add_child(stem)
            var cap := MeshInstance3D.new()
            var cap_mesh := SphereMesh.new()
            cap_mesh.radial_segments = 8
            cap_mesh.rings = 5
            cap_mesh.radius = _rng.randf_range(0.16, 0.23)
            cap_mesh.height = 0.15
            cap.mesh = cap_mesh
            cap.position = Vector3(x + offset.x, ground_y + 0.25, z + offset.y)
            cap.material_override = _material(Color(0.62, 0.16, 0.12) if cluster_index % 3 != 0 else Color(0.72, 0.62, 0.34))
            add_child(cap)

    # Папоротниковые кочки и мелкие камни делают переходы между биомами естественнее.
    for detail_index in 46:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(8.0, 76.0)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var pebble := MeshInstance3D.new()
        var pebble_mesh := SphereMesh.new()
        pebble_mesh.radial_segments = 7
        pebble_mesh.rings = 4
        pebble_mesh.radius = _rng.randf_range(0.12, 0.30)
        pebble_mesh.height = pebble_mesh.radius * 0.55
        pebble.mesh = pebble_mesh
        pebble.position = Vector3(x, _terrain_height(x, z) + 0.06, z)
        pebble.rotation.y = _rng.randf_range(0.0, TAU)
        pebble.material_override = _material(Color(0.30, 0.33, 0.31).lightened(_rng.randf_range(0.0, 0.12)))
        add_child(pebble)

    print("SURVIVAK JUNGLE DETAILS: 54 flower patches, 30 mushroom clusters and 46 ground stones.")

func _create_fern_clusters() -> void:
    # Папоротники собраны в MultiMesh: плотный подлесок без сотен отдельных узлов.
    var ferns := MultiMeshInstance3D.new()
    ferns.name = "FernUnderstory"
    var frond_mesh := CylinderMesh.new()
    frond_mesh.top_radius = 0.0
    frond_mesh.bottom_radius = 0.075
    frond_mesh.height = 1.15
    frond_mesh.radial_segments = 5
    ferns.multimesh = MultiMesh.new()
    ferns.multimesh.transform_format = MultiMesh.TRANSFORM_3D
    ferns.multimesh.use_colors = true
    ferns.multimesh.mesh = frond_mesh
    ferns.multimesh.instance_count = 216
    # Лёгкий шейдер ветра: кончики папоротников двигаются, основание остаётся устойчивым.
    var fern_shader := Shader.new()
    fern_shader.code = """
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
varying float fern_height;
void vertex() {
    fern_height = clamp((VERTEX.y + 0.575) / 1.15, 0.0, 1.0);
    float wind_a = sin(TIME * 1.45 + VERTEX.x * 2.8 + VERTEX.z * 1.7);
    float wind_b = sin(TIME * 2.05 - VERTEX.x * 1.9 + VERTEX.z * 2.4);
    float bend = fern_height * fern_height;
    VERTEX.x += (wind_a * 0.075 + wind_b * 0.022) * bend;
    VERTEX.z += cos(TIME * 1.28 + VERTEX.x * 2.2) * 0.052 * bend;
}
void fragment() {
    vec3 leaf_color = COLOR.rgb;
    float light_variation = 0.92 + fern_height * 0.12;
    ALBEDO = leaf_color * light_variation;
    ROUGHNESS = 0.92;
    SPECULAR = 0.12;
}
"""
    var fern_material := ShaderMaterial.new()
    fern_material.shader = fern_shader
    ferns.material_override = fern_material
    for cluster_index in 72:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(9.0, island_radius * 0.66)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var ground_y := _terrain_height(x, z)
        for frond_index in 3:
            var instance_index := cluster_index * 3 + frond_index
            var spread_angle := TAU * float(frond_index) / 3.0 + _rng.randf_range(-0.35, 0.35)
            var height := _rng.randf_range(0.72, 1.25)
            var offset := Vector3(cos(spread_angle) * 0.28, height * 0.48, sin(spread_angle) * 0.28)
            var tilt := Vector3(cos(spread_angle) * 0.28, 0.0, sin(spread_angle) * 0.28)
            var basis := Basis.from_euler(Vector3(tilt.x, spread_angle, tilt.z)).scaled(Vector3(1.0, height, 1.0))
            ferns.multimesh.set_instance_transform(instance_index, Transform3D(basis, Vector3(x, ground_y, z) + offset))
            var green := _rng.randf_range(0.78, 1.12)
            ferns.multimesh.set_instance_color(instance_index, Color(0.10 * green, 0.30 * green, 0.075 * green, 1.0))
    add_child(ferns)


func _create_fallen_logs() -> void:
    # Поваленные стволы и обломанные ветви добавляют лесной подстилке масштаб.
    var log_material := _material(Color(0.24, 0.13, 0.075))
    var bark_light := _material(Color(0.34, 0.20, 0.105))
    for i in 18:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(12.0, island_radius * 0.62)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var ground_y := _terrain_height(x, z)
        var length := _rng.randf_range(2.4, 5.2)
        var log := MeshInstance3D.new()
        log.name = "FallenTreeTrunk"
        var log_mesh := CylinderMesh.new()
        log_mesh.top_radius = _rng.randf_range(0.16, 0.23)
        log_mesh.bottom_radius = log_mesh.top_radius * _rng.randf_range(1.05, 1.3)
        log_mesh.height = length
        log_mesh.radial_segments = 7
        log.mesh = log_mesh
        log.position = Vector3(x, ground_y + log_mesh.bottom_radius * 0.78, z)
        log.rotation = Vector3(_rng.randf_range(-0.12, 0.12), _rng.randf_range(0.0, TAU), PI * 0.5 + _rng.randf_range(-0.10, 0.10))
        log.material_override = log_material
        add_child(log)
        # Светлый срез на одном конце имитирует свежий излом древесины.
        var broken_end := MeshInstance3D.new()
        var end_mesh := CylinderMesh.new()
        end_mesh.top_radius = log_mesh.bottom_radius * 0.82
        end_mesh.bottom_radius = log_mesh.bottom_radius * 0.82
        end_mesh.height = 0.035
        end_mesh.radial_segments = 7
        broken_end.mesh = end_mesh
        broken_end.position = log.position + Vector3(length * 0.48, 0.0, 0.0)
        broken_end.rotation = log.rotation
        broken_end.material_override = bark_light
        add_child(broken_end)

func _create_palms() -> void:
    # Несколько пальм у побережья дают острову узнаваемый тропический силуэт.
    for i in 6:
        var angle := TAU * float(i) / 6.0 + 0.35
        var palm_x := cos(angle) * _rng.randf_range(63.0, 70.0)
        var palm_z := sin(angle) * 66.0
        var center := Vector3(palm_x, _terrain_height(palm_x, palm_z), palm_z)
        var trunk := MeshInstance3D.new()
        var trunk_mesh := CylinderMesh.new()
        trunk_mesh.top_radius = 0.12
        trunk_mesh.bottom_radius = 0.22
        trunk_mesh.height = _rng.randf_range(4.7, 5.8)
        trunk_mesh.radial_segments = 8
        trunk.mesh = trunk_mesh
        trunk.position = center + Vector3(0.0, 2.45, 0.0)
        trunk.rotation.z = cos(angle) * 0.10
        trunk.rotation.x = sin(angle) * 0.10
        trunk.material_override = _material(Color(0.38, 0.25, 0.12))
        add_child(trunk)
        for leaf in 8:
            var frond := MeshInstance3D.new()
            var leaf_mesh := CylinderMesh.new()
            leaf_mesh.top_radius = 0.0
            leaf_mesh.radial_segments = 6
            leaf_mesh.height = 3.8
            leaf_mesh.bottom_radius = 0.34
            frond.mesh = leaf_mesh
            var a := TAU * float(leaf) / 8.0
            frond.position = center + Vector3(cos(a) * 1.05, trunk_mesh.height - 0.15, sin(a) * 1.05)
            frond.rotation = Vector3(0.36 + _rng.randf_range(-0.12, 0.12), -a, PI * 0.42 + _rng.randf_range(-0.10, 0.10))
            frond.material_override = _foliage_material(Color(0.075, _rng.randf_range(0.27, 0.38), 0.11))
            add_child(frond)
        # Небольшие кокосы у основания веера листьев.
        for coconut_index in 3:
            var coconut_angle := TAU * float(coconut_index) / 3.0 + angle
            var coconut := MeshInstance3D.new()
            var coconut_mesh := SphereMesh.new()
            coconut_mesh.radial_segments = 8
            coconut_mesh.rings = 5
            coconut_mesh.radius = 0.19
            coconut.mesh = coconut_mesh
            coconut.position = center + Vector3(cos(coconut_angle) * 0.34, trunk_mesh.height - 0.42, sin(coconut_angle) * 0.34)
            coconut.material_override = _material(Color(0.28, 0.16, 0.075))
            add_child(coconut)

func _create_rocks() -> void:
    # Угловатые валуны с разной высотой и скошенными гранями вместо одинаковых гладких сфер.
    for i in rock_count:
        var rock := MeshInstance3D.new()
        var radius := _rng.randf_range(0.82, 2.25)
        var rock_height := radius * _rng.randf_range(0.72, 1.18)
        rock.mesh = RockVisuals.create_rock_mesh(radius, rock_height, i + 71)
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(12.0, island_radius * 0.8)
        var rock_x := cos(angle) * distance
        var rock_z := sin(angle) * distance
        rock.position = Vector3(rock_x, _terrain_height(rock_x, rock_z) + rock_height * 0.36, rock_z)
        rock.rotation = Vector3(_rng.randf_range(-0.28, 0.28), _rng.randf_range(0.0, TAU), _rng.randf_range(-0.28, 0.28))
        rock.scale = Vector3(_rng.randf_range(0.8, 1.5), _rng.randf_range(0.72, 1.12), _rng.randf_range(0.8, 1.4))
        var stone_tone := _rng.randf_range(0.88, 1.12)
        var rock_material := RockVisuals.make_rock_material(Color(0.34, 0.36, 0.35) * stone_tone)
        rock.material_override = rock_material
        add_child(rock)

func _create_rock_scatter() -> void:
    # Единый MultiMesh добавляет сотни мелких камней без сотен отдельных draw calls.
    var scatter := MultiMeshInstance3D.new()
    scatter.name = "TerrainPebbleScatter"
    var pebble_mesh := SphereMesh.new()
    pebble_mesh.radius = 1.0
    pebble_mesh.height = 0.78
    pebble_mesh.radial_segments = 7
    pebble_mesh.rings = 4
    scatter.multimesh = MultiMesh.new()
    scatter.multimesh.transform_format = MultiMesh.TRANSFORM_3D
    scatter.multimesh.mesh = pebble_mesh
    scatter.multimesh.instance_count = maxi(0, rock_scatter_count)
    for i in scatter.multimesh.instance_count:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(12.0, island_radius * 0.86)
        var pebble_x := cos(angle) * distance
        var pebble_z := sin(angle) * distance
        var size := _rng.randf_range(0.14, 0.46)
        var pebble_scale := Vector3(size * _rng.randf_range(0.8, 1.5), size * _rng.randf_range(0.45, 0.85), size * _rng.randf_range(0.8, 1.4))
        var basis := Basis(Vector3.UP, _rng.randf_range(0.0, TAU)).scaled(pebble_scale)
        var pebble_y := _terrain_height(pebble_x, pebble_z) + size * 0.20
        scatter.multimesh.set_instance_transform(i, Transform3D(basis, Vector3(pebble_x, pebble_y, pebble_z)))
    scatter.material_override = _material(Color(0.28, 0.30, 0.29))
    add_child(scatter)

func _create_ore_deposits() -> void:
    var deposits := [
        {"position": Vector3(18.0, 0.0, 14.0), "kind": "iron"},
        {"position": Vector3(-18.0, 0.0, 8.0), "kind": "iron"},
        {"position": Vector3(42.0, 0.0, 10.0), "kind": "iron"},
        {"position": Vector3(-46.0, 0.0, -12.0), "kind": "iron"},
        {"position": Vector3(8.0, 0.0, -42.0), "kind": "crystal"},
        {"position": Vector3(-12.0, 0.0, 43.0), "kind": "crystal"},
        {"position": Vector3(53.0, 0.0, -32.0), "kind": "sulfur"},
        {"position": Vector3(-55.0, 0.0, 34.0), "kind": "sulfur"},
        {"position": Vector3(64.0, 0.0, 18.0), "kind": "gold"},
        {"position": Vector3(-36.0, 0.0, -38.0), "kind": "gold"},
        {"position": Vector3(-62.0, 0.0, 8.0), "kind": "coal"},
        {"position": Vector3(36.0, 0.0, -62.0), "kind": "coal"}
    ]
    for deposit in deposits:
        var center: Vector3 = deposit["position"]
        var kind := str(deposit["kind"])
        var root := Node3D.new()
        root.name = "%s_ore_vein" % kind
        root.position = Vector3(center.x, _terrain_height(center.x, center.z), center.z)
        add_child(root)
        var base_color := Color(0.20, 0.22, 0.22)
        if kind == "crystal":
            base_color = Color(0.16, 0.24, 0.28)
        elif kind == "sulfur":
            base_color = Color(0.30, 0.25, 0.13)
        elif kind == "gold":
            base_color = Color(0.27, 0.22, 0.14)
        elif kind == "coal":
            base_color = Color(0.075, 0.082, 0.085)
        var base_material := _material(base_color)
        base_material.roughness = 0.88
        base_material.normal_scale = 0.75
        for rock_index in 4:
            var boulder := MeshInstance3D.new()
            var boulder_radius := _rng.randf_range(0.72, 1.20)
            var boulder_height := boulder_radius * _rng.randf_range(0.78, 1.18)
            boulder.mesh = RockVisuals.create_rock_mesh(boulder_radius, boulder_height, rock_index + int(center.x * 13.0) + 211)
            boulder.position = Vector3(_rng.randf_range(-1.25, 1.25), boulder_height * 0.34, _rng.randf_range(-0.9, 0.9))
            boulder.scale = Vector3(_rng.randf_range(0.85, 1.2), 1.0, _rng.randf_range(0.85, 1.2))
            boulder.rotation = Vector3(_rng.randf_range(-0.25, 0.25), _rng.randf_range(0.0, TAU), _rng.randf_range(-0.25, 0.25))
            boulder.material_override = RockVisuals.make_rock_material(base_color)
            root.add_child(boulder)
        var shard_color := Color(0.48, 0.57, 0.60)
        if kind == "crystal":
            shard_color = Color(0.12, 0.72, 0.88)
        elif kind == "sulfur":
            shard_color = Color(0.88, 0.62, 0.20)
        elif kind == "gold":
            shard_color = Color(1.0, 0.72, 0.12)
        elif kind == "coal":
            shard_color = Color(0.14, 0.13, 0.12)
        var shard_material := _material(shard_color)
        shard_material.metallic = 0.58 if kind in ["iron", "gold"] else (0.08 if kind == "coal" else 0.12)
        shard_material.roughness = 0.32 if kind in ["iron", "gold"] else 0.52
        for shard_index in 5:
            var shard := MeshInstance3D.new()
            var shard_mesh := PrismMesh.new()
            shard_mesh.size = Vector3(_rng.randf_range(0.22, 0.42), _rng.randf_range(0.8, 1.5), _rng.randf_range(0.22, 0.42))
            shard.mesh = shard_mesh
            shard.position = Vector3(_rng.randf_range(-1.0, 1.0), shard_mesh.size.y * 0.35, _rng.randf_range(-0.8, 0.8))
            shard.rotation = Vector3(_rng.randf_range(-0.18, 0.18), _rng.randf_range(0.0, TAU), _rng.randf_range(-0.18, 0.18))
            shard.material_override = shard_material
            root.add_child(shard)
        # Выступающие жилы руды проходят по поверхности каменных глыб.
        for seam_index in 7:
            var seam := MeshInstance3D.new()
            var seam_mesh := PrismMesh.new()
            seam_mesh.size = Vector3(0.075, _rng.randf_range(0.55, 1.15), 0.09)
            seam.mesh = seam_mesh
            var seam_angle := TAU * float(seam_index) / 7.0
            seam.position = Vector3(cos(seam_angle) * 0.88, _rng.randf_range(0.35, 0.95), sin(seam_angle) * 0.72)
            seam.rotation = Vector3(_rng.randf_range(-0.28, 0.28), seam_angle, _rng.randf_range(-0.32, 0.32))
            seam.material_override = shard_material
            root.add_child(seam)
        for chip_index in 10:
            var chip := MeshInstance3D.new()
            var chip_mesh := RockVisuals.create_rock_mesh(_rng.randf_range(0.08, 0.18), _rng.randf_range(0.07, 0.15), chip_index + int(center.z * 9.0))
            chip.mesh = chip_mesh
            chip.position = Vector3(_rng.randf_range(-1.8, 1.8), _rng.randf_range(0.04, 0.16), _rng.randf_range(-1.2, 1.2))
            chip.material_override = RockVisuals.make_rock_material(base_color.lightened(0.18))
            root.add_child(chip)

func _create_cave_entrance() -> void:
    var cave := Node3D.new()
    cave.name = "RockCaveEntrance"
    cave.position = Vector3(-34.0, _terrain_height(-34.0, 27.0), 27.0)
    add_child(cave)
    for side in [-1.0, 1.0]:
        var pillar := MeshInstance3D.new()
        var mesh := CylinderMesh.new()
        mesh.top_radius = 2.0
        mesh.bottom_radius = 3.0
        mesh.height = 6.0
        mesh.radial_segments = 7
        pillar.mesh = mesh
        pillar.position = Vector3(side * 4.2, 2.5, 0)
        pillar.material_override = _material(Color(0.25, 0.27, 0.25))
        cave.add_child(pillar)
    var lintel := MeshInstance3D.new()
    var lintel_mesh := BoxMesh.new()
    lintel_mesh.size = Vector3(10.0, 2.2, 3.0)
    lintel.mesh = lintel_mesh
    lintel.position = Vector3(0, 5.2, 0)
    lintel.material_override = _material(Color(0.22, 0.24, 0.23))
    cave.add_child(lintel)
    var darkness := MeshInstance3D.new()
    var opening := BoxMesh.new()
    opening.size = Vector3(5.0, 4.5, 0.2)
    darkness.mesh = opening
    darkness.position = Vector3(0, 2.0, -0.15)
    var dark_material := _material(Color(0.025, 0.035, 0.035))
    darkness.material_override = dark_material
    cave.add_child(darkness)
    # The entrance opens into a short illuminated mineral chamber instead of an empty face.
    for i in 7:
        var crystal := MeshInstance3D.new()
        var crystal_mesh := CylinderMesh.new()
        crystal_mesh.top_radius = 0.0
        crystal_mesh.bottom_radius = _rng.randf_range(0.18, 0.36)
        crystal_mesh.height = _rng.randf_range(0.9, 2.0)
        crystal_mesh.radial_segments = 6
        crystal.mesh = crystal_mesh
        var side := -1.0 if i % 2 == 0 else 1.0
        crystal.position = Vector3(side * _rng.randf_range(1.2, 3.8), _rng.randf_range(0.45, 1.1), _rng.randf_range(-2.2, -5.2))
        crystal.rotation.z = side * _rng.randf_range(0.12, 0.38)
        var crystal_material := StandardMaterial3D.new()
        crystal_material.albedo_color = Color(0.16, 0.72, 0.82)
        crystal_material.emission_enabled = true
        crystal_material.emission = Color(0.08, 0.54, 0.68)
        crystal_material.emission_energy_multiplier = 0.58
        crystal_material.roughness = 0.20
        crystal.material_override = crystal_material
        cave.add_child(crystal)
    var cave_light := OmniLight3D.new()
    cave_light.name = "CaveCrystalLight"
    cave_light.position = Vector3(0.0, 2.2, -3.0)
    cave_light.light_color = Color(0.28, 0.78, 0.84)
    cave_light.light_energy = 1.4
    cave_light.omni_range = 8.0
    cave.add_child(cave_light)


func _create_coastal_boulders() -> void:
    # Большие валуны формируют неровную береговую линию и переход к мелководью.
    var boulders := MultiMeshInstance3D.new()
    boulders.name = "CoastalBoulderField"
    var mesh := SphereMesh.new()
    mesh.radius = 1.0
    mesh.height = 0.82
    mesh.radial_segments = 8
    mesh.rings = 5
    boulders.multimesh = MultiMesh.new()
    boulders.multimesh.transform_format = MultiMesh.TRANSFORM_3D
    boulders.multimesh.use_colors = true
    boulders.multimesh.mesh = mesh
    boulders.multimesh.instance_count = maxi(0, coastal_boulder_count)
    var stone_material := StandardMaterial3D.new()
    stone_material.roughness = 0.96
    stone_material.vertex_color_use_as_albedo = true
    boulders.material_override = stone_material
    for i in boulders.multimesh.instance_count:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(82.0, 98.0)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var size := _rng.randf_range(0.55, 2.2)
        var y := _terrain_height(x, z) + size * 0.22 if distance < 92.0 else -1.45 + size * 0.12
        var basis := Basis.from_euler(Vector3(_rng.randf_range(-0.25, 0.25), _rng.randf_range(0.0, TAU), _rng.randf_range(-0.25, 0.25))).scaled(Vector3(size * _rng.randf_range(0.8, 1.4), size * _rng.randf_range(0.65, 1.0), size * _rng.randf_range(0.8, 1.3)))
        boulders.multimesh.set_instance_transform(i, Transform3D(basis, Vector3(x, y, z)))
        var shade := _rng.randf_range(0.78, 1.08)
        boulders.multimesh.set_instance_color(i, Color(shade, shade * _rng.randf_range(0.96, 1.02), shade * _rng.randf_range(0.90, 0.98), 1.0))
    add_child(boulders)

func _create_underwater_reef() -> void:
    for i in 18:
        var angle := TAU * float(i) / 18.0
        var distance := _rng.randf_range(87.0, 105.0)
        var reef := MeshInstance3D.new()
        var mesh := SphereMesh.new()
        mesh.radial_segments = 7
        mesh.rings = 4
        mesh.radius = _rng.randf_range(1.35, 3.0)
        mesh.height = mesh.radius * 1.4
        reef.mesh = mesh
        reef.position = Vector3(cos(angle) * distance, -3.1, sin(angle) * distance)
        reef.scale = Vector3(1.3, 0.8, 1.0)
        reef.material_override = _material(Color(0.12, 0.34, 0.32))
        add_child(reef)
        var coral := MeshInstance3D.new()
        var coral_mesh := CylinderMesh.new()
        coral_mesh.top_radius = 0.0
        coral_mesh.radial_segments = 5
        coral_mesh.height = _rng.randf_range(1.25, 2.0)
        coral_mesh.bottom_radius = _rng.randf_range(0.42, 0.62)
        coral.mesh = coral_mesh
        coral.position = reef.position + Vector3(0, 0.9, 0)
        coral.rotation.z = _rng.randf_range(-0.12, 0.12)
        coral.material_override = _material(Color(0.68, 0.32, 0.22))
        add_child(coral)
        # Три небольших боковых коралловых ветви создают сложный рифовый силуэт.
        for branch_index in 3:
            var branch := MeshInstance3D.new()
            var branch_mesh := CylinderMesh.new()
            branch_mesh.top_radius = 0.0
            branch_mesh.bottom_radius = 0.22
            branch_mesh.height = _rng.randf_range(0.75, 1.15)
            branch_mesh.radial_segments = 5
            branch.mesh = branch_mesh
            var branch_angle := TAU * float(branch_index) / 3.0 + angle
            branch.position = reef.position + Vector3(cos(branch_angle) * 0.72, 0.62, sin(branch_angle) * 0.72)
            branch.rotation = Vector3(cos(branch_angle) * 0.42, 0.0, sin(branch_angle) * -0.42)
            branch.material_override = _material(Color(0.72, 0.39, 0.25) if branch_index % 2 == 0 else Color(0.30, 0.52, 0.43))
            add_child(branch)

func _create_starter_camp() -> void:
    # A guaranteed, visible first-play area directly ahead of the beach spawn.
    var props = load("res://Scripts/prop_visuals.gd")
    var camp_center := Vector2(-7.0, 27.0)
    var ground_y := _terrain_height(camp_center.x, camp_center.y)
    var camp := Node3D.new()
    camp.name = "StarterSurvivorCamp"
    camp.position = Vector3(camp_center.x, ground_y, camp_center.y)
    add_child(camp)

    # Raised timber platform and three-sided shelter, open toward the approach path.
    var foundation: Node3D = props.create_building("foundation")
    foundation.position = Vector3(0.0, 0.02, 0.0)
    foundation.scale = Vector3(1.45, 1.0, 1.25)
    camp.add_child(foundation)

    for wall_data in [
        {"position": Vector3(0.0, 0.0, -2.0), "rotation": 0.0},
        {"position": Vector3(-2.8, 0.0, 0.0), "rotation": PI * 0.5},
        {"position": Vector3(2.8, 0.0, 0.0), "rotation": PI * 0.5}
    ]:
        var wall: Node3D = props.create_building("wall")
        wall.position = wall_data["position"]
        wall.rotation.y = float(wall_data["rotation"])
        wall.scale = Vector3(1.35, 1.0, 1.0)
        camp.add_child(wall)

    var roof := MeshInstance3D.new()
    var roof_mesh := BoxMesh.new()
    roof_mesh.size = Vector3(6.7, 0.32, 5.2)
    roof.mesh = roof_mesh
    roof.position = Vector3(0.0, 3.25, -0.75)
    roof.rotation.z = -0.10
    roof.material_override = _material(Color(0.25, 0.16, 0.085))
    camp.add_child(roof)

    var campfire: Node3D = props.create_building("campfire")
    campfire.position = Vector3(0.0, 0.0, 3.6)
    var campfire_audio_path := "res://Assets/Audio/FoleyKit/campfire.wav"
    if ResourceLoader.exists(campfire_audio_path):
        var fire_stream := load(campfire_audio_path) as AudioStreamWAV
        if fire_stream != null:
            fire_stream.loop_mode = AudioStreamWAV.LOOP_FORWARD
            var fire_player := AudioStreamPlayer3D.new()
            fire_player.name = "CampfireAudio"
            fire_player.stream = fire_stream
            fire_player.volume_db = -13.0
            fire_player.max_distance = 22.0
            fire_player.position = Vector3(0.0, 0.8, 0.0)
            campfire.add_child(fire_player)
            fire_player.play()
    camp.add_child(campfire)

    var workbench: Node3D = props.create_building("workbench")
    workbench.position = Vector3(-4.2, 0.0, -0.1)
    workbench.rotation.y = PI * 0.5
    camp.add_child(workbench)

    var chest: Node3D = props.create_building("chest")
    chest.position = Vector3(4.0, 0.0, 2.0)
    camp.add_child(chest)

    for barrel_index in 3:
        var barrel: Node3D = props.create_building("barrel")
        barrel.position = Vector3(3.9 + float(barrel_index % 2) * 0.9, 0.0, -1.5 + float(barrel_index) * 0.85)
        camp.add_child(barrel)

    # Torch posts make the camp readable at dusk and from the spawn path.
    for side in [-1.0, 1.0]:
        var post := MeshInstance3D.new()
        var post_mesh := CylinderMesh.new()
        post_mesh.top_radius = 0.07
        post_mesh.bottom_radius = 0.11
        post_mesh.height = 2.4
        post.mesh = post_mesh
        post.position = Vector3(side * 4.7, 1.2, 3.1)
        post.material_override = _material(Color(0.24, 0.13, 0.065))
        camp.add_child(post)
        var flame := MeshInstance3D.new()
        var flame_mesh := SphereMesh.new()
        flame_mesh.radius = 0.22
        flame_mesh.height = 0.58
        flame.mesh = flame_mesh
        flame.position = Vector3(side * 4.7, 2.55, 3.1)
        var flame_material := StandardMaterial3D.new()
        flame_material.albedo_color = Color(1.0, 0.32, 0.045)
        flame_material.emission_enabled = true
        flame_material.emission = Color(1.0, 0.20, 0.025)
        flame_material.emission_energy_multiplier = 2.4
        flame.material_override = flame_material
        camp.add_child(flame)
        var light := OmniLight3D.new()
        light.position = Vector3(side * 4.7, 2.7, 3.1)
        light.light_color = Color(1.0, 0.48, 0.18)
        light.light_energy = 1.35
        light.omni_range = 9.0
        camp.add_child(light)

    # A signpost and perimeter stakes visually lead new players toward crafting.
    var sign_post := MeshInstance3D.new()
    var sign_mesh := CylinderMesh.new()
    sign_mesh.top_radius = 0.10
    sign_mesh.bottom_radius = 0.15
    sign_mesh.height = 2.2
    sign_post.mesh = sign_mesh
    sign_post.position = Vector3(-5.4, 1.1, 5.0)
    sign_post.material_override = _material(Color(0.25, 0.14, 0.07))
    camp.add_child(sign_post)
    var sign := MeshInstance3D.new()
    var sign_mesh_board := BoxMesh.new()
    sign_mesh_board.size = Vector3(2.1, 0.9, 0.12)
    sign.mesh = sign_mesh_board
    sign.position = Vector3(-5.4, 2.0, 5.0)
    sign.material_override = _material(Color(0.48, 0.31, 0.14))
    camp.add_child(sign)

    # Timber palisade frames the rear and sides while keeping the approach open.
    for side in [-1.0, 1.0]:
        for post_index in 5:
            var fence_z := -5.2 + float(post_index) * 1.45
            var fence_post := MeshInstance3D.new()
            var fence_post_mesh := BoxMesh.new()
            fence_post_mesh.size = Vector3(0.22, 1.55, 0.22)
            fence_post.mesh = fence_post_mesh
            fence_post.position = Vector3(side * 6.2, 0.78, fence_z)
            fence_post.material_override = _material(Color(0.29, 0.17, 0.085))
            camp.add_child(fence_post)
        for rail_index in 2:
            var side_rail := MeshInstance3D.new()
            var side_rail_mesh := BoxMesh.new()
            side_rail_mesh.size = Vector3(0.16, 0.16, 6.0)
            side_rail.mesh = side_rail_mesh
            side_rail.position = Vector3(side * 6.2, 0.48 + float(rail_index) * 0.62, -2.3)
            side_rail.material_override = _material(Color(0.39, 0.24, 0.12))
            camp.add_child(side_rail)
    for post_index in 9:
        var back_post := MeshInstance3D.new()
        var back_post_mesh := BoxMesh.new()
        back_post_mesh.size = Vector3(0.22, 1.55, 0.22)
        back_post.mesh = back_post_mesh
        back_post.position = Vector3(-5.8 + float(post_index) * 1.45, 0.78, -5.2)
        back_post.material_override = _material(Color(0.29, 0.17, 0.085))
        camp.add_child(back_post)
    for rail_index in 2:
        var back_rail := MeshInstance3D.new()
        var back_rail_mesh := BoxMesh.new()
        back_rail_mesh.size = Vector3(12.0, 0.16, 0.16)
        back_rail.mesh = back_rail_mesh
        back_rail.position = Vector3(0.0, 0.48 + float(rail_index) * 0.62, -5.2)
        back_rail.material_override = _material(Color(0.39, 0.24, 0.12))
        camp.add_child(back_rail)

    # A ring of fire stones grounds the campfire visually on the timber clearing.
    for stone_index in 10:
        var stone_angle := TAU * float(stone_index) / 10.0
        var fire_stone := MeshInstance3D.new()
        var fire_stone_mesh := SphereMesh.new()
        fire_stone_mesh.radial_segments = 8
        fire_stone_mesh.rings = 5
        fire_stone_mesh.radius = 0.22
        fire_stone_mesh.height = 0.16
        fire_stone.mesh = fire_stone_mesh
        fire_stone.position = Vector3(cos(stone_angle) * 1.15, 0.12, 3.6 + sin(stone_angle) * 1.15)
        fire_stone.material_override = _material(Color(0.30, 0.32, 0.31))
        camp.add_child(fire_stone)

    # Distinct boulders and resource crates around the camp, not just distant decoration.
    for rock_index in 9:
        var angle := TAU * float(rock_index) / 9.0
        var distance := 8.0 + float(rock_index % 3) * 1.2
        var rock := MeshInstance3D.new()
        var rock_mesh := SphereMesh.new()
        rock_mesh.radial_segments = 9
        rock_mesh.rings = 6
        rock_mesh.radius = _rng.randf_range(0.45, 0.9)
        rock_mesh.height = rock_mesh.radius * 0.82
        rock.mesh = rock_mesh
        var rx := camp_center.x + cos(angle) * distance
        var rz := camp_center.y + sin(angle) * distance
        rock.position = Vector3(rx, _terrain_height(rx, rz) + rock_mesh.radius * 0.35, rz)
        rock.rotation.y = _rng.randf_range(0.0, TAU)
        rock.material_override = _material(Color(0.31, 0.34, 0.33))
        add_child(rock)

    # Small grove frames the clearing; trunks and crowns use the same terrain height function.
    for tree_index in 12:
        var angle := TAU * float(tree_index) / 12.0
        var distance := _rng.randf_range(11.5, 16.0)
        var tx := camp_center.x + cos(angle) * distance
        var tz := camp_center.y + sin(angle) * distance
        var tree_height := _rng.randf_range(3.4, 5.0)
        var trunk := MeshInstance3D.new()
        var trunk_mesh := CylinderMesh.new()
        trunk_mesh.top_radius = 0.16
        trunk_mesh.bottom_radius = 0.30
        trunk_mesh.height = tree_height
        trunk_mesh.radial_segments = 9
        trunk.mesh = trunk_mesh
        var tree_y := _terrain_height(tx, tz)
        trunk.position = Vector3(tx, tree_y + tree_height * 0.5, tz)
        trunk.material_override = _material(Color(0.24, 0.13, 0.065))
        add_child(trunk)
        for crown_index in 5:
            var crown := MeshInstance3D.new()
            var crown_mesh := SphereMesh.new()
            crown_mesh.radial_segments = 10
            crown_mesh.rings = 7
            crown_mesh.radius = _rng.randf_range(0.95, 1.45)
            crown_mesh.height = crown_mesh.radius * 1.35
            crown.mesh = crown_mesh
            var crown_angle := TAU * float(crown_index) / 5.0
            crown.position = Vector3(tx + cos(crown_angle) * 0.65, tree_y + tree_height * 0.82 + _rng.randf_range(-0.2, 0.6), tz + sin(crown_angle) * 0.65)
            crown.material_override = _foliage_material(Color(0.065, _rng.randf_range(0.22, 0.34), 0.075))
            add_child(crown)

    print("SURVIVAK STARTER CAMP: shelter, workbench, chest, campfire, torches, rocks and 12 trees.")

func _create_ground_detail_pass() -> void:
    # Mobile-friendly MultiMesh ground dressing: scattered pebbles and leaf litter
    # break up large uninterrupted terrain areas without creating hundreds of nodes.
    var pebble_mesh := SphereMesh.new()
    pebble_mesh.radial_segments = 8
    pebble_mesh.rings = 4
    pebble_mesh.radius = 0.32
    pebble_mesh.height = 0.24
    var pebble_material := StandardMaterial3D.new()
    pebble_material.albedo_color = Color.WHITE
    pebble_material.vertex_color_use_as_albedo = true
    pebble_material.roughness = 0.97
    pebble_mesh.material = pebble_material
    var pebble_multi := MultiMesh.new()
    pebble_multi.transform_format = MultiMesh.TRANSFORM_3D
    pebble_multi.use_colors = true
    pebble_multi.mesh = pebble_mesh
    pebble_multi.instance_count = 190
    for i in pebble_multi.instance_count:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(22.0, 83.0)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var y := _terrain_height(x, z)
        var pebble_scale := Vector3(
            _rng.randf_range(0.45, 1.65),
            _rng.randf_range(0.55, 1.25),
            _rng.randf_range(0.55, 1.45)
        )
        var basis := Basis(Vector3.UP, _rng.randf_range(0.0, TAU)).scaled(pebble_scale)
        pebble_multi.set_instance_transform(i, Transform3D(basis, Vector3(x, y + 0.08, z)))
        var pebble_tint := _rng.randf_range(0.72, 1.18)
        pebble_multi.set_instance_color(i, Color(pebble_tint * 0.96, pebble_tint, pebble_tint * 1.04, 1.0))
    var pebble_instance := MultiMeshInstance3D.new()
    pebble_instance.name = "GroundPebbleDetail"
    pebble_instance.multimesh = pebble_multi
    add_child(pebble_instance)

    var leaf_mesh := SphereMesh.new()
    leaf_mesh.radial_segments = 6
    leaf_mesh.rings = 3
    leaf_mesh.radius = 0.22
    leaf_mesh.height = 0.07
    var leaf_material := StandardMaterial3D.new()
    leaf_material.albedo_color = Color.WHITE
    leaf_material.vertex_color_use_as_albedo = true
    leaf_material.roughness = 1.0
    leaf_mesh.material = leaf_material
    var leaf_multi := MultiMesh.new()
    leaf_multi.transform_format = MultiMesh.TRANSFORM_3D
    leaf_multi.use_colors = true
    leaf_multi.mesh = leaf_mesh
    leaf_multi.instance_count = 125
    for i in leaf_multi.instance_count:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(18.0, 78.0)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var y := _terrain_height(x, z)
        var leaf_scale := Vector3(_rng.randf_range(1.0, 2.8), 1.0, _rng.randf_range(0.45, 1.1))
        var basis := Basis(Vector3.UP, _rng.randf_range(0.0, TAU)).scaled(leaf_scale)
        leaf_multi.set_instance_transform(i, Transform3D(basis, Vector3(x, y + 0.035, z)))
        var leaf_tint := _rng.randf_range(0.68, 1.22)
        var leaf_color := Color(leaf_tint * 0.72, leaf_tint, leaf_tint * 0.42, 1.0)
        if i % 7 == 0:
            leaf_color = Color(0.42, 0.25, 0.075, 1.0)
        elif i % 5 == 0:
            leaf_color = Color(0.30, 0.39, 0.10, 1.0)
        leaf_multi.set_instance_color(i, leaf_color)
    var leaf_instance := MultiMeshInstance3D.new()
    leaf_instance.name = "ForestLeafLitter"
    leaf_instance.multimesh = leaf_multi
    add_child(leaf_instance)
    print("SURVIVAK DETAIL PASS: 190 terrain pebbles and 125 leaf-litter instances.")

func _material(color: Color) -> StandardMaterial3D:
    return SurfaceMaterials.make(color, 0.9, 0.0, Vector3(3.5, 3.5, 3.5))

func _spawn_imported_asset(path: String, world_position: Vector3, scale_value: float, yaw: float = 0.0) -> Node3D:
    if not ResourceLoader.exists(path):
        return null
    var packed := load(path) as PackedScene
    if packed == null:
        return null
    var instance := packed.instantiate() as Node3D
    if instance == null:
        return null
    instance.position = world_position
    instance.rotation.y = yaw
    instance.scale = Vector3.ONE * scale_value
    instance.set_meta("source_asset", "Quaternius CC0")
    for child in instance.find_children("*", "GeometryInstance3D", true, false):
        var geometry := child as GeometryInstance3D
        if geometry != null:
            geometry.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
    add_child(instance)
    return instance

func _create_imported_asset_pass() -> void:
    # Реальные CC0-модели дополняют процедурный мир; если пак не установлен,
    # остаются прежние процедурные деревья, скалы и предметы.
    for i in 18:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(16.0, island_radius * 0.68)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var species := "CommonTree" if i % 3 != 0 else "PineTree"
        var variant := _rng.randi_range(1, 5)
        var path := "res://Assets/Imported/Quaternius/nature_pack/%s_%d.glb" % [species, variant]
        _spawn_imported_asset(path, Vector3(x, _terrain_height(x, z), z), _rng.randf_range(1.7, 2.35), _rng.randf_range(0.0, TAU))
    for i in 6:
        var angle := TAU * float(i) / 6.0 + 0.22
        var x := cos(angle) * _rng.randf_range(61.0, 72.0)
        var z := sin(angle) * 66.0
        var variant := _rng.randi_range(1, 4)
        var path := "res://Assets/Imported/Quaternius/nature_pack/PalmTree_%d.glb" % variant
        _spawn_imported_asset(path, Vector3(x, _terrain_height(x, z), z), 2.2, -angle)
    for i in 14:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(8.0, island_radius * 0.78)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var variant := _rng.randi_range(1, 7)
        var path := "res://Assets/Imported/Quaternius/nature_pack/Rock_%d.glb" % variant
        _spawn_imported_asset(path, Vector3(x, _terrain_height(x, z), z), _rng.randf_range(0.75, 1.45), _rng.randf_range(0.0, TAU))
    for i in 12:
        var angle := _rng.randf_range(0.0, TAU)
        var distance := _rng.randf_range(10.0, island_radius * 0.70)
        var x := cos(angle) * distance
        var z := sin(angle) * distance
        var variant := _rng.randi_range(1, 2)
        var path := "res://Assets/Imported/Quaternius/nature_pack/Bush_%d.glb" % variant
        _spawn_imported_asset(path, Vector3(x, _terrain_height(x, z), z), _rng.randf_range(0.75, 1.25), _rng.randf_range(0.0, TAU))
    # Декорации стартового лагеря: бочки, ящики и походная палатка.
    _spawn_imported_asset("res://Assets/Imported/Quaternius/medieval_village_pack/Barrel.glb", Vector3(5.5, _terrain_height(5.5, 3.0), 3.0), 0.85, 0.4)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/medieval_village_pack/Crate.glb", Vector3(7.0, _terrain_height(7.0, 4.0), 4.0), 0.95, 1.1)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/survival_pack/Tent.glb", Vector3(-5.0, _terrain_height(-5.0, 4.0), 4.0), 1.15, -0.5)


func _biome_vertex(point: Vector2, radius: float) -> Vector3:
    var distance := point.length()
    var edge := clampf(1.0 - distance / radius, 0.0, 1.0)
    var height := 0.35 + pow(edge, 0.72) * 4.8 + sin(point.x * 0.11) * cos(point.y * 0.09) * 0.22
    return Vector3(point.x, height, point.y)

func _ambientcg_surface_material(texture_id: String, tint: Color) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = tint
    material.roughness = 0.96
    var base := "res://Assets/Textures/AmbientCG/%s/%s_2K-JPG_" % [texture_id, texture_id]
    var color_path := base + "Color.jpg"
    var normal_path := base + "NormalGL.jpg"
    var roughness_path := base + "Roughness.jpg"
    if ResourceLoader.exists(color_path):
        material.albedo_texture = load(color_path) as Texture2D
    if ResourceLoader.exists(normal_path):
        material.normal_enabled = true
        material.normal_texture = load(normal_path) as Texture2D
    if ResourceLoader.exists(roughness_path):
        material.roughness_texture = load(roughness_path) as Texture2D
    material.uv1_scale = Vector3(5.0, 5.0, 1.0)
    return material

func _create_biome_island(center: Vector2, radius: float, surface_color: Color, texture_id: String, island_name: String, base_height: float = -0.5) -> void:
    # Compact satellite landmass: one mesh and one collider, suitable for mobile rendering.
    var tool := SurfaceTool.new()
    tool.begin(Mesh.PRIMITIVE_TRIANGLES)
    var cells := 28
    for zi in cells:
        for xi in cells:
            var x0 := -radius + (2.0 * radius * float(xi) / float(cells))
            var x1 := -radius + (2.0 * radius * float(xi + 1) / float(cells))
            var z0 := -radius + (2.0 * radius * float(zi) / float(cells))
            var z1 := -radius + (2.0 * radius * float(zi + 1) / float(cells))
            var p00 := Vector2(x0, z0)
            var p10 := Vector2(x1, z0)
            var p01 := Vector2(x0, z1)
            var p11 := Vector2(x1, z1)
            if p00.length() <= radius and p11.length() <= radius:
                tool.set_uv(p00 / 8.0)
                tool.add_vertex(_biome_vertex(p00, radius))
                tool.set_uv(p01 / 8.0)
                tool.add_vertex(_biome_vertex(p01, radius))
                tool.set_uv(p10 / 8.0)
                tool.add_vertex(_biome_vertex(p10, radius))
                tool.set_uv(p01 / 8.0)
                tool.add_vertex(_biome_vertex(p01, radius))
                tool.set_uv(p11 / 8.0)
                tool.add_vertex(_biome_vertex(p11, radius))
                tool.set_uv(p10 / 8.0)
                tool.add_vertex(_biome_vertex(p10, radius))
    tool.generate_normals()
    var mesh := tool.commit()
    var mat := _ambientcg_surface_material(texture_id, surface_color)
    mesh.surface_set_material(0, mat)
    var body := StaticBody3D.new()
    body.name = island_name
    body.position = Vector3(center.x, base_height, center.y)
    var visual := MeshInstance3D.new()
    visual.mesh = mesh
    body.add_child(visual)
    var collider := CollisionShape3D.new()
    collider.shape = mesh.create_trimesh_shape()
    body.add_child(collider)
    add_child(body)

func _create_expansion_biomes() -> void:
    # Four additional expedition zones around the starter island.
    var military := Vector2(158.0, 0.0)
    var snow := Vector2(-158.0, 0.0)
    var volcano := Vector2(0.0, 158.0)
    var reef := Vector2(0.0, -158.0)
    _create_biome_island(military, 38.0, Color(0.24, 0.27, 0.28), "Ground002", "MilitaryBaseIsland")
    _create_biome_island(snow, 38.0, Color(0.72, 0.82, 0.88), "Snow012", "SnowBiomeIsland")
    _create_biome_island(volcano, 38.0, Color(0.19, 0.12, 0.105), "Gravel023", "VolcanicBiomeIsland")
    _create_biome_island(reef, 38.0, Color(0.10, 0.31, 0.34), "Ground078", "DeepReefIsland", -20.0)

    # MILITARY BASE: barracks, hangar-like buildings, armored vehicles and supply props.
    _spawn_imported_asset("res://Assets/Imported/Quaternius/buildings_pack_2/Building1_Large.glb", Vector3(military.x, 5.2, military.y), 2.0, 0.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/buildings_pack_2/Building2_Large.glb", Vector3(military.x + 13.0, 3.7, military.y + 8.0), 1.55, 0.8)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/tank_pack/Tank.glb", Vector3(military.x - 11.0, 3.5, military.y + 12.0), 1.5, -0.6)
    _play_spatial_world_sound("diesel_truck", Vector3(military.x - 11.0, 2.0, military.y + 12.0), -16.0, 32.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/tank_pack/Tank2.glb", Vector3(military.x + 10.0, 3.8, military.y - 10.0), 1.35, 2.2)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/modular_sci_fi/Props_Crate.glb", Vector3(military.x - 7.0, 2.4, military.y - 7.0), 1.4, 0.2)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/modular_sci_fi/Props_ContainerFull.glb", Vector3(military.x + 7.0, 2.4, military.y + 16.0), 1.7, 1.1)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/street_pack/Streetlight_Double.glb", Vector3(military.x - 17.0, 2.5, military.y), 1.4, 0.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/ultimate_space_pack/Roof_Radar-transformed.glb", Vector3(military.x, 8.5, military.y), 1.3, 0.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/ultimate_space_pack/Rover_1-transformed.glb", Vector3(military.x - 14.0, 2.7, military.y - 12.0), 1.5, 0.7)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/ultimate_space_pack/Rover_2-transformed.glb", Vector3(military.x + 15.0, 2.7, military.y - 12.0), 1.4, -0.5)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/mech_pack/George.glb", Vector3(military.x + 18.0, 2.8, military.y + 16.0), 2.2, PI)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/cyberpunk_pack/Turret_GunDouble.glb", Vector3(military.x - 17.0, 3.0, military.y + 15.0), 1.25, 0.4)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/modular_medieval_buildings_pack/Watchtower.glb", Vector3(military.x + 23.0, 2.8, military.y - 20.0), 1.6, 0.2)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/medieval_village_pack/Cart.glb", Vector3(military.x - 1.0, 2.8, military.y + 22.0), 1.4, PI * 0.5)

    # SNOW BIOME: snow-colored terrain, cold-climate wildlife and a cave entrance.
    _spawn_imported_asset("res://Assets/Imported/Quaternius/animals_pack/Husky.glb", Vector3(snow.x - 9.0, 4.3, snow.y + 7.0), 1.7, 0.7)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/animals_pack/Wolf.glb", Vector3(snow.x + 10.0, 4.0, snow.y - 8.0), 1.8, -1.0)
    _play_spatial_world_sound("wolf_howl", Vector3(snow.x + 10.0, 3.0, snow.y - 8.0), -12.0, 55.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/modular_dungeon_pack/Rock3.glb", Vector3(snow.x, 3.5, snow.y - 18.0), 2.7, 0.2)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/modular_sci_fi/Props_ContainerFull.glb", Vector3(snow.x + 12.0, 2.5, snow.y + 12.0), 1.3, 0.4)
    for i in 5:
        var tree_path := "res://Assets/Imported/Quaternius/nature_pack/PineTree_Snow_%d.glb" % (i + 1)
        var tree_angle := TAU * float(i) / 5.0
        var tree_pos := Vector3(snow.x + cos(tree_angle) * 23.0, 2.0, snow.y + sin(tree_angle) * 23.0)
        _spawn_imported_asset(tree_path, tree_pos, 1.8, tree_angle)
    for i in 4:
        var snow_rock_path := "res://Assets/Imported/Quaternius/nature_pack/Rock_Snow_%d.glb" % (i + 1)
        var rock_angle := TAU * float(i) / 4.0 + 0.3
        _spawn_imported_asset(snow_rock_path, Vector3(snow.x + cos(rock_angle) * 15.0, 2.4, snow.y + sin(rock_angle) * 15.0), 1.4, rock_angle)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/ultimate_space_pack/Enemy_Large-transformed.glb", Vector3(snow.x, 4.0, snow.y + 17.0), 2.0, 0.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/rpg_items_pack/Snowflake3.glb", Vector3(snow.x - 5.0, 5.0, snow.y - 2.0), 1.8, 0.0)

    # VOLCANIC BIOME: dark rock formations, hostile creatures and rare crystal-like loot props.
    for i in 5:
        var a := TAU * float(i) / 5.0
        var px := volcano.x + cos(a) * 19.0
        var pz := volcano.y + sin(a) * 19.0
        var rock_path := "res://Assets/Imported/Quaternius/modular_dungeon_pack/Rock%d.glb" % (_rng.randi_range(1, 5))
        _spawn_imported_asset(rock_path, Vector3(px, 2.7, pz), _rng.randf_range(1.8, 3.0), a)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/easy_enemies_pack/Spider.glb", Vector3(volcano.x + 5.0, 4.7, volcano.y + 5.0), 2.8, 0.0)
    _play_spatial_world_sound("beast_roar", Vector3(volcano.x + 5.0, 3.0, volcano.y + 5.0), -9.0, 65.0)
    _play_spatial_world_sound("fire_blast", Vector3(volcano.x, 3.0, volcano.y), -14.0, 40.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/modular_dungeon_pack/Chest_gold.glb", Vector3(volcano.x - 8.0, 4.5, volcano.y - 7.0), 1.35, 0.4)
    for i in 3:
        var lava_path := "res://Assets/Imported/Quaternius/ultimate_space_pack/Tree_Lava_%d-transformed.glb" % (i + 1)
        var lava_angle := TAU * float(i) / 3.0
        _spawn_imported_asset(lava_path, Vector3(volcano.x + cos(lava_angle) * 23.0, 2.4, volcano.y + sin(lava_angle) * 23.0), 2.0, lava_angle)
    for i in 5:
        var crystal_path := "res://Assets/Imported/Quaternius/rpg_items_pack/Crystal%d.glb" % (i + 1)
        var crystal_angle := TAU * float(i) / 5.0
        _spawn_imported_asset(crystal_path, Vector3(volcano.x + cos(crystal_angle) * 11.0, 4.5, volcano.y + sin(crystal_angle) * 11.0), 1.6, crystal_angle)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/ultimate_space_pack/Enemy_Flying-transformed.glb", Vector3(volcano.x, 8.0, volcano.y), 2.8, 0.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/mech_pack/Mike.glb", Vector3(volcano.x - 18.0, 3.0, volcano.y + 12.0), 2.3, 0.8)
    _play_spatial_world_sound("stone_golem", Vector3(volcano.x - 18.0, 3.0, volcano.y + 12.0), -11.0, 50.0)

    # UNDERWATER WORLD: schools of fish, sharks, rays, whales, and a wreck-like ship.
    _spawn_imported_asset("res://Assets/Imported/Quaternius/fish_pack/Shark.glb", Vector3(reef.x + 10.0, -5.0, reef.y + 7.0), 2.1, 0.6)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/fish_pack/Manta_ray.glb", Vector3(reef.x - 12.0, -8.0, reef.y - 5.0), 2.4, -0.8)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/fish_pack/Whale.glb", Vector3(reef.x + 2.0, -13.0, reef.y + 18.0), 1.65, 1.2)
    _play_spatial_world_sound("whale_song", Vector3(reef.x + 2.0, -13.0, reef.y + 18.0), -12.0, 75.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/cute_fish_pack/Anglerfish.glb", Vector3(reef.x - 18.0, -12.0, reef.y + 14.0), 1.9, 0.2)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/ships_pack/Lifeboat.glb", Vector3(reef.x + 4.0, -3.0, reef.y - 17.0), 1.8, 0.4)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/fish_pack/Dolphin.glb", Vector3(reef.x + 17.0, -6.0, reef.y - 10.0), 1.6, 1.4)
    _play_spatial_world_sound("dolphin_clicks", Vector3(reef.x + 17.0, -6.0, reef.y - 10.0), -15.0, 36.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/fish_pack/Whale.glb", Vector3(reef.x - 2.0, -17.0, reef.y + 20.0), 2.2, -0.4)

    # TRANSPORT AND BOSSES: ship access, oversized apex predator and cave guardian.
    _spawn_imported_asset("res://Assets/Imported/Quaternius/ships_pack/Boat.glb", Vector3(10.0, -0.9, 82.0), 1.8, PI)
    _spawn_imported_asset("res://Assets/Imported/tyrannosaurus-rex.glb", Vector3(-28.0, _terrain_height(-28.0, -18.0), -18.0), 2.4, 1.0)
    _spawn_imported_asset("res://Assets/Imported/Quaternius/modular_dungeon_pack/Chest_gold.glb", Vector3(volcano.x + 12.0, 2.7, volcano.y + 10.0), 1.5, 0.0)
    print("SURVIVAK EXPANSION: military base, snow, volcano, underwater wildlife, ships, vehicles and boss landmarks added.")

func _play_spatial_world_sound(file_name: String, world_position: Vector3, volume_db: float = -10.0, max_distance: float = 42.0, looped: bool = false) -> void:
    var audio_path := "res://Assets/Audio/FoleyKit/%s.wav" % file_name
    if not ResourceLoader.exists(audio_path):
        return
    var stream := load(audio_path) as AudioStreamWAV
    if stream == null:
        return
    if looped:
        stream.loop_mode = AudioStreamWAV.LOOP_FORWARD
    var player := AudioStreamPlayer3D.new()
    player.name = "WorldSound_" + file_name
    player.stream = stream
    player.volume_db = volume_db
    player.max_distance = max_distance
    player.position = world_position
    add_child(player)
    player.play()

func _start_world_audio() -> void:
    # CC0 synthesized ambience. Missing audio files safely fall back to silence.
    for entry in [
        {"file": "forest_birds", "volume": -25.0},
        {"file": "ocean_waves", "volume": -29.0}
    ]:
        var audio_path := "res://Assets/Audio/FoleyKit/%s.wav" % entry["file"]
        if not ResourceLoader.exists(audio_path):
            continue
        var stream := load(audio_path) as AudioStreamWAV
        if stream == null:
            continue
        stream.loop_mode = AudioStreamWAV.LOOP_FORWARD
        var player := AudioStreamPlayer.new()
        player.name = "Ambient_" + str(entry["file"])
        player.stream = stream
        player.volume_db = float(entry["volume"])
        add_child(player)
        player.play()

func _create_survivor_road() -> void:
    # Dirt-and-gravel route from the beach spawn to the first camp.
    var route: Array[Vector2] = [
        Vector2(0.0, 78.0), Vector2(1.0, 68.0), Vector2(0.0, 58.0),
        Vector2(-1.5, 48.0), Vector2(-2.0, 38.0), Vector2(-1.0, 28.0),
        Vector2(3.0, 18.0), Vector2(8.0, 8.0), Vector2(13.0, -2.0)
    ]
    var road_material := _material(Color(0.31, 0.25, 0.16))
    var gravel_material := _material(Color(0.43, 0.39, 0.30))
    for segment_index in range(route.size() - 1):
        var a: Vector2 = route[segment_index]
        var b: Vector2 = route[segment_index + 1]
        var midpoint := (a + b) * 0.5
        var segment_length := a.distance_to(b) + 0.7
        var center_y := (_terrain_height(a.x, a.y) + _terrain_height(b.x, b.y)) * 0.5 + 0.055
        var road := MeshInstance3D.new()
        var road_mesh := BoxMesh.new()
        road_mesh.size = Vector3(5.2, 0.12, segment_length)
        road.mesh = road_mesh
        road.position = Vector3(midpoint.x, center_y, midpoint.y)
        road.rotation.y = atan2(b.x - a.x, b.y - a.y)
        road.material_override = road_material
        add_child(road)
        for edge in [-1.0, 1.0]:
            var shoulder := MeshInstance3D.new()
            var shoulder_mesh := BoxMesh.new()
            shoulder_mesh.size = Vector3(0.42, 0.08, segment_length)
            shoulder.mesh = shoulder_mesh
            shoulder.position = Vector3(midpoint.x + edge * 2.75, center_y + 0.025, midpoint.y)
            shoulder.rotation.y = road.rotation.y
            shoulder.material_override = gravel_material
            add_child(shoulder)
    var props = load("res://Scripts/prop_visuals.gd")
    for marker in [Vector2(3.4, 57.0), Vector2(-4.2, 40.0), Vector2(5.5, 20.0), Vector2(15.5, -3.0)]:
        var barrel: Node3D = props.create_building("barrel")
        barrel.position = Vector3(marker.x, _terrain_height(marker.x, marker.y), marker.y)
        add_child(barrel)
