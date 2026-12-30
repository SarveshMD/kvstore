using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;

namespace KVStore;

public class LogRecord
{
    public const int HeaderLength = 21;
    private const int _intLength = 4;
    private const int _longLength = 8;
    private const int _crcStartIndex = 0;
    private const int _timestampStartIndex = 4;
    private const int _keySizeStartIndex = 12;
    private const int _valSizeStartIndex = 16;
    private const int _tombstoneStartIndex = 20;
    public const string CrcMismatchErrorMessage = "Computed and Stored Crc32 values do not match";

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
        int recordSize = HeaderLength + keySize + valSize;

        int valueStartIndex = HeaderLength + keySize;

        byte isTombstoneByte = (byte)(IsTombstone ? 1 : 0);

        byte[] bytes = new byte[recordSize];

        Span<byte> s = bytes;

        BinaryPrimitives.WriteInt64LittleEndian(s.Slice(_timestampStartIndex, _longLength), Timestamp);
        BinaryPrimitives.WriteInt32LittleEndian(s.Slice(_keySizeStartIndex, _intLength), keySize);
        BinaryPrimitives.WriteInt32LittleEndian(s.Slice(_valSizeStartIndex, _intLength), valSize);

        s[_tombstoneStartIndex] = isTombstoneByte;

        key.CopyTo(s.Slice(HeaderLength, keySize));
        val.CopyTo(s.Slice(valueStartIndex, valSize));

        Crc32.Hash(s.Slice(_timestampStartIndex, recordSize - _intLength), s.Slice(_crcStartIndex, _intLength));

        return bytes;
    }

    public static LogRecord Decode(byte[] bytes)
    {
        ReadOnlySpan<byte> s = bytes;

        int recordSize = bytes.Length;

        if (recordSize < HeaderLength)
        {
            throw new InvalidDataException("Record Size is lower than Header Length");
        }

        byte[] computedCrc32 = Crc32.Hash(s.Slice(_timestampStartIndex, recordSize - _intLength));
        ReadOnlySpan<byte> storedCrc32 = s.Slice(_crcStartIndex, _intLength);

        bool crcMatch = storedCrc32.SequenceEqual(computedCrc32);

        if (!crcMatch)
        {
            throw new InvalidDataException(CrcMismatchErrorMessage);
        }

        long timestamp = BinaryPrimitives.ReadInt64LittleEndian(s.Slice(_timestampStartIndex, _longLength));
        int keySize = BinaryPrimitives.ReadInt32LittleEndian(s.Slice(_keySizeStartIndex, _intLength));
        int valSize = BinaryPrimitives.ReadInt32LittleEndian(s.Slice(_valSizeStartIndex, _intLength));

        if (keySize < 0 || valSize < 0 || ((long)HeaderLength + keySize + valSize) != recordSize)
        {
            throw new InvalidDataException("Invalid Key/Value Sizes");
        }

        byte isTombstoneByte = s[_tombstoneStartIndex];
        int valueStartIndex = HeaderLength + keySize;

        if (isTombstoneByte != 1 && isTombstoneByte != 0)
        {
            throw new InvalidDataException("Tombstone byte cannot be non-0/1");
        }

        bool isTombstone = isTombstoneByte == 1;

        string key = Encoding.UTF8.GetString(s.Slice(HeaderLength, keySize));
        string value = Encoding.UTF8.GetString(s.Slice(valueStartIndex, valSize));

        return new LogRecord(timestamp, isTombstone, key, value);
    }

    public static int GetRecordSize(ReadOnlySpan<byte> headerSpan)
    {
        long keySize = BinaryPrimitives.ReadInt32LittleEndian(headerSpan.Slice(_keySizeStartIndex, _intLength));
        long valSize = BinaryPrimitives.ReadInt32LittleEndian(headerSpan.Slice(_valSizeStartIndex, _intLength));

        if (keySize < 0 || valSize < 0)
        {
            throw new InvalidDataException("Invalid header - negative keySize or valSize");
        }

        long res = HeaderLength + keySize + valSize;

        if (res > int.MaxValue)
        {
            throw new InvalidDataException($"Record Size greater than int.MaxValue: {int.MaxValue}");
        }

        return (int)res;
    }
}
