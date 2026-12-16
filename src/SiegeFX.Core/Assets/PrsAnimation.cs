using System.Numerics;

namespace SiegeFX.Core.Assets;

/// <summary>
/// A Dungeon Siege skeletal animation clip parsed from a <c>.prs</c> file. PRS is a
/// flat sequence of FourCC-tagged chunks — <c>ANIM</c> header, then any of
/// <c>NOTE</c>/<c>TRCR</c>/<c>RKEY</c>/<c>KLST</c>, terminated by <c>AEND</c> + <c>INFO</c>.
///
/// The authoritative reference is GPG's <c>PRSImport.ms</c> (siege_max MaxScript). This
/// loader ports its layout faithfully; axis/scale conventions (Max's Z-up vs GL's Y-up)
/// are deferred to the runtime skinning path rather than baked in at load time.
/// </summary>
public sealed class PrsAnimation
{
    public uint AnimVersion { get; }
    public int NumBones { get; }
    /// <summary>Clip length in seconds (the key-time floats are normalized 0..1, so
    /// the real time at a key is <c>key.time * AnimLength</c>).</summary>
    public float AnimLength { get; }
    public Vector3 RootTravel { get; }
    public IReadOnlyList<string> BoneNames { get; }
    public IReadOnlyList<NoteEvent> Notes { get; }
    public KeyList? RootKeys { get; }
    /// <summary>One entry per bone, indexed by the same order as <see cref="BoneNames"/>.
    /// May be null for bones the animator didn't key; empty key lists are also valid.</summary>
    public IReadOnlyList<KeyList?> BoneKeys { get; }
    /// <summary>Number of tracers: parsed tracer blocks when TRCR is
    /// understood (v3 has one tracer with N samples; v5 has one block per
    /// tracer), otherwise the raw TRCR header count from the resync fallback.</summary>
    public int TracerCount { get; }
    /// <summary>Parsed TRCR tracer trails. Empty when the TRCR payload was an
    /// unknown/opaque layout and had to be skipped by resync.</summary>
    public IReadOnlyList<PrsTracer> Tracers { get; }
    public IReadOnlyList<string> InfoStrings { get; }

    private PrsAnimation(
        uint animVersion, int numBones, float animLength, Vector3 rootTravel,
        IReadOnlyList<string> boneNames, IReadOnlyList<NoteEvent> notes,
        KeyList? rootKeys, IReadOnlyList<KeyList?> boneKeys,
        int tracerCount, IReadOnlyList<PrsTracer> tracers, IReadOnlyList<string> infoStrings)
    {
        AnimVersion = animVersion;
        NumBones = numBones;
        AnimLength = animLength;
        RootTravel = rootTravel;
        BoneNames = boneNames;
        Notes = notes;
        RootKeys = rootKeys;
        BoneKeys = boneKeys;
        TracerCount = tracerCount;
        Tracers = tracers;
        InfoStrings = infoStrings;
    }

    // FourCC tags on disk: "ANIM" etc. are read as little-endian u32 with the first
    // byte in the low byte — so these constants match the disk order when loaded.
    private const uint TagAnim = 0x4D494E41; // 'ANIM'
    private const uint TagNote = 0x45544F4E; // 'NOTE'
    private const uint TagTrcr = 0x52435254; // 'TRCR'
    private const uint TagRkey = 0x59454B52; // 'RKEY'
    private const uint TagKlst = 0x54534C4B; // 'KLST'
    private const uint TagAend = 0x444E4541; // 'AEND'
    private const uint TagInfo = 0x4F464E49; // 'INFO'

