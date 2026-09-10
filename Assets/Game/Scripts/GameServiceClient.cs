using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace TumbleCircuit.Services
{
    public sealed class ServiceException : Exception
    {
        public readonly string Code; public readonly long Status;
        public ServiceException(string code, long status) : base(code) { Code=code; Status=status; }
    }
    // Use on Unity's main thread. Transport continuations stay on UnitySynchronizationContext.
    public sealed partial class GameServiceClient : IDisposable
    {
        readonly string endpoint, storageKey;
        readonly ICredentialStore storage;
        readonly SemaphoreSlim authentication = new SemaphoreSlim(1,1);
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        SessionCredentials credentials;
        bool stored, loaded;
        string savedRefresh;
        readonly SemaphoreSlim partyOperations = new SemaphoreSlim(1,1);
        public bool NeedsSessionRecovery { get; private set; }
        DateTime expires;
        public ServiceProfile Profile { get; private set; }
        public PartySnapshot Party { get; private set; }
        public string PlayerId => credentials?.playerId;
        public string Endpoint => endpoint;
        public GameServiceClient(string url, ICredentialStore credentialStore, string clientProfile = "default")
        {
            if (!Uri.TryCreate(url,UriKind.Absolute,out var uri) || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
                throw new ServiceException("SERVICE_NOT_CONFIGURED",0);
            bool valid = uri.Scheme == "https";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            valid |= uri.Scheme == "http" && uri.IsLoopback;
#endif
            if (!valid) throw new ServiceException("HTTPS_REQUIRED",0);
            endpoint = url.TrimEnd('/'); storage=credentialStore ?? throw new ArgumentNullException(nameof(credentialStore));
            using (var sha=SHA256.Create()) storageKey="session-"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(endpoint+"/"+clientProfile))).Replace("-","");
        }
        public static string ConfiguredEndpoint()
        {
            var asset=Resources.Load<TextAsset>("ServiceConfig");
            var settings=asset ? JsonUtility.FromJson<ServiceConfig>(asset.text) : new ServiceConfig();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string overrideUrl=Environment.GetEnvironmentVariable("TC_API_URL");
            if (!string.IsNullOrWhiteSpace(overrideUrl)) return overrideUrl;
            if (!string.IsNullOrWhiteSpace(settings.developmentUrl)) return settings.developmentUrl;
#endif
            return settings.url;
        }
        async Task Authenticate(string name, string rejectedToken = null)
        {
            await authentication.WaitAsync(lifetime.Token);
            try
            {
                if (NeedsSessionRecovery) throw new ServiceException("SAVED_SESSION_INVALID",0);
                if (credentials != null && (rejectedToken == null ? DateTime.UtcNow < expires : rejectedToken != credentials.accessToken))
                { await Persist(); return; }
                if (!loaded)
                {
                    string value=await Task.Run(()=>storage.Read(storageKey),lifetime.Token);
                    if (!string.IsNullOrEmpty(value))
                    {
                        RefreshCredentials previous;
                        try { previous=JsonUtility.FromJson<RefreshCredentials>(value); } catch { NeedsSessionRecovery=true; throw new ServiceException("SAVED_SESSION_INVALID",0); }
                        if (previous==null || string.IsNullOrEmpty(previous.refreshToken) || previous.refreshToken.Length<40 || previous.refreshToken.Length>100 || !Guid.TryParse(previous.playerId,out _)) { NeedsSessionRecovery=true; throw new ServiceException("SAVED_SESSION_INVALID",0); }
                        savedRefresh=previous.refreshToken;
                    }
                    loaded=true;
                }
                string refresh=credentials?.refreshToken ?? savedRefresh;
                try { credentials = string.IsNullOrEmpty(refresh)
                    ? await Raw<SessionCredentials>("POST","/v1/auth/guest",new NameRequest(name),null)
                    : await Raw<SessionCredentials>("POST","/v1/auth/refresh",new RefreshRequest(refresh),null); }
                catch (ServiceException error) when (!string.IsNullOrEmpty(refresh) && error.Status==401)
                { NeedsSessionRecovery=true; throw; }
                if (string.IsNullOrEmpty(credentials?.accessToken) || string.IsNullOrEmpty(credentials.refreshToken))
                    throw new ServiceException("INVALID_SERVICE_RESPONSE",0);
                stored=false; expires=DateTime.UtcNow.AddSeconds(Math.Max(1,credentials.expiresIn-30)); await Persist();
            }
            finally { authentication.Release(); }
        }
        async Task Persist()
        {
            if (stored) return;
            string value=JsonUtility.ToJson(new RefreshCredentials { playerId=credentials.playerId,refreshToken=credentials.refreshToken });
            await Task.Run(()=>storage.Write(storageKey,value),lifetime.Token);
            stored=true;
        }
        async Task<T> Raw<T>(string method,string path,object body,string token) where T : class
        {
            lifetime.Token.ThrowIfCancellationRequested();
            using (var req = new UnityWebRequest(endpoint+path,method))
            {
                req.downloadHandler=new DownloadHandlerBuffer(); req.timeout=12; req.redirectLimit=0;
                req.SetRequestHeader("Accept","application/json");
                if (body==null && method=="POST") body=new EmptyResponse();
                if (body != null) { req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body))); req.SetRequestHeader("Content-Type","application/json"); }
                if (token!=null) req.SetRequestHeader("Authorization","Bearer "+token);
                var operation=req.SendWebRequest();
                while (!operation.isDone)
                {
                    if (lifetime.IsCancellationRequested) { req.Abort(); lifetime.Token.ThrowIfCancellationRequested(); }
                    await Task.Yield();
                }
                if (req.result == UnityWebRequest.Result.ConnectionError) throw new ServiceException("CONNECTION_FAILED",0);
                if (req.responseCode < 200 || req.responseCode >= 300)
                {
                    string code="SERVICE_ERROR";
                    try { code=JsonUtility.FromJson<ApiError>(req.downloadHandler.text)?.error ?? code; } catch { }
                    throw new ServiceException(code,req.responseCode);
                }
                try { return JsonUtility.FromJson<T>(req.downloadHandler.text) ?? throw new Exception(); }
                catch { throw new ServiceException("INVALID_SERVICE_RESPONSE",req.responseCode); }
            }
        }
        async Task<T> Send<T>(string method,string path,object body=null) where T:class
        {
            await Authenticate(Profile?.name ?? "Rookie"); string token=credentials.accessToken;
            try { return await Raw<T>(method,path,body,token); }
            catch (ServiceException error) when (error.Status==401)
            {
                await Authenticate(Profile?.name ?? "Rookie",token);
                return await Raw<T>(method,path,body,credentials.accessToken);
            }
        }
        public async Task<ServiceProfile> Connect(string name)
        {
            await Authenticate(name); return await RefreshProfile();
        }
        public async Task<ServiceProfile> RefreshProfile() { Profile=await Send<ServiceProfile>("GET","/v1/me"); return Profile; }
        public async Task Rename(string name) { Profile=await Send<ServiceProfile>("PATCH","/v1/me",new NameRequest(name)); }
        public Task<CatalogResponse> Catalog() => Send<CatalogResponse>("GET","/v1/catalog");
        public Task<EventsResponse> Events() => Send<EventsResponse>("GET","/v1/events");
        public Task<RotationResponse> Playlists() => Send<RotationResponse>("GET","/v1/playlists");
        public Task<PassResponse> Pass() => Send<PassResponse>("GET","/v1/pass");
        public Task<MissionsResponse> Missions() => Send<MissionsResponse>("GET","/v1/missions");
        public async Task UnlockPass(string season) {await Send<EmptyResponse>("POST","/v1/pass/unlock",new SeasonRequest(season));await RefreshProfile();}
        public async Task ClaimPass(string season,int tier,string track) {await Send<EmptyResponse>("POST","/v1/pass/claim",new PassClaimRequest(season,tier,track));await RefreshProfile();}
        public async Task ClaimMission(string key) {await Send<EmptyResponse>("POST","/v1/missions/claim",new MissionClaimRequest(key));await RefreshProfile();}
        public async Task Buy(string id) { await Send<EmptyResponse>("POST","/v1/cosmetics/buy",new CosmeticRequest(id)); await RefreshProfile(); }
        public async Task Equip(string id) { await Send<EmptyResponse>("POST","/v1/cosmetics/equip",new CosmeticRequest(id)); await RefreshProfile(); }
        public async Task Claim(string id) { await Send<EmptyResponse>("POST","/v1/events/claim",new ClaimRequest(id)); await RefreshProfile(); }
        // Reads and mutations share one queue: an older poll cannot restore a party after leaving.
        async Task<T> PartyOperation<T>(Func<Task<T>> action)
        {
            await partyOperations.WaitAsync(lifetime.Token);
            try { return await action(); } finally { partyOperations.Release(); }
        }
        public Task<PartySnapshot> CurrentParty() => PartyOperation(async () => {
            var result=(await Send<CurrentPartyResponse>("GET","/v1/party")).party;
            // JsonUtility can instantiate a nested object even when JSON explicitly contains null.
            Party=string.IsNullOrEmpty(result?.id) ? null : result; return Party;
        });
        public Task<PartySnapshot> CreateParty(PartyOptions options) => PartyOperation(async () => Party=await Send<PartySnapshot>("POST","/v1/parties",options));
        public Task<PartySnapshot> JoinParty(string code) => PartyOperation(async () => Party=await Send<PartySnapshot>("POST","/v1/parties/join",new JoinRequest(code.Trim().ToUpperInvariant())));
        public Task<PartySnapshot> Queue(string mode="knockout") => PartyOperation(async () => Party=await Send<PartySnapshot>("POST","/v1/queue",new QueueRequest(mode)));
        public Task<PartySnapshot> QueueEvent(string id) => PartyOperation(async () => Party=await Send<PartySnapshot>("POST","/v1/queue",new EventQueueRequest(id)));
        public Task<PartySnapshot> PollParty() => PartyOperation(async () => Party==null ? null : Party=await Send<PartySnapshot>("GET","/v1/parties/"+RequireParty()));
        public Task<PartySnapshot> SelectTeam(string player,int team)=>PartyOperation(async()=>Party=await Send<PartySnapshot>("POST","/v1/parties/"+RequireParty()+"/team",new TeamRequest(player,team,Party.revision)));
        public Task<PartySnapshot> Ready(bool ready) => PartyOperation(async () => Party=await Send<PartySnapshot>("POST","/v1/parties/"+RequireParty()+"/ready",new ReadyRequest(ready)));
        public Task<PartySnapshot> EditParty(PartyOptions options) => PartyOperation(async () => Party=await Send<PartySnapshot>("PATCH","/v1/parties/"+RequireParty(),new PartyEdit(Party,options)));
        public Task<EmptyResponse> Heartbeat() => PartyOperation(() => Send<EmptyResponse>("POST","/v1/parties/"+RequireParty()+"/heartbeat"));
        public Task LeaveParty() => PartyOperation(async () => { await Send<EmptyResponse>("DELETE","/v1/parties/"+RequireParty()+"/membership"); Party=null; return true; });
        public Task ReopenParty() => PartyOperation(async () => { await Send<EmptyResponse>("POST","/v1/parties/"+RequireParty()+"/reopen"); Party=await Send<PartySnapshot>("GET","/v1/parties/"+RequireParty()); return true; });
        public Task StartMatch() => PartyOperation(async () => { await Send<EmptyResponse>("POST","/v1/parties/"+RequireParty()+"/start"); Party=await Send<PartySnapshot>("GET","/v1/parties/"+RequireParty()); return true; });
        // Only a confirmed, invalid saved session can be discarded. Network failures preserve it.
        public Task ResetInvalidSession() => PartyOperation(async () => {
            await authentication.WaitAsync(lifetime.Token);
            try {
                if (!NeedsSessionRecovery) throw new ServiceException("SESSION_RESET_NOT_REQUIRED",0);
                await Task.Run(()=>storage.Delete(storageKey),lifetime.Token);
                credentials=null; savedRefresh=null; Profile=null; Party=null;
                stored=false; loaded=false; NeedsSessionRecovery=false;
                return true;
            } finally { authentication.Release(); }
        });
        public Task<MatchConnection> Match(string id) => Send<MatchConnection>("GET","/v1/matches/"+Uri.EscapeDataString(id));
        [Serializable] sealed class LoadFailureReport {
            public string stage,errorType,stack,version,platform;
        }
        public async Task ReportRaceLoadFailure(string id,string stage,Exception error,string context=null)
        {
            // Best effort only: a diagnostic must never hold up returning home.
            string trace=(string.IsNullOrEmpty(context)?"":"ApplyRace: "+context+"\n")+(error.StackTrace??"");
            try { await Send<EmptyResponse>("POST","/v1/matches/"+Uri.EscapeDataString(id)+"/load-failure",new LoadFailureReport {
                stage=stage,errorType=error.GetType().Name,stack=trace.Substring(0,Math.Min(trace.Length,4096)),
                version=Application.version,platform=Application.platform+" "+SystemInfo.operatingSystem
            }); } catch(Exception) { }
        }
        string RequireParty() { if (Party==null) throw new ServiceException("NOT_IN_PARTY",0); return Party.id; }
        public void Dispose() { lifetime.Cancel(); }
    }
}
