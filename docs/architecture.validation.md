# Architecture — Validation

> Validation pipeline, interfaces, result types, and extensibility.

## Interfaces

| Interface | Implementations | Purpose |
|---|---|---|
| `IValidator` | `ContentValidator`, `DatabaseValidator` | Sync validation → `ValidationResult` |
| `IValidatorAsync` | `DatabaseValidator` | Async validation → `Task<ValidationResult>` |
| `IPxFileStreamValidator` | `SyntaxValidator`, `DataValidator`, `PxFileValidator` | Sync stream-based PX file validation |
| `IPxFileStreamValidatorAsync` | `SyntaxValidator`, `DataValidator`, `PxFileValidator` | Async stream-based PX file validation |
| `IDatabaseValidator` | — (consumer-provided) | Extension point for database-level custom validators |
| `IFileSystem` | `LocalFileSystem` | File system abstraction for database validation |

## Pipeline

`PxFileValidator` orchestrates: `SyntaxValidator` → `ContentValidator` → `DataValidator` → custom validators.

The synchronous and asynchronous paths share content validation and data-validator preparation, while retaining separate I/O and custom-validator dispatch.

```
Validate(stream, filename, encoding?, fileSystem?)
ValidateAsync(stream, filename, encoding?, fileSystem?, cancellationToken)
```

Concrete validators also expose `ValidationOptions` overloads. `ValidationOptions.MaxFeedbackItemsPerSignature` defaults to `100` and limits retained feedback by filename, level, and rule; set it to `null` through `ValidationOptions.Unlimited` to retain all feedback. Validators report each discovered finding directly to `ValidationFeedbackSink`, so configured limits bound retained feedback during syntax, content, and data scans instead of only truncating completed results. When a limit is exceeded, the last retained item is annotated with a truncation notice. `ValidationFeedbackSink` applies this policy safely while database validation processes files concurrently.

### SyntaxValidator

Validates PX file metadata syntax (key-value structure, encoding, characters).  
File: `Validation/SyntaxValidation/SyntaxValidator.cs`  
Partial helpers: `SyntaxValidationFunctions.StringValidationFunctions.cs`, `KeyValueValidationFunctions.cs`, `StructuredValidationFunctions.cs`

Before parsing metadata, it locates the first non-whitespace value after the top-level `DATA=` entry using `StreamUtilities`. `SyntaxValidationResult.DataStartStreamPosition` is the resulting absolute raw byte offset, suitable for direct assignment to `Stream.Position`, or `-1` if no data value is found. An empty entry such as `DATA=;` is treated as missing data and produces error-level `StartOfDataSectionNotFound` feedback in file and standalone data validation.

### ContentValidator

Validates metadata content (required keys, language definitions, dimension consistency).  
File: `Validation/ContentValidation/ContentValidator.cs`  
Partial files: `ValidationEntryFunctions.cs`, `ValidationFindKeywordFunctions.cs`, `ContentValidator.TimeRanges.cs`, `UtilityMethods.cs`

Both `STUB` and `HEADING` entries are required for every language. A missing dimension axis is reported as an error, and the file is invalid for the built-in metadata builder and data reader.

Dimension type validation uses `PxFileConfiguration.TokenDefinitions.VariableTypeTokens`. The first configured token for each dimension type is treated as the recommended primary value, while additional configured tokens are accepted as aliases and reported as warnings.

