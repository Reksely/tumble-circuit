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
                LobbyButton(page,linked?"SIGN IN TO ANOTHER APPLE ACCOUNT":"SIGN IN WITH APPLE",360,440,880,95,Color.black,SignInApple,28);
                LobbyText(page,"An existing Apple game account loads its saved progress.",200,565,1200,60,23);
            }else LobbyText(page,"Open the game on iPhone or iPad to link your Apple account.",200,450,1200,90,28);
        }
        void SignInApple()=>ServiceAction(async()=> {
            if(service==null)service=new GameServiceClient(GameServiceClient.ConfiguredEndpoint(),new DeviceCredentials());
            await service.SignInWithApple();accountInfo=await service.Account();game.RefreshPaint();
        },Home,false);
    }
}
