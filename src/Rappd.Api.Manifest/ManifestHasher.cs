using System.Buffers.Binary;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rappd.Api.Manifest;

internal class ManifestHasher : IDisposable
{
    private bool _disposed = false;
    private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

    private ManifestHasher AppendBytes(ReadOnlySpan<byte> bytes)
    {
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
        _hash.AppendData(length);
        _hash.AppendData(bytes);
        return this;
    }
    private ManifestHasher AppendEnumerable(IEnumerable enumerable)
    {
        int i = 0;
        foreach (var item in enumerable)
            Append(i++).Append(item);
        return this;
    }
    private ManifestHasher AppendNumber<T>(T number, int size, Action<Span<byte>, T> write)
    {
        Span<byte> buffer = stackalloc byte[size];
        write(buffer, number);
        AppendBytes(buffer);
        return this;
    }
    public ManifestHasher Append(object? data)
        => data switch
        {
            null => AppendBytes([]),
            bool b => AppendBytes([b ? (byte)1 : (byte)0]),
            string str => AppendBytes(Encoding.UTF8.GetBytes(str)),
            Guid guid => AppendBytes(guid.ToByteArray(bigEndian: true)),
            DateTime dt => Append(dt.Ticks),
            DateTimeOffset dto => Append(dto.ToUnixTimeSeconds()),
            byte b => AppendBytes([b]),
            short s => AppendNumber(s, sizeof(short), BinaryPrimitives.WriteInt16BigEndian),
            int i => AppendNumber(i, sizeof(int), BinaryPrimitives.WriteInt32BigEndian),
            long l => AppendNumber(l, sizeof(long), BinaryPrimitives.WriteInt64BigEndian),
            Int128 i128 => AppendNumber(i128, sizeof(long) * 2, BinaryPrimitives.WriteInt128BigEndian),
            ushort us => AppendNumber(us, sizeof(ushort), BinaryPrimitives.WriteUInt16BigEndian),
            uint ui => AppendNumber(ui, sizeof(uint), BinaryPrimitives.WriteUInt32BigEndian),
            ulong ul => AppendNumber(ul, sizeof(ulong), BinaryPrimitives.WriteUInt64BigEndian),
            UInt128 ui128 => AppendNumber(ui128, sizeof(ulong) * 2, BinaryPrimitives.WriteUInt128BigEndian),
            IEnumerable<byte> bytes => AppendBytes(bytes.ToArray()),
            IEnumerable enumerable => AppendEnumerable(enumerable),
            _ => AppendBytes(JsonSerializer.SerializeToUtf8Bytes(data))
        };

    public byte[] Finish()
        => _hash.GetHashAndReset();

    public void Dispose()
    {
        if (!_disposed)
        {
            _hash.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
