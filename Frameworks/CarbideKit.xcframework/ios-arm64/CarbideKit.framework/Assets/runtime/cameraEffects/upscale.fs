#version 430
#include <codea/common.glsl>
#include <codea/dither.glsl>

in vec2 uv;
out vec4 FragColor;
uniform sampler2D source;
uniform sampler2D original;
uniform vec4 outputDither;
uniform vec4 grain;

void main()
{
    // Preserve camera coverage independently of how the scaler treats alpha.
    vec4 c = vec4(texture(source, uv).rgb, texture(original, uv).a);
    c.rgb += cameraGrain(uv, u_time.x, grain.x);
    FragColor = cameraDither(c, gl_FragCoord.xy, outputDither);
}
