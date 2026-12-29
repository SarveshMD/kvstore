namespace KVStore;

public sealed class KVEngine : IDisposable
{
    private readonly LogFile _logFile;
    private readonly Dictionary<string, long> _index;

    public KVEngine(string filePath)
    {
        _logFile = new LogFile(filePath);
        _index = [];
    }

    public void Put(string key, string value)
    {
        LogRecord logRecord = new LogRecord(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), false, key, value);

        long appendPos = _logFile.Append(logRecord);

        _index[key] = appendPos;
    }

    public string? Get(string key)
    {
        if (!_index.TryGetValue(key, out long getPos))
        {
            return null;
        }

        LogRecord logRecord = _logFile.ReadAt(getPos);
        return logRecord.Value;
    }

    public void Delete(string key)
    {
        if (!_index.ContainsKey(key))
        {
            return;
        }

        LogRecord logRecord = new LogRecord(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), true, key, "");

        _logFile.Append(logRecord);

        _index.Remove(key);
    }

    public void Dispose()
    {
        _logFile.Dispose();
    }
}

