# Architecture Reference — Px.Utils

> Machine-readable architecture index for AI coding agents. Read only the sub-file relevant to your task.

Use these guides for current responsibilities, contracts, and operational constraints. Record significant choices, alternatives, and trade-offs in the [architecture decision records](adr.md) instead of expanding a guide with design history. Update a guide when its description of current behavior or structure changes.

## Sub-files

| File | Scope | When to read |
|---|---|---|
| [architecture.overview.md](architecture.overview.md) | Solution structure, configuration, patterns, dependencies, file map | Onboarding, cross-cutting changes, understanding project layout |
| [architecture.validation.md](architecture.validation.md) | Validation pipeline, interfaces, result types, extensibility | Working on any validator, feedback types, or custom validation |
| [architecture.models.md](architecture.models.md) | Matrix, metadata, dimensions, properties, data values, model builders | Working on data models, metadata, or model building |
| [architecture.readers.md](architecture.readers.md) | Metadata reader, data reader, binary data codecs | Working on file reading, stream processing, or binary I/O |
| [architecture.operations.md](architecture.operations.md) | Matrix aggregation and arithmetic extensions | Working on sum/multiply/divide or adding new operations |
| [architecture.serializers.md](architecture.serializers.md) | JSON converters for model types | Working on JSON serialization/deserialization |
| [architecture.testing.md](architecture.testing.md) | Unit tests, mocks, benchmarking CLI | Writing tests, finding test coverage, or running benchmarks |
| [adr.md](adr.md) | Rationale and trade-offs for significant decisions | Making or reviewing architectural decisions |
