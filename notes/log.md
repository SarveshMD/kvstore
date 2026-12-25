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
  - Cloned `microsoft/garnet`. Read a fixed issue (#62). Learned what `PX` is
  - NeetCode150: 2D-DP: Longest Common Subsequence
  - next steps:
    - read DDIA chapter 2
    - learn how to write encoded records (`byte[]`) to files, and how to read them back
    - start implementing LogFile class
