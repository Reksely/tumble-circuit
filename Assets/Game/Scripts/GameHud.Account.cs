using UnityEngine;
using TumbleCircuit.Services;
namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        AccountInfo accountInfo;
        void OpenAccount()=>ServiceAction(async()=>{accountInfo=await service.Account();},AccountScreen);
        void AccountScreen()
        {
            PartyHeader("YOUR ACCOUNT",Settings);servicePage=ServicePage.None;
            bool linked=accountInfo?.provider=="apple";
            LobbyText(page,linked?"SAVED WITH APPLE":"SAVE YOUR PROGRESS",180,190,1240,80,43);
            LobbyText(page,linked?"Your skins and rewards are linked to your Apple account.":"Link this guest to Apple to keep your skins and rewards.",180,300,1240,70,27);
            if(AppleSignIn.Supported) {
                LobbyButton(page,linked?"SIGN IN TO ANOTHER APPLE ACCOUNT":"SIGN IN WITH APPLE",360,440,880,95,Color.black,BeginAppleSignIn,28);
                LobbyText(page,"An existing Apple game account loads its saved progress.",200,565,1200,60,23);
            }else LobbyText(page,"Open the game on iPhone or iPad to link your Apple account.",200,450,1200,90,28);
            LobbyButton(page,"DELETE ACCOUNT",360,700,880,84,lobbyPurple,DeleteAccountScreen,26);
        }
        // Offering Sign in with Apple obliges us to offer deletion in the app as well.
        // Two deliberate taps, and the copy states plainly what does not come back.
        void DeleteAccountScreen()
        {
            PartyHeader("DELETE YOUR ACCOUNT?",AccountScreen);servicePage=ServicePage.None;
            bool linked=accountInfo?.provider=="apple";
            LobbyText(page,"This erases your couriers, skins, bolts, pass progress and clan membership. It cannot be undone.",180,300,1240,140,30);
            LobbyText(page,linked?"Signing in with Apple afterwards starts a brand new account.":"You are playing as a guest, so nothing can be restored afterwards.",180,455,1240,90,26);
            LobbyButton(page,"KEEP MY ACCOUNT",245,620,520,87,lobbyBlue,AccountScreen,29);
            LobbyButton(page,"DELETE FOREVER",835,620,520,87,lobbyPurple,ConfirmDeleteAccount,29);
        }
        void ConfirmDeleteAccount()=>ServiceAction(async()=> {
            await service.DeleteAccount();accountInfo=null;
        },Home,false);
        // Signing into an Apple account that already has a profile loads that profile and
        // leaves this guest's progress behind. Silently discarding earned skins and bolts is
        // not acceptable, so a guest with anything to lose is asked first.
        void BeginAppleSignIn()
        {
            var profile=game.Profile;
            bool linked=accountInfo?.provider=="apple";
            bool worthKeeping=!linked&&profile!=null&&(profile.bolts>0||profile.experience>0||profile.matches>0);
            if(!worthKeeping){SignInApple();return;}
            PartyHeader("SIGN IN WITH APPLE?",AccountScreen);servicePage=ServicePage.None;
            LobbyText(page,"If that Apple account already has a courier, its saved progress loads instead and this guest's "+
                profile.bolts+" bolts and level "+(1+profile.experience/250)+" stay behind.",180,290,1240,150,29);
            LobbyText(page,"If the Apple account is new, this guest's progress is kept and linked to it.",180,455,1240,80,26);
            LobbyButton(page,"NOT NOW",245,620,520,87,lobbyBlue,AccountScreen,29);
            LobbyButton(page,"CONTINUE",835,620,520,87,lobbyYellow,SignInApple,29);
        }
        void SignInApple()=>ServiceAction(async()=> {
            if(service==null)service=new GameServiceClient(GameServiceClient.ConfiguredEndpoint(),new DeviceCredentials());
            await service.SignInWithApple();accountInfo=await service.Account();game.RefreshPaint();
        },Home,false);
    }
}
