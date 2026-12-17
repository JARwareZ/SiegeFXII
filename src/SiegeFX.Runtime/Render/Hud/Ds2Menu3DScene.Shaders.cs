namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Menu3DScene
{
    const string VertexSource = @"#version 330 core
layout(location=0) in vec3 aPos;
layout(location=1) in vec3 aNormal;
layout(location=2) in vec2 aUv;
layout(location=3) in vec4 aWeights;
layout(location=4) in uvec4 aBones;
uniform mat4 uModel;
uniform mat4 uViewProj;
uniform mat4 uBones[64];
uniform int uSkinned;
out vec3 vNormal;
out vec2 vUv;
out vec3 vWorldPos;
void main()
{
    vec4 local; vec3 n;
    if (uSkinned != 0) {
        mat4 skin = aWeights.x * uBones[aBones.x]
                  + aWeights.y * uBones[aBones.y]
                  + aWeights.z * uBones[aBones.z]
                  + aWeights.w * uBones[aBones.w];
        local = skin * vec4(aPos, 1.0);
        n = mat3(skin) * aNormal;
    } else {
        local = vec4(aPos, 1.0);
        n = aNormal;
    }
    vec4 wp = uModel * local;
    gl_Position = uViewProj * wp;
    vWorldPos = wp.xyz;
    vNormal = mat3(uModel) * n;
    vUv = aUv;
}";

    const string FragmentSource = @"#version 330 core
in vec3 vNormal;
in vec2 vUv;
in vec3 vWorldPos;
uniform sampler2D uAlbedo;
uniform int uHasTexture;
uniform vec4 uTint;
uniform float uAlphaCutoff;
uniform int uUnlit;
uniform vec3 uAmbient;
uniform int uDirCount;
uniform vec3 uDirDir[4];
uniform vec3 uDirColor[4];
uniform int uPointCount;
uniform vec3 uPointPos[8];
uniform vec3 uPointColor[8];
uniform vec3 uPointRadius[8];
uniform int uSpotCount;
uniform vec3 uSpotPos[8];
uniform vec3 uSpotDir[8];
uniform vec3 uSpotColor[8];
uniform vec3 uSpotParams[8];
uniform vec3 uSpotOuter[8];
out vec4 FragColor;
void main()
{
    vec4 tex = (uHasTexture != 0) ? texture(uAlbedo, vUv) : vec4(1.0);
    if (tex.a < uAlphaCutoff) discard;
    vec3 lighting;
    if (uUnlit != 0) {
        lighting = vec3(1.0);
    } else {
        vec3 N = normalize(vNormal);
        lighting = uAmbient;
        for (int i = 0; i < uDirCount; ++i) {
            float ndl = max(dot(N, normalize(uDirDir[i])), 0.0);
            lighting += uDirColor[i] * ndl;
        }
        for (int i = 0; i < uPointCount; ++i) {
            vec3 toL = uPointPos[i] - vWorldPos;
            float dist = length(toL);
            float att = 1.0 - smoothstep(uPointRadius[i].x,
                max(uPointRadius[i].y, uPointRadius[i].x + 0.01), dist);
            if (att <= 0.001) continue;
            float ndl = max(dot(N, normalize(toL)), 0.0);
            lighting += uPointColor[i] * ndl * att;
        }
        for (int i = 0; i < uSpotCount; ++i) {
            vec3 toL = uSpotPos[i] - vWorldPos;
            float dist = length(toL);
            float att = 1.0 - smoothstep(uSpotParams[i].x,
                max(uSpotParams[i].y, uSpotParams[i].x + 0.01), dist);
            if (att <= 0.001) continue;
            float cosA = dot(normalize(-toL), normalize(uSpotDir[i]));
            float cone = smoothstep(uSpotOuter[i].x, uSpotParams[i].z, cosA);
            float ndl = max(dot(N, normalize(toL)), 0.0);
            lighting += uSpotColor[i] * ndl * att * cone;
        }
    }
    vec3 rgb = tex.rgb * uTint.rgb * lighting;
    FragColor = vec4(rgb, tex.a * uTint.a);
}";
}