`TIMEVAL` entries require a dimension specifier. Time dimension codes must match
the interval-specific formats in [the PX specification](PXFILE_SPECIFICATION.md#timeval);
incorrect formats are errors for both ranges and timestamp lists. Range endpoints
contain digits only. Syntax and content validation use a validation-layer range
parser independent of the metadata builder's range extraction. At most one format
error is reported per dimension and interval, even when multiple translations
contain invalid codes. A short-form
range must match all consecutive time-dimension codes within its inclusive
endpoints, with no codes outside the range. When codes
are absent for a range, default-language values are checked in the same format.
An incorrect format prevents a complete continuity check, but detected invalid
or out-of-range codes are still reported. Full timestamp lists are not subject
to the range completeness check, and their value labels are not checked when
codes are absent.

### DataValidator

Validates data section (row counts, row lengths, value types, separators).  
File: `Validation/DataValidation/DataValidator.cs`

When invoked at the start of a stream, it uses its supplied `PxFileConfiguration` to locate the configured DATA keyword and syntax separators.

### DatabaseValidator

Validates entire PX database directory (all `.px` files, alias files, directory structure).  
File: `Validation/DatabaseValidation/DatabaseValidator.cs`

## Extensibility

- `CustomSyntaxValidationFunctions` — inject custom string/key-value/structured validation functions.
- `CustomContentValidationFunctions` — inject custom content validation functions.
- `PxFileValidator.SetCustomValidators(...)` — inject `IPxFileStreamValidator[]`, `IPxFileStreamValidatorAsync[]`, `IValidator[]`, `IValidatorAsync[]`.
- `DatabaseValidator` accepts `IDatabaseValidator[]` arrays for px files, alias files, and directories.

## Result Types

- `ValidationResult` — wraps `ValidationFeedback`
- `ValidationFeedback` — `ConcurrentDictionary<ValidationFeedbackKey, List<ValidationFeedbackValue>>`
- `ValidationFeedbackKey` — (`ValidationFeedbackLevel`, `ValidationFeedbackRule`)
- `ValidationFeedbackLevel` — `Warning` | `Error`
- `ValidationFeedbackRule` — enum with 59 rule codes (see `Validation/Enums.cs`)

`ValidationFeedback.Add` and `AddRange` synchronize with each other using a private lock. Direct dictionary operations and access to the mutable value lists do not participate in that lock; callers must avoid concurrent list access or mutation, and must keep an `AddRange` source stable while it is read.

## Dependency Graph

```
PxFileValidator
├── SyntaxValidator : IPxFileStreamValidator
│   ├── PxFileConfiguration
│   ├── CustomSyntaxValidationFunctions (optional)
│   └── IFileSystem → LocalFileSystem
├── ContentValidator : IValidator
│   ├── PxFileConfiguration
│   ├── ValidationStructuredEntry[] (from SyntaxValidator)
│   └── CustomContentValidationFunctions (optional)
├── DataValidator : IPxFileStreamValidator
│   └── PxFileConfiguration
└── Custom validators (optional)

DatabaseValidator : IValidator, IValidatorAsync
├── IFileSystem → LocalFileSystem
├── PxFileConfiguration
├── PxFileMetadataReader
├── SyntaxValidator
└── IDatabaseValidator[] (optional custom)
```

## File Map

```
Validation/
├── IValidator.cs                            -- IValidator, IValidatorAsync
├── IPxFileStreamValidator.cs                -- IPxFileStreamValidator, IPxFileStreamValidatorAsync
├── IValidationResult.cs                     -- ValidationResult
├── ValidationFeedback.cs                    -- ValidationFeedbackKey, ValidationFeedbackValue, ValidationFeedback
├── ValidationOptions.cs                     -- Feedback retention configuration
├── ValidationFeedbackSink.cs                -- Concurrent feedback retention and truncation
├── ValidationObject.cs                      -- Validation context
├── Enums.cs                                 -- ValidationFeedbackLevel, ValidationFeedbackRule, ValueType
├── PxFileValidator.cs                       -- Orchestrator
├── ContentValidation/
│   ├── ContentValidator.cs                  -- + partial files
│   ├── ContentValidationResult.cs
│   └── CustomContentValidationFunctions.cs
├── DataValidation/
│   ├── DataValidator.cs
│   └── DataValidatorFunctions.cs
├── DatabaseValidation/
│   ├── DatabaseValidator.cs
│   ├── DatabaseValidatorFunctions.cs
│   ├── IFileSystem.cs
│   └── LocalFileSystem.cs
└── SyntaxValidation/
    ├── SyntaxValidator.cs
    ├── SyntaxValidationFunctions.*.cs
    ├── SyntaxValidationResult.cs
    ├── SyntaxValidationUtilityMethods.cs
    ├── CustomSyntaxValidationFunctions.cs
    ├── ValidationEntry.cs / ValidationStructuredEntry.cs / ValidationKeyValuePair.cs
    └── Bcp47Codes.cs
```
