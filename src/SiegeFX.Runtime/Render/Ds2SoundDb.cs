using SiegeFX.Core.Assets;
using SiegeFX.Core.Tank;

namespace SiegeFX.Runtime.Render;

/// <summary>DS2 sounddb.gas material matrix. DS2 authors rows with the
/// event sub-block name folded into the colon key
/// (<c>src:dest:event:normal_sounds:* = sound;</c>), whereas DS1 uses the
/// four-part form parsed by <see cref="SoundDb.LoadMaterialMatrix"/>. Used
/// only as a fallback when the DS1 parser returns no rows.</summary>
internal static class Ds2SoundDb
{
    public static (IReadOnlyDictionary<string, string> Matrix,
                   IReadOnlyList<string> Diagnostics)
        LoadMaterialMatrix(TankReader logicTank)
    {
        var diags = new List<string>();
        var matrix = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        byte[] bytes;
        try { bytes = logicTank.ExtractToMemory(SoundDb.TankPath); }
        catch (Exception ex)
        {
            diags.Add($"{SoundDb.TankPath}: extract failed: {ex.Message}");
            return (matrix, diags);
        }
        GasDocument doc;
        try { doc = GasDocument.Load(bytes); }
        catch (Exception ex)
        {
            diags.Add($"{SoundDb.TankPath}: parse failed: {ex.Message}");
            return (matrix, diags);
        }
        foreach (var root in doc.Roots)
        {
            if (!root.Header.Trim().Equals("sounddb", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var attr in root.Attributes)
            {
                var parts = attr.Name.Split(':', StringSplitOptions.TrimEntries);
                if (parts.Length != 5) continue;
                if (!parts[3].Equals("normal_sounds", StringComparison.OrdinalIgnoreCase) &&
                    !parts[3].Equals("intense_sounds", StringComparison.OrdinalIgnoreCase)) continue;
                if (parts[4] != "*") continue;
                var snd = attr.Value.Trim().Trim('"');
                if (snd.Length == 0) continue;
                matrix[$"{parts[0]}|{parts[1]}|{parts[2]}".ToLowerInvariant()] = snd;
            }
        }
        if (matrix.Count == 0) diags.Add($"{SoundDb.TankPath}: no DS2 material-matrix rows parsed");
        return (matrix, diags);
    }
}
