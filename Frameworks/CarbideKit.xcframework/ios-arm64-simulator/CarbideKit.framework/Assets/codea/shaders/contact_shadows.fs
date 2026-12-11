//------------------------------------------------------------------------------
// Screen-space contact shadows
//------------------------------------------------------------------------------

// Marches a short ray toward a light through the camera's depth prepass, and shadows the
// fragment where the ray passes a little way behind a visible surface. Adapted from Bevy's
// contact shadows and depth ray marcher; see BEVY-LICENSE.txt alongside this file.

uniform highp sampler2D light_sceneDepth;
uniform vec4 light_sceneDepthUV;   // viewport coordinate to depth texture: scale (xy), offset (zw)
uniform vec4 light_contactShadows; // ray length, surface thickness, steps, directional light enabled
uniform vec4 light_contactTint;  // linear color tinting ambient light where contact shadows fall, by alpha

// The darkest contact shadow from any light, which tints ambient light when asked to
float contact_ambientVisibility = 1.0;

/** Whether a light's contact shadow is wanted, given its shadow map visibility. Tinting
 * ambient light needs it even where the shadow map already blocks the light. */
bool contactShadowWanted(float visibility) {
    return visibility > 0.0 || light_contactTint.a > 0.0;
}

/** Ambient light, multiplied toward the tint color by its alpha, as deeply as contact
 * shadows fall. */
vec3 contactShadowAmbient(vec3 ambient) {
    float amount = light_contactTint.a * (1.0 - contact_ambientVisibility);
    return ambient * mix(vec3(1.0), light_contactTint.rgb, amount);
}

/** View-space depth of the visible surface at a normalized device coordinate. */
highp float contactSceneDepth(highp vec2 ndc) {
    highp vec2 uv = (ndc * 0.5 + 0.5) * light_sceneDepthUV.xy + light_sceneDepthUV.zw;
    highp float depth = textureLod(light_sceneDepth, uv, 0.0).r;
    highp vec4 view = getViewFromClipMatrix() * vec4(ndc, depth, 1.0);
    return view.z / view.w;
}

/**
 * Visibility (0 shadowed, 1 lit) of the current fragment from a light in direction l, marching
 * no further than maxLength. Every depth sample is treated as a slab of the camera's thickness,
 * so rays may pass behind thin objects and keep looking for occluders beyond them.
 */
float contactShadow(const vec3 l, float maxLength) {
    float rayLength = min(light_contactShadows.x, maxLength);
    if (rayLength <= 0.0) return 1.0;

    highp mat4 viewFromWorld = getViewFromWorldMatrix();
    highp mat4 clipFromView = getClipFromViewMatrix();
    // Start a little off the surface: on low-poly meshes with smooth normals, a ray toward a
    // light the normal faces can still pass through the mesh's own neighbouring facets
    highp vec3 origin = shading_position + shading_geometricNormal * (light_contactShadows.y * 0.15);
    highp vec3 start = (viewFromWorld * vec4(origin, 1.0)).xyz;
    highp vec3 end = (viewFromWorld * vec4(origin + l * rayLength, 1.0)).xyz;

    // A ray covering few pixels needs no more steps than it has pixels
    int steps = int(light_contactShadows.z);
    highp vec4 startClip = clipFromView * vec4(start, 1.0);
    highp vec4 endClip = clipFromView * vec4(end, 1.0);
    if (endClip.w > 0.0) {
        highp vec2 pixels = (endClip.xy / endClip.w - startClip.xy / startClip.w) * 0.5 *
            vec2(textureSize(light_sceneDepth, 0));
        steps = clamp(int(length(pixels)), 2, steps);
    }

    float thickness = light_contactShadows.y;
    // Ignore the receiver's own depth texels, which nearest sampling misplaces by up to a pixel
    highp float bias = abs(end.z - start.z) / float(steps) * 0.5 + start.z * 1e-4;
    const vec3 m = vec3(0.06711056, 0.00583715, 52.9829189);
    float jitter = fract(m.z * fract(dot(gl_FragCoord.xy, m.xy)));

    for (int i = 0; i < 64; i++) {
        if (i >= steps) break;
        float t = (float(i) + jitter) / float(steps);
        highp vec3 p = mix(start, end, t);
        highp vec4 clip = clipFromView * vec4(p, 1.0);
        if (clip.w <= 0.0) break;
        highp vec3 ndc = clip.xyz / clip.w;
        if (any(greaterThan(abs(ndc.xy), vec2(1.0))) || ndc.z < 0.0) break;

        highp float penetration = p.z - contactSceneDepth(ndc.xy);
        if (penetration > bias && penetration < thickness) {
            // Hits shadow fully, fading only near the thickness limit so occluders deeper than
            // the thickness still shadow their contact area (Bevy fades from half the thickness)
            float visibility = saturate((penetration / thickness - 0.8) * 5.0);
            // Shadows soften with distance from their occluder, as a light's penumbra widens
            visibility = mix(visibility, 1.0, saturate(t * rayLength / light_contactShadows.x));
            // Depth stops at the screen's edge, so fade toward it rather than cut off
            vec2 edge = max(12.0 * abs(ndc.xy * 0.5) - 5.0, 0.0);
            return mix(1.0, visibility, saturate(1.0 - dot(edge, edge)));
        }
    }
    return 1.0;
}
