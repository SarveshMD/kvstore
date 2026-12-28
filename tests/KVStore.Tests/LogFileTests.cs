using FluentAssertions;

namespace KVStore.Tests;

public sealed class LogFileTests : IDisposable
{
    private readonly string _logFilePath;
    private readonly LogFile _logFile;

    public LogFileTests()
    {
        _logFilePath = Path.GetTempFileName();
        _logFile = new LogFile(_logFilePath);
    }

    [Fact]
    public void Append_OnPassingValidRecordWithNewTempFile_ReturnsZero()
    {
        LogRecord logRecord = new LogRecord(1000, false, "abcd", "efgh");
        long res = _logFile.Append(logRecord);

        res.Should().Be(0);
    }

    [Fact]
    public void Append_OnPassingNonExistentFile_CreatesItAndReturnsZero()
    {
        LogRecord logRecord = new LogRecord(1000, false, "abcd", "efgh");

        string randomFileName = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            using (LogFile logFile = new LogFile(randomFileName))
            {
                long res = logFile.Append(logRecord);
                res.Should().Be(0);
            }
        }
        finally
        {
            File.Delete(randomFileName);
        }
    }

    [Fact]
    public void AppendAndReadAtRoundTrip_OnValidLogRecord_WritesAndReadsIdenticalLogRecord()
    {
        LogRecord logRecord = new LogRecord(1000, false, "abcd", "efgh");

        long position = _logFile.Append(logRecord);

        LogRecord readLogRecord = _logFile.ReadAt(position);

        readLogRecord.Should().BeEquivalentTo(logRecord);
    }

    [Fact]
    public void AppendAndReadAt_SecondAppendAndReadAt_DoesNotBreakFirst()
    {
        LogRecord logRecordOne = new LogRecord(1000, false, "abcd", "efgh");
        LogRecord logRecordTwo = new LogRecord(2048, false, "hermione", "granger");

        long posOne = _logFile.Append(logRecordOne);
        long posTwo = _logFile.Append(logRecordTwo);

        LogRecord readLogRecordOne = _logFile.ReadAt(posOne);
        LogRecord readLogRecordTwo = _logFile.ReadAt(posTwo);

        readLogRecordOne.Should().BeEquivalentTo(logRecordOne);
        readLogRecordTwo.Should().BeEquivalentTo(logRecordTwo);

        // this test implicitly verifies:
        //   * posTwo is exactly the start position of where logRecordTwo was written
        //   * not writing another assertion for it was a deliberate choice
    }

    [Fact]
    public void AppendAndReadAt_AfterClosingFileAndReopening_ReturnsIdenticalLogRecord()
    {
        LogRecord logRecord = new LogRecord(1000, false, "abcd", "efgh");
        string randomFileName = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            long pos;

            using (LogFile writer = new LogFile(randomFileName))
            {
                pos = writer.Append(logRecord);
            }

            LogRecord readLogRecord;

            using (LogFile reader = new LogFile(randomFileName))
            {
                readLogRecord = reader.ReadAt(pos);
            }

            readLogRecord.Should().BeEquivalentTo(logRecord);
        }
        finally
        {
            File.Delete(randomFileName);
        }
    }

    public void Dispose()
    {
        _logFile.Dispose();
        File.Delete(_logFilePath);
    }
}
