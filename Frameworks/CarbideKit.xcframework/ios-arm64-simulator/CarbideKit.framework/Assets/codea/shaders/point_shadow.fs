// Six perspective faces follow Godot's omni cube-shadow path. Carbide stores
// forward depth in array layers to retain material and explicit raw depth passes.
// See GODOT-SHADOW-LICENSE.txt for the Godot attribution.
uniform highp sampler2DArray light_pointShadowMap;
uniform highp mat4 light_pointTextureFromWorld[6];
uniform highp vec4 light_pointShadowParams; // bias distance, normal bias, far, near

float pointShadowVisibility(const Light light) {
    highp float distanceToLight = length(light.worldPosition - vertex_worldPosition);
    if (distanceToLight > light_pointShadowParams.z) return 1.0;
    highp vec3 biasedPosition = vertex_worldPosition + shading_normal * distanceToLight * light_pointShadowParams.y *
        (1.0 - abs(dot(shading_normal, light.l)));
    highp vec3 ray = biasedPosition - light.worldPosition;
    highp vec3 magnitude = abs(ray);
    // Choose after normal bias so a receiver crossing a face edge uses the new face.
    int face = magnitude.x >= magnitude.y && magnitude.x >= magnitude.z ? (ray.x >= 0.0 ? 0 : 1) :
        (magnitude.y >= magnitude.z ? (ray.y >= 0.0 ? 2 : 3) : (ray.z >= 0.0 ? 4 : 5));
    highp vec4 projected = light_pointTextureFromWorld[face] * vec4(biasedPosition, 1.0);
    if (projected.w <= 0.0) return 1.0;
    highp vec3 coord = projected.xyz / projected.w;
    // Major-axis selection guarantees XY coverage; tolerate roundoff at face seams.
    if (coord.z < 0.0 || coord.z > 1.0) return 1.0;
    // Depth is a + b / distance along the face's axis; bias the distance, not the depth
    highp float far = light_pointShadowParams.z;
    highp float near = light_pointShadowParams.w;
    highp float depthOffset = far / (far - near);
    highp float depthScale = -far * near / (far - near);
    highp float lightDepth = depthScale / min(coord.z - depthOffset, -1e-6);
    highp float depth = depthOffset + depthScale / max(lightDepth - light_pointShadowParams.x, 1e-4);
    ivec2 size = textureSize(light_pointShadowMap, 0).xy;
    highp vec2 texel = coord.xy * vec2(size) - 0.5;
    ivec2 base = ivec2(floor(texel));
    vec2 weight = fract(texel);
    ivec2 lo = clamp(base, ivec2(0), size - 1);
    ivec2 hi = clamp(base + 1, ivec2(0), size - 1);
    float a = step(depth, texelFetch(light_pointShadowMap, ivec3(lo.x, lo.y, face), 0).r);
    float b = step(depth, texelFetch(light_pointShadowMap, ivec3(hi.x, lo.y, face), 0).r);
    float c = step(depth, texelFetch(light_pointShadowMap, ivec3(lo.x, hi.y, face), 0).r);
    float d = step(depth, texelFetch(light_pointShadowMap, ivec3(hi.x, hi.y, face), 0).r);
    return mix(mix(a, b, weight.x), mix(c, d, weight.x), weight.y);
}
