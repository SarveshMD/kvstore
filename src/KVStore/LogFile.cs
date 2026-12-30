
namespace KVStore;

public sealed class LogFile : IDisposable
{
    private readonly FileStream _stream;

    public LogFile(string filePath)
    {
        _stream = new FileStream(
            path: filePath,
            mode: FileMode.OpenOrCreate,
            access: FileAccess.ReadWrite
        );
    }

    public long Append(LogRecord logRecord)
    {
        byte[] bytes = logRecord.Encode();

        long endPosition = _stream.Seek(0, SeekOrigin.End);

        _stream.Write(bytes);

        return endPosition;
    }

    public LogRecord ReadAt(long position)
    {
        byte[] headerBytes = new byte[LogRecord.HeaderLength];
        Span<byte> headerSpan = headerBytes;

        _stream.Seek(position, SeekOrigin.Begin);
        _stream.ReadExactly(headerSpan);

        int recordSize = LogRecord.GetRecordSize(headerSpan);

        if (recordSize > _stream.Length - position)
        {
            throw new EndOfStreamException();
        }

        byte[] recordBytes = new byte[recordSize];
        Span<byte> recordSpan = recordBytes;

        _stream.Seek(position, SeekOrigin.Begin);
        _stream.ReadExactly(recordSpan);

        return LogRecord.Decode(recordBytes);
    }

    public IEnumerable<(LogRecord, long)> Scan()
    {
        long position = 0;

        while (position < _stream.Length)
        {
            LogRecord record;

            try
            {
                record = ReadAt(position);
            }
            catch (EndOfStreamException)
            {
                _stream.SetLength(position);
                break;
            }
            catch (InvalidDataException ex) when (
                ex.Message == LogRecord.CrcMismatchErrorMessage &&
                _stream.Position == _stream.Length
            )
            {
                _stream.SetLength(position);
                break;
            }

            long next = _stream.Position;

            yield return (record, position);
            position = next;
        }
    }

    public void Dispose()
    {
        _stream.Dispose();
    }
}
