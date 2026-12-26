#version 430
#include <codea/common.glsl>

out vec4 FragColor;
uniform sampler2D sceneDepth;
uniform vec4 sampling; // inverse input size, jitter in UV units
uniform mat4 reprojection;
uniform mat4 skyReprojection;

void main()
{
    vec2 raster = gl_FragCoord.xy * sampling.xy;
    float depth = textureLod(sceneDepth, raster, 0.0).r;
    vec2 current = raster - sampling.zw;
    vec4 clip = vec4(current * vec2(2, -2) + vec2(-1, 1), depth, 1);
    vec4 previous = (depth == 1.0 ? skyReprojection : reprojection) * clip;
    vec2 uv = previous.xy / max(previous.w, 1e-6) * vec2(0.5, -0.5) + 0.5;
    FragColor = vec4(clamp(uv - current, -1.0, 1.0), 0, 0);
}
