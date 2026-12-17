using System.Numerics;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Menu3DScene
{
    void ApplyLighting(Ds2Menu3DModel m)
    {
        var set = m.Lights;
        _shader.SetVec3("uAmbient", set.Ambience);
        Span<Vector3> dirDir = stackalloc Vector3[4];
        Span<Vector3> dirColor = stackalloc Vector3[4];
        Span<Vector3> pointPos = stackalloc Vector3[8];
        Span<Vector3> pointColor = stackalloc Vector3[8];
        Span<Vector3> pointRadius = stackalloc Vector3[8];
        Span<Vector3> spotPos = stackalloc Vector3[8];
        Span<Vector3> spotDir = stackalloc Vector3[8];
        Span<Vector3> spotColor = stackalloc Vector3[8];
        Span<Vector3> spotParams = stackalloc Vector3[8];
        Span<Vector3> spotOuter = stackalloc Vector3[8];
        int dc = 0, pc = 0, sc = 0;
        var rot = m.Transform;
        foreach (var light in set.Lights)
        {
            var color = light.Color * light.Intensity;
            switch (light.Type)
            {
                case Core.Assets.Ds2LightSourceType.Infinite when dc < 4:
                    dirDir[dc] = Vector3.TransformNormal(light.Direction, rot);
                    dirColor[dc] = color;
                    dc++;
                    break;
                case Core.Assets.Ds2LightSourceType.Point when pc < 8:
                    pointPos[pc] = Vector3.Transform(light.Position, rot);
                    pointColor[pc] = color;
                    pointRadius[pc] = new Vector3(light.InnerRadius, light.OuterRadius, 0f);
                    pc++;
                    break;
                case Core.Assets.Ds2LightSourceType.Spot when sc < 8:
                    spotPos[sc] = Vector3.Transform(light.Position, rot);
                    spotDir[sc] = Vector3.TransformNormal(light.Direction, rot);
                    spotColor[sc] = color;
                    spotParams[sc] = new Vector3(light.InnerRadius, light.OuterRadius,
                        MathF.Cos(light.InnerCone));
                    spotOuter[sc] = new Vector3(MathF.Cos(light.OuterCone), 0f, 0f);
                    sc++;
                    break;
            }
        }
        _shader.SetInt("uDirCount", dc);
        if (dc > 0)
        {
            _shader.SetVec3Array("uDirDir", dirDir[..dc]);
            _shader.SetVec3Array("uDirColor", dirColor[..dc]);
        }
        _shader.SetInt("uPointCount", pc);
        if (pc > 0)
        {
            _shader.SetVec3Array("uPointPos", pointPos[..pc]);
            _shader.SetVec3Array("uPointColor", pointColor[..pc]);
            _shader.SetVec3Array("uPointRadius", pointRadius[..pc]);
        }
        _shader.SetInt("uSpotCount", sc);
        if (sc > 0)
        {
            _shader.SetVec3Array("uSpotPos", spotPos[..sc]);
            _shader.SetVec3Array("uSpotDir", spotDir[..sc]);
            _shader.SetVec3Array("uSpotColor", spotColor[..sc]);
            _shader.SetVec3Array("uSpotParams", spotParams[..sc]);
            _shader.SetVec3Array("uSpotOuter", spotOuter[..sc]);
        }
    }
}
