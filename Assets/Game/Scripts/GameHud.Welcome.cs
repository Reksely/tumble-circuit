using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        // The game always talks to SupabaseAuth. Tests substitute these to script a sign-in
        // without a browser or a native sheet.
        Func<bool> authConfigured=()=>SupabaseAuth.Configured;
        Func<SupabaseProvider,bool> authAvailable=SupabaseAuth.Available;
        Func<SupabaseProvider,CancellationToken,Task<string>> authSignIn=SupabaseAuth.SignIn;
        CancellationTokenSource signIn;
        bool sessionChecked,linkOffered;
        RectTransform curtain;
        const string ExpiredSessionNote="Your saved session has expired. Sign in again to keep going.";
        const string UnconfiguredNote="Sign-in isn't set up yet on this build, so nobody is signed in.";
        const string NameRule="Use 2–20 letters, numbers, spaces, hyphens or underscores.";
        // Same rule the club applies to PATCH /v1/me and /v1/auth/nickname.
        static readonly Regex nameShape=new Regex(@"^[\p{L}\p{N} _-]{2,20}$");
        static bool ValidName(string name)=>name!=null&&nameShape.IsMatch(name.Trim());
        static string ProviderTitle(string provider)=>provider=="apple"?"Apple":provider=="google"?"Google":null;
        static string ProviderTitle(SupabaseProvider provider)=>provider==SupabaseProvider.Apple?"Apple":"Google";

        // Decides, once per launch, what stands between the player and the lobby. Throws
        // OperationCanceledException whenever it has drawn a screen of its own, so the online
        // action that asked simply stops; every caller already swallows that.
        async Task OpenSession()
        {
            if(!sessionChecked&&!curtain)SessionCurtain();
            try {
                string note=null;bool saved;
                try { saved=await service.HasStoredSession(); }
                catch(ServiceException) when(service.NeedsSessionRecovery) { saved=false;note=ExpiredSessionNote; }
                if(destroyed)throw new OperationCanceledException();
                if(!saved){WelcomeScreen(note);throw new OperationCanceledException();}
                try { await service.Restore(); }
                catch(ServiceException) when(service.NeedsSessionRecovery) { if(!destroyed)WelcomeScreen(ExpiredSessionNote);throw new OperationCanceledException(); }
                accountInfo=await service.Account();
                if(destroyed)throw new OperationCanceledException();
                if(accountInfo.needsNickname){NicknameOnboarding();throw new OperationCanceledException();}
                if(string.IsNullOrEmpty(accountInfo.provider)&&!linkOffered&&authConfigured()){linkOffered=true;LinkOfferScreen();throw new OperationCanceledException();}
            }
            finally { sessionChecked=true; if(curtain){Destroy(curtain.gameObject);curtain=null;} }
        }
        // Drawn synchronously over the lobby while the saved session is read, so a fresh install
        // never flashes the lobby before welcome. It shields input; it is not decoration.
        void SessionCurtain()
        {
            curtain=Box(page,0,0,1600,900,new Color(.09f,.22f,.45f));curtain.name="Session curtain";
            curtain.GetComponent<Image>().raycastTarget=true;
            LobbyText(curtain,"TUMBLE\nCIRCUIT",0,320,1600,190,64);
            LobbyText(curtain,"ONE MOMENT…",0,540,1600,50,24,tint:mint);
        }
        void WelcomeScreen()=>WelcomeScreen(null);
        void WelcomeScreen(string note)
        {
            signIn?.Cancel();signIn=null;
            game.FrameShowcase(true);Clear();ShowcaseSurface();servicePage=ServicePage.None;
            var card=LobbyPlate(page,400,118,800,664,lobbyBlue,"Welcome");
            LobbyText(card,"TUMBLE CIRCUIT",0,30,800,80,58);
            LobbyText(card,"WELCOME, COURIER!",0,112,800,46,31,tint:lobbyYellow);
            for(int i=0;i<3;i++)WelcomeFace(card,285+i*80,172,GameCatalog.Paints[(i*2)%GameCatalog.Paints.Length]);
            LobbyText(card,"Sign in to save your couriers, skins and bolts\nand carry them to every device.",40,256,720,70,24);
            bool ready=authConfigured();float y=346;
            if(authAvailable(SupabaseProvider.Apple)){LobbyButton(card,"CONTINUE WITH APPLE",120,y,560,84,ink,()=>BeginSignIn(SupabaseProvider.Apple,false,WelcomeScreen),30).interactable=ready;y+=100;}
            LobbyButton(card,"CONTINUE WITH GOOGLE",120,y,560,84,lobbyPurple,()=>BeginSignIn(SupabaseProvider.Google,false,WelcomeScreen),30).interactable=ready;y+=100;
            string line=!ready?UnconfiguredNote:note;
            if(!string.IsNullOrEmpty(line))LobbyText(card,line,40,y,720,60,22,tint:lobbyYellow);
            LobbyText(card,"No guest accounts. Nothing is saved until you sign in.",40,616,720,36,19,tint:mint);
        }
        // A tiny courier face in a chosen paint; purely decorative.
        void WelcomeFace(Transform parent,float x,float y,Color paint)
        {
            var face=Box(parent,x,y,70,70,paint);face.GetComponent<RoundedPanel>().Radius=35;
            foreach(int side in new[]{0,1}) {
                var eye=Box(face,21+side*23,22,8,17,ink);eye.GetComponent<RoundedPanel>().Radius=4;
                Box(face,23+side*23,23,3,6,Color.white);
                Box(face,12+side*39,43,11,6,new Color(1,.46f,.65f));
            }
        }
        void SignInProgressScreen(SupabaseProvider provider,bool cancellable)
        {
            game.FrameShowcase(true);Clear();ShowcaseSurface();servicePage=ServicePage.None;
            var card=LobbyPlate(page,400,220,800,440,lobbyBlue,"Sign-in progress");
            LobbyText(card,cancellable?"SIGNING IN WITH "+ProviderTitle(provider).ToUpperInvariant():"SETTING UP YOUR COURIER",0,60,800,70,40);
            LobbyText(card,cancellable?"Finish in the "+(provider==SupabaseProvider.Apple?"Apple sheet":"browser window")+" and come back here.":"Almost there…",40,150,720,60,24);
            if(cancellable)LobbyButton(card,"CANCEL",220,290,360,80,lobbyPurple,()=>signIn?.Cancel(),28);
        }
        // One provider attempt. Cancelling returns to the screen that started it with nothing said;
        // a failure returns there with a plain message. A guest is never created on any path.
        async void BeginSignIn(SupabaseProvider provider,bool link,Action<string> retreat)
        {
            if(serviceBusy||signIn!=null){Toast("Connecting…",2);return;}
            if(!authConfigured()){retreat(UnconfiguredNote);return;}
            if(!authAvailable(provider)){retreat(CodeMessage("PROVIDER_UNAVAILABLE",null));return;}
            if(service==null)service=NewClient();
            serviceBusy=true;serviceActionVersion++;
            signIn=new CancellationTokenSource();var token=signIn.Token;
            SignInProgressScreen(provider,true);
            try {
                // Cancel is answered at once even if the provider is slow to notice the token;
                // a token that arrives after that is dropped, never exchanged.
                var attempt=authSignIn(provider,token);var cancelled=new TaskCompletionSource<bool>();
                using(token.Register(()=>cancelled.TrySetResult(true)))await Task.WhenAny(attempt,cancelled.Task);
                if(destroyed)return;
                token.ThrowIfCancellationRequested();
                string access=await attempt;
                // Past this point the exchange is committed: no cancel button.
                SignInProgressScreen(provider,false);
                string previous=service.PlayerId;
                var session=await service.SignInWithSupabase(access,link);
                if(destroyed)return;
                game.RefreshPaint();accountInfo=null;
                if(session.needsNickname){NicknameOnboarding();return;}
                // The lobby's refresh window was claimed by the launch that ended on welcome.
                ResumeServices();Home();
                if(link)Toast(previous==service.PlayerId?"Your progress is now saved to your "+ProviderTitle(provider)+" account.":"That "+ProviderTitle(provider)+" account already had a courier, so its saved progress loaded.",6);
            }
            catch(OperationCanceledException) { if(!destroyed)retreat(null); }
            catch(Exception error) { if(!destroyed)retreat(ServiceMessage(error)); }
            finally { serviceBusy=false;signIn=null; }
        }
        // The one step between a first sign-in and the lobby. There is no back button: the club
        // will not serve a player who has not chosen a name.
        void NicknameOnboarding()=>NicknameOnboarding(null);
        void NicknameOnboarding(string note)
        {
            game.FrameShowcase(true);Clear();ShowcaseSurface();servicePage=ServicePage.None;
            var card=LobbyPlate(page,400,140,800,620,lobbyPurple,"Nickname");
            LobbyText(card,"NAME YOUR COURIER",0,34,800,80,50);
            LobbyText(card,NameRule,40,122,720,46,22,tint:mint);
            var entry=ServiceInput(card,"","COURIER NAME",120,196,560,20);
            var status=LobbyText(card,note??"",40,284,720,50,22,tint:lobbyYellow);
            LobbyButton(card,"LET’S GO!",120,356,560,90,lobbyYellow,()=>{
                string name=entry.text.Trim();
                if(!ValidName(name)){status.text=NameRule;return;}
                bool taken=false;
                ServiceAction(async()=>{
                    try { await service.SetNickname(name); }
                    // Named already, from another device or a repeated tap: keep that name and carry on.
                    catch(ServiceException error) when(error.Code=="ALREADY_ONBOARDED") { taken=true;await service.RefreshProfile(); }
                },()=>{ResumeServices();Home();Toast(taken?"Your courier is already named "+service.Profile.name+".":"Welcome, "+service.Profile.name+"!",5);},false);
            },36);
            LobbyText(card,"You can change it later from your profile.",40,470,720,40,19,tint:mint);
            LobbyButton(card,"NOT YOU? SIGN OUT",220,530,360,60,lobbyBlue,()=>SignOut(true),20);
        }
        // A restored guest is asked once per launch. Declining leaves the guest exactly as it was.
        void LinkOfferScreen()=>LinkOfferScreen(null);
        void LinkOfferScreen(string note)
        {
            game.FrameShowcase(true);Clear();ShowcaseSurface();servicePage=ServicePage.None;
            var p=service.Profile;
            var card=LobbyPlate(page,320,96,960,708,lobbyPurple,"Link offer");
            LobbyText(card,"KEEP YOUR PROGRESS",0,30,960,80,50);
            LobbyText(card,"You've been playing as a guest: "+p.bolts+" bolts, level "+(1+p.xp/250)+", "+(p.inventory?.Length??0)+" cosmetics.",50,118,860,50,24,tint:lobbyYellow);
            LobbyText(card,"Sign in and this progress moves to your account, so it follows you to every device.\nIf that account already has a courier, that courier loads instead and this guest stays behind.",50,178,860,110,22);
            float y=310;
            if(authAvailable(SupabaseProvider.Apple)){LobbyButton(card,"CONTINUE WITH APPLE",200,y,560,84,ink,()=>BeginSignIn(SupabaseProvider.Apple,true,LinkOfferScreen),30);y+=100;}
            LobbyButton(card,"CONTINUE WITH GOOGLE",200,y,560,84,lobbyBlue,()=>BeginSignIn(SupabaseProvider.Google,true,LinkOfferScreen),30);y+=100;
            if(!string.IsNullOrEmpty(note))LobbyText(card,note,50,y,860,50,22,tint:lobbyYellow);
            LobbyButton(card,"NOT NOW",200,612,560,70,new Color(.30f,.18f,.55f),()=>{ResumeServices();Home();},26);
        }
    }
}
