using System;
using System.Threading.Tasks;
namespace TumbleCircuit.Services
{
    public sealed partial class GameServiceClient
    {
        public Task<SocialSnapshot> Social()=>Send<SocialSnapshot>("GET","/v1/social");
        public Task<EmptyResponse> SocialPresence()=>Send<EmptyResponse>("POST","/v1/social/presence");
        public Task<SocialSearch> SearchFriends(string query)=>Send<SocialSearch>("GET","/v1/social/search?q="+Uri.EscapeDataString(query.Trim()));
        public Task<EmptyResponse> RequestFriend(string player)=>Send<EmptyResponse>("POST","/v1/social/requests/"+Uri.EscapeDataString(player));
        public Task<EmptyResponse> AcceptFriend(string player)=>Send<EmptyResponse>("POST","/v1/social/requests/"+Uri.EscapeDataString(player)+"/accept");
        public Task<EmptyResponse> RemoveFriend(string player)=>Send<EmptyResponse>("DELETE","/v1/social/friends/"+Uri.EscapeDataString(player));
        public Task<EmptyResponse> BlockPlayer(string player)=>Send<EmptyResponse>("POST","/v1/social/blocks/"+Uri.EscapeDataString(player));
        public Task<EmptyResponse> UnblockPlayer(string player)=>Send<EmptyResponse>("DELETE","/v1/social/blocks/"+Uri.EscapeDataString(player));
        public Task<EmptyResponse> InviteFriend(string player)=>PartyOperation(()=>Send<EmptyResponse>("POST","/v1/social/invites",new InviteFriendRequest(player,RequireParty())));
        public Task<PartySnapshot> AcceptInvitation(string id)=>PartyOperation(async()=>Party=await Send<PartySnapshot>("POST","/v1/social/invites/"+Uri.EscapeDataString(id)+"/accept"));
        public Task<EmptyResponse> DeclineInvitation(string id)=>Send<EmptyResponse>("DELETE","/v1/social/invites/"+Uri.EscapeDataString(id));
    }
}
