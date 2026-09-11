using System;

namespace TumbleCircuit.Services
{
    // Outcome of a batch reward claim. 'claimed' is what this call awarded; anything the
    // player already held is alreadyClaimed rather than lost, and 'complete' is false when
    // some entry could not be claimed even though earlier ones were paid out.
    [System.Serializable] public sealed class ClaimSummary
    {
        public int claimed, alreadyClaimed, failed;
        public string[] reasons;
        public bool complete;
    }

    // url/developmentUrl point at this game's own API. supabaseUrl/supabasePublishableKey are the
    // sign-in project: a shipped iOS build has no environment variables, so this asset is the only
    // way sign-in reaches a device, and the publishable key is the one Supabase key designed to sit
    // inside a client. A secret key here is refused by SupabaseAuth rather than sent anywhere.
    [Serializable] public sealed class ServiceConfig { public string url, developmentUrl, supabaseUrl, supabasePublishableKey; }
    [Serializable] public sealed class SessionCredentials { public string playerId, refreshToken, accessToken; public int expiresIn; }
    [Serializable] public sealed class RefreshCredentials { public string playerId, refreshToken; }
    // POST /v1/auth/supabase. The Supabase token goes in, the game's own session comes out; only
    // that session's refresh token is ever stored. 'adopted' is informational: the UI decides what
    // happened to a linked guest by comparing player ids, never by trusting this flag.
    [Serializable] public sealed class SupabaseSession { public string playerId, accessToken, refreshToken, provider; public int expiresIn; public bool needsNickname, adopted; }
    [Serializable] public sealed class NicknameResponse { public string name; }
    [Serializable] public sealed class AccountInfo { public string provider; public string[] providers; public bool needsNickname, identityDeletionAvailable; }
    // DELETE /v1/account. identityDeleted is false whenever the backend has no admin key, and the
    // provider identity then still exists: the UI must never call that a full deletion.
    [Serializable] public sealed class DeletionResult { public bool gameDataDeleted, identityRevoked, identityDeleted; }
    [Serializable] public sealed class ServiceProfile {
        public string id, name; public int bolts, xp, wins, matches; public string[] inventory; public EquippedItem[] equipment;
    }
    [Serializable] public sealed class EquippedItem { public string slot, cosmetic_id; }
    [Serializable] public sealed class CosmeticItem { public string id, name, slot, asset_key, rarity,unlock_metric; public int price,unlock_target; public bool available; }
    [Serializable] public sealed class CatalogResponse { public CosmeticItem[] cosmetics; }
    [Serializable] public sealed class PartySnapshot {
        public string id, code, host_id, visibility, mode, state, queue_key, created_at; public int max_players, revision,queued_slots,team_count=2;
        public int[] playlist; public RoundMapPool[] map_pools; public bool bot_fill, abilities; public PartyMember[] members; public MatchSummary match;
    }
    [Serializable] public sealed class PartyMember { public string id, name; public bool ready;public int team_id; public EquippedSlots equipment; }
    [Serializable] public sealed class EquippedSlots { public string body, paint, head, back, trail, emote; }
    [Serializable] public sealed class MatchSummary { public string id, state; }
    [Serializable] public sealed class MatchConnection { public string id, state, endpoint, server_id, ticket,visibility; public int place,reward_bolts,reward_xp; public bool finished,awarded; }
    [Serializable] public sealed class CurrentPartyResponse { public PartySnapshot party; }
    [Serializable] public sealed class RoundMapPool { public int[] maps; }
    [Serializable] public sealed class PartyOptions {
        public string mode = "knockout"; public int maxPlayers = 8,teamCount=2; public int[] playlist = { 0, 1, 3 };
        public RoundMapPool[] mapPools=Array.Empty<RoundMapPool>();
        public bool botFill = true, abilities = true;
    }
    [Serializable] public sealed class PartyEdit {
        public string mode; public int maxPlayers, revision,teamCount; public int[] playlist; public RoundMapPool[] mapPools; public bool botFill, abilities;
        public PartyEdit(PartySnapshot p, PartyOptions o) { mode=o.mode; maxPlayers=o.maxPlayers;teamCount=o.teamCount; playlist=o.playlist; mapPools=o.mapPools; botFill=o.botFill; abilities=o.abilities; revision=p.revision; }
    }
    [Serializable] public sealed class EventItem {
        public string id, title, description, starts_at, ends_at, metric, reward_cosmetic, claimed_at;
        public int target, reward_bolts, progress; public int[] playlist; public bool daily;
    }
    [Serializable] public sealed class EventsResponse { public string serverTime,day,resetsAt; public EventItem[] events; }
    [Serializable] public sealed class RotationMode { public string key,title,subtitle,mode; public int[] playlist; public int maxPlayers,teamCount; }
    [Serializable] public sealed class RotationResponse { public string serverTime,day,endsAt; public RotationMode[] modes; }
    [Serializable] public sealed class PassResponse { public string season,title,endsAt,serverTime;public int xp,level,cost;public bool premium;public PassTier[] tiers; }
    [Serializable] public sealed class PassTier { public int tier,xp,freeBolts,premiumBolts;public string cosmetic;public bool freeClaimed,premiumClaimed; }
    [Serializable] public sealed class MissionsResponse { public string serverTime;public MissionItem[] missions; }
    [Serializable] public sealed class MissionItem { public string id,key,period,title,metric,endsAt;public int target,progress,bolts,xp;public bool claimed; }
    [Serializable] public sealed class SeasonRequest { public string season;public SeasonRequest(string s){season=s;} }
    [Serializable] public sealed class PassClaimRequest { public string season,track;public int tier;public PassClaimRequest(string s,int t,string k){season=s;tier=t;track=k;} }
    [Serializable] public sealed class MissionClaimRequest { public string key;public MissionClaimRequest(string k){key=k;} }
    [Serializable] public sealed class ApiError { public string error; }
    [Serializable] public sealed class EmptyResponse { }
    [Serializable] public sealed class NameRequest { public string name; public NameRequest(string value) { name=value; } }
    [Serializable] public sealed class RefreshRequest { public string refreshToken; public RefreshRequest(string value) { refreshToken=value; } }
    [Serializable] public sealed class JoinRequest { public string code; public JoinRequest(string value) { code=value; } }
    [Serializable] public sealed class QueueRequest { public string mode; public QueueRequest(string value) { mode=value; } }
    [Serializable] public sealed class EventQueueRequest { public string mode="event",eventId; public EventQueueRequest(string value) { eventId=value; } }
    [Serializable] public sealed class TeamRequest {public string playerId;public int team,revision;public TeamRequest(string id,int t,int r){playerId=id;team=t;revision=r;}}
    [Serializable] public sealed class ReadyRequest { public bool ready; public ReadyRequest(bool value) { ready=value; } }
    [Serializable] public sealed class CosmeticRequest { public string cosmeticId; public CosmeticRequest(string value) { cosmeticId=value; } }
    [Serializable] public sealed class ClaimRequest { public string eventId; public ClaimRequest(string value) { eventId=value; } }
}
