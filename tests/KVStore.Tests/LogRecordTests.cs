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

    [Fact]
    public void TestEncodeAndDecode()
    {
        LogRecord logRecord = new(1000, false, "abcd", "efghijkl");

        byte[] bytes = logRecord.Encode();

        LogRecord decodedLogRecord = LogRecord.Decode(bytes);

        byte[] decodedLogBytes = decodedLogRecord.Encode();

        logRecord.Should().BeEquivalentTo(decodedLogRecord);
        bytes.AsSpan().SequenceEqual(decodedLogBytes).Should().BeTrue();
    }

    [Fact]
    public void TestIdenticalCrc()
    {
        LogRecord logRecordOne = new(19842343, true, "hello", "world");
        LogRecord logRecordTwo = new(19842343, true, "hello", "world");

        byte[] bytesOfOne = logRecordOne.Encode();
        byte[] bytesOfTwo = logRecordTwo.Encode();

        bytesOfOne.AsSpan().SequenceEqual(bytesOfTwo).Should().BeTrue();
    }

    [Fact]
    public void TestDifferentCrc()
    {
        LogRecord logRecordOne = new(19842343, true, "hello", "world");
        LogRecord logRecordTwo = new(19842343, false, "hello", "world");

        byte[] bytesOfOne = logRecordOne.Encode();
        byte[] bytesOfTwo = logRecordTwo.Encode();

        bytesOfOne.SequenceEqual(bytesOfTwo).Should().BeFalse();
    }
}
