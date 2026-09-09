using System.Threading.Tasks;
namespace TumbleCircuit.Services
{
    public sealed partial class GameServiceClient
    {
        public async Task ClaimReadyPass(){await Send<EmptyResponse>("POST","/v1/pass/claim-ready");await RefreshProfile();}
        public async Task ClaimReadyMissions(){await Send<EmptyResponse>("POST","/v1/missions/claim-ready");await RefreshProfile();}
    }
}
