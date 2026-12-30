using FluentAssertions;

namespace KVStore.Tests;

public sealed class KVEngineTests : IDisposable
{
    private readonly KVEngine _kvEngine;
    private readonly string _logFilePath;

    public KVEngineTests()
    {
        _logFilePath = Path.GetTempFileName();
        _kvEngine = new KVEngine(_logFilePath);
    }

    [Theory]
    [InlineData("harry", "potter")]
    [InlineData("abcd", "efgh")]
    [InlineData("empty value", "")]
    [InlineData("", "empty key")]
    [InlineData("an absurdly long key : 239487 ikvnqpo2384u93284 u982vlakj-3982 u(*&2394(!$_!+]/\\ \n /t\t))",
    "a normal sized value")]
    [InlineData("non-ascii 💀😶‍🌫️🤦✨🙄", "ГлавнаяТопКаталогСоревнованияТренировкиАрхивГруппыРейтингEduAPIКалендарьПомощь")]
    public void PutAndGet_RoundTrip_ReturnsCorrectValue(string key, string val)
    {

        _kvEngine.Put(key, val);
        var roundTripVal = _kvEngine.Get(key);

        roundTripVal.Should().Be(val);
    }

    [Fact]
    public void PutSameKeyTwiceAndGet_LatestWins_ReturnsLatestValue()
    {
        string key = "abcdefg";
        string valOne = "hijklmnopqrst";
        string valTwo = "latest value";

        _kvEngine.Put(key, valOne);
        _kvEngine.Put(key, valTwo);
        var returnedVal = _kvEngine.Get(key);

        returnedVal.Should().Be(valTwo);
    }

    [Fact]
    public void GetNonExistentKey_ReturnsNull()
    {
        string nonExistentKey = "harry";

        var returnedVal = _kvEngine.Get(nonExistentKey);

        returnedVal.Should().BeNull();
    }

    [Fact]
    public void GetAfterDelete_ReturnsNull()
    {
        string key = "hermione";
        string val = "granger";

        _kvEngine.Put(key, val);
        _kvEngine.Delete(key);
        var returnedVal = _kvEngine.Get(key);

        returnedVal.Should().BeNull();
    }

