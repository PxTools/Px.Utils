# Architecture — JSON Serializers

> Custom `System.Text.Json` converters for model types.

## Converters

| Type | File | Serializes |
|---|---|---|
| `MultilanguageStringConverter` | `Serializers/Json/MultilanguageStringConverter.cs` | `MultilanguageString` |
| `DimensionConverter` | `Serializers/Json/DimensionConverter.cs` | `Dimension` and subtypes |
| `MetaPropertyConverter` | `Serializers/Json/MetaPropertyConverter.cs` | `MetaProperty` subtypes |
| `ContentValueListConverter` | `Serializers/Json/ContentValueListConverter.cs` | Content dimension value lists |
| `ValueListConverter` | `Serializers/Json/ValueListConverter.cs` | Generic value lists |

`DateTimeProperty` uses the `DateTime` discriminator and standard `System.Text.Json`
ISO 8601 formatting for `Value`, independently of PX timestamp configuration.

### Helpers

`ExtensionMethods.cs` — `JsonElement.GetProperty` with case-insensitive support.
