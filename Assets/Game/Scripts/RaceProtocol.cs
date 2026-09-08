using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TumbleCircuit.Online
{
    [Serializable] public sealed class RacePlayer { public string id,name; public int team; public Services.EquippedSlots equipment; }
    [Serializable] public sealed class RaceAllocation {
        public string matchId,mode; public int[] playlist; public bool botFill,abilities; public int maxPlayers,teamCount=2; public RacePlayer[] players;
    }
    [Serializable] public sealed class RaceWelcome { public RaceAllocation allocation; public int slot; }
    [Serializable] public sealed class TicketRequest { public string ticket; }
    [Serializable] public sealed class TicketIdentity { public string playerId,ticketId; }
    [Serializable] public sealed class EndpointRequest { public string endpoint; }
    [Serializable] public sealed class Placement { public string playerId; public int place; public bool finished; }
    [Serializable] public sealed class MatchResults { public Placement[] placements; }

    public struct RaceInput {
        public uint Sequence,Jump,Dash; public byte Round; public Vector2 Move;
    }
    // Bound input work, reject replay/invalid values, and retain button edges across dropped packets.
    public sealed class RaceInputGate {
        public uint Acknowledged { get; private set; }
        uint jump,dash; int packets; double window,seen;
        RunnerCommand pending;
        public bool Accept(RaceInput input, byte round, double now) {
            if(input.Round!=round || !Finite(input.Move.x)||!Finite(input.Move.y))return false;
            if(now-window>=1) {window=now;packets=0;} if(++packets>120)return false;
            if(input.Sequence==0 || unchecked((int)(input.Sequence-Acknowledged))<=0 || input.Sequence-Acknowledged>256)return false;
            if(input.Jump-jump>32 || input.Dash-dash>32)return false;
            Acknowledged=input.Sequence;
            pending.Move=Vector2.ClampMagnitude(input.Move,1);pending.Jump|=input.Jump!=jump;pending.Dash|=input.Dash!=dash;
            jump=input.Jump;dash=input.Dash;seen=now;return true;
        }
        public RunnerCommand Consume(double now) {
            var command=pending;pending.Jump=pending.Dash=false;
            if(now-seen>.25)command=default;return command;
        }
        public static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
    }
    public struct RaceRunnerState {
        public byte Slot,Flags,Checkpoint;public Vector3 Position,Velocity;public float Yaw,Dash,Stun;public int Score;public uint Ack;public ushort Blooms;
    }
    public sealed class RaceSnapshot {
        public uint Tick;public MatchPhase Phase;public byte Round,Rounds,Course,Capacity;public PlayMode Mode;
        public int Winner;public float Elapsed,Countdown;public RaceRunnerState[] Runners;public byte[] FinishOrder;public BlockWaveState[] BlockWaves;public RevivalOrbState Orb;public float[] BridgeTimers;public uint CollectedBlooms;public ushort BloomStage;public BattleSideState[] Battle;public byte[] PetalCells;
    }
    public static partial class RaceProtocol {
        public const ushort Version=11;
        public const int MaxSnapshotBytes=1200;
        public static void WriteInput(ref FastBufferWriter w,RaceInput i) {
            w.WriteValueSafe(Version);w.WriteValueSafe(i.Sequence);w.WriteValueSafe(i.Jump);w.WriteValueSafe(i.Dash);w.WriteValueSafe(i.Round);w.WriteValueSafe(i.Move);
        }
        public static RaceInput ReadInput(ref FastBufferReader r) {
            r.ReadValueSafe(out ushort version);if(version!=Version)throw new FormatException("Protocol mismatch");
            var i=new RaceInput();r.ReadValueSafe(out i.Sequence);r.ReadValueSafe(out i.Jump);r.ReadValueSafe(out i.Dash);r.ReadValueSafe(out i.Round);r.ReadValueSafe(out i.Move);
            if(r.Position!=r.Length)throw new FormatException("Unexpected input payload");return i;
        }
        public static void WriteSnapshot(ref FastBufferWriter w,RaceSnapshot s) {
            w.WriteValueSafe(Version);w.WriteValueSafe(s.Tick);w.WriteValueSafe((byte)s.Phase);w.WriteValueSafe(s.Round);w.WriteValueSafe(s.Rounds);
            w.WriteValueSafe(s.Course);w.WriteValueSafe((byte)s.Mode);w.WriteValueSafe(s.Capacity);w.WriteValueSafe((byte)(s.Winner<0?255:s.Winner));
            w.WriteValueSafe(s.Elapsed);w.WriteValueSafe(s.Countdown);w.WriteValueSafe((byte)s.Runners.Length);w.WriteValueSafe((byte)s.FinishOrder.Length);
            foreach(var p in s.Runners) {
                w.WriteValueSafe(p.Slot);w.WriteValueSafe(p.Flags);w.WriteValueSafe(p.Checkpoint);
                if(s.Course==10)WritePetalPosition(ref w,p.Position);else w.WriteValueSafe(p.Position);
                w.WriteValueSafe((ushort)(Mathf.Repeat(p.Yaw,360)*65535/360));
                if(s.Course==10)WritePetalVelocity(ref w,p.Velocity);
                else {
                    w.WriteValueSafe((short)Mathf.Clamp(p.Velocity.x*100,short.MinValue,short.MaxValue));
                    w.WriteValueSafe((short)Mathf.Clamp(p.Velocity.y*100,short.MinValue,short.MaxValue));
                    w.WriteValueSafe((short)Mathf.Clamp(p.Velocity.z*100,short.MinValue,short.MaxValue));
                }
                w.WriteValueSafe((ushort)Mathf.Clamp(p.Dash*1000,0,65535));w.WriteValueSafe((ushort)Mathf.Clamp(p.Stun*1000,0,65535));
                if(s.Mode==PlayMode.Endless)w.WriteValueSafe(p.Score);else w.WriteValueSafe((ushort)p.Score);w.WriteValueSafe(p.Ack);if(s.Course==7)w.WriteValueSafe(p.Blooms);
            }
            foreach(byte slot in s.FinishOrder)w.WriteValueSafe(slot);
            if(s.Course==7) {
                if((s.CollectedBlooms&~BloomHunt.ValidMask)!=0||s.BloomStage<1)throw new FormatException("Invalid bloom stage");
                w.WriteValueSafe(s.CollectedBlooms);w.WriteValueSafe(s.BloomStage);return;
            }
            if(s.Course==8){WriteBattle(ref w,s);return;}
            if(s.Course==10){
                if(!PetalPlunge.ValidState(s.PetalCells)||s.Mode==PlayMode.Teams||s.Mode==PlayMode.Endless)throw new FormatException("Invalid petal snapshot");
                foreach(byte cell in s.PetalCells)w.WriteValueSafe(cell);return;
            }
            var waves=s.BlockWaves??Array.Empty<BlockWaveState>();
            if(waves.Length>(s.Course==6?BlockDashArena.RushMaxActiveWaves:BlockDashArena.MaxActiveWaves))throw new FormatException("Too many block waves");
            w.WriteValueSafe((byte)waves.Length);
            foreach(var wave in waves){if(s.Mode==PlayMode.Endless)w.WriteValueSafe(wave.Id);else w.WriteValueSafe((ushort)wave.Id);w.WriteValueSafe(wave.Broken);}
            var bridges=s.BridgeTimers??Array.Empty<float>();
            if(bridges.Length!=0&&(s.Course!=6||bridges.Length!=BlockRushCourse.TileCount))throw new FormatException("Invalid bridge timers");
            w.WriteValueSafe((byte)bridges.Length);
            foreach(float timer in bridges) {
                if(!RaceInputGate.Finite(timer)||timer<0||timer>BlockRushCourse.RecoveryDelay)throw new FormatException("Invalid bridge timer");
                w.WriteValueSafe((ushort)Mathf.RoundToInt(timer*1000));
            }
            w.WriteValueSafe(s.Orb.Active);w.WriteValueSafe(s.Orb.Position);w.WriteValueSafe(s.Orb.NextSpawn);
        }
        public static RaceSnapshot ReadSnapshot(ref FastBufferReader r) {
            r.ReadValueSafe(out ushort version);if(version!=Version)throw new FormatException("Protocol mismatch");
            var s=new RaceSnapshot();r.ReadValueSafe(out s.Tick);r.ReadValueSafe(out byte phase);s.Phase=(MatchPhase)phase;
            r.ReadValueSafe(out s.Round);r.ReadValueSafe(out s.Rounds);r.ReadValueSafe(out s.Course);r.ReadValueSafe(out byte mode);s.Mode=(PlayMode)mode;
            r.ReadValueSafe(out s.Capacity);r.ReadValueSafe(out byte winner);s.Winner=winner==255?-1:winner;r.ReadValueSafe(out s.Elapsed);r.ReadValueSafe(out s.Countdown);
            r.ReadValueSafe(out byte count);r.ReadValueSafe(out byte finishCount);
            if(count<1||count>32||finishCount>count||s.Capacity<1||s.Capacity>count||s.Course>=GameCatalog.Courses.Length||s.Round<1||s.Round>s.Rounds||s.Rounds>10||phase>4||mode>4||!RaceInputGate.Finite(s.Elapsed)||!RaceInputGate.Finite(s.Countdown))throw new FormatException("Invalid match snapshot");
            if(s.Mode==PlayMode.Endless&&(s.Course!=4||s.Rounds!=1||finishCount!=0))throw new FormatException("Invalid endless snapshot");
            s.Runners=new RaceRunnerState[count];s.FinishOrder=new byte[finishCount];uint slots=0,finishSlots=0;
            for(int n=0;n<count;n++) {
                var p=new RaceRunnerState();r.ReadValueSafe(out p.Slot);r.ReadValueSafe(out p.Flags);r.ReadValueSafe(out p.Checkpoint);
                if(s.Course==10)p.Position=ReadPetalPosition(ref r);else r.ReadValueSafe(out p.Position);
                r.ReadValueSafe(out ushort yaw);p.Yaw=yaw*360f/65535;
                if(s.Course==10)p.Velocity=ReadPetalVelocity(ref r);
                else {r.ReadValueSafe(out short x);r.ReadValueSafe(out short y);r.ReadValueSafe(out short z);p.Velocity=new Vector3(x,y,z)/100;}
                r.ReadValueSafe(out ushort dash);r.ReadValueSafe(out ushort stun);p.Dash=dash/1000f;p.Stun=stun/1000f;if(s.Mode==PlayMode.Endless){r.ReadValueSafe(out p.Score);if(p.Score<0)throw new FormatException("Invalid survival time");}else{r.ReadValueSafe(out ushort score);p.Score=score;}r.ReadValueSafe(out p.Ack);if(s.Course==7)r.ReadValueSafe(out p.Blooms);
                if(p.Slot>=32||(slots&(1u<<p.Slot))!=0||!RaceInputGate.Finite(p.Position.x)||!RaceInputGate.Finite(p.Position.y)||!RaceInputGate.Finite(p.Position.z))throw new FormatException("Invalid runner snapshot");
                slots|=1u<<p.Slot;s.Runners[n]=p;
            }
            for(int n=0;n<finishCount;n++) {
                r.ReadValueSafe(out byte slot);if(slot>=32||(slots&(1u<<slot))==0||(finishSlots&(1u<<slot))!=0)throw new FormatException("Invalid finish order");
                finishSlots|=1u<<slot;s.FinishOrder[n]=slot;
            }
            if(s.Course==7) {
                r.ReadValueSafe(out s.CollectedBlooms);r.ReadValueSafe(out s.BloomStage);
                if((s.CollectedBlooms&~BloomHunt.ValidMask)!=0||s.BloomStage<1||r.Position!=r.Length)throw new FormatException("Invalid bloom stage");
                s.BlockWaves=Array.Empty<BlockWaveState>();s.BridgeTimers=Array.Empty<float>();return s;
            }
            if(s.Course==8){ReadBattle(ref r,s);return s;}
            if(s.Course==10){
                s.PetalCells=new byte[PetalPlunge.PackedBytes];for(int i=0;i<s.PetalCells.Length;i++)r.ReadValueSafe(out s.PetalCells[i]);
                if(!PetalPlunge.ValidState(s.PetalCells)||s.Mode==PlayMode.Teams||s.Mode==PlayMode.Endless||r.Position!=r.Length)throw new FormatException("Invalid petal snapshot");
                s.BlockWaves=Array.Empty<BlockWaveState>();s.BridgeTimers=Array.Empty<float>();return s;
            }
            r.ReadValueSafe(out byte waveCount);
            if(waveCount>(s.Course==6?BlockDashArena.RushMaxActiveWaves:BlockDashArena.MaxActiveWaves)||(waveCount>0&&s.Course!=4&&s.Course!=6))throw new FormatException("Invalid block waves");
            s.BlockWaves=new BlockWaveState[waveCount];
            for(int n=0;n<waveCount;n++) {
                int id;if(s.Mode==PlayMode.Endless)r.ReadValueSafe(out id);else{r.ReadValueSafe(out ushort compact);id=compact;}r.ReadValueSafe(out uint broken);
                if(id<0||(s.Mode!=PlayMode.Endless&&id>=128)||(broken&~BlockDashArena.ValidMask)!=0||(n>0&&id<=s.BlockWaves[n-1].Id))throw new FormatException("Invalid block wave state");
                s.BlockWaves[n]=new BlockWaveState{Id=id,Broken=broken};
            }
            r.ReadValueSafe(out byte bridgeCount);
            if(bridgeCount!=0&&(s.Course!=6||bridgeCount!=BlockRushCourse.TileCount))throw new FormatException("Invalid bridge timers");
            s.BridgeTimers=new float[bridgeCount];
            for(int i=0;i<bridgeCount;i++){r.ReadValueSafe(out ushort timer);if(timer>BlockRushCourse.RecoveryDelay*1000)throw new FormatException("Invalid bridge timer");s.BridgeTimers[i]=timer/1000f;}
            r.ReadValueSafe(out s.Orb.Active);r.ReadValueSafe(out s.Orb.Position);r.ReadValueSafe(out s.Orb.NextSpawn);
            if(!RaceInputGate.Finite(s.Orb.Position.x)||!RaceInputGate.Finite(s.Orb.Position.y)||!RaceInputGate.Finite(s.Orb.Position.z)||!RaceInputGate.Finite(s.Orb.NextSpawn))throw new FormatException("Invalid revival orb");
            if(r.Position!=r.Length)throw new FormatException("Unexpected snapshot payload");return s;
        }
    }
}
