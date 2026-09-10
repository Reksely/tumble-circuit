using System.Threading.Tasks;
namespace TumbleCircuit.Services
{
    public sealed partial class GameServiceClient
    {
        // The batch reports precisely what it did, because a partial failure still keeps
        // whatever it already granted; the screen must not claim everything was collected.
        public async Task<ClaimSummary> ClaimReadyPass(){var r=await Send<ClaimSummary>("POST","/v1/pass/claim-ready");await RefreshProfile();return r;}
        public async Task<ClaimSummary> ClaimReadyMissions(){var r=await Send<ClaimSummary>("POST","/v1/missions/claim-ready");await RefreshProfile();return r;}
    }
}
