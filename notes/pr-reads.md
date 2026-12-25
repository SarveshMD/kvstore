# PR Reads

- _25th December 2026_
  - Issue: [The PX command does not seem to be supported](https://github.com/microsoft/garnet/issues/62)
  - Corresponding PR: [support PX in SET command](https://github.com/microsoft/garnet/pull/93)
  - What `PX` is:
    - The `PX` command lets users set expiration date in milliseconds, while `EX` command uses seconds. Essentially `PX` is used to set "Precise eXpiration".
    - Use: `SET key value PX milliseconds`
  - Today's todo: clone and run microsoft/garnet locally
