namespace Px.Utils.Models.Data
{
    /// <summary>
    /// Type of a singular data value in a px file.
    /// </summary>
    public enum DataValueType : byte
    {
        /// <summary>The data value is numeric and exists.</summary>
        Exists = 0,
        /// <summary>The data value is missing.</summary>
        Missing = 1,
        /// <summary>The data value cannot be represented.</summary>
        CanNotRepresent = 2,
        /// <summary>The data value is confidential.</summary>
        Confidential = 3,
        /// <summary>The data value has not been acquired.</summary>
        NotAcquired = 4,
        /// <summary>The data value was not requested.</summary>
        NotAsked = 5,
        /// <summary>The data value is empty.</summary>
        Empty = 6,
        /// <summary>The data value is nil.</summary>
        Nill = 7,
    }
}
