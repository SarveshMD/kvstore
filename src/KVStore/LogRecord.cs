using System.Buffers.Binary;
using System.Text;

namespace KVStore;

public class LogRecord
{
    private const int _headerLength = 21;
    private const int _intLength = 4;
    private const int _longLength = 8;
    private const int _timestampStartIndex = 4;
    private const int _keySizeStartIndex = 12;
    private const int _valSizeStartIndex = 16;
    private const int _tombstoneStartIndex = 20;

    public long Timestamp { get; }
    public bool IsTombstone { get; }
    public string Key { get; }
    public string Value { get; }

    public LogRecord(long timestamp, bool isTombstone, string key, string value)
    {
        Timestamp = timestamp;
        IsTombstone = isTombstone;
        Key = key;
        Value = value;
    }

    public byte[] Encode()
    {
        byte[] key = Encoding.UTF8.GetBytes(Key);
        byte[] val = Encoding.UTF8.GetBytes(Value);

        int keySize = key.Length;
        int valSize = val.Length;

        int valueStartIndex = _headerLength + keySize;

        byte isTombstoneByte = (byte)(IsTombstone ? 1 : 0);

        byte[] bytes = new byte[_headerLength + keySize + valSize];

        Span<byte> s = bytes;

        BinaryPrimitives.WriteInt64LittleEndian(s.Slice(_timestampStartIndex, _longLength), Timestamp);
        BinaryPrimitives.WriteInt32LittleEndian(s.Slice(_keySizeStartIndex, _intLength), keySize);
        BinaryPrimitives.WriteInt32LittleEndian(s.Slice(_valSizeStartIndex, _intLength), valSize);

        s[_tombstoneStartIndex] = isTombstoneByte;

        key.CopyTo(s.Slice(_headerLength, keySize));
        val.CopyTo(s.Slice(valueStartIndex, valSize));

        return bytes;
    }

    public static LogRecord Decode(byte[] bytes)
    {
        ReadOnlySpan<byte> s = bytes;

        long timestamp = BinaryPrimitives.ReadInt64LittleEndian(s.Slice(_timestampStartIndex, _longLength));
        int keySize = BinaryPrimitives.ReadInt32LittleEndian(s.Slice(_keySizeStartIndex, _intLength));
        int valSize = BinaryPrimitives.ReadInt32LittleEndian(s.Slice(_valSizeStartIndex, _intLength));
        byte isTombstoneByte = s[_tombstoneStartIndex];
        int valueStartIndex = _headerLength + keySize;

        bool isTombstone = isTombstoneByte == 1;

        string key = Encoding.UTF8.GetString(s.Slice(_headerLength, keySize));
        string value = Encoding.UTF8.GetString(s.Slice(valueStartIndex, valSize));

        return new LogRecord(timestamp, isTombstone, key, value);
    }
}
