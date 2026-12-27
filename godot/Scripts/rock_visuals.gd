extends RefCounted

static func create_rock_mesh(radius: float, height: float, seed_value: int = 1) -> ArrayMesh:
    var surface := SurfaceTool.new()
    surface.begin(Mesh.PRIMITIVE_TRIANGLES)
    var segments := 16
    var rings := 9
    var rows: Array = []
    for ring_index in range(rings + 1):
        var v := float(ring_index) / float(rings)
        var latitude := -PI * 0.5 + v * PI
        var row: Array[Vector3] = []
        for segment_index in segments:
            var angle := TAU * float(segment_index) / float(segments)
            var noise := 1.0 + sin(angle * 3.0 + float(seed_value) * 0.17) * 0.075 + cos(angle * 5.0 - float(seed_value) * 0.11) * 0.045
            var r := cos(latitude) * radius * noise
            var y := sin(latitude) * height * 0.5
            row.append(Vector3(cos(angle) * r, y, sin(angle) * r))
        rows.append(row)
    for ring_index in rings:
        var lower: Array = rows[ring_index]
        var upper: Array = rows[ring_index + 1]
        for segment_index in segments:
            var next_index := (segment_index + 1) % segments
            var a: Vector3 = lower[segment_index]
            var b: Vector3 = lower[next_index]
            var c: Vector3 = upper[segment_index]
            var d: Vector3 = upper[next_index]
            surface.set_uv(Vector2(float(segment_index) / segments, float(ring_index) / rings))
            surface.add_vertex(a)
            surface.set_uv(Vector2(float(next_index) / segments, float(ring_index) / rings))
            surface.add_vertex(b)
            surface.set_uv(Vector2(float(segment_index) / segments, float(ring_index + 1) / rings))
            surface.add_vertex(c)
            surface.set_uv(Vector2(float(next_index) / segments, float(ring_index) / rings))
            surface.add_vertex(b)
            surface.set_uv(Vector2(float(next_index) / segments, float(ring_index + 1) / rings))
            surface.add_vertex(d)
            surface.set_uv(Vector2(float(segment_index) / segments, float(ring_index + 1) / rings))
            surface.add_vertex(c)
    surface.generate_normals()
    return surface.commit()

static func make_rock_material(base_tint: Color) -> ShaderMaterial:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
varying vec2 rock_uv;
varying vec3 rock_pos;
uniform vec4 rock_tint : source_color = vec4(0.34, 0.36, 0.35, 1.0);
void vertex() {
    rock_uv = UV;
    rock_pos = VERTEX;
}
float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 19.19);
    return fract(p.x * p.y);
}
void fragment() {
    float bands = sin(rock_uv.y * 30.0 + sin(rock_uv.x * 17.0) * 2.2 + rock_pos.x * 0.8);
    float strata = smoothstep(0.35, 0.78, bands * 0.5 + 0.5);
    float grain = hash21(floor(rock_uv * vec2(42.0, 27.0)));
    float fleck = hash21(floor(rock_uv * vec2(105.0, 71.0)));
    vec3 tint = rock_tint.rgb;
    vec3 dark_layer = tint * vec3(0.58, 0.62, 0.64);
    vec3 light_layer = tint * vec3(1.18, 1.16, 1.10);
    vec3 stone = mix(dark_layer, light_layer, strata * 0.62 + grain * 0.22);
    stone *= mix(0.88, 1.12, fleck);
    float moss = smoothstep(0.82, 0.98, hash21(floor(rock_uv * vec2(11.0, 8.0))));
    stone = mix(stone, stone * vec3(0.58, 0.88, 0.48), moss * 0.32);
    ALBEDO = stone;
    ROUGHNESS = 0.91;
    SPECULAR = 0.16;
}
"""
    var material := ShaderMaterial.new()
    material.shader = shader
    material.set_shader_parameter("base_tint", base_tint)
    return material