    [Theory]
    [InlineData("harry", "potter")]
    [InlineData("abcd", "efgh")]
    [InlineData("empty value", "")]
    [InlineData("", "empty key")]
    [InlineData("an absurdly long key : 239487 ikvnqpo2384u93284 u982vlakj-3982 u(*&2394(!$_!+]/\\ \n /t\t))",
    "a normal sized value")]
    [InlineData("non-ascii 💀😶‍🌫️🤦✨🙄", "ГлавнаяТопКаталогСоревнованияТренировкиАрхивГруппыРейтингEduAPIКалендарьПомощь")]
    public void GetAfterReopen_ReturnsCorrectValue(string key, string val)
    {
        string tmpFilePath = Path.GetTempFileName();

        try
        {
            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Put(key, val);
            }

            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Get(key).Should().Be(val);
            }
        }
        finally
        {
            File.Delete(tmpFilePath);
        }
    }

    [Fact]
    public void GetAfterReopen_InvalidatesDeletedAndKeepsLatest_ReturnsCorrectValues()
    {
        string tmpFilePath = Path.GetTempFileName();

        string key1 = "The Hunger Games";
        string val1 = "Catching Fire";
        string latestVal1 = "Sunrise on the Reaping";

        string key2 = "Avengers";
        string val2 = "Doomsday";

        try
        {
            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Put(key1, val1); // { "The Hunger Games": "Catching Fire" }
                engine.Put(key2, val2); // { "Avengers": "Doomsday" }
                engine.Put(key1, latestVal1); // { "The Hunger Games": "Sunrise on the Reaping" }
                engine.Delete(key2); // { DEL "Avengers" }
            }

            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Get(key1).Should().Be(latestVal1);
                engine.Get(key2).Should().BeNull();
            }
        }
        finally
        {
            File.Delete(tmpFilePath);
        }
    }

    [Theory]
    [InlineData(1)] // just the last byte of val
    [InlineData(16)] // all of key + val
    [InlineData(25)] // KeySize, ValSize, tombstone, key, val
    [InlineData(36)] // three bytes of CRC, TimeStamp, KeySize, ValSize, tombstone, key, val
    [InlineData(37)] // the whole record
    public void KVEngine_TornWrite_DropsCorruptRecordFromFileAndPreservesValidRecords(int chopLength)
    {
        string tmpFilePath = Path.GetTempFileName();

        string key1 = "The Hunger Games";
        string val1 = "Catching Fire";

        string key2 = "Avengers"; // length: 8
        string val2 = "Doomsday"; // length: 8
        // total record length = 21 + 8 + 8 = 37 (maximum safe bytes to chop)

        string key3 = "Dune";
        string val3 = "Part Two";

        try
        {
            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Put(key1, val1);
                engine.Put(key2, val2);
            }

            // chop chopLength bytes off
            using (var stream = new FileStream(
                path: tmpFilePath,
                mode: FileMode.Open,
                access: FileAccess.Write
            ))
            {
                long newLength = Math.Max(0, stream.Length - chopLength);
                stream.SetLength(newLength);
            }

            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Get(key1).Should().Be(val1);
                engine.Get(key2).Should().BeNull();
                engine.Put(key3, val3);
            }

            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Get(key1).Should().Be(val1);
                engine.Get(key2).Should().BeNull();
                engine.Get(key3).Should().Be(val3);
            }
        }
        finally
        {
            File.Delete(tmpFilePath);
        }
    }

    [Theory]
    [InlineData(0)]  // value byte (considering 0-indexed from the end - this flips the last byte) (last byte in record)
    [InlineData(15)] // key byte
    [InlineData(16)] // tombstone byte
    [InlineData(32)] // timestamp byte
    [InlineData(36)] // crc byte (first byte in record)
    public void KVEngine_FlippingLastRecordBytes_DropsCorruptRecordFromFileAndPreservesValidRecords(int distanceFromEnd)
    {
        string tmpFilePath = Path.GetTempFileName();

        string key1 = "The Hunger Games";
        string val1 = "Catching Fire";

        string key2 = "Avengers"; // length: 8
        string val2 = "Doomsday"; // length: 8
        // total record length = 21 + 8 + 8 = 37

        string key3 = "Dune";
        string val3 = "Part Two";

        try
        {
            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Put(key1, val1);
                engine.Put(key2, val2);
            }

            using (var stream = new FileStream(
                path: tmpFilePath,
                mode: FileMode.Open,
                access: FileAccess.ReadWrite
            ))
            {
                long offset = stream.Length - distanceFromEnd - 1; // offset from start of file
                stream.Position = offset;

                int curr = stream.ReadByte();
                curr.Should().NotBe(-1, "the offset to corrupt must be inside the file");

                stream.Position = offset;
                stream.WriteByte((byte)(curr ^ 0xFF));
            }

            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Get(key1).Should().Be(val1);
                engine.Get(key2).Should().BeNull();
                engine.Put(key3, val3);
            }

            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Get(key1).Should().Be(val1);
                engine.Get(key2).Should().BeNull();
                engine.Get(key3).Should().Be(val3);
            }
        }
        finally
        {
            File.Delete(tmpFilePath);
        }
    }


    [Theory]
    [InlineData(0)] // crc
    [InlineData(4)] // timestamp
    [InlineData(20)] // tombstone
    [InlineData(30)] // key
    [InlineData(40)] // value
    public void KVEngine_FlippingFirstRecordBytes_ThrowsImmediately(int offset)
    {
        string tmpFilePath = Path.GetTempFileName();

        string key1 = "The Hunger Games"; // length: 16
        string val1 = "Catching Fire"; // length: 13
        // total record length: 21 + 16 + 13 = 50

        string key2 = "Avengers";
        string val2 = "Doomsday";

        try
        {
            long fileLength;
            using (var engine = new KVEngine(tmpFilePath))
            {
                engine.Put(key1, val1);
                engine.Put(key2, val2);
            }

            using (var stream = new FileStream(
                path: tmpFilePath,
                mode: FileMode.Open,
                access: FileAccess.ReadWrite
            ))
            {
                fileLength = stream.Length;
                stream.Position = offset;

                int curr = stream.ReadByte();
                curr.Should().NotBe(-1, "the offset to corrupt must be inside the file");

                stream.Position = offset;
                stream.WriteByte((byte)(curr ^ 0xFF));
            }

            Action action = () => new KVEngine(tmpFilePath);

            action.Should().Throw<InvalidDataException>();

            new FileInfo(tmpFilePath).Length.Should().Be(fileLength);
        }
        finally
        {
            File.Delete(tmpFilePath);
        }
    }

    public void Dispose()
    {
        _kvEngine.Dispose();
        File.Delete(_logFilePath);
    }
}