    public static PrsAnimation Load(byte[] data)
    {
        var r = new Reader(data);

        if (r.ReadU32() != TagAnim)
            throw new InvalidDataException("prs: missing ANIM tag");
        var animVersion = r.ReadU32();
        // Known PRS versions ship across the Dungeon Siege games: v3 (DS1, the
        // layout PRSImport.ms documents), the older legacy pair v0x0202 + v0x0302
        // emitted by an earlier siege_max revision, and DS2's v4 + v5. The ANIM
        // header, NOTE, TRCR, AEND and INFO chunks are identical across all five.
        // The keylist chunks differ only for the legacy pair:
        //   * v3 / v4 / v5 RKEY/KLST split keys into a rotation list (time + quat
        //     = 20 bytes) followed by a position list (time + vec3 = 16 bytes),
        //     with both counts in the chunk header (nrk, npk). DS2 v4/v5 KLST
        //     chunks carry chunk version 4/5 but keep this exact layout (verified
        //     across DS2 Objects.ds2res: 33 v4 + 2,526 v5 clips; quats unit).
        //   * v0x0202 / v0x0302 RKEY/KLST collapse the lists into a single combined
        //     stream of 32-byte (time, quat[xyzw], vec3) bundles, with only nrk in
        //     the header (no npk field).
        // The runtime AnimationRuntime path consumes RotKey/PosKey arrays, so the
        // legacy branch fans the combined stream back into matching parallel lists.
        bool legacyKeys = animVersion is 0x202u or 0x302u;
        if (animVersion is not (3 or 4 or 5) && !legacyKeys)
            throw new NotSupportedException($"prs: anim version 0x{animVersion:X} not supported (only v3, v0x202, v0x302, v4, v5)");
        var sizeTextField = r.ReadU32();
        var numBones = (int)r.ReadU32();
        var animLength = r.ReadF32();
        var rootTravel = r.ReadVec3();
        _ = r.ReadQuat();  // unkrot1 — purpose unclear; PRSImport.ms doesn't consume it either.
        _ = r.ReadQuat();  // unkrot2 — same.
        _ = r.ReadF32();   // unk float — same.

        // Bone-name text blob: null-terminated strings, each padded to 4-byte alignment.
        // sizeTextField is the total bytes including padding; we read exactly that span.
        var boneNames = new List<string>(numBones);
        var textEnd = r.Position + (int)sizeTextField;
        while (r.Position < textEnd)
        {
            var start = r.Position;
            while (r.Position < textEnd && data[r.Position] != 0) r.Position++;
            var name = System.Text.Encoding.ASCII.GetString(data, start, r.Position - start);
            boneNames.Add(name);
            // Consume null + pad to 4-byte alignment (count = name.Length + 1 null).
            var consumed = (r.Position - start) + 1;
            var pad = (4 - (consumed % 4)) % 4;
            r.Position += 1 + pad;
        }
        // Defensive: if the text blob over-ran (rare), snap to the declared end.
        r.Position = textEnd;

        // The text blob must yield exactly numBones names; a mismatch would desync the
        // BoneNames index space from the bone-keyed KLST chunks below. Downstream
        // AnimationRuntime maps ASP bone names to PRS indices via BoneNames, so a short
        // read would silently drop keyed bones; a long read would index past the KLST
        // key array. Either is an asset bug worth failing loud.
        if (boneNames.Count != numBones)
            throw new InvalidDataException(
                $"prs: bone-name blob yielded {boneNames.Count} names but header declared {numBones}");

        var notes = new List<NoteEvent>();
        KeyList? rootKeys = null;
        var boneKeys = new KeyList?[numBones];
        var tracerCount = 0;
        IReadOnlyList<PrsTracer> tracers = Array.Empty<PrsTracer>();
        var infoStrings = new List<string>();

        while (true)
        {
            var tag = r.ReadU32();
            if (tag == TagAend)
            {
                // AEND is followed immediately by an INFO sub-section with authoring
                // strings (animator name, tool versions, etc.). Best-effort parse.
                if (r.Remaining >= 4 && r.PeekU32() == TagInfo)
                {
                    r.ReadU32();
                    var infoCount = (int)r.ReadU32();
                    // DS2 v4/v5 INFO strings are not guaranteed to carry a trailing NUL
                    // before EOF (the last string runs to the end of the file).
                    var allowEofTerminator = animVersion is 4u or 5u;
                    for (var i = 0; i < infoCount; i++) infoStrings.Add(ReadCString(r, allowEofTerminator));
                }
                break;
            }

            switch (tag)
            {
                case TagNote:
                    _ = r.ReadU32(); // chunk version
                    var nnotes = (int)r.ReadU32();
                    for (var i = 0; i < nnotes; i++)
                        notes.Add(new NoteEvent(r.ReadF32(), r.ReadU32()));
                    break;

                case TagTrcr:
                {
                    // Tracer data — weapon-trail samples. v3 (DS1/DS2-v3): 8-byte
                    // (start,end) header then N samples with N=count. v5 (DS2):
                    // chunk count is the number of tracer blocks, each a 48-byte
                    // header (start at +4, end at +8, N at +44) followed by N
                    // samples; N = (end-start)*240+1. Each sample set is a
                    // struct-of-arrays: N row-major 3x3 rotations (36 bytes each,
                    // orthonormal det +1) then N positions (12 bytes each). Any
                    // layout/sample that fails validation falls back to the old
                    // 4-byte-aligned tag resync below (canary: fb stance-1
                    // a_c_gah_fb_fs1_at.prs TRCR ver=3 count=81, 3896 bytes).
                    var trcrVersion = r.ReadU32();
                    var rawCount = (int)r.ReadU32();
                    int payloadStart = r.Position;
                    if (TryReadTracers(r.Data, payloadStart, trcrVersion, rawCount, numBones,
                            out var parsedTracers, out int payloadEnd))
                    {
                        tracers = parsedTracers;
                        tracerCount = parsedTracers.Count;
                        r.Position = payloadEnd;
                        break;
                    }
                    tracerCount = rawCount;
                    int found = -1;
                    for (int p = payloadStart; p + 8 <= r.Length; p += 4)
                    {
                        uint candidate = BitConverter.ToUInt32(r.Data, p);
                        if (candidate != TagRkey && candidate != TagKlst && candidate != TagAend)
                            continue;
                        if (candidate == TagAend)
                        {
                            // AEND has no chunk-version / count field, so accept directly.
                            found = p;
                            break;
                        }
                        // RKEY / KLST: validate the chunk-version u32 is small (shipped DS1
                        // uses 1 or 3) and, for KLST, that the bone index is in range.
                        uint chunkVer = BitConverter.ToUInt32(r.Data, p + 4);
                        if (chunkVer > 16) continue;
                        if (candidate == TagKlst)
                        {
                            if (p + 12 > r.Length) continue;
                            uint klstBoneIdx = BitConverter.ToUInt32(r.Data, p + 8);
                            if (klstBoneIdx >= (uint)numBones) continue;
                        }
                        found = p;
                        break;
                    }
                    if (found < 0)
                        throw new InvalidDataException(
                            $"prs: TRCR resync failed — no RKEY/KLST/AEND with plausible header found after offset 0x{payloadStart:X}");
                    r.Position = found;
                    break;
                }

                case TagRkey:
                    _ = r.ReadU32(); // chunk version
                    rootKeys = legacyKeys ? ReadCombinedKeyList(r) : ReadKeyList(r);
                    break;

                case TagKlst:
                    _ = r.ReadU32(); // chunk version
                    var boneIdx = (int)r.ReadU32();
                    _ = r.ReadU32(); // text offset into the name blob — we already have names.
                    if ((uint)boneIdx >= (uint)numBones)
                        throw new InvalidDataException($"prs: KLST bone index {boneIdx} out of range ({numBones} bones)");
                    boneKeys[boneIdx] = legacyKeys ? ReadCombinedKeyList(r) : ReadKeyList(r);
                    break;

                default:
                    throw new InvalidDataException($"prs: unknown chunk tag 0x{tag:X8} at offset 0x{r.Position - 4:X}");
            }
        }

        return new PrsAnimation(animVersion, numBones, animLength, rootTravel,
            boneNames, notes, rootKeys, boneKeys, tracerCount, tracers, infoStrings);
    }

