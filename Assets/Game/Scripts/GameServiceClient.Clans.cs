using System;
using System.Threading.Tasks;
namespace TumbleCircuit.Services
{
    public sealed partial class GameServiceClient
    {
        public Task<ClanResponse> Clan()=>Send<ClanResponse>("GET","/v1/clan");
        public Task<ClanDirectory> FindClans(string query="")=>Send<ClanDirectory>("GET","/v1/clans?q="+Uri.EscapeDataString(query));
        public Task<ClanResponse> CreateClan(string name,int emblem)=>Send<ClanResponse>("POST","/v1/clans",new CreateClanRequest{name=name,emblem=emblem});
        public Task<ClanResponse> JoinClan(string code)=>Send<ClanResponse>("POST","/v1/clans/join",new JoinRequest(code));
        public Task LeaveClan()=>Send<EmptyResponse>("DELETE","/v1/clan/membership");
        public Task<ClanResponse> RemoveClanMember(string id)=>Send<ClanResponse>("DELETE","/v1/clan/members/"+Uri.EscapeDataString(id));
        public Task<ClanResponse> TransferClan(string id)=>Send<ClanResponse>("POST","/v1/clan/leader/"+Uri.EscapeDataString(id));
        public Task<ClanResponse> ShareClanParty(string id)=>Send<ClanResponse>("POST","/v1/clan/party",new ShareClanPartyRequest{lobbyId=id});
    }
}
