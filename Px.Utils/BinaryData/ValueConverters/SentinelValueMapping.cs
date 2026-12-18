using Px.Utils.Models.Data;
using System.Runtime.CompilerServices;

namespace Px.Utils.BinaryData.ValueConverters
{
    internal static class SentinelValueMapping
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int GetOffset(DataValueType type)
        {
            return type switch
            {
                DataValueType.Missing => 0,
                DataValueType.CanNotRepresent => 1,
                DataValueType.Confidential => 2,
                DataValueType.NotAcquired => 3,
                DataValueType.NotAsked => 4,
                DataValueType.Empty => 5,
                DataValueType.Nill => 6,
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static DataValueType GetType(long offset)
        {
            return offset switch
            {
                0 => DataValueType.Missing,
                1 => DataValueType.CanNotRepresent,
                2 => DataValueType.Confidential,
                3 => DataValueType.NotAcquired,
                4 => DataValueType.NotAsked,
                5 => DataValueType.Empty,
                6 => DataValueType.Nill,
                _ => DataValueType.Exists
            };
        }
    }
}