    private static KeyList ReadKeyList(Reader r)
    {
        var nrk = (int)r.ReadU32();
        var npk = (int)r.ReadU32();
        var rot = new RotKey[nrk];
        for (var i = 0; i < nrk; i++)
            rot[i] = new RotKey(r.ReadF32(), r.ReadQuat());
        var pos = new PosKey[npk];
        for (var i = 0; i < npk; i++)
            pos[i] = new PosKey(r.ReadF32(), r.ReadVec3());
        return new KeyList(rot, pos);
    }

    // v0x0202 / v0x0302 keylist: nrk only (no npk), then nrk * 32-byte combined keys
    // laid out as (time, qx, qy, qz, qw, px, py, pz). Verified against the wraith
    // (v0x202, 45 keys * 32 = 1440 bytes data, 1665 unit quats across RKEY + 36 KLST),
    // the skeleton-guard pose anim (v0x302, 2 keys per chunk, 62 unit quats over 30
    // KLST + 1 RKEY) and a swamp-stinger 2-frame pose (v0x202, 35 KLST + 1 RKEY, 72
    // unit quats). All 1799 quats normalize within 1e-6, times stride 1/12s monotonic.
    private static KeyList ReadCombinedKeyList(Reader r)
    {
        var nrk = (int)r.ReadU32();
        var rot = new RotKey[nrk];
        var pos = new PosKey[nrk];
        for (var i = 0; i < nrk; i++)
        {
            var t = r.ReadF32();
            var q = r.ReadQuat();
            var p = r.ReadVec3();
            rot[i] = new RotKey(t, q);
            pos[i] = new PosKey(t, p);
        }
        return new KeyList(rot, pos);
    }

