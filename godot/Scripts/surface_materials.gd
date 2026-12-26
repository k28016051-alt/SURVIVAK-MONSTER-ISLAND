extends RefCounted
## Общие лёгкие процедурные материалы для мобильного 3D-мира.

static var _detail_texture: NoiseTexture2D
static var _normal_texture: NoiseTexture2D

static func _texture() -> NoiseTexture2D:
    if _detail_texture == null:
        var noise := FastNoiseLite.new()
        noise.seed = 918273
        noise.noise_type = FastNoiseLite.TYPE_SIMPLEX
        noise.frequency = 0.045
        noise.fractal_type = FastNoiseLite.FRACTAL_FBM
        noise.fractal_octaves = 4
        noise.fractal_gain = 0.52
        noise.fractal_lacunarity = 2.0
        _detail_texture = NoiseTexture2D.new()
        _detail_texture.noise = noise
        _detail_texture.width = 128
        _detail_texture.height = 128
    return _detail_texture

static func _normal_map() -> NoiseTexture2D:
    if _normal_texture == null:
        var noise := FastNoiseLite.new()
        noise.seed = 192837
        noise.noise_type = FastNoiseLite.TYPE_SIMPLEX
        noise.frequency = 0.075
        noise.fractal_type = FastNoiseLite.FRACTAL_FBM
        noise.fractal_octaves = 3
        noise.fractal_gain = 0.48
        var texture := NoiseTexture2D.new()
        texture.noise = noise
        texture.width = 128
        texture.height = 128
        texture.as_normal_map = true
        texture.bump_strength = 0.16
        _normal_texture = texture
    return _normal_texture

static func make(color: Color, roughness: float = 0.82, metallic: float = 0.0, tiling: Vector3 = Vector3(3.0, 3.0, 3.0)) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    material.albedo_texture = _texture()
    material.normal_enabled = true
    material.normal_texture = _normal_map()
    material.normal_scale = 0.28
    material.uv1_scale = tiling
    material.roughness = roughness
    material.metallic = metallic
    material.specular_mode = BaseMaterial3D.SPECULAR_SCHLICK_GGX
    return material
