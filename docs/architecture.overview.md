# Architecture — Overview

> Solution structure, configuration, patterns, dependencies, and file map.

## Solution

Library for reading, processing, and validating PX (PC-Axis) statistical file data and metadata.

| Project | Type | Target | Description |
|---|---|---|---|
| `Px.Utils` | Class library (NuGet) | `net10.0` | Core library — validation, models, readers, serializers, operations |
| `Px.Utils.TestingApp` | Console app | `net10.0` | Benchmarking CLI for performance testing |
| `Px.Utils.UnitTests` | Test project (MSTest) | `net10.0` | Unit tests for `Px.Utils` |
| `Px.Utils.IntegrationTest` | Console app | `net10.0` | Deterministic PX database integration runner; CI consumes its process exit code |

## Configuration

`PxFileConfiguration` — configurable symbols and tokens for PX file format. Access default via `PxFileConfiguration.Default`.

| Property path | Purpose | Default |
|---|---|---|
| `Symbols.Key.ListSeparator` | Separator in keys | `,` |
| `Symbols.Key.StringDelimeter` | String delimiter in keys | `"` |
| `Symbols.Value.StringDelimeter` | String delimiter in values | `"` |
| `Symbols.Value.ListSeparator` | Separator in values | `,` |
| `Symbols.KeywordSeparator` | Keyword = value separator | `=` |
| `Symbols.EntrySeparator` | Entry separator | `;` |
| `Tokens.KeyWords.Data` | Data section keyword | `DATA` |
| `Tokens.VariableTypes.Mappings` | `VARIABLE-TYPE` token to `DimensionType` mapping | Case-insensitive dictionary (`StringComparer.OrdinalIgnoreCase`) |
| `DateTimeKeywords` | Exact keywords treated as timestamps | Empty array |
| `Symbols.Value.DateTimeFormat` | Timestamp format for configured date/time properties | `yyyyMMdd HH:mm` |

## Key Patterns

- Types are wired directly through constructors; there is no DI container.
- `PxFileConfiguration` is passed to readers and validators, with `.Default` as the fallback.
- Stream-based APIs commonly provide sync and async variants.
- `IFileSystem` abstracts file access for database validation and tests.

## External Dependencies (Px.Utils only)

| Dependency | Purpose |
|---|---|
| `System.Text.Json` | JSON serialization of metadata models |
| `Ude.NetStandard` | Character encoding detection for database alias files |

`Ude.NetStandard` is the only third-party NuGet dependency in the main library.

## Architecture Guides

The guides are organized by concern: [models](architecture.models.md), [operations](architecture.operations.md), [readers](architecture.readers.md), [serializers](architecture.serializers.md), [validation](architecture.validation.md), and [testing](architecture.testing.md). They describe current responsibilities and contracts; significant decision rationale belongs in [architecture decision records](adr.md).
