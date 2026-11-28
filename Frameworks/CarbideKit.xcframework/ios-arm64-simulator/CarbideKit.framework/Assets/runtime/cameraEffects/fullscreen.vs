#version 430
#include <codea/common.glsl>

layout (location = POSITION) in vec3 position;
layout (location = TEXCOORD0) in vec2 texcoord;

out vec2 uv;

void main()
{
    gl_Position = u_modelViewProj * vec4(position, 1.0);
    uv = texcoord;
}