    private static string ReadCString(Reader r, bool allowEofTerminator = false)
    {
        // INFO strings are null-terminated ASCII packed back-to-back (no length prefix,
        // no alignment padding). Matches PRSImport.ms's ReadString, which loops ReadByte
        // until a 0x00 terminator. DS2 v4/v5 may omit the final terminator, so those
        // versions treat EOF as the end of the last string.
        var start = r.Position;
        while (r.Position < r.Length && r.Data[r.Position] != 0) r.Position++;
        if (r.Position >= r.Length)
        {
            if (allowEofTerminator)
                return System.Text.Encoding.ASCII.GetString(r.Data, start, r.Position - start);
            throw new InvalidDataException("prs: INFO string ran past EOF without terminator");
        }
        var s = System.Text.Encoding.ASCII.GetString(r.Data, start, r.Position - start);
        r.Position++; // skip the null
        return s;
    }


    private static bool TryReadTracers(byte[] data, int payloadStart, uint version,
        int rawCount, int numBones, out IReadOnlyList<PrsTracer> tracers, out int payloadEnd)
    {
        tracers = Array.Empty<PrsTracer>();
        payloadEnd = payloadStart;
        if (rawCount <= 0 || rawCount > 1_000_000) return false;
        var result = new List<PrsTracer>();
        var pos = payloadStart;
        if (version == 3)
        {
            if (pos + 8 > data.Length) return false;
            var start = BitConverter.ToSingle(data, pos);
            var end = BitConverter.ToSingle(data, pos + 4);
            if (!ValidTracerTimes(start, end, rawCount)) return false;
            var rotations = pos + 8;
            var positions = rotations + rawCount * 36;
            pos = positions + rawCount * 12;
            if (pos > data.Length || !IsChunkBoundary(data, pos, numBones)) return false;
            if (!TryReadTracerSamples(data, rotations, positions, rawCount, out var samples)) return false;
            result.Add(new PrsTracer(start, end, samples));
        }
        else if (version == 5)
        {
            for (var b = 0; b < rawCount; b++)
            {
                if (pos + 48 > data.Length) return false;
                var start = BitConverter.ToSingle(data, pos + 4);
                var end = BitConverter.ToSingle(data, pos + 8);
                var nRaw = BitConverter.ToUInt32(data, pos + 44);
                if (nRaw == 0 || nRaw > 1_000_000) return false;
                var n = (int)nRaw;
                if (!ValidTracerTimes(start, end, n)) return false;
                var rotations = pos + 48;
                var positions = rotations + n * 36;
                pos = positions + n * 12;
                if (pos > data.Length) return false;
                if (!TryReadTracerSamples(data, rotations, positions, n, out var samples)) return false;
                result.Add(new PrsTracer(start, end, samples));
            }
            if (!IsChunkBoundary(data, pos, numBones)) return false;
        }
        else return false;
        payloadEnd = pos;
        tracers = result;
        return true;
    }

    private static bool ValidTracerTimes(float start, float end, int n)
    {
        if (!float.IsFinite(start) || !float.IsFinite(end) || n <= 0) return false;
        var expected = (end - start) * PrsTracer.SampleRateHz + 1f;
        return MathF.Abs(expected - n) <= 0.05f;
    }

    private static bool IsChunkBoundary(byte[] data, int pos, int numBones)
    {
        if (pos + 4 > data.Length) return false;
        var tag = BitConverter.ToUInt32(data, pos);
        if (tag == TagAend) return true;
        if (tag != TagRkey && tag != TagKlst) return false;
        if (pos + 8 > data.Length || BitConverter.ToUInt32(data, pos + 4) > 16) return false;
        if (tag == TagKlst)
            return pos + 12 <= data.Length && BitConverter.ToUInt32(data, pos + 8) < (uint)numBones;
        return true;
    }

    private static bool TryReadTracerSamples(byte[] data, int rotationsStart, int positionsStart,
        int n, out List<PrsTracerSample> samples)
    {
        samples = new List<PrsTracerSample>(n);
        for (var i = 0; i < n; i++)
        {
            var r = rotationsStart + i * 36;
            float m0 = BitConverter.ToSingle(data, r), m1 = BitConverter.ToSingle(data, r + 4),
                m2 = BitConverter.ToSingle(data, r + 8), m3 = BitConverter.ToSingle(data, r + 12),
                m4 = BitConverter.ToSingle(data, r + 16), m5 = BitConverter.ToSingle(data, r + 20),
                m6 = BitConverter.ToSingle(data, r + 24), m7 = BitConverter.ToSingle(data, r + 28),
                m8 = BitConverter.ToSingle(data, r + 32);
            if (!IsRotation3x3(m0, m1, m2, m3, m4, m5, m6, m7, m8)) return false;
            var p = positionsStart + i * 12;
            float px = BitConverter.ToSingle(data, p), py = BitConverter.ToSingle(data, p + 4),
                pz = BitConverter.ToSingle(data, p + 8);
            if (!float.IsFinite(px) || !float.IsFinite(py) || !float.IsFinite(pz)) return false;
            var rotation = new Matrix4x4(m0, m1, m2, 0, m3, m4, m5, 0, m6, m7, m8, 0, 0, 0, 0, 1);
            samples.Add(new PrsTracerSample(rotation, new Vector3(px, py, pz)));
        }
        return true;
    }

