#version 430
#include <codea/common.glsl>

in vec2 uv;
out vec4 FragColor;

uniform sampler2D glow;
uniform sampler2D haze;
// Sampling radii in the two input textures
uniform vec4 settings;

// Pull the diagonal taps inward to keep small highlights round.
vec3 filteredGlow(sampler2D level, vec2 radius)
{
    vec2 x = vec2(radius.x, 0.0);
    vec2 y = vec2(0.0, radius.y);
    vec2 d = radius * 0.75;
    vec2 e = vec2(d.x, -d.y);
    vec3 corners = texture(level, uv - d).rgb + texture(level, uv + d).rgb
                 + texture(level, uv - e).rgb + texture(level, uv + e).rgb;
    vec3 sides = texture(level, uv - x).rgb + texture(level, uv + x).rgb
               + texture(level, uv - y).rgb + texture(level, uv + y).rgb;
    return (corners + 2.0 * sides + 4.0 * texture(level, uv).rgb) * (1.0 / 16.0);
}

void main()
{
    vec3 tight = filteredGlow(glow, settings.xy);
    vec3 wide = filteredGlow(haze, settings.zw);
    // Keep the 0.8 : 0.6 balance normalized until finish.fs so a bright
    // but finite flat field cannot overflow the half-float output.
    FragColor = vec4(mix(tight, wide, 3.0 / 7.0), 1.0);
}
