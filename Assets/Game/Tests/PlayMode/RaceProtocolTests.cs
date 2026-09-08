using System;
using System.Linq;
using NUnit.Framework;
using TumbleCircuit.Online;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TumbleCircuit.Tests
{
    public sealed class RaceProtocolTests
    {
        [Test]public void InputGateRejectsReplayAndNonFiniteInputAndConsumesEdgesOnce()
        {
            var gate=new RaceInputGate();var input=new RaceInput{Sequence=1,Jump=1,Round=1,Move=new Vector2(100,100)};
            Assert.IsTrue(gate.Accept(input,1,1));var first=gate.Consume(1);Assert.IsTrue(first.Jump);Assert.LessOrEqual(first.Move.magnitude,1.001f);
            Assert.IsFalse(gate.Accept(input,1,1.01));Assert.IsFalse(gate.Consume(1.01).Jump);
            input.Sequence=2;Assert.IsTrue(gate.Accept(input,1,1.02));Assert.IsFalse(gate.Consume(1.02).Jump,"Repeated edge counters must not repeat a jump.");
            input.Sequence=3;input.Move=new Vector2(float.NaN,1);Assert.IsFalse(gate.Accept(input,1,1.03));
            input.Move=Vector2.up;Assert.IsFalse(gate.Accept(input,2,1.04),"Stale-round input must not affect the next course.");
            Assert.AreEqual(Vector2.zero,gate.Consume(2).Move,"Missing input must stop movement.");
        }
        [Test]public void Full32RunnerSnapshotFitsOneUnreliablePacketAndRoundTrips()
        {
            var snapshot=new RaceSnapshot{Tick=42,Phase=MatchPhase.Playing,Round=2,Rounds=3,Course=4,Orb=new RevivalOrbState{Active=true,Position=new Vector3(1,1,-2),NextSpawn=14},BlockWaves=new[]{new BlockWaveState{Id=3,Broken=5},new BlockWaveState{Id=4,Broken=0xABC},new BlockWaveState{Id=5,Broken=0xFFFFFF}},Mode=PlayMode.GrandPrix,Capacity=32,Winner=-1,Elapsed=4.2f,Countdown=0,
                FinishOrder=Enumerable.Range(0,32).Select(i=>(byte)i).ToArray(),Runners=Enumerable.Range(0,32).Select(i=>new RaceRunnerState{Slot=(byte)i,Flags=16,Position=new Vector3(i,2,30),Velocity=new Vector3(1,2,3),Yaw=120,Dash=4.5f,Stun=.2f,Score=300,Ack=50}).ToArray()};
            var writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
            try {
                RaceProtocol.WriteSnapshot(ref writer,snapshot);Assert.LessOrEqual(writer.Length,1200);
                var reader=new FastBufferReader(writer,Allocator.Temp);
                try {var restored=RaceProtocol.ReadSnapshot(ref reader);Assert.IsTrue(restored.Orb.Active);Assert.AreEqual(snapshot.Orb.Position,restored.Orb.Position);Assert.AreEqual(3,restored.BlockWaves.Length);Assert.AreEqual(0xFFFFFF,restored.BlockWaves[2].Broken);Assert.AreEqual(32,restored.Runners.Length);Assert.AreEqual(16,restored.Runners[0].Flags);Assert.AreEqual(42,restored.Tick);Assert.AreEqual(-1,restored.Winner);CollectionAssert.AreEqual(snapshot.FinishOrder,restored.FinishOrder);Assert.AreEqual(snapshot.Runners[31].Position,restored.Runners[31].Position);Assert.AreEqual(4.5f,restored.Runners[31].Dash,.002f);}
                finally{reader.Dispose();}
            }finally{writer.Dispose();}
        }
    }
}
