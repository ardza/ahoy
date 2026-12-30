using Ahoy.AtSea;
using UnityEngine;

namespace Ahoy.Net
{
    /// The fire on the wire: the last of the leg's state, and only while the fire is switched on.
    static class FireWire
    {
        const float Farthest = 500f;

        public static void Write(Writer w, in FireState f)
        {
            w.Byte((byte)((f.Laid ? 1 : 0) | (f.Rich ? 2 : 0))); w.Real(f.At.x); w.Real(f.At.y); w.Real(f.At.z);
            w.UInt(f.On); w.UInt(f.Far); w.Byte(f.Pot); w.Byte(f.StewIn); w.Byte(f.Stew); w.Byte(f.StewFar); w.UInt(f.Shell); w.UInt(f.Black); w.UInt(f.Grows);
        }

        public static FireState Read(Reader r)
        {
            int b = r.Byte(3); var f = new FireState { Laid = (b & 1) != 0, Rich = (b & 2) != 0, At = new Vector3(r.Real(Farthest), r.Real(Farthest), r.Real(Farthest)) };
            f.On = r.UInt(); f.Far = r.UInt(); f.Pot = r.Byte(World.MostThings); f.StewIn = r.Byte(World.MostThings); f.Stew = r.Byte(FireRules.MostStew); f.StewFar = r.Byte(FireState.Done); f.Shell = r.UInt();
            uint black = r.UInt(); if (black >= 1u << ItemCatalog.Fishes + FireState.Shells) r.Fail(); f.Black = (ushort)black; f.Grows = r.UInt();
            for (int i = 0; i < FireState.Stones; i++) if (f.Thing(i) >= World.MostThings || f.FarOn(i) > FireState.Burnt) r.Fail();
            return f;
        }
    }
}
