using SiegeFX.Core.Tank;

namespace SiegeFX.Runtime.Render;

/// <summary>Opened audio tanks (DS1 <c>Sound.dsres</c>, or DS2
/// <c>Sound1.ds2res</c> + <c>Sound2.ds2res</c>). Indexes every tank once and
/// resolves a clip by exact tank path first, then by basename: DS2 puts wavs
/// under /sound/gui, /sound/monster/... instead of DS1's /sound/effects, so
/// callers that only know the basename still find them.</summary>
internal sealed class SoundTankSet : IDisposable
{
    readonly List<TankFile> _files = new();
    readonly List<TankReader> _readers = new();
    readonly Dictionary<string, (TankReader Reader, string Path)> _byBasename =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<TankReader> Readers => _readers;
    public string Label { get; }
    public int TankCount => _readers.Count;

    SoundTankSet(string label) { Label = label; }

    public static SoundTankSet? Open(string label, IEnumerable<string> paths)
    {
        var set = new SoundTankSet(label);
        foreach (var path in paths)
        {
            if (!File.Exists(path)) continue;
            var tank = TankFile.Open(path);
            set._files.Add(tank);
            var reader = new TankReader(tank);
            set._readers.Add(reader);
            foreach (var file in reader.ListFiles())
            {
                var slash = file.LastIndexOf('/');
                var basename = slash < 0 ? file : file[(slash + 1)..];
                set._byBasename[basename] = (reader, file);
            }
        }
        if (set._readers.Count == 0)
        {
            set.Dispose();
            return null;
        }
        return set;
    }

    bool TryResolve(string requestedPath, out TankReader reader, out string actualPath)
    {
        foreach (var r in _readers)
        {
            if (r.TryGetFile(requestedPath, out _))
            {
                reader = r;
                actualPath = requestedPath;
                return true;
            }
        }
        var name = requestedPath[(requestedPath.LastIndexOf('/') + 1)..];
        if (_byBasename.TryGetValue(name, out var hit))
        {
            reader = hit.Reader;
            actualPath = hit.Path;
            return true;
        }
        reader = null!;
        actualPath = "";
        return false;
    }

    public bool TryGetFile(string requestedPath, out string actualPath) =>
        TryResolve(requestedPath, out _, out actualPath);

    public bool TryExtract(string requestedPath, out string actualPath, out byte[] bytes)
    {
        if (!TryResolve(requestedPath, out var reader, out actualPath))
        {
            bytes = Array.Empty<byte>();
            return false;
        }
        bytes = reader.ExtractToMemory(actualPath);
        return true;
    }

    public void Dispose()
    {
        foreach (var file in _files) file.Dispose();
        _files.Clear();
        _readers.Clear();
        _byBasename.Clear();
    }
}
