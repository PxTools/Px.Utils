namespace Px.Utils.Exceptions
{
    /// <summary>
    /// The PX file metadata is invalid or cannot be processed.
    /// </summary>
    public class InvalidPxFileMetadataException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="InvalidPxFileMetadataException"/> class.
        /// </summary>
        public InvalidPxFileMetadataException() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="InvalidPxFileMetadataException"/> class with a message.
        /// </summary>
        /// <param name="message">The error message.</param>
        public InvalidPxFileMetadataException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="InvalidPxFileMetadataException"/> class with a message and inner exception.
        /// </summary>
        /// <param name="message">The error message.</param>
        /// <param name="innerException">The exception that caused this exception.</param>
        public InvalidPxFileMetadataException(string message, Exception innerException) : base(message, innerException) { }
    }
}
