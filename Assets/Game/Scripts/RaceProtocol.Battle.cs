using System;
using Unity.Netcode;
using UnityEngine;

namespace TumbleCircuit.Online
{
    public static partial class RaceProtocol
    {
        static bool PointValid(Vector3 p)=>RaceInputGate.Finite(p.x)&&RaceInputGate.Finite(p.y)&&RaceInputGate.Finite(p.z)&&p.sqrMagnitude<10000;
        static void ValidateBattle(RaceSnapshot s)
        {
            if(s.Mode!=PlayMode.Teams||s.Runners.Length>BloomBattle.MaxPlayers||s.Battle==null||s.Battle.Length!=2)throw new FormatException("Invalid battle snapshot");
            foreach(var side in s.Battle) {
                if(side.Charge>31||side.Collected>15||side.Cycle>1000||(byte)side.Attack>6||!RaceInputGate.Finite(side.AttackStart)||!PointValid(side.AttackPoint)||!PointValid(side.Orb.Position)||!RaceInputGate.Finite(side.Orb.NextSpawn))throw new FormatException("Invalid battle side");
                var waves=side.Waves??Array.Empty<BlockWaveState>();if(waves.Length>BlockDashArena.MaxActiveWaves)throw new FormatException("Too many battle waves");
                for(int i=0;i<waves.Length;i++)if(waves[i].Id<0||waves[i].Id>=128||(waves[i].Broken&~BlockDashArena.ValidMask)!=0||(i>0&&waves[i].Id<=waves[i-1].Id))throw new FormatException("Invalid battle wave");
            }
        }
        static void WriteBattle(ref FastBufferWriter w,RaceSnapshot s)
        {
            ValidateBattle(s);
            foreach(var side in s.Battle) {
                w.WriteValueSafe(side.Charge);w.WriteValueSafe(side.Collected);w.WriteValueSafe(side.Total);w.WriteValueSafe(side.Cycle);
                w.WriteValueSafe((byte)side.Attack);w.WriteValueSafe(side.AttackStart);w.WriteValueSafe(side.AttackSerial);w.WriteValueSafe(side.AttackPoint);
                w.WriteValueSafe(side.Orb.Active);w.WriteValueSafe(side.Orb.Position);w.WriteValueSafe(side.Orb.NextSpawn);
                var waves=side.Waves??Array.Empty<BlockWaveState>();w.WriteValueSafe((byte)waves.Length);
                foreach(var wave in waves){w.WriteValueSafe((byte)wave.Id);w.WriteValueSafe(wave.Broken);}
            }
        }
        static void ReadBattle(ref FastBufferReader r,RaceSnapshot s)
        {
            s.Battle=new BattleSideState[2];s.BlockWaves=Array.Empty<BlockWaveState>();s.BridgeTimers=Array.Empty<float>();
            for(int team=0;team<2;team++) {
                var side=new BattleSideState();r.ReadValueSafe(out side.Charge);r.ReadValueSafe(out side.Collected);r.ReadValueSafe(out side.Total);r.ReadValueSafe(out side.Cycle);
                r.ReadValueSafe(out byte kind);side.Attack=(BattleAttack)kind;r.ReadValueSafe(out side.AttackStart);r.ReadValueSafe(out side.AttackSerial);r.ReadValueSafe(out side.AttackPoint);
                r.ReadValueSafe(out side.Orb.Active);r.ReadValueSafe(out side.Orb.Position);r.ReadValueSafe(out side.Orb.NextSpawn);
                r.ReadValueSafe(out byte count);if(count>BlockDashArena.MaxActiveWaves)throw new FormatException("Too many battle waves");
                side.Waves=new BlockWaveState[count];
                for(int i=0;i<count;i++){r.ReadValueSafe(out byte id);r.ReadValueSafe(out uint broken);side.Waves[i]=new BlockWaveState{Id=id,Broken=broken};}
                s.Battle[team]=side;
            }
            ValidateBattle(s);if(r.Position!=r.Length)throw new FormatException("Unexpected battle payload");
        }
    }
}
