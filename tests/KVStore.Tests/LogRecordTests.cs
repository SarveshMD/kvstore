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
        bytes.Should().BeEqualTo(decodedLogBytes);
    }

}
