namespace Px.Utils.PxFile
{
    /// <summary>
    /// Character and byte constants used by the PX file format.
    /// </summary>
    public static class CharacterConstants
    {
        /// <summary>
        /// Gets the space, tab, carriage return, and line feed characters.
        /// </summary>
        public static char[] WhitespaceCharacters { get; } = [CHARSPACE, CHARHORIZONTALTAB, CHARCARRIAGERETURN, CHARLINEFEED];

        /// <summary>Gets the Unix line-ending sequence.</summary>
        public static string UnixNewLine => "\n";

        /// <summary>Gets the Windows line-ending sequence.</summary>
        public static string WindowsNewLine => "\r\n";

        /// <summary>The ASCII byte value for a space.</summary>
        public const byte SPACE = 0x20;
        /// <summary>The ASCII byte value for a horizontal tab.</summary>
        public const byte HORIZONTALTAB = 0x09;
        /// <summary>The ASCII byte value for a carriage return.</summary>
        public const byte CARRIAGERETURN = 0x0D;
        /// <summary>The ASCII byte value for a line feed.</summary>
        public const byte LINEFEED = 0x0A;
        /// <summary>The ASCII byte value for a quotation mark.</summary>
        public const byte QUOTATIONMARK = 0x22;
        /// <summary>The ASCII byte value for a semicolon.</summary>
        public const byte SEMICOLON = 0x3B;

        /// <summary>The space character.</summary>
        public const char CHARSPACE = (char)SPACE;
        /// <summary>The horizontal tab character.</summary>
        public const char CHARHORIZONTALTAB = (char)HORIZONTALTAB;
        /// <summary>The carriage return character.</summary>
        public const char CHARCARRIAGERETURN = (char)CARRIAGERETURN;
        /// <summary>The line feed character.</summary>
        public const char CHARLINEFEED = (char)LINEFEED;

        /// <summary>The UTF-8 byte order mark.</summary>
        public readonly static byte[] BOMUTF8 = [0xEF, 0xBB, 0xBF];
        /// <summary>The UTF-16 byte order mark.</summary>
        public readonly static byte[] BOMUTF16 = [0xFE, 0xFF];
        /// <summary>The UTF-32 byte order mark prefix.</summary>
        public readonly static byte[] BOMUTF32 = [0x00, 0x00, 0xFE];

        /// <summary>The ASCII byte value for the digit zero.</summary>
        public const byte Zero = 0x30;
        /// <summary>The ASCII byte value for the digit nine.</summary>
        public const byte Nine = 0x39;
    }
}
