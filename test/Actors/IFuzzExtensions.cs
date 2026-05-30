using System;
using Fuzzy;

namespace Microsoft.ServiceFabric.Actors.Tests
{
    static class IFuzzExtensions
    {
        internal static ActorId ActorId(this IFuzz fuzzy)
        {
            switch(fuzzy.Enum<ActorIdKind>())
            {
                case ActorIdKind.Guid: return new ActorId(Guid.NewGuid());
                case ActorIdKind.Long: return new ActorId(fuzzy.Int64());
                case ActorIdKind.String: return new ActorId(fuzzy.String());
                default: throw new NotSupportedException();
            }
        }

        internal static ActorId ActorIdDifferentFrom(this IFuzz fuzzy, ActorId other)
        {
            switch(other.Kind)
            {
                case ActorIdKind.Guid:
                    byte[] bytes = other.GetGuidId().ToByteArray();
                    bytes[0] ^= fuzzy.Byte().Minimum(1);
                    return new ActorId(new Guid(bytes));
                case ActorIdKind.Long: return new ActorId(other.GetLongId() + fuzzy.SByte().Between(1, 5));
                case ActorIdKind.String: return new ActorId(other.GetStringId() + fuzzy.String());
                default: throw new NotSupportedException();
            }
        }
    }
}
