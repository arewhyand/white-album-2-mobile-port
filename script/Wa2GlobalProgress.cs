// SPDX-License-Identifier: Apache-2.0
using System;
using System.IO;
using System.Buffers.Binary;

// WA2's original byte layout, held in memory until an atomic publication.
// Unknown/reserved bytes survive migration; only the storage envelope is new.
public sealed class Wa2GlobalProgress
{
    public const int Size = 0x26A000;
    private readonly string _path;
    private readonly byte[] _bytes;
    public bool Dirty { get; private set; }
    public bool Recovered { get; }
    public static void Validate(byte[] bytes)
    {
        if (bytes.Length != Size) throw new InvalidDataException("Global progress has an invalid size.");
    }
    public Wa2GlobalProgress(string path)
    {
        _path = path;
        string source = ReaderSaveStore.Resolve(path, Validate);
        if (source == null)
        {
            if (File.Exists(path) || File.Exists(path + ".previous"))
                throw new InvalidDataException("Global progress and its recovery copy are damaged. The files were preserved; restore a backup before continuing.");
            _bytes = new byte[Size]; Dirty = true; Flush();
        }
        else { _bytes = ReaderSaveStore.Payload(ReaderSaveStore.ReadBounded(source)); Recovered = source != path; }
    }
    private static int Checked(int offset, int count)
    {
        if (offset < 0 || offset > Size - count) throw new ArgumentOutOfRangeException(nameof(offset));
        return offset;
    }
    public byte ReadByte(int offset) => _bytes[Checked(offset, 1)];
    public int ReadInt(int offset) => BinaryPrimitives.ReadInt32LittleEndian(_bytes.AsSpan(Checked(offset, 4), 4));
    public void WriteByte(int offset, byte value)
    {
        Checked(offset, 1); if (_bytes[offset] == value) return;
        _bytes[offset] = value; Dirty = true;
    }
    public void WriteInt(int offset, int value)
    {
        if (ReadInt(offset) == value) return;
        BinaryPrimitives.WriteInt32LittleEndian(_bytes.AsSpan(offset, 4), value); Dirty = true;
    }
    public void Flush()
    {
        if (!Dirty) return;
        ReaderSaveStore.Write(_path, _bytes, Validate);
        Dirty = false;
    }
    public void Close() => Flush();
}
