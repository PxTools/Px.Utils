namespace Px.Utils.Validation.SyntaxValidation
{

    /// <summary>
    /// Collection of custom validation functions to be used during validation.
    /// </summary>
    public class CustomSyntaxValidationFunctions(
        List<EntryValidationFunction> stringValidationFunctions,
        List<KeyValuePairValidationFunction> keyValueValidationFunctions,
        List<StructuredValidationFunction> structuredValidationFunctions)
    {
        /// <summary>
        /// Gets custom functions that validate string entries.
        /// </summary>
        public List<EntryValidationFunction> CustomStringValidationFunctions { get; } = stringValidationFunctions;

        /// <summary>
        /// Gets custom functions that validate key-value entries.
        /// </summary>
        public List<KeyValuePairValidationFunction> CustomKeyValueValidationFunctions { get; } = keyValueValidationFunctions;

        /// <summary>
        /// Gets custom functions that validate structured entries.
        /// </summary>
        public List<StructuredValidationFunction> CustomStructuredValidationFunctions { get; } = structuredValidationFunctions;
    }
}
