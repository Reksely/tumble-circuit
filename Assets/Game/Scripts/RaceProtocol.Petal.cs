using System;
using Unity.Netcode;
using UnityEngine;

namespace TumbleCircuit.Online
{
    public static partial class RaceProtocol
    {
        // Petal's bounded arena uses centimetre positions and quarter-unit visual
        // velocities, leaving space for every tile in a full 32-player snapshot.
        // Authoritative movement remains full precision.
        static short PetalCoordinate(float value)
        {
            if(!RaceInputGate.Finite(value)||Mathf.Abs(value)>327.67f)throw new FormatException("Invalid petal position");
            return (short)Mathf.RoundToInt(value*100);
        }
        static void WritePetalPosition(ref FastBufferWriter writer,Vector3 value)
        {
            writer.WriteValueSafe(PetalCoordinate(value.x));writer.WriteValueSafe(PetalCoordinate(value.y));writer.WriteValueSafe(PetalCoordinate(value.z));
        }
        static Vector3 ReadPetalPosition(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out short x);reader.ReadValueSafe(out short y);reader.ReadValueSafe(out short z);return new Vector3(x,y,z)/100;
        }
        static sbyte PetalVelocity(float value)
        {
            if(!RaceInputGate.Finite(value))throw new FormatException("Invalid petal velocity");
            return (sbyte)Mathf.Clamp(Mathf.RoundToInt(value*4),sbyte.MinValue,sbyte.MaxValue);
        }
        static void WritePetalVelocity(ref FastBufferWriter writer,Vector3 value)
        {
            writer.WriteValueSafe(PetalVelocity(value.x));writer.WriteValueSafe(PetalVelocity(value.y));writer.WriteValueSafe(PetalVelocity(value.z));
        }
        static Vector3 ReadPetalVelocity(ref FastBufferReader reader)
        {
            reader.ReadValueSafe(out sbyte x);reader.ReadValueSafe(out sbyte y);reader.ReadValueSafe(out sbyte z);return new Vector3(x,y,z)/4;
        }
    }
}
