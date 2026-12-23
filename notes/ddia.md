# Designing Data-Intensive Applications Notes

## Chapter 1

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
