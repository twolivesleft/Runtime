#version 430
#include <codea/common.glsl>

in vec4 previous;
out vec4 FragColor;
uniform sampler2D sceneDepth;
uniform vec4 sampling;

void main()
{
    vec2 raster = gl_FragCoord.xy * sampling.xy;
    // Reject occluded faces and alpha-cutout holes. Allow a few depth ULPs
    // for differences between the material's vertex shader and this one.
    if (abs(gl_FragCoord.z - textureLod(sceneDepth, raster, 0.0).r) > 3e-7) discard;
    vec2 current = raster - sampling.zw;
    vec2 uv = previous.xy / max(previous.w, 1e-6) * vec2(0.5, -0.5) + 0.5;
    FragColor = vec4(clamp(uv - current, -1.0, 1.0), 0, 0);
}
