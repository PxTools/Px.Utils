namespace Px.Utils.BinaryData.ValueConverters
{
    /// <summary>
    /// Enumeration of supported binary value codec types.
    /// Explicit integer values start from 1 to allow stable mapping.
    /// </summary>
    public enum BinaryValueCodecType : uint
    {
        /// <summary>Unsigned 16-bit integer codec.</summary>
        UInt16Codec = 1,
        /// <summary>Signed 16-bit integer codec.</summary>
        Int16Codec = 2,
        /// <summary>Unsigned 24-bit integer codec.</summary>
        UInt24Codec = 3,
        /// <summary>Signed 24-bit integer codec.</summary>
        Int24Codec = 4,
        /// <summary>Unsigned 32-bit integer codec.</summary>
        UInt32Codec = 5,
        /// <summary>Signed 32-bit integer codec.</summary>
        Int32Codec = 6,
        /// <summary>32-bit floating-point codec.</summary>
        FloatCodec = 7,
        /// <summary>64-bit floating-point codec.</summary>
        DoubleCodec = 8
    }
}
