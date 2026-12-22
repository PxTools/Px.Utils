namespace Px.Utils.Exceptions
{
    /// <summary>
    /// Indicates that no translation is available for a language.
    /// </summary>
    /// <param name="language">The language for which no translation was found.</param>
    public class TranslationNotFoundException(string language) : Exception()
    {
        /// <summary>
        /// Gets the language for which no translation was found.
        /// </summary>
        public string Language { get; } = language;

        /// <summary>
        /// Gets the message describing the missing translation.
        /// </summary>
        public override string Message => $"No translation could be found for language {Language}.";
    }
}
