using KVStore;
using FluentAssertions;
using Xunit;

namespace KVStore.Tests;

public class LogRecordTests
{
    [Fact]
    public void TestLength()
    {
        LogRecord logRecord = new(1000, false, "a", "b");

        byte[] bytes = logRecord.Encode();

        bytes.Length.Should().Be(23);
    }

}
