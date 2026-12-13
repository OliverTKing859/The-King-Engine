#version 450

// Shared debug marker representation: an instanced screen-space quad.
// The per-instance position comes from the bound instance buffer; the quad
// corners are generated procedurally from gl_VertexIndex.

layout(push_constant, row_major) uniform Transform
{
    mat4 model;
    mat4 view;
    mat4 projection;
    vec2 viewport;
} transform;

layout(location = 0) in vec3 inPosition;

const vec2 QuadCorners[6] = vec2[6](
    vec2(-1.0, -1.0),
    vec2( 1.0, -1.0),
    vec2( 1.0,  1.0),
    vec2(-1.0, -1.0),
    vec2( 1.0,  1.0),
    vec2(-1.0,  1.0));

void main()
{
    vec4 clip = vec4(inPosition, 1.0) * transform.model * transform.view * transform.projection;

    // 10 x 10 pixel quad: half extent is 5 px, expressed in NDC and scaled by w
    // so the marker keeps a constant screen size at any depth.
    vec2 corner = QuadCorners[gl_VertexIndex % 6];
    vec2 offset = corner * (vec2(10.0) / transform.viewport);
    clip.xy += offset * clip.w;

    gl_Position = clip;
}
