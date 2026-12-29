# Designing Data-Intensive Applications Notes

## Chapter 1: Trade-Offs In Data Systems Architecture

> 23rd December 2026

- Operational Systems vs Analytical Systems
  - _Operational Systems_
    - backend services where data is created
    - OLTP (Online Transaction Processing)
    - reads are "point queries" / fetches (by keys)
    - individual records CRUD pattern
    - eg: end user mobile / web app
  - _Analytical Systems_
    - services that serve analysts and data scientists
    - OLAP (Online Anlytical Processing)
    - reads are aggregates over large number of records / rows
    - writes are bulk imports (extract-transform-load)
    - eg: whatever business analysts use

- Systems of Record vs Derived Data
  - _Systems of Record_
    - source of truth, canonical version of the data
    - raw and unmodified
    - normalized (each fact represented exactly once)
  - _Derived Data_
    - transformed or processed copies of systems of record
    - can be re-created from original source

> 26th December 2026

## Chapter 2: Defining Nonfunctional Requirements

- Example of social network feed timeline (home page)
  - Polling
    - each client polls (queries) the server in regular time intervals for the latest feed
    - high cost of timeline reads - `O(following_count)`, `O(1)` writes
  - Fan-Out
    - precompute the results of the timeline query for each user and cache it (_materialization_)
    - serve timeline read requests from cache (_materialized view_)
    - new posts get pushed to all of the post's author's followers's respective precomputed cache
    - higher cost of writes (new posts) - `O(followers_count)`. much faster timeline reads (home page) - `O(1)` reads.

- Response Time
  - From the client's point of view `response_timestamp - request_timestamp`. Unit: s, ms, µs, etc.
  - Time between the moment the client makes the request and the moment the client receives the response.
- Throughput
  - The number of requests per second the system is processing.
- Maximum Throughput
  - The maximum number of requests per second the system _can_ process.
- Scalable
  - A scalable system's maximum throughput can be increased a lot by adding more hardware / computing resources (cpu, ram, gpu).

- Response Time vs Service Time vs Queueing Delay vs Latency

- Some more terms
  - Median (p50) and Percentiles (p95, p99, p999)
  - retry storm
  - metastable failure
  - exponential backoff
  - circuit breaker
  - token bucket
  - load shedding
  - backpressure
  - head-of-line blocking (a big slow truck in front blocking a fast car in a single lane)

- Faults and Failures
  - faults are when a part / component of a system stops working correctly, and are sometimes tolerable (in fault tolerant systems)
  - failures are when a system completely stops working as a whole.
  - they're the same when looked at from different levels:
    - say in a backend service, a redis server used as a cache for quick reads goes down.
    - in this case, when looking at the cache as a service, the server has failed. the entire cache system is down.
    - but when you look at it from a higher level of the whole backend service, a fault has occurred in the cache service.
    - if the system falls back to reading from the database, the system hasn't failed. it has had a fault, and it's a tolerable fault.

- Reliability
  - A reliable system keeps working correctly even after an unexpected event, or something that was not supposed to happen, occurs.
