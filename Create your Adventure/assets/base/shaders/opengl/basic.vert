#version 460 core

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec2 aTextureCoordinates;
layout (location = 2) in vec4 aAtlasRegion; // ═══ U0, V0, U1, V1

out vec2 vTextureCoordinates;
out vec4 vAtlasRegion;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;

void main()
{
    gl_Position         = uProjection * uView * uModel * vec4(aPosition, 1.0);
    vTextureCoordinates = aTextureCoordinates;
    vAtlasRegion        = aAtlasRegion;
}