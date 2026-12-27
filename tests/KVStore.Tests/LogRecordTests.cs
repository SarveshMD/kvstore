using System.Buffers.Binary;
using System.IO.Hashing;
using FluentAssertions;

namespace KVStore.Tests;

public class LogRecordTests
{
    [Fact]
    public void TestEncodeLength()
    {
        LogRecord logRecord = new(1000, false, "a", "b");

        byte[] bytes = logRecord.Encode();

        bytes.Length.Should().Be(23);
    }

    [Theory]
    [InlineData(1000, false, "abcd", "hijklm")]
    [InlineData(1989, false, "a", "")]
    [InlineData(1940238, true, "a", "")]
    [InlineData(2026, true, "", "")]
    [InlineData(14, false, "வணக்கம் 🙏", "안녕하세요 👻")]
    public void TestEncodeAndDecodeRoundTrip(long timestamp, bool isTombstone, string key, string value)
    {
        LogRecord logRecord = new(timestamp, isTombstone, key, value);

        byte[] bytes = logRecord.Encode();

        LogRecord decodedLogRecord = LogRecord.Decode(bytes);

        decodedLogRecord.Should().BeEquivalentTo(logRecord);
    }

    [Theory]
    [InlineData(1000, false, "abcd", "hijklm")]
    [InlineData(1989, false, "a", "")]
    [InlineData(1940238, true, "a", "")]
    [InlineData(2026, true, "", "")]
    [InlineData(14, false, "வணக்கம் 🙏", "안녕하세요 👻")]
    public void Encode_WhenIdenticalLogRecord_ProducesIdenticalBytes(long timestamp, bool isTombstone, string key, string value)
    {
        LogRecord logRecordOne = new(timestamp, isTombstone, key, value);
        LogRecord logRecordTwo = new(timestamp, isTombstone, key, value);

        Span<byte> spanOfOne = logRecordOne.Encode();
        Span<byte> spanOfTwo = logRecordTwo.Encode();

        spanOfOne.SequenceEqual(spanOfTwo).Should().BeTrue();
    }

