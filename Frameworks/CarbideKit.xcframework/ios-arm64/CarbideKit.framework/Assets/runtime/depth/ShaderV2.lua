{
    name = "depth",

    options =
    {
        HAS_SKINNING_OR_MORPHING = {false},
    },

    properties =
    {
        -- Pushes depths back by their slope (x) and a number of the smallest depth steps (y)
        {"polygonOffset", "vec4", {2.0, 0.5, 0.0, 0.0}}
    },

    passes =
    {
        {
            cullFace = "back",
            renderQueue = "shadow",
            depthWrite = true,
            depthFunc = "less",

            vertex =
            [[
                #version 430
                #include <codea/common.glsl>

                #if defined(SPIRV)
                layout(std140, binding = 0) uniform VertexUniforms {
                    mat4 u_modelViewProj;
                    #if defined(HAS_SKINNING_OR_MORPHING)
                    mat4 u_model[BGFX_CONFIG_MAX_BONES];
                    #endif
                };
                #endif

                layout (location = POSITION) in vec3 position;
                #if defined(HAS_SKINNING_OR_MORPHING)
                layout (location = INDICES) in uvec4 joints;
                layout (location = WEIGHT) in vec4 weights;
                #endif

                void main()
                {
                    vec3 skinned = position;
                    #if defined(HAS_SKINNING_OR_MORPHING)
                    // Match surface/getters.vs: slot zero is the model transform,
                    // and each bone's world * inverse-bind matrix starts at one.
                    vec4 vertex = vec4(skinned, 1.0);
                    skinned = (u_model[joints.x + 1u] * vertex).xyz * weights.x
                             + (u_model[joints.y + 1u] * vertex).xyz * weights.y
                             + (u_model[joints.z + 1u] * vertex).xyz * weights.z
                             + (u_model[joints.w + 1u] * vertex).xyz * weights.w;
                    #endif
                    gl_Position = u_modelViewProj * vec4(skinned, 1.0);
                }
            ]],

            fragment =
            [[
                #version 430
                #include <codea/common.glsl>

                #if defined(SPIRV)
                layout(std140, binding = 0) uniform FragUniforms {
                    vec4 polygonOffset;
                };
                #else
                uniform vec4 polygonOffset;
                #endif

                layout (location = 0) out vec4 FragColor;

                // Stands in for a depth bias, which bgfx doesn't have, so that surfaces don't
                // shadow themselves where they slope away from the light
                void main()
                {
                    float depth = gl_FragCoord.z;
                    float slope = max(abs(dFdx(depth)), abs(dFdy(depth)));
                    gl_FragDepth = depth + slope * polygonOffset.x + polygonOffset.y / 16777216.0;
                }
            ]],
        }
    }
}
