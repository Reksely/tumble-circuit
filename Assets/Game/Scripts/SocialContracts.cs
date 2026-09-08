using System;
namespace TumbleCircuit.Services
{
    [Serializable] public sealed class SocialPlayer
    {
        public string id,name,relationship,presence;
        public int xp,wins;
        public EquippedSlots equipment;
    }
    [Serializable] public sealed class PartyInvitation
    {
        public string id,lobby_id,expires_at,sender_id,sender_name,mode;
        public int players,max_players;
    }
    [Serializable] public sealed class SocialSnapshot
    {
        public string friend_code;
        public int limit;
        public SocialPlayer[] friends,incoming,outgoing,blocked;
        public PartyInvitation[] invites;
        public int Notifications => (incoming?.Length??0)+(invites?.Length??0);
    }
    [Serializable] public sealed class SocialSearch { public SocialPlayer[] players; }
    [Serializable] public sealed class InviteFriendRequest
    {
        public string playerId,lobbyId;
        public InviteFriendRequest(string player,string lobby) {playerId=player;lobbyId=lobby;}
    }
}
