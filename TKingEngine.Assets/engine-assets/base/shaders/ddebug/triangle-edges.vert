#version 450

layout(push_constant, row_major) uniform Transform
{
    mat4 model;
    mat4 view;
    mat4 projection;
    vec2 viewport;
} transform;

layout(location = 0) in vec3 inPosition;

void main()
{
    gl_Position = vec4(inPosition, 1.0) * transform.model * transform.view * transform.projection;
}
