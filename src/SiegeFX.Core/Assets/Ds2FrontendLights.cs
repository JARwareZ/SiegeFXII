using System.Globalization;
using System.Numerics;

namespace SiegeFX.Core.Assets;

public enum Ds2LightSourceType { Infinite, Point, Spot }

/// <summary>One authored notification ramp on a frontend light.</summary>
public sealed class Ds2FrontendLightNotification
{
    public required string Name { get; init; }
    public bool Ramp { get; init; }
    public float RampDuration { get; init; }
    public float StartIntensity { get; init; }
    public float EndIntensity { get; init; }
}

/// <summary>One authored notification ramp on an element's ambience.</summary>
public sealed class Ds2FrontendAmbienceNotification
{
    public required string Name { get; init; }
    public bool Ramp { get; init; }
    public float RampDuration { get; init; }
    public uint StartAmbienceArgb { get; init; }
    public uint AmbienceArgb { get; init; }
}

/// <summary>A frontend 3D element light from frontend_lights.gas.</summary>
public sealed class Ds2FrontendLight
{
    public Ds2LightSourceType Type { get; init; }
    /// <summary>0xAARRGGBB authored color.</summary>
    public uint ColorArgb { get; init; }
    public Vector3 Direction { get; init; }
    public Vector3 Position { get; init; }
    public float Intensity { get; init; }
    public float InnerCone { get; init; }
    public float OuterCone { get; init; }
    public float InnerRadius { get; init; }
    public float OuterRadius { get; init; }
    public IReadOnlyList<Ds2FrontendLightNotification> Notifications { get; init; } =
        Array.Empty<Ds2FrontendLightNotification>();

    public Vector3 Color => Ds2FrontendLights.ToColorVector(ColorArgb);
}

/// <summary>Ambience + lights attached to one frontend 3D element.</summary>
public sealed class Ds2FrontendLightSet
{
    public required string Name { get; init; }
    public uint AmbienceArgb { get; init; }
    public IReadOnlyList<Ds2FrontendLight> Lights { get; init; } = Array.Empty<Ds2FrontendLight>();
    public IReadOnlyList<Ds2FrontendAmbienceNotification> Notifications { get; init; } =
        Array.Empty<Ds2FrontendAmbienceNotification>();
    public Vector3 Ambience => Ds2FrontendLights.ToColorVector(AmbienceArgb);
}

/// <summary>
/// Parses /ui/config/frontend_lights/frontend_lights.gas: per-element
/// ambience, infinite/point/spot lights and notification ramps for the DS2
/// frontend 3D scene. Values stay raw and convertible; rendering conventions
/// belong to the runtime.
/// </summary>
public sealed partial class Ds2FrontendLights
{
    readonly Dictionary<string, Ds2FrontendLightSet> _elements =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, Ds2FrontendLightSet> Elements => _elements;

    public Ds2FrontendLightSet? Get(string elementName) =>
        _elements.TryGetValue(elementName, out var s) ? s : null;

    internal static Vector3 ToColorVector(uint argb) => new(
        ((argb >> 16) & 0xFF) / 255f,
        ((argb >> 8) & 0xFF) / 255f,
        (argb & 0xFF) / 255f);
}
