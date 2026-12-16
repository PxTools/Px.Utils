# Architecture — Testing

> Unit tests and fixture-based integration verification.

## Unit Tests (`Px.Utils.UnitTests`)

Framework: MSTest + Moq. Test names follow `MethodNameStateUnderTestExpectedBehavior`.

Name test files and classes after the production type or method under test when there is a single clear target. A behavior-based name is fine when the containing folder already identifies the type.

Tests are organized by feature under `Px.Utils.UnitTests/`: validation, PX readers, models and builders, operations, binary data, and serializers. Reader tests include dedicated stream handling, chunked read, and indexer coverage. Find the current test inventory directly in the project rather than maintaining a duplicate list here.

Mocks cover file systems, custom validator functions, and database file streams. They support unit-level isolation; they do not replace testing the public library behavior over PX fixtures.

## Benchmarking CLI (`Px.Utils.TestingApp`)

The CLI contains opt-in benchmarks for validation, metadata, data reading, file I/O, matrix operations, and binary data. Consult `Px.Utils.TestingApp/` for the current command list and usage. Benchmark results depend on the machine and data set; use representative inputs when comparing changes.

## Integration Runner (`Px.Utils.IntegrationTest`)

The .NET 10 console runner verifies the public `Px.Utils` APIs against checked-in PX fixtures. It returns `0` when every scenario passes, `1` for expectation mismatches, and `2` when setup or execution fails.

It compares structured validation feedback for all checked-in PX files, complete reads for every valid file, representative mapped reads, and public sum, multiplication, division, and relative-subtraction operations. Complete and mapped reads also run through `ReadDoubleDataValuesInChunks` against the same expectations. Expected results are committed JSON fixtures under `Px.Utils.IntegrationTest/ExpectedResults`; comparisons require exact value types and use a documented tolerance only for division values.

The runner locates copied `test-database` and expectation assets from `AppContext.BaseDirectory`, so it can run independently of the repository working directory. CI runs it after build only for the `10.x` SDK matrix entries on Windows and Linux.

The integration runner is fixture-based library verification, not a DUMMY build or a substitute for unit tests. Do not use shared external data directories or regenerate expectations during reviews.
