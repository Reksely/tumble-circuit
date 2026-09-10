using System;
using System.Collections.Generic;
using System.Linq;
using TumbleCircuit.Online;
using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class MatchDirector
    {
        public NetworkRace NetworkRace { get; private set; }
        public bool IsOnline { get; private set; }
        public string OnlineMatchId=>onlineAllocation?.matchId;
        RaceAllocation onlineAllocation;
        readonly Dictionary<int,int> reachedRound=new Dictionary<int,int>();
        readonly HashSet<int> forfeited=new HashSet<int>();
        readonly Dictionary<int,RunnerMotor> replicas=new Dictionary<int,RunnerMotor>();
        float lastSnapshotTime,lastSnapshotElapsed;
        // How stale the newest authoritative snapshot is. This is presentation lag, which
        // is what a player actually feels; it is not a ping and must not be reported as one.
        public float PresentationLagMs => HasSimulationAuthority||lastSnapshotTime<=0 ? 0 : (Time.unscaledTime-lastSnapshotTime)*1000;
        public void InitializeNetworkRace()
        {
            NetworkRace=gameObject.AddComponent<NetworkRace>();NetworkRace.Initialize(this);
        }
        public void ConfigureOnline(RaceAllocation allocation,int localSlot,bool authority)
        {
            if(allocation?.players==null||allocation.players.Length<1||allocation.players.Length>32||allocation.playlist==null||allocation.playlist.Length<1||allocation.playlist.Length>10||allocation.playlist.Any(i=>i<0||i>=GameCatalog.Courses.Length)||allocation.maxPlayers<allocation.players.Length||allocation.maxPlayers>32||allocation.players.Select(p=>p.id).Distinct().Count()!=allocation.players.Length)
                throw new ArgumentException("Invalid race allocation");
            if(allocation.mode!="knockout"&&allocation.mode!="grand_prix"&&allocation.mode!="teams"&&allocation.mode!="endless")throw new ArgumentException("Unsupported race mode");
            if(allocation.mode=="teams"&&(allocation.teamCount<2||allocation.teamCount>6||allocation.maxPlayers<allocation.teamCount||allocation.playlist.Any(i=>!SupportsTeams(i))||allocation.players.Any(p=>p.team<0||p.team>=allocation.teamCount)))throw new ArgumentException("Invalid team allocation");
            if(allocation.mode=="endless"&&(allocation.playlist.Length!=1||allocation.playlist[0]!=4))throw new ArgumentException("Invalid endless allocation");
            if(allocation.playlist.Contains(8)&&(allocation.mode!="teams"||allocation.teamCount!=2||allocation.maxPlayers!=8||allocation.players.GroupBy(p=>p.team).Any(g=>g.Count()>4)))throw new ArgumentException("Invalid battle allocation");
            if(allocation.maxPlayers>GameCatalog.PlaylistCapacity(allocation.mode,allocation.playlist))throw new ArgumentException("Map capacity exceeded");
            onlineAllocation=allocation;IsOnline=true;HasSimulationAuthority=authority;LocalPlayerId=localSlot;AbilitiesEnabled=allocation.abilities;
            Mode=allocation.mode=="endless"?PlayMode.Endless:allocation.mode=="teams"?PlayMode.Teams:allocation.mode=="grand_prix"?PlayMode.GrandPrix:PlayMode.Knockout;RoundNumber=0;RoundCount=allocation.playlist.Length;
            entrants.Clear();Scores.Clear();playlist.Clear();reachedRound.Clear();forfeited.Clear();settled=false;Winner=-1;
            int count=allocation.botFill?allocation.maxPlayers:allocation.players.Length;
            for(int id=0;id<count;id++){entrants.Add(id);Scores[id]=0;reachedRound[id]=0;}
            if(IsTeamMatch)AssignTeams(count);
            playlist.AddRange(allocation.playlist);
            if(authority)StartRound();
        }
        public void ResetOnline()
        {
            IsOnline=false;onlineAllocation=null;forfeited.Clear();LocalPlayerId=0;HasSimulationAuthority=true;AbilitiesEnabled=true;
        }
        public TumbleCircuit.Services.EquippedSlots OutfitFor(int id)
        {
            if(IsOnline&&id<onlineAllocation.players.Length)return onlineAllocation.players[id].equipment;
            return id==LocalPlayerId?CourierWardrobe.FromProfile(Hud?.OnlineService?.Profile):new TumbleCircuit.Services.EquippedSlots{body=CourierSkins.Ids[(id*5+RoundNumber)%CourierSkins.Ids.Length]};
        }
        bool IsBotSlot(int id)=>IsOnline?id>=onlineAllocation.players.Length:id!=0;
        Color SlotPaint(int id)
        {
            if(IsOnline&&id<onlineAllocation.players.Length) {
                int paint=Array.IndexOf(GameCatalog.PaintIds,onlineAllocation.players[id].equipment?.paint);
                return GameCatalog.Paints[Mathf.Max(0,paint)];
            }
            return GameCatalog.Paints[id==LocalPlayerId?AppearancePaint:id%GameCatalog.Paints.Length];
        }
        public RaceSnapshot CaptureRace(uint tick,Func<int,uint> acknowledged)
        {
            return new RaceSnapshot { Tick=tick,Phase=Phase,Round=(byte)RoundNumber,Rounds=(byte)RoundCount,Course=(byte)Course.Index,Mode=Mode,
                Capacity=(byte)Standings.Capacity,Winner=Winner,Elapsed=Elapsed,Countdown=Countdown,
                PetalCells=Course.Petal?Course.Petal.Capture(Elapsed):null,Battle=Course.Battle?Course.Battle.Capture():null,Orb=Teams?Teams.State:default,CollectedBlooms=Course.Collection?Course.Collection.Collected:0,BloomStage=(ushort)(Course.Collection?Course.Collection.Stage:0),
                BridgeTimers=Course.Rush?Course.Rush.Capture(Elapsed):Array.Empty<float>(),
                BlockWaves=Course.BlockDash?Course.BlockDash.Capture():Array.Empty<BlockWaveState>(),
                FinishOrder=Standings.FinishOrder.Select(i=>(byte)i).ToArray(),
                Runners=Runners.Select(r=>new RaceRunnerState {Slot=(byte)r.Id,Flags=(byte)((r.Qualified?1:0)|(r.Eliminated?2:0)|(r.IsBot?4:0)|(r.Grounded?8:0)|(r.IsDiving?16:0)|(forfeited.Contains(r.Id)?32:0)),
                    Checkpoint=(byte)r.Checkpoint,Position=r.transform.position,Yaw=r.transform.eulerAngles.y,Velocity=r.Velocity,
                    Dash=r.DashCooldown,Stun=r.Stun,Score=IsEndless?Scores[r.Id]:Mathf.Clamp(Scores[r.Id],0,65535),Ack=acknowledged(r.Id),Blooms=(ushort)(Course.Collection?Course.Collection.Points(r.Id):0)}).ToArray() };
        }
        public string RaceApplyStage { get; private set; }
        public void ApplyRace(RaceSnapshot s)
        {
            RaceApplyStage="validate";
            if(!IsOnline||HasSimulationAuthority||s.Round>onlineAllocation.playlist.Length||s.Course!=onlineAllocation.playlist[s.Round-1]||s.Runners.Any(r=>!Scores.ContainsKey(r.Slot)))return;
            bool newRound=RoundNumber!=s.Round||Course==null;MatchPhase previous=Phase;
            if(newRound) {
                RaceApplyStage="course";
                ClearWorld();replicas.Clear();RoundNumber=s.Round;RoundCount=s.Rounds;Course=CourseFactory.Build(this,s.Course,s.Runners.Length);StartTeamRound();
                RaceApplyStage="runner-init";
                foreach(var state in s.Runners) {
                    var motor=new GameObject("Network Courier "+state.Slot).AddComponent<RunnerMotor>();
                    motor.Initialize(this,state.Slot,IsBotSlot(state.Slot),SlotPaint(state.Slot),state.Position);motor.SetReplica(true);Runners.Add(motor);replicas.Add(state.Slot,motor);AddTeamMarker(motor);
                }
                RaceApplyStage="camera";cameraSnap=1;Camera.fieldOfView=56;
            }
            RaceApplyStage="standings";
            Phase=s.Phase;Countdown=s.Countdown;Elapsed=s.Elapsed;Winner=s.Winner;lastSnapshotTime=Time.unscaledTime;lastSnapshotElapsed=s.Elapsed;
            if(newRound||Standings.Capacity!=s.Capacity)Standings=new RoundStandings(replicas.Keys,s.Capacity);
            else Standings.ResetResults();
            foreach(byte id in s.FinishOrder)Standings.Qualify(id);
            RaceApplyStage="runner-state";
            foreach(var state in s.Runners) {
                var motor=replicas[state.Slot];
                // Seen from a client, a respawn is a position snap. Teleport() clears the emote on
                // the authority; the replica must drop it here too or it keeps waving from its new spot.
                if(!newRound&&Vector3.Distance(motor.transform.position,state.Position)>4&&motor.Visual)motor.Visual.GetComponent<CourierAnimation>()?.ClearEmote();
                motor.ApplyReplica(state,newRound);Scores[state.Slot]=state.Score;
                if(motor.Eliminated)Standings.Eliminate(motor.Id);
                if((state.Flags&32)!=0)forfeited.Add(motor.Id);
            }
            RaceApplyStage="course-state";
            if(Teams)Teams.Apply(s.Orb);
            if(Course.Collection)Course.Collection.Apply(s.CollectedBlooms,s.BloomStage,s.Runners);
            if(IsBattle)Course.Battle.Apply(s.Elapsed,s.Battle);
            else if(Course.BlockDash)Course.BlockDash.Apply(s.Elapsed,s.BlockWaves);
            else if(Course.Prism)Course.Prism.Advance(s.Elapsed,false);
            else if(Course.Petal)Course.Petal.Apply(s.Elapsed,s.PetalCells);
            else if(Course.Kind==CourseKind.Survival) {float size=SurvivalArenaScale(Elapsed);Course.Arena.localScale=new Vector3(size,1,size);Course.ArenaRadius=9*size;}
            if(Course.Rush)Course.Rush.Apply(s.Elapsed,s.BridgeTimers);
            RaceApplyStage="camera";
            if(!CameraTarget||!CameraTarget.Active)CameraTarget=Player&&Player.Active?Player:AutoSpectatorTarget()??Runners.FirstOrDefault();
            RaceApplyStage="hud";
            if(newRound)Hud.Race();
            if(newRound||previous!=Phase) {
                if(Phase==MatchPhase.RoundResults)Hud.RoundResults();
                else if(Phase==MatchPhase.Podium)Hud.Podium();
                else if(Phase==MatchPhase.Playing) {Sound.Play(SoundCue.Go);}
            }
            RaceApplyStage=null;
        }
        public void Forfeit(int slot)
        {
            if(!HasSimulationAuthority||!IsOnline||Phase==MatchPhase.Podium)return;forfeited.Add(slot);
            var runner=Runners.FirstOrDefault(r=>r.Id==slot);
            if(runner&&runner.Active){runner.Eliminated=true;Standings.Eliminate(slot);}
        }
        public void FinishUnattendedOnlineMatch()
        {
            if(!IsOnline||!HasSimulationAuthority||Phase==MatchPhase.Podium)return;
            for(int slot=0;slot<onlineAllocation.players.Length;slot++)Forfeit(slot);
            nextEntrants.Clear();
            FinishMatch();
        }
        public MatchResults OnlineResults()
        {
            if(!IsOnline||!HasSimulationAuthority||Phase!=MatchPhase.Podium)throw new InvalidOperationException();
            if(IsEndless) {
                var order=EndlessOrder();return new MatchResults{placements=onlineAllocation.players.Select((p,id)=>new Placement{playerId=p.id,place=Array.IndexOf(order,id)+1,finished=!forfeited.Contains(id)&&eliminatedOrder.Contains(id)}).ToArray()};
            }
            if(IsTeamMatch) {
                var teams=teamAssignments.Values.Distinct().OrderByDescending(t=>t==WinningTeam).ThenByDescending(t=>teamAssignments.Where(p=>p.Value==t).Max(p=>reachedRound[p.Key])).ThenBy(t=>IsTeamRace?Array.IndexOf(TeamRaceOrder(),t):0).ThenByDescending(t=>teamLastAlive[t]).ThenBy(t=>t).ToList();
                return new MatchResults{placements=onlineAllocation.players.Select((p,id)=>new Placement{playerId=p.id,place=teams.IndexOf(TeamOf(id))+1,finished=!forfeited.Contains(id)&&TeamOf(id)==WinningTeam}).ToArray()};
            }
            var ranked=Scores.Keys.OrderByDescending(id=>id==Winner).ThenByDescending(id=>Mode==PlayMode.GrandPrix?Scores[id]:reachedRound[id])
                .ThenByDescending(id=>Scores[id]).ThenByDescending(id=>Runners.FirstOrDefault(r=>r.Id==id)?.Furthest??0).ThenBy(id=>id).ToArray();
            return new MatchResults { placements=ranked.Select((id,index)=>new {id,index}).Where(x=>x.id<onlineAllocation.players.Length)
                .Select(x=>new Placement { playerId=onlineAllocation.players[x.id].id,place=x.index+1,
                    finished=!forfeited.Contains(x.id)&&Standings.IsQualified(x.id)}).ToArray() };
        }
    }
}
