#version 430
#include <codea/common.glsl>

layout (location = POSITION) in vec3 position;
uniform float isSurface;
uniform mat4 previousClip;
out vec4 previous;

void main()
{
    // Match the arithmetic in the surface shader so large world coordinates
    // produce the same depth for the visibility test.
    mat4 m = u_model[0];
    vec4 world = position.x * m[0] + (position.y * m[1] + (position.z * m[2] + m[3]));
    gl_Position = isSurface > 0.0 ? u_viewProj * world : u_modelViewProj * vec4(position, 1);
    previous = previousClip * vec4(position, 1);
}
