
namespace KVStore;

public class LogFile
{
    public FileStream FileStream { get; }

    public LogFile(string filePath)
    {
        FileStream = new FileStream(
            path: filePath,
            mode: FileMode.OpenOrCreate,
            access: FileAccess.ReadWrite
        );
    }

    public long Append(LogRecord logRecord)
    {
        // byte[] bytes = logRecord.Encode();

        return 0;
    }

    public LogRecord ReadAt(long position)
    {
        return new LogRecord(1, false, "a", "b");
    }
}
