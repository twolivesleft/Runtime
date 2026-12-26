#version 430
#include <codea/common.glsl>
#include <codea/tonemap.glsl>
#include <codea/color_lut.glsl>

#include <codea/grading.glsl>
#include <codea/dither.glsl>

in vec2 uv;
out vec4 FragColor;

uniform sampler2D source;
uniform sampler2D coverage;
uniform vec2 sourceOffset;
uniform sampler2D glow;
// As in tiltShift.fs, the second pass of the blur
uniform vec4 blurStep;
uniform vec4 band;
// Bloom strength (x), coverage UV jitter (zw)
uniform vec4 bloom;
// Saturation (x), vignette (y), grain (z) and original coverage (w)
uniform vec4 grade;
// Tonemapper (0 = linear, 1 = AgX), exposure multiplier, gamma-space input
uniform vec4 tonemap;

uniform sampler2D colorLut;
// Cube edge length, strength, and whether the scene is in GAMMA mode
uniform vec4 lutSettings;

// Brightness, contrast, and whether the scene is in GAMMA mode
uniform vec4 adjustments;
// Quantization step and whether the destination encodes sRGB
uniform vec4 outputDither;

// Finishes the tilt shift blur, adds bloom, tone maps and grades the picture
void main()
{
    float radius = smoothstep(band.y, band.y + band.z, abs(uv.y - band.x)) * band.w;
    vec2 sourceUV = uv + sourceOffset;
    vec4 c = texture(source, sourceUV);
    if (radius > 0.0)
    {
        vec4 sum = vec4(0.0);
        float total = 0.0;
        for (int i = -7; i <= 7; i++)
        {
            float weight = exp(-float(i * i) / 24.0);
            sum += texture(source, sourceUV + blurStep.xy * float(i) * radius / 7.0) * weight;
            total += weight;
        }
        c = sum / total;
    }

    if (grade.w > 0.0) c.a = texture(coverage, uv + bloom.zw).a;

    if (bloom.x > 0.0)
    {
        c.rgb += texture(glow, sourceUV).rgb * (1.4 * bloom.x);
    }

    // The default render path is linear, including the floating-point camera image.
    // The sRGB display target performs the final encoding. Convert explicitly only
    // for projects using colorspace(GAMMA), whose targets do not encode sRGB.
    if (tonemap.x > 0.0 || tonemap.y != 1.0)
    {
        vec3 rgb = max(c.rgb, vec3(0.0));
        if (tonemap.z > 0.0) rgb = cameraSRGBToLinear(rgb);
        rgb *= tonemap.y;
        if (tonemap.x > 0.0) rgb = cameraTonemapAgX(rgb);
        if (tonemap.z > 0.0) rgb = cameraLinearToSRGB(rgb);
        c.rgb = rgb;
    }


    c.rgb = cameraBrightnessContrast(c.rgb, adjustments);
    float luma = dot(c.rgb, vec3(0.299, 0.587, 0.114));
    c.rgb = mix(vec3(luma), c.rgb, grade.x);
    c.rgb = cameraColorLut(c.rgb, colorLut, lutSettings);

    // Dark corners, and grain that also stops dark gradients banding
    vec2 d = uv - 0.5;
    c.rgb *= max(0.0, 1.0 - dot(d, d) * grade.y);
    c.rgb += cameraGrain(uv, u_time.x, grade.z);

    FragColor = cameraDither(c, gl_FragCoord.xy, outputDither);
}
