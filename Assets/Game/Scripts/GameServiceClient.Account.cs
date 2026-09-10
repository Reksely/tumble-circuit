using System;
using System.Threading.Tasks;
namespace TumbleCircuit.Services
{
    [Serializable] public sealed class AccountInfo { public string provider; }
    [Serializable] public sealed class AppleChallenge { public string challengeId,nonce; }
    [Serializable] sealed class AppleLoginRequest { public string challengeId,identityToken; }
    [Serializable] sealed class DeleteAccountRequest { public string confirm="DELETE"; }
    public sealed partial class GameServiceClient
    {
        public Task<AccountInfo> Account()=>Send<AccountInfo>("GET","/v1/account");
        // Deletion is irreversible, so the stored session is destroyed locally as well;
        // leaving it behind would only produce 401s against a account that no longer exists.
        public async Task DeleteAccount()
        {
            await partyOperations.WaitAsync(lifetime.Token);
            try {
                await Send<EmptyResponse>("DELETE","/v1/account",new DeleteAccountRequest());
                await authentication.WaitAsync(lifetime.Token);
                try {
                    await Task.Run(()=>storage.Delete(storageKey),lifetime.Token);
                    credentials=null;savedRefresh=null;Profile=null;Party=null;
                    stored=false;loaded=false;NeedsSessionRecovery=false;
                } finally { authentication.Release(); }
            } finally { partyOperations.Release(); }
        }
        public async Task SignInWithApple()
        {
            await partyOperations.WaitAsync(lifetime.Token);
            try {
                // Leaving an existing party prevents a late heartbeat belonging to
                // the old profile after a deliberate account switch.
                if(Party!=null&&!NeedsSessionRecovery){await Send<EmptyResponse>("DELETE","/v1/parties/"+RequireParty()+"/membership");Party=null;}
                if(!NeedsSessionRecovery)await Authenticate("Rookie");
                var challenge=await Raw<AppleChallenge>("POST","/v1/auth/apple/challenge",null,NeedsSessionRecovery?null:credentials?.accessToken);
                string token=await TumbleCircuit.AppleSignIn.Authorize(challenge.nonce);
                var session=await Raw<SessionCredentials>("POST","/v1/auth/apple",new AppleLoginRequest{challengeId=challenge.challengeId,identityToken=token},null);
                if(!Guid.TryParse(session?.playerId,out _)||string.IsNullOrEmpty(session.accessToken)||string.IsNullOrEmpty(session.refreshToken))throw new ServiceException("INVALID_SERVICE_RESPONSE",0);
                await authentication.WaitAsync(lifetime.Token);
                try {credentials=session;savedRefresh=session.refreshToken;stored=false;loaded=true;NeedsSessionRecovery=false;expires=DateTime.UtcNow.AddSeconds(Math.Max(1,session.expiresIn-30));await Persist();}
                finally{authentication.Release();}
                Profile=await Send<ServiceProfile>("GET","/v1/me");
            } finally{partyOperations.Release();}
        }
    }
}
