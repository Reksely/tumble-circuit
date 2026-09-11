using System;
using System.Threading.Tasks;
namespace TumbleCircuit.Services
{
    [Serializable] sealed class DeleteAccountRequest { public string confirm="DELETE"; }
    [Serializable] sealed class SupabaseExchangeRequest { public string accessToken; public bool link; }
    public sealed partial class GameServiceClient
    {
        public Task<AccountInfo> Account()=>Send<AccountInfo>("GET","/v1/account");
        // The Supabase access token is spent here, once, and never written anywhere. 'link' sends the
        // current game bearer so the backend can attach this guest's player to the new identity; the
        // backend only honours it with a valid bearer, so the token is refreshed first.
        public async Task<SupabaseSession> SignInWithSupabase(string supabaseAccessToken,bool link)
        {
            if(string.IsNullOrEmpty(supabaseAccessToken))throw new ServiceException("SUPABASE_AUTH_FAILED",0);
            await partyOperations.WaitAsync(lifetime.Token);
            try {
                string bearer=null;
                if(link){await Authenticate();bearer=credentials.accessToken;await LeavePartyQuietly();}
                var session=await Raw<SupabaseSession>("POST","/v1/auth/supabase",new SupabaseExchangeRequest{accessToken=supabaseAccessToken,link=link},bearer);
                await Adopt(new SessionCredentials{playerId=session.playerId,accessToken=session.accessToken,refreshToken=session.refreshToken,expiresIn=session.expiresIn});
                Profile=await Send<ServiceProfile>("GET","/v1/me");
                return session;
            } finally{partyOperations.Release();}
        }
        public async Task SetNickname(string name)
        {
            await Send<NicknameResponse>("POST","/v1/auth/nickname",new NameRequest(name));
            await RefreshProfile();
        }
        // Sign-out is honoured on the device even when the club cannot be reached: the player asked
        // to leave, and the server session expires by itself. Returns whether the club revoked it.
        public async Task<bool> Logout()
        {
            await partyOperations.WaitAsync(lifetime.Token);
            try {
                bool revoked=false;
                if(SignedIn||!string.IsNullOrEmpty(savedRefresh)) {
                    await LeavePartyQuietly();
                    try { await Send<EmptyResponse>("POST","/v1/auth/logout"); revoked=true; } catch(ServiceException) { }
                }
                await Forget(); return revoked;
            } finally{partyOperations.Release();}
        }
        // Deletion is irreversible, so the stored session is destroyed locally as well;
        // leaving it behind would only produce 401s against an account that no longer exists.
        public async Task<DeletionResult> DeleteAccount()
        {
            await partyOperations.WaitAsync(lifetime.Token);
            try {
                var result=await Send<DeletionResult>("DELETE","/v1/account",new DeleteAccountRequest());
                await Forget(); return result;
            } finally{partyOperations.Release();}
        }
        // A late heartbeat from the old profile must not follow a deliberate account change.
        async Task LeavePartyQuietly()
        {
            if(Party==null)return;
            try { await Send<EmptyResponse>("DELETE","/v1/parties/"+Party.id+"/membership"); } catch(ServiceException) { }
            Party=null;
        }
    }
}
