#version 330 core

layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec2 aTexCoord;
layout(location = 3) in vec4 aColor;
layout(location = 4) in float aPart; // share of the vertex that hangs on the first bone, only read with smxPartOnly

out vec2 texCoord;
out vec4 color;

out float fogDepth;   // eye-space depth in GAME units (used by the in-game LIT fog)
out vec3 Normal_cameraspace;
out vec3 LightDirection_cameraspace;
flat out int NormalIsZero;

uniform mat4 view;
uniform mat4 projection;
uniform vec3 CameraPosition;

// View > SMX Options > Enable Swing And rot And Tex movement: the SMX motion of the object this mesh belongs to.
// smxMotion = 0 -> the mesh is drawn exactly as loaded.
uniform int smxMotion;
uniform mat4 smxRot;      // rotation applied around the object origin: inverse(initial rotation) * animated rotation
uniform vec3 smxPivot;    // object origin (editor units)
uniform vec3 smxMove;     // way of the object from its place (editor units), only used by the ANM preview
uniform int smxPartOnly;  // ANM preview, FIRST_CHILD: only that share of the vertex moves
uniform vec3 smxUv;       // texture scroll (u, v, unused)

void main(void)
{
    texCoord = aTexCoord;
    color = aColor;

    vec3 basePos = aPosition;
    vec3 baseNormal = aNormal;
    if (smxMotion != 0)
    {
        basePos = (vec4(aPosition - smxPivot, 1.0) * smxRot).xyz + smxPivot + smxMove;
        baseNormal = (vec4(aNormal, 0.0) * smxRot).xyz;
        if (smxPartOnly != 0)
        {
            basePos = mix(aPosition, basePos, aPart);
            baseNormal = mix(aNormal, baseNormal, aPart);
        }
        texCoord = aTexCoord + smxUv.xy;
    }

    // aPosition is already in world space (this loader transforms vertices on the CPU, unlike
    // NewAge's RoomShaderVert.vert which transforms them here via mRotation/mPosition/mScale
    // uniforms). So there's no model matrix step here - aPosition IS the world position already.
    vec4 worldPos = vec4(basePos, 1.0);
    gl_Position = worldPos * view * projection;

    // distance along the view axis, GX fog works on this. Editor world units are game units / 100.
    fogDepth = -(worldPos * view).z * 100.0;

    NormalIsZero = 0;
    if (aNormal.x == 0.0 && aNormal.y == 0.0 && aNormal.z == 0.0)
    {
        NormalIsZero = 1;
    }

    // aNormal is already rotated into world space AND normalized on the CPU (see
    // RoomSmdLoader.cs BuildBaseMeshes / normalization step), so it only needs to be carried
    // into camera space here, matching NewAge's Normal_cameraspace exactly (NewAge computes it
    // as `view * vec4(vertex_normal, 1)` after its own vertex-shader rotation step - same math,
    // just with the rotation+normalization already applied before upload instead of here).
    Normal_cameraspace = (view * vec4(baseNormal, 1.0)).xyz;

    // Vector from the vertex to the camera (light source), in camera space - matches NewAge's
    // LightDirection_cameraspace computation (light position == camera position).
    vec3 vertexPosition_cameraspace = (view * worldPos).xyz;
    vec3 EyeDirection_cameraspace = vec3(0.0, 0.0, 0.0) - vertexPosition_cameraspace;
    vec3 LightPosition_cameraspace = (view * vec4(CameraPosition, 1.0)).xyz;
    LightDirection_cameraspace = LightPosition_cameraspace + EyeDirection_cameraspace;
}
