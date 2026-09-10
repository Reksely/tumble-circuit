using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using TumbleCircuit.Services;

namespace TumbleCircuit.Online
{
    [DefaultExecutionOrder(-100)]
    public sealed partial class NetworkRace : MonoBehaviour
    {
        MatchDirector game;NetworkManager manager;RaceAllocation allocation;ServerServiceClient api;
        readonly CancellationTokenSource lifetime=new CancellationTokenSource();
        readonly Dictionary<ulong,int> clients=new Dictionary<ulong,int>();
        readonly Dictionary<int,RaceInputGate> inputs=new Dictionary<int,RaceInputGate>();
        readonly Dictionary<int,double> disconnected=new Dictionary<int,double>();
        readonly HashSet<string> usedTickets=new HashSet<string>();
        uint tick,receivedTick,sequence,jump,dash;int approvals;float nextSnapshot,nextInput,created,settledAt;
        bool stopping,welcomed,settling,settled;string matchId;
        float clientStarted,lastStateAt;
        public bool HasRaceState { get; private set; }
        public bool IsServer { get; private set; }
        public bool IsActive=>manager&&manager.IsListening;
        public bool WaitingForPlayers { get; private set; }
        public string IgnoredMatchId { get; private set; }
        public float RetryAfter { get; private set; }
        public void Initialize(MatchDirector director){game=director;}
        void CreateManager(bool server,string address,ushort port,string listen=null)
        {
            stopping=false;IsServer=server;welcomed=false;receivedTick=0;sequence=jump=dash=0;
            HasRaceState=false;clientStarted=lastStateAt=Time.unscaledTime;nextInput=0;
            emoteCooldowns.Clear();
            manager=new GameObject(server?"Race Server Transport":"Race Client Transport").AddComponent<NetworkManager>();
            var transport=manager.gameObject.AddComponent<UnityTransport>();transport.SetConnectionData(address,port,listen);
            // Course collision/layout changed in beta 3. Clients and authoritative
            // workers must use the same moving obstacle set.
            manager.NetworkConfig=new NetworkConfig {ProtocolVersion=5,NetworkTransport=transport,EnableSceneManagement=false,ConnectionApproval=true,TickRate=30,ClientConnectionBufferTimeout=20};
            manager.OnClientConnectedCallback+=Connected;manager.OnClientDisconnectCallback+=Disconnected;
            if(server)manager.ConnectionApprovalCallback=Approve;
        }
        void RegisterMessages()
        {
            manager.CustomMessagingManager.RegisterNamedMessageHandler("tc/input",OnInput);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("tc/state",OnState);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("tc/welcome",OnWelcome);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("tc/emote-request",OnEmoteRequest);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("tc/emote",OnEmote);
        }
        public async void StartConfiguredServer()
        {
#if UNITY_SERVER || UNITY_EDITOR || DEVELOPMENT_BUILD
            string id=Environment.GetEnvironmentVariable("TC_SERVER_MATCH");if(string.IsNullOrEmpty(id)||!Application.isBatchMode)return;
            try {
                matchId=Guid.Parse(id).ToString();
                string bind=Environment.GetEnvironmentVariable("TC_SERVER_BIND")??"127.0.0.1";
                string host=Environment.GetEnvironmentVariable("TC_SERVER_HOST")??"127.0.0.1";
                ushort port=ushort.Parse(Environment.GetEnvironmentVariable("TC_SERVER_PORT")??"7777");
                api=new ServerServiceClient(Environment.GetEnvironmentVariable("TC_API_URL"),Environment.GetEnvironmentVariable("TC_SERVER_KEY"),lifetime.Token);
                CreateManager(true,host,port,bind);if(!manager.StartServer())throw new InvalidOperationException("Transport failed to listen");RegisterMessages();
                allocation=await api.Post<RaceAllocation>("/internal/matches/"+matchId+"/allocate",new EndpointRequest{endpoint="udp://"+host+":"+port});
                game.ConfigureOnline(allocation,-1,true);Time.fixedDeltaTime=1f/30;created=Time.unscaledTime;WaitingForPlayers=true;
                for(int i=0;i<allocation.players.Length;i++)inputs[i]=new RaceInputGate();
                Debug.Log("TC_SERVER_READY "+matchId);
            }catch(Exception e){Debug.LogError("TC_SERVER_START_FAILED "+e.GetType().Name);Stop();Application.Quit(2);}
#endif
        }
        public void Connect(MatchConnection connection)
        {
            if(IsActive)return;
            if(connection.state!="playing"||string.IsNullOrEmpty(connection.ticket)||!Uri.TryCreate(connection.endpoint,UriKind.Absolute,out var endpoint)||endpoint.Scheme!="udp"||endpoint.Port<1||endpoint.Port>65535)throw new ServiceException("MATCH_CONNECTION_INVALID",0);
            matchId=connection.id;IgnoredMatchId=null;allocation=null;
            CreateManager(false,endpoint.Host,(ushort)endpoint.Port);
            manager.NetworkConfig.ConnectionData=Encoding.UTF8.GetBytes(connection.ticket);
            if(!manager.StartClient()){Stop();throw new ServiceException("MATCH_CONNECTION_FAILED",0);}RegisterMessages();
            game.Hud.Toast("Joining the race server…",20);
        }
        async void Approve(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject=false;response.Approved=false;
            if(allocation==null||request.Payload==null||request.Payload.Length>2048||approvals>=32){response.Reason="Race is preparing. Retry shortly.";return;}
            response.Pending=true;approvals++;
            try {
                var identity=await api.Post<TicketIdentity>("/internal/matches/"+matchId+"/verify-ticket",new TicketRequest{ticket=Encoding.UTF8.GetString(request.Payload)});
                int slot=Array.FindIndex(allocation.players,p=>p.id==identity.playerId);
                if(stopping||!manager||!manager.PendingClients.ContainsKey(request.ClientNetworkId)||slot<0||clients.ContainsValue(slot)||usedTickets.Contains(identity.ticketId)||game.Phase==MatchPhase.Podium) {response.Reason="Race entry unavailable.";return;}
                clients[request.ClientNetworkId]=slot;inputs[slot]=new RaceInputGate();usedTickets.Add(identity.ticketId);response.Approved=true;
            }catch(Exception){response.Reason="Race ticket could not be verified.";}
            finally{approvals--;response.Pending=false;}
        }
        void Connected(ulong client)
        {
            if(!IsServer)return;
            if(!clients.TryGetValue(client,out int slot)){manager.DisconnectClient(client);return;}
            disconnected.Remove(slot);
            using(var writer=new FastBufferWriter(8192,Allocator.Temp)) {
                writer.WriteValueSafe(JsonUtility.ToJson(new RaceWelcome{allocation=allocation,slot=slot}));
                manager.CustomMessagingManager.SendNamedMessage("tc/welcome",client,writer,NetworkDelivery.ReliableFragmentedSequenced);
            }
        }
        void Disconnected(ulong client)
        {
            if(stopping)return;
            if(IsServer){if(clients.TryGetValue(client,out int slot)){clients.Remove(client);disconnected[slot]=Time.unscaledTime;emoteCooldowns.Remove(slot);}return;}
            if(game.IsOnline&&game.Phase==MatchPhase.Podium){IgnoredMatchId=matchId;Stop();return;}
            RetryAfter=Time.unscaledTime+3;Stop();game.Hud.RaceConnectionLost();
        }
        void OnWelcome(ulong sender,FastBufferReader reader)
        {
            if(IsServer||sender!=NetworkManager.ServerClientId||welcomed)return;
            try {
                reader.ReadValueSafe(out string json);var welcome=JsonUtility.FromJson<RaceWelcome>(json);
                if(welcome?.allocation?.matchId!=matchId||welcome.slot<0||welcome.slot>=welcome.allocation.players.Length)throw new FormatException();
                allocation=welcome.allocation;game.ConfigureOnline(allocation,welcome.slot,false);welcomed=true;lastStateAt=Time.unscaledTime;
            }catch(Exception error){FailClientLoad(error,"welcome");}
        }
        void OnInput(ulong sender,FastBufferReader reader)
        {
            if(!IsServer||allocation==null||!clients.TryGetValue(sender,out int slot))return;
            try {inputs[slot].Accept(RaceProtocol.ReadInput(ref reader),(byte)game.RoundNumber,Time.unscaledTimeAsDouble);}catch(Exception){manager.DisconnectClient(sender);}
        }
        void OnState(ulong sender,FastBufferReader reader)
        {
            if(IsServer||sender!=NetworkManager.ServerClientId||!welcomed)return;
            string stage="snapshot";
            try {
                var snapshot=RaceProtocol.ReadSnapshot(ref reader);if(unchecked((int)(snapshot.Tick-receivedTick))<=0)return;
                stage="apply";
                receivedTick=snapshot.Tick;game.ApplyRace(snapshot);lastStateAt=Time.unscaledTime;HasRaceState=true;
            }catch(Exception error){FailClientLoad(error,stage);}
        }
        void FailClientLoad(Exception error,string stage)
        {
            string context=stage=="apply"?game.RaceApplyStage:null;
            Debug.LogWarning("TC_CLIENT_RACE_LOAD_FAILED "+stage+" "+context+" "+error.GetType().Name+" "+error.StackTrace);
            var service=game.Hud.OnlineService;
            if(service!=null)_=service.ReportRaceLoadFailure(matchId,stage,error,context);
            IgnoredMatchId=matchId;Stop();game.Hud.RaceLoadFailed();
        }
        void FixedUpdate()
        {
            if(!IsActive||!IsServer||allocation==null)return;
            if(WaitingForPlayers) {
                if(manager.ConnectedClientsIds.Count(id=>clients.ContainsKey(id))>=allocation.players.Length||Time.unscaledTime-created>=15) {
                    WaitingForPlayers=false;
                    for(int slot=0;slot<allocation.players.Length;slot++)if(!clients.ContainsValue(slot))game.Forfeit(slot);
                    Debug.Log("TC_SERVER_RACE_STARTED "+matchId+" humans="+clients.Count);
                }
            }
            foreach(var pair in disconnected.ToArray())if(Time.unscaledTime-pair.Value>=15){game.Forfeit(pair.Key);disconnected.Remove(pair.Key);}
            // Once the reconnect grace has expired, an empty match must release its
            // worker rather than play several bot-only rounds while new players queue.
            if(!WaitingForPlayers&&clients.Count==0&&approvals==0&&disconnected.Count==0)game.FinishUnattendedOnlineMatch();
            foreach(var runner in game.Runners)if(inputs.TryGetValue(runner.Id,out var input))runner.SetCommand(input.Consume(Time.unscaledTimeAsDouble));
        }
        void Update()
        {
            if(!IsActive)return;
            if(IsServer) {
                if(allocation==null)return;
                if(Time.unscaledTime>=nextSnapshot && manager.ConnectedClientsIds.Count>0) {
                    nextSnapshot=Time.unscaledTime+.05f;
                    var snapshot=game.CaptureRace(++tick,id=>inputs.TryGetValue(id,out var gate)?gate.Acknowledged:0);
                    var writer=new FastBufferWriter(RaceProtocol.MaxSnapshotBytes,Allocator.Temp);
                    try {RaceProtocol.WriteSnapshot(ref writer,snapshot);manager.CustomMessagingManager.SendNamedMessageToAll("tc/state",writer,NetworkDelivery.UnreliableSequenced);}finally{writer.Dispose();}
                }
                if(game.Phase==MatchPhase.Podium&&!settling){settling=true;SubmitResults();}
                if(settled&&Time.unscaledTime-settledAt>(clients.Count==0?1:20)&&Application.isBatchMode){Stop();Application.Quit();}
                return;
            }
            if((!welcomed&&Time.unscaledTime-clientStarted>12)||(welcomed&&Time.unscaledTime-lastStateAt>8)) {
                RetryAfter=Time.unscaledTime+3;Stop();game.Hud.RaceConnectionLost();return;
            }
            if(!welcomed||!game.Player)return;
            var command=game.Player.TakeCommand();if(command.Jump)jump++;if(command.Dash)dash++;
            if(Time.unscaledTime<nextInput)return;nextInput=Time.unscaledTime+1f/30;
            var packet=new RaceInput{Sequence=++sequence,Jump=jump,Dash=dash,Round=(byte)game.RoundNumber,Move=command.Move};
            var output=new FastBufferWriter(64,Allocator.Temp);
            try {RaceProtocol.WriteInput(ref output,packet);manager.CustomMessagingManager.SendNamedMessage("tc/input",NetworkManager.ServerClientId,output,NetworkDelivery.UnreliableSequenced);}finally{output.Dispose();}
        }
        async void SubmitResults()
        {
            var result=game.OnlineResults();
            while(!lifetime.IsCancellationRequested) {
                try {await api.Post<EmptyResponse>("/internal/matches/"+matchId+"/results",result);settled=true;settledAt=Time.unscaledTime;Debug.Log("TC_MATCH_SETTLED "+matchId);return;}
                catch(OperationCanceledException){return;}
                catch(Exception e){Debug.LogWarning("TC_RESULT_RETRY "+e.GetType().Name);}
                try{await Task.Delay(2000,lifetime.Token);}catch(OperationCanceledException){return;}
            }
        }
        public void StopClient(){if(IsServer)return;if(IsActive)IgnoredMatchId=matchId;Stop();}
        void Stop()
        {
            stopping=true;welcomed=false;
            if(manager){var old=manager;manager=null;old.OnClientConnectedCallback-=Connected;old.OnClientDisconnectCallback-=Disconnected;old.Shutdown();Destroy(old.gameObject);}
        }
        void OnDestroy(){lifetime.Cancel();Stop();}
    }
}
