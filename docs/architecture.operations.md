# Architecture — Operations

> Matrix aggregation and arithmetic extension methods.

## Extension Methods on `Matrix<T>`

| Class | File | Purpose |
|---|---|---|
| `MatrixFunctionExtensions` | `Operations/MatrixFunctionExtensions.cs` | `ApplyOverDimension` — abstract aggregation over a dimension |
| `SumMatrixFunctionExtensions` | `Operations/SumMatrixFunctionExtensions.cs` | Sum operations |
| `MultiplicationMatrixFunctionExtensions` | `Operations/MultiplicationMatrixFunction.cs` | Multiplication operations |
| `DivisionMatrixFunctionExtensions` | `Operations/DivisionMatrixFunctionExtensions.cs` | Division operations |

## Patterns

Operations are extension methods on `Matrix<T>`.

- **Aggregation:** `SumMatrixFunctionExtensions` and `MultiplicationMatrixFunctionExtensions` use `ApplyOverDimension` to aggregate a source dimension and return a matrix with the result represented in its metadata.
- **Relative calculations:** `DivisionMatrixFunctionExtensions` uses `ApplyRelative` to calculate values against a selected base value.
