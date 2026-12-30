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

    public void Dispose()
    {
        _kvEngine.Dispose();
        File.Delete(_logFilePath);
    }
}
