# Log

- _23rd December 2026_
  - NeetCode150: 1D-DP: Partition Equal Subset Sum
  - KVStore init
  - next step: design the initial record format and encode/decode methods

- _24th December 2026_
  - Read a bit of Fermat's Last Theorem book
  - Learned about K-V store internals in much more detail
  - Decided on the "Record" format
  - Learned to work with bytes in C# - `byte[]`, `Span<byte>`, `BinaryPrimitives`
  - Built the LogRecord class, implemented Encode and Decode and a couple basic tests
  - Learned about CRC: implementation, how and why it works - [How do CRCs work?
    ](https://www.youtube.com/watch?v=izG7qT0EpBw)
  - NeetCode150: 2D-DP/Combinatorics: Unique Paths
  - next step: implement CRC and add tests for it, and thoroughly test `LogRecord`

- _25th December 2026_
  - Implemented CRC using `Crc32.Hash()`
  - Added `InvalidDataException` for invalid input `byte[]` inside `Decode` method
  - Added a lot of tests for LogRecord Decode class, with `Theory` and `InlineData` and for multiple error paths
  - Tested Crc32 invalidating bad `byte[]` thoroughly
  - Cloned `microsoft/garnet`. Read an old fixed issue (#62). Learned what `PX` is
  - NeetCode150: 2D-DP: Longest Common Subsequence
  - next steps:
    - read DDIA chapter 2
    - learn how to write encoded records (`byte[]`) to files, and how to read them back
    - start implementing LogFile class

- _26th December 2026_
  - Read a bit of Chapter 2 of DDIA
  - NeetCode150: 2D-DP: Best Time to Buy & Sell Stock with Cooldown
  - Add skeleton LogFile.cs with constructor
  - next steps:
    - implement Append and ReadAt methods of LogFile
    - read about reliability and fault tolerance

- _27th December 2026_
  - NeetCode150: 2D-DP: Coin Change II
  - Implement `LogFile.Append`, `LogFile.ReadAt`, `LogRecord.GetRecordSize`
  - Write a few tests for `LogRecord.GetRecordSize` (passed)
  - next steps:
    - (from yesterday): read about reliability and fault tolerance
    - write tests for `LogFile.Append` and `LogFile.ReadAt`
    - think about `PUT`, `GET` and `DELETE`

- _28th December 2026_
  - Add `LogFile.Dispose`, write `LogFileTests.cs` (passed)
  - Decide on `PUT`, `GET`, `DELETE` design and tests
  - NeetCode150: 2D-DP: Target Sum (brute force, top-down dp, bottom-up dp)
  - next steps:
    - (past): read DDIA
    - implement the kvstore engine class with `PUT`, `GET`, `DELETE`

- _29th December 2026_
  - Create `KVEngine` class with methods `KVEngine.Put`, `KVEngine.Get` and `KVEngine.Delete`
  - Write `KVEngine.Tests` class and unit test KVEngine methods (passed)
  - NeetCode150: Greedy: Maximum Subarray
  - Read DDIA: Reliability and Fault Tolerance
  - next steps:
    - write a test in `KVEngine.Tests` that fails, because currently KVEngine can't rebuild its dictionary `_index` when reopening a log file
    - implement building the `Dictionary<string,long>` in `KVEngine` constructor when reopening a log file
    - test the reconstructed `KVEngine._index`

- _30th December 2026_
  - Write a few tests in `KVEngine.Tests` that break without rebuilding `KVEngine._index`
  - Implement rebuilding the `_index` in constructor. Implement `LogFile.Scan` method. Learn about `yield return`
  - NeetCode150: 2DDP: Interleaving String (brute force, top-down dp)

- _31st December 2026_
  - NeetCode150: 2DDP: Interleaving String (bottom-up dp, then optimized to time and space complexity of O(pq) from O(pqr))
  - Read the original `Bitcask` paper.
  - Read _Navigating Large, Unfamiliar Codebases_ blog post
  - Read about Software Design Patterns (MVC, MVVM, MVT and such)
  - next steps:
    - basic CI: github actions
    - decide how to measure throughput: a simple C# console application right here inside `kvstore/` ?
    - read DDIA chap2. finish and write some notes
