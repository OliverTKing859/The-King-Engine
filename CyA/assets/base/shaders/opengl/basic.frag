#version 460 core

in vec2 vTextureCoordinates;
in vec4 vAtlasRegion; // ═══ x=U0, y=V0, z=U1, w=V1

out vec4 FragColor;

uniform sampler2D   uTexture;
uniform int         uDebugTriColor;
uniform vec4        uDebugColor;

void main()
{
    if (uDebugTriColor == 1)
    {
        FragColor = uDebugColor; // ═══ Consistent debug color
        return;
    }

    // ═══ Tiling within the atlas region
    // ═══ fract() maps 0–N back to 0–1
    // ═══ Then scale to the specific atlas region of this vertex
    vec2 atlasMin   = vAtlasRegion.xy;
    vec2 atlasMax   = vAtlasRegion.zw;
    vec2 tileUV     = fract(vTextureCoordinates) * (atlasMax - atlasMin) + atlasMin;
    
    FragColor = texture(uTexture, tileUV);
}