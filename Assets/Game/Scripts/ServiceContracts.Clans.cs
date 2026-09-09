using System;
namespace TumbleCircuit.Services
{
    [Serializable] public sealed class ClanSummary { public string id,code,name;public int emblem,members; }
    [Serializable] public sealed class ClanDirectory { public ClanSummary[] clans; }
    [Serializable] public sealed class ClanMember { public string id,name;public int xp,wins;public bool online;public EquippedSlots equipment; }
    [Serializable] public sealed class ClanParty { public string id,code;public int players,max_players; }
    [Serializable] public sealed class ClanInfo { public string id,code,name,leader_id;public int emblem,limit;public ClanMember[] members;public ClanParty party; }
    [Serializable] public sealed class ClanResponse { public ClanInfo clan; }
    [Serializable] sealed class CreateClanRequest { public string name;public int emblem; }
    [Serializable] sealed class ShareClanPartyRequest { public string lobbyId; }
}
