# Architecture — Validation

> Validation pipeline, interfaces, result types, and extensibility.

## Interfaces and pipeline

| Interface | Implementations | Purpose |
|---|---|---|
| `IValidator` | `ContentValidator`, `DatabaseValidator` | Sync validation → `ValidationResult` |
| `IValidatorAsync` | `DatabaseValidator` | Async validation → `Task<ValidationResult>` |
| `IPxFileStreamValidator` | `SyntaxValidator`, `DataValidator`, `PxFileValidator` | Sync stream-based PX file validation |
| `IPxFileStreamValidatorAsync` | `SyntaxValidator`, `DataValidator`, `PxFileValidator` | Async stream-based PX file validation |
| `IDatabaseValidator` | — (consumer-provided) | Extension point for database-level custom validators |
| `IFileSystem` | `LocalFileSystem` | File system abstraction for database validation |

`PxFileValidator` orchestrates: `SyntaxValidator` → `ContentValidator` → `DataValidator` → custom validators.

The synchronous and asynchronous paths share content validation and data-validator preparation, while retaining separate I/O and custom-validator dispatch.

```
Validate(stream, filename, encoding?, fileSystem?)
ValidateAsync(stream, filename, encoding?, fileSystem?, cancellationToken)
```

Concrete validators also expose `ValidationOptions` overloads. `ValidationOptions.MaxFeedbackItemsPerSignature` defaults to `100` and limits retained feedback by filename, level, and rule; set it to `null` through `ValidationOptions.Unlimited` to retain all feedback. Validators report each discovered finding directly to `ValidationFeedbackSink`, so configured limits bound retained feedback during syntax, content, and data scans instead of only truncating completed results. When a limit is exceeded, the last retained item is annotated with a truncation notice. `ValidationFeedbackSink` applies this policy safely while database validation processes files concurrently.

### SyntaxValidator

Validates PX file metadata syntax, including key-value structure, encoding, and characters. Implementation: `Validation/SyntaxValidation/`.

Before parsing metadata, it locates the first non-whitespace value after the top-level `DATA=` entry using `StreamUtilities`. `SyntaxValidationResult.DataStartStreamPosition` is the resulting absolute raw byte offset, suitable for direct assignment to `Stream.Position`, or `-1` if no data value is found. An empty entry such as `DATA=;` is treated as missing data and produces error-level `StartOfDataSectionNotFound` feedback in file and standalone data validation.

### ContentValidator

Validates required metadata, language definitions, and dimension consistency. Implementation: `Validation/ContentValidation/`.

Both `STUB` and `HEADING` entries are required for every language. A missing dimension axis is reported as an error, and the file is invalid for the built-in metadata builder and data reader.

Dimension type validation uses `PxFileConfiguration.TokenDefinitions.VariableTypeTokens`. The first configured token for each dimension type is treated as the recommended primary value, while additional configured tokens are accepted as aliases and reported as warnings.

Keywords in `DateTimeKeywords` require a single quoted timestamp in the
[configured format](architecture.overview.md#configuration); other values produce
`UnmatchingValueType` errors. `LAST-UPDATED` requires a timestamp regardless of
that array.

`TIMEVAL` entries require a dimension specifier, interval-appropriate codes, and digit-only range endpoints. Short-form ranges must include every consecutive time code between their inclusive endpoints; when codes are absent, default-language values are checked. Invalid formats prevent the continuity check, but detected invalid or out-of-range codes are still reported. Full timestamp lists are not subject to range-completeness checks. See [the PX specification](PXFILE_SPECIFICATION.md#timeval) for formats.

### DataValidator

Validates data section row counts, row lengths, value types, and separators. Implementation: `Validation/DataValidation/`.

When invoked at the start of a stream, it uses its supplied `PxFileConfiguration` to locate the configured DATA keyword and syntax separators.

### DatabaseValidator

Validates a PX database directory, including `.px` files, alias files, and directory structure. Implementation: `Validation/DatabaseValidation/`.

## Extensibility

- `CustomSyntaxValidationFunctions` — inject custom string/key-value/structured validation functions.
- `CustomContentValidationFunctions` — inject custom content validation functions.
- `PxFileValidator.SetCustomValidators(...)` — inject `IPxFileStreamValidator[]`, `IPxFileStreamValidatorAsync[]`, `IValidator[]`, `IValidatorAsync[]`.
- `DatabaseValidator` accepts `IDatabaseValidator[]` arrays for px files, alias files, and directories.

## Result Types

- `ValidationResult` — wraps `ValidationFeedback`
- `ValidationFeedback` — groups feedback values by level and rule
- `ValidationFeedbackKey` — (`ValidationFeedbackLevel`, `ValidationFeedbackRule`)
- `ValidationFeedbackLevel` — `Warning` | `Error`
- `ValidationFeedbackRule` — rule codes in `Validation/Enums.cs`

`ValidationOptions.MaxFeedbackItemsPerSignature` defaults to 100 retained items per filename, level, and rule. Use `ValidationOptions.Unlimited` or set the limit to `null` to retain all findings. Limits are applied as findings are reported, including during concurrent database validation; a retained item is annotated when further findings were detected. See [ADR 005](adr.md#005-bound-validation-feedback-while-scanning) for the rationale and trade-off.

`ValidationFeedback` is a concurrent dictionary, but its values are mutable lists. Its `Add` and `AddRange` helpers synchronize with each other; direct access to the dictionary or lists is not synchronized.

Implementation is organized under `Validation/` by concern: orchestration, syntax, content, data, and database validation.