    private static bool IsRotation3x3(float a0, float a1, float a2, float b0, float b1, float b2,
        float c0, float c1, float c2)
    {
        const float tol = 1e-2f;
        var n0 = a0 * a0 + a1 * a1 + a2 * a2;
        var n1 = b0 * b0 + b1 * b1 + b2 * b2;
        var n2 = c0 * c0 + c1 * c1 + c2 * c2;
        if (MathF.Abs(n0 - 1) > tol || MathF.Abs(n1 - 1) > tol || MathF.Abs(n2 - 1) > tol) return false;
        var d01 = a0 * b0 + a1 * b1 + a2 * b2;
        var d02 = a0 * c0 + a1 * c1 + a2 * c2;
        var d12 = b0 * c0 + b1 * c1 + b2 * c2;
        if (MathF.Abs(d01) > tol || MathF.Abs(d02) > tol || MathF.Abs(d12) > tol) return false;
        var det = a0 * (b1 * c2 - b2 * c1) - a1 * (b0 * c2 - b2 * c0) + a2 * (b0 * c1 - b1 * c0);
        return det > 0.9f;
    }

    public readonly record struct NoteEvent(float Time, uint Token);

    public readonly record struct RotKey(float Time, Quaternion Rotation);
    public readonly record struct PosKey(float Time, Vector3 Position);

    public sealed class KeyList
    {
        public IReadOnlyList<RotKey> RotKeys { get; }
        public IReadOnlyList<PosKey> PosKeys { get; }
        public KeyList(IReadOnlyList<RotKey> rot, IReadOnlyList<PosKey> pos)
        {
            RotKeys = rot;
            PosKeys = pos;
        }
    }

    private sealed class Reader
    {
        public byte[] Data { get; }
        public int Position;
        public int Length => Data.Length;
        public int Remaining => Data.Length - Position;

        public Reader(byte[] data) { Data = data; }

        public uint ReadU32()
        {
            if (Position + 4 > Data.Length) throw new EndOfStreamException("prs: unexpected EOF reading u32");
            var v = BitConverter.ToUInt32(Data, Position);
            Position += 4;
            return v;
        }
        public uint PeekU32()
        {
            if (Position + 4 > Data.Length) throw new EndOfStreamException("prs: unexpected EOF peeking u32");
            return BitConverter.ToUInt32(Data, Position);
        }
        public float ReadF32()
        {
            if (Position + 4 > Data.Length) throw new EndOfStreamException("prs: unexpected EOF reading f32");
            var v = BitConverter.ToSingle(Data, Position);
            Position += 4;
            return v;
        }
        public Vector3 ReadVec3() => new(ReadF32(), ReadF32(), ReadF32());
        public Quaternion ReadQuat() => new(ReadF32(), ReadF32(), ReadF32(), ReadF32());
    }
}


/// <summary>One parsed DS2/DS1 TRCR tracer trail: N samples at 240 Hz across
/// [StartTime, EndTime] (N = round((EndTime - StartTime) * 240) + 1).
/// Each sample stores a row-major 3x3 orthonormal rotation matrix in the
/// upper-left of <see cref="PrsTracerSample.Rotation"/> plus a local position.
/// The TRCR header bytes beyond start/end/count (v5 flags, packed color-ish
/// words, scalar) are not yet semantically identified and stay unexposed.</summary>
public sealed class PrsTracer
{
    public const float SampleRateHz = 240f;
    public float StartTime { get; }
    public float EndTime { get; }
    public IReadOnlyList<PrsTracerSample> Samples { get; }
    public int SampleCount => Samples.Count;

    public PrsTracer(float startTime, float endTime, IReadOnlyList<PrsTracerSample> samples)
    {
        StartTime = startTime;
        EndTime = endTime;
        Samples = samples;
    }

    public float SampleTime(int index) => StartTime + index / SampleRateHz;
}

/// <summary>One tracer sample: row-major 3x3 rotation (identity elsewhere in
/// the 4x4 matrix) and a local-space position vector.</summary>
public readonly record struct PrsTracerSample(Matrix4x4 Rotation, Vector3 Position);
