namespace Px.Utils.Exceptions
{
    /// <summary>
    /// Indicates that a translation has already been defined for a language.
    /// </summary>
    /// <param name="language">The language whose translation is already defined.</param>
    public class TranslationAlreadyDefinedException(string language) : Exception()
    {
        /// <summary>
        /// Gets the language that already has a translation.
        /// </summary>
        public string Language { get; } = language;

        /// <summary>
        /// Gets the message describing the duplicate translation.
        /// </summary>
        public override string Message => $"Translation for language {Language} has already been defined.";
    }
}