    [Fact]
    public void Encode_WhenTombstoneDiffers_ProducesDifferentCrc32()
    {
        LogRecord logRecordOne = new(19842343, true, "hello", "world");
        LogRecord logRecordTwo = new(19842343, false, "hello", "world");

        byte[] bytesOfOne = logRecordOne.Encode();
        byte[] bytesOfTwo = logRecordTwo.Encode();

        bytesOfOne.AsSpan()[..4].SequenceEqual(bytesOfTwo.AsSpan()[..4]).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(12)]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(24)]
    public void Decode_OnCorruptedByte_ThrowsInvalidDataException(int idx)
    {
        LogRecord logRecord = new(1024, false, "ab", "cd"); // should be 21 + 4 = 25 bytes

        byte[] bytes = logRecord.Encode();

        bytes[idx] ^= 0xFF; // corrupt

        Action act = () => LogRecord.Decode(bytes);
        act.Should().Throw<InvalidDataException>().WithMessage("Computed and Stored Crc32 values do not match");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(20)]
    public void Decode_OnTruncatedBytesLowerThanHeaderSize_ThrowsInvalidDataException(int length)
    {
        LogRecord logRecord = new(1024, false, "ab", "cd"); // 21 + 4 = 25 bytes

        byte[] bytes = logRecord.Encode();

        Action act = () => LogRecord.Decode(bytes[..length]);
        act.Should().Throw<InvalidDataException>().WithMessage("Record Size is lower than Header Length");
    }

    [Theory]
    [InlineData(21)]
    [InlineData(22)]
    [InlineData(29)]
    [InlineData(30)]
    public void Decode_OnTruncatedBytesGreaterThanHeaderSize_ThrowsInvalidDataException(int length)
    {
        LogRecord logRecord = new(1024, false, "abcde", "fghij"); // 21 + 10 = 31 bytes

        byte[] bytes = logRecord.Encode();

        Action act = () => LogRecord.Decode(bytes[..length]);
        act.Should().Throw<InvalidDataException>().WithMessage("Computed and Stored Crc32 values do not match");
    }

    [Theory]
    [InlineData(21)]
    [InlineData(22)]
    [InlineData(23)]
    [InlineData(24)]
    public void Decode_OnTruncatedBytesAndRecomputedCrc32_ThrowsInvalidDataException(int length)
    {
        LogRecord logRecord = new(1024, false, "abcde", "fghij"); // 21 + 10 = 31 bytes

        byte[] bytes = logRecord.Encode()[..length];
        Span<byte> s = bytes;

        Crc32.Hash(s[4..], s[..4]);

        Action act = () => LogRecord.Decode(bytes);
        act.Should().Throw<InvalidDataException>().WithMessage("Invalid Key/Value Sizes");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(250)]
    public void Decode_OnAppendedBytes_ThrowsInvalidDataException(int length)
    {
        LogRecord logRecord = new(1024, false, "ab", "cd"); // 21 + 4 = 25 bytes

        byte[] bytes = logRecord.Encode();

        byte[] garbage = new byte[length];
        garbage.AsSpan().Fill(0xFF);

        Action act = () => LogRecord.Decode([.. bytes, .. garbage]);
        act.Should().Throw<InvalidDataException>().WithMessage("Computed and Stored Crc32 values do not match");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(250)]
    public void Decode_OnAppendedBytesAndRecomputedCrc32_ThrowsInvalidDataException(int length)
    {
        LogRecord logRecord = new(1024, false, "ab", "cd"); // 21 + 4 = 25 bytes

        byte[] bytes = logRecord.Encode();

        byte[] garbage = new byte[length];
        garbage.AsSpan().Fill(0xFF);

        byte[] badBytes = [.. bytes, .. garbage];
        Span<byte> s = badBytes;

        Crc32.Hash(s[4..], s[..4]);

        Action act = () => LogRecord.Decode(badBytes);
        act.Should().Throw<InvalidDataException>().WithMessage("Invalid Key/Value Sizes");
    }


    [Theory]
    [InlineData(-1, 2)]
    [InlineData(2, -1)]
    [InlineData(4, 2)]
    [InlineData(2, 4)]
    [InlineData(int.MaxValue, 4)]
    public void Decode_OnCorruptSizeAndRecomputedCrc32_ThrowsInvalidDataException(int keySize, int valSize)
    {
        LogRecord logRecord = new(1024, false, "ab", "cd"); // 21 + 4 = 25 bytes

        byte[] bytes = logRecord.Encode();
        Span<byte> s = bytes;

        BinaryPrimitives.WriteInt32LittleEndian(s[12..16], keySize); // actual keySize = 2
        BinaryPrimitives.WriteInt32LittleEndian(s[16..20], valSize); // actual valSize = 2

        Crc32.Hash(s[4..], s[..4]);

        Action act = () => LogRecord.Decode(bytes);
        act.Should().Throw<InvalidDataException>().WithMessage("Invalid Key/Value Sizes");
    }

    [Theory]
    [InlineData(0x02)]
    [InlineData(0x13)]
    [InlineData(0xFF)]
    [InlineData(0x44)]
    [InlineData(0x09)]
    public void Decode_OnInvalidTombstoneByteAndRecomputedCrc32_ThrowsInvalidDataException(byte tombstoneByte)
    {
        LogRecord logRecord = new(1024, false, "ab", "cd");

        byte[] bytes = logRecord.Encode();
        Span<byte> s = bytes;

        s[20] = tombstoneByte;

        Crc32.Hash(s[4..], s[..4]);

        Action act = () => LogRecord.Decode(bytes);
        act.Should().Throw<InvalidDataException>().WithMessage("Tombstone byte cannot be non-0/1");
    }

    [Theory]
    [InlineData(1000, false, "abc", "def")]
    [InlineData(1000, true, "ab", "de")]
    [InlineData(12345, true, "empty", "")]
    [InlineData(67890, false, "", "")]
    [InlineData(10439, false, "key", "value")]
    public void GetRecordSize_OnValidHeaders_ReturnsCorrectSize(long timestamp, bool isTombstone, string key, string value)
    {
        LogRecord logRecord = new(timestamp, isTombstone, key, value);

        int expectedRecordSize = LogRecord.HeaderLength + key.Length + value.Length;

        byte[] bytes = logRecord.Encode();
        ReadOnlySpan<byte> s = bytes;

        int returnedRecordSize = LogRecord.GetRecordSize(s[..LogRecord.HeaderLength]);

        returnedRecordSize.Should().Be(expectedRecordSize);
    }

    [Theory]
    [InlineData(-1, 2)]
    [InlineData(2, -1)]
    [InlineData(-1, -2)]
    [InlineData(-104, 234)]
    public void GetRecordSize_OnInvalidKeyValueSizes_ThrowsInvalidDataException(int keySize, int valSize)
    {
        LogRecord logRecord = new(1024, false, "ab", "cd");

        byte[] bytes = logRecord.Encode();
        Span<byte> s = bytes;

        BinaryPrimitives.WriteInt32LittleEndian(s[12..16], keySize);
        BinaryPrimitives.WriteInt32LittleEndian(s[16..20], valSize);

        // couldn't use s[..LogRecord.HeaderLength] because spans cannot be passed into lambda functions

        Action action = () => LogRecord.GetRecordSize(bytes.AsSpan()[..LogRecord.HeaderLength]);

        action.Should().Throw<InvalidDataException>().WithMessage("Invalid header - negative keySize or valSize");
    }
}
