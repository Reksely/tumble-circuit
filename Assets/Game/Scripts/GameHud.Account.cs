using System;
using UnityEngine;
using TumbleCircuit.Services;
namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        AccountInfo accountInfo;
        DeletionResult deletion;
        void OpenAccount()=>ServiceAction(async()=>{accountInfo=await service.Account();},AccountScreen);
        void AccountScreen()
        {
            PartyHeader("YOUR ACCOUNT",Settings);servicePage=ServicePage.None;
            string provider=ProviderTitle(accountInfo?.provider);
            if(provider!=null) {
                LobbyText(page,"SIGNED IN WITH "+provider.ToUpperInvariant(),180,150,1240,80,43);
                LobbyText(page,"Your couriers, skins and bolts are saved to your "+provider+" account.",180,245,1240,60,26);
                LobbyButton(page,"SIGN OUT",245,380,520,87,lobbyBlue,()=>SignOut(false),29);
                LobbyButton(page,"SWITCH ACCOUNT",835,380,520,87,lobbyPurple,()=>SignOut(true),29);
                LobbyText(page,"Switching signs you out here. Each account keeps its own saved progress.",200,485,1200,50,22);
                LobbyButton(page,"DELETE ACCOUNT",360,700,880,84,lobbyPurple,DeleteAccountScreen,26);
                return;
            }
            var p=service.Profile;
            LobbyText(page,"SAVE YOUR PROGRESS",180,150,1240,80,43);
            LobbyText(page,"You're playing as a guest. Sign in to move this guest's progress to an account and keep it on every device.",180,240,1240,80,25);
            LobbyText(page,"If that account already has a courier, its saved progress loads instead and this guest's "+p.bolts+" bolts and level "+(1+p.xp/250)+" stay behind.",180,335,1240,80,22,tint:lobbyYellow);
            bool ready=authConfigured();float y=440;
            Action<string> retreat=note=>{AccountScreen();if(!string.IsNullOrEmpty(note))Toast(note,6);};
            if(authAvailable(SupabaseProvider.Apple)){LobbyButton(page,"CONTINUE WITH APPLE",245,y,520,84,ink,()=>BeginSignIn(SupabaseProvider.Apple,true,retreat),28).interactable=ready;}
            LobbyButton(page,"CONTINUE WITH GOOGLE",835,y,520,84,lobbyBlue,()=>BeginSignIn(SupabaseProvider.Google,true,retreat),28).interactable=ready;
            if(!ready)LobbyText(page,UnconfiguredNote,200,540,1200,50,22,tint:lobbyYellow);
            LobbyButton(page,"DELETE GUEST DATA",360,700,880,84,lobbyPurple,DeleteAccountScreen,26);
        }
        // Signing out is honest about what it could reach; the device is signed out either way.
        void SignOut(bool switching)=>ServiceAction(async()=>{
            bool revoked=await service.Logout();
            welcomeAfterSignOut=switching?"Signed out. Choose the account to continue with.":revoked?"You're signed out.":"Signed out on this device. The club couldn't be reached, so that session ends on its own.";
        },()=>{accountInfo=null;linkOffered=false;WelcomeScreen(welcomeAfterSignOut);},false);
        string welcomeAfterSignOut;
        // Offering third-party sign-in obliges us to offer deletion in the app as well.
        // Two deliberate taps, and the copy states plainly what does and does not come back.
        void DeleteAccountScreen()
        {
            PartyHeader("DELETE YOUR ACCOUNT?",AccountScreen);servicePage=ServicePage.None;
            string provider=ProviderTitle(accountInfo?.provider);
            LobbyText(page,"This erases your couriers, skins, bolts, pass progress and clan membership. It cannot be undone.",180,290,1240,140,30);
            string identity=provider==null?"You are playing as a guest, so nothing can be restored afterwards.":
                accountInfo.identityDeletionAvailable?"Your "+provider+" sign-in identity is removed with it. Signing in again later starts a brand new courier.":
                "Only your game data is removed here. Your "+provider+" sign-in identity stays with "+provider+", and signing in again later starts a brand new courier.";
            LobbyText(page,identity,180,445,1240,110,25);
            LobbyButton(page,"KEEP MY ACCOUNT",245,620,520,87,lobbyBlue,AccountScreen,29);
            LobbyButton(page,"DELETE FOREVER",835,620,520,87,lobbyPurple,ConfirmDeleteAccount,29);
        }
        void ConfirmDeleteAccount()=>ServiceAction(async()=>{deletion=await service.DeleteAccount();},DeletionResultScreen,false);
        // Reports exactly what the club did. "Account deleted" is only ever said when the
        // sign-in identity is gone too; otherwise the identity still exists and the copy says so.
        void DeletionResultScreen()
        {
            game.FrameShowcase(true);Clear();ShowcaseSurface();servicePage=ServicePage.None;
            var r=deletion??new DeletionResult();string provider=ProviderTitle(accountInfo?.provider);
            var card=LobbyPlate(page,320,140,960,620,lobbyPurple,"Deletion result");
            LobbyText(card,r.identityDeleted?"ACCOUNT DELETED":"GAME DATA DELETED",0,34,960,80,50);
            LobbyText(card,r.gameDataDeleted?"Your couriers, skins, bolts and progress are gone.":"The club did not confirm that your game data was removed. Please contact support.",50,130,860,60,26,tint:lobbyYellow);
            string identity=r.identityDeleted?"Your "+(provider??"sign-in")+" identity was deleted as well. Nothing of this account remains.":
                provider==null?"This was a guest, so there was no sign-in identity to remove.":
                "Your "+provider+" sign-in identity still exists"+(r.identityRevoked?" and has been signed out everywhere":"")+". Only your game data was removed. Signing in with "+provider+" again starts a brand new courier.";
            LobbyText(card,identity,50,210,860,150,24);
            LobbyButton(card,"CONTINUE",200,470,560,84,lobbyBlue,()=>{accountInfo=null;deletion=null;linkOffered=false;WelcomeScreen();},30);
        }
    }
}
