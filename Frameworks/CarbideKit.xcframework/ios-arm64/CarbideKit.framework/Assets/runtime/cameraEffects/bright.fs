#version 430
#include <codea/common.glsl>

in vec2 uv;
out vec4 FragColor;

uniform sampler2D source;
// One source pixel (xy), threshold (z), first level (w)
uniform vec4 settings;

// Integrate a four-pixel-wide box even when the centre is between pixels.
// In each axis the five covered texels have weights [1-f, 1, 1, 1, f].
// Pair the outer texels with bilinear reads. Fixed offsets would skip or
// double-count small highlights when the resolution does not divide evenly.
vec3 box4(vec2 texel)
{
    vec2 f = fract(uv / texel);
    vec2 left = 2.0 - f;
    vec2 right = 1.0 + f;
    vec2 mid = uv + (0.5 - f) * texel;
    vec2 lo = mid - (2.0 - 1.0 / left) * texel;
    vec2 hi = mid + (2.0 - 1.0 / right) * texel;

    vec3 a = texture(source, lo).rgb * left.x + texture(source, vec2(mid.x, lo.y)).rgb
           + texture(source, vec2(hi.x, lo.y)).rgb * right.x;
    vec3 b = texture(source, vec2(lo.x, mid.y)).rgb * left.x + texture(source, mid).rgb
           + texture(source, vec2(hi.x, mid.y)).rgb * right.x;
    vec3 c = texture(source, vec2(lo.x, hi.y)).rgb * left.x + texture(source, vec2(mid.x, hi.y)).rgb
           + texture(source, hi).rgb * right.x;
    return (a * left.y + b + c * right.y) * (1.0 / 16.0);
}

void main()
{
    vec3 c = box4(settings.xy);
    if (settings.w > 0.0)
    {
        // A single non-finite HDR sample would spread through the entire pyramid.
        // Test the exponent bits so fast math cannot assume finite values.
        const uvec3 exponent = uvec3(0x7f800000u);
        if (any(equal(floatBitsToUint(c) & exponent, exponent))) c = vec3(0.0);
        float brightest = max(c.r, max(c.g, c.b));
        c *= smoothstep(settings.z, settings.z + 0.35, brightest);
    }
    FragColor = vec4(c, 1.0);
}
