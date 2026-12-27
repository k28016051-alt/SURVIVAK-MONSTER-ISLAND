extends RefCounted
## Общие лёгкие процедурные материалы для мобильного 3D-мира.

static var _detail_texture: NoiseTexture2D
static var _normal_texture: NoiseTexture2D
static var _roughness_texture: NoiseTexture2D

static func _texture() -> NoiseTexture2D:
    if _detail_texture == null:
        var noise := FastNoiseLite.new()
        noise.seed = 918273
        noise.noise_type = FastNoiseLite.TYPE_SIMPLEX
        noise.frequency = 0.082
        noise.fractal_type = FastNoiseLite.FRACTAL_FBM
        noise.fractal_octaves = 8
        noise.fractal_gain = 0.49
        noise.fractal_lacunarity = 2.08
        _detail_texture = NoiseTexture2D.new()
        _detail_texture.noise = noise
        _detail_texture.width = 1024
        _detail_texture.height = 1024
        _detail_texture.seamless = true
        _detail_texture.generate_mipmaps = true
    return _detail_texture

static func _roughness_map() -> NoiseTexture2D:
    if _roughness_texture == null:
        var noise := FastNoiseLite.new()
        noise.seed = 564738
        noise.noise_type = FastNoiseLite.TYPE_SIMPLEX
        noise.frequency = 0.19
        noise.fractal_type = FastNoiseLite.FRACTAL_FBM
        noise.fractal_octaves = 4
        noise.fractal_gain = 0.52
        noise.fractal_lacunarity = 2.15
        var texture := NoiseTexture2D.new()
        texture.noise = noise
        texture.width = 512
        texture.height = 512
        texture.seamless = true
        texture.generate_mipmaps = true
        _roughness_texture = texture
    return _roughness_texture

static func _normal_map() -> NoiseTexture2D:
    if _normal_texture == null:
        var noise := FastNoiseLite.new()
        noise.seed = 192837
        noise.noise_type = FastNoiseLite.TYPE_SIMPLEX
        noise.frequency = 0.145
        noise.fractal_type = FastNoiseLite.FRACTAL_FBM
        noise.fractal_octaves = 5
        noise.fractal_gain = 0.46
        var texture := NoiseTexture2D.new()
        texture.noise = noise
        texture.width = 512
        texture.height = 512
        texture.seamless = true
        texture.generate_mipmaps = true
        texture.as_normal_map = true
        texture.bump_strength = 0.34
        _normal_texture = texture
    return _normal_texture

static func make(color: Color, roughness: float = 0.82, metallic: float = 0.0, tiling: Vector3 = Vector3(3.0, 3.0, 3.0)) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    material.albedo_texture = _texture()
    material.normal_enabled = true
    material.normal_texture = _normal_map()
    material.normal_scale = 0.88
    material.roughness_texture = _roughness_map()
    material.ao_enabled = true
    material.ao_texture = _texture()
    material.ao_light_affect = 0.30
    material.uv1_triplanar = true
    material.uv1_world_triplanar = true
    material.uv1_scale = tiling
    material.roughness = clampf(roughness, 0.08, 1.0)
    material.metallic = metallic
    material.specular_mode = BaseMaterial3D.SPECULAR_SCHLICK_GGX
    material.distance_fade_mode = BaseMaterial3D.DISTANCE_FADE_PIXEL_ALPHA
    material.distance_fade_min_distance = 90.0
    material.distance_fade_max_distance = 125.0
    return material
