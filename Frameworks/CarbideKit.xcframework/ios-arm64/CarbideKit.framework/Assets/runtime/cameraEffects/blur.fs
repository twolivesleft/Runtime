#version 430
#include <codea/common.glsl>

in vec2 uv;
out vec4 FragColor;

uniform sampler2D source;
uniform vec4 blurStep;

// Reconstruct the combined glow at quarter resolution. Four diagonal
// offsets smooth the coarse grid before the final full-screen lookup.
void main()
{
    vec2 d = blurStep.xy;
    vec2 e = vec2(d.x, -d.y);
    vec3 sum = texture(source, uv - d).rgb + texture(source, uv + d).rgb
             + texture(source, uv - e).rgb + texture(source, uv + e).rgb;
    FragColor = vec4(sum * 0.25, 1.0);
}
