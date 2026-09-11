using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    // The welcome gate, exercised against a scripted club and scripted providers. Nothing here
    // reaches a network, a browser or a native sheet; every request the client makes is recorded
    // so the tests can prove what was never sent.
    public sealed class WelcomeFlowTests
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly string PlayerId=Guid.NewGuid().ToString();
        const string SupabaseToken="supabase-access-token-that-must-never-be-stored";
        static string Token(char c)=>new string(c,48);
        static SessionCredentials Session()=>new SessionCredentials{playerId=PlayerId,accessToken=Token('a'),refreshToken=Token('r'),expiresIn=900};
        static ServiceProfile Profile(string name)=>new ServiceProfile{id=PlayerId,name=name,bolts=120,xp=300,inventory=new[]{"body_cloud"},equipment=new EquippedItem[0]};
        static string SavedGuest()=>JsonUtility.ToJson(new RefreshCredentials{playerId=PlayerId,refreshToken=Token('r')});

        sealed class MemoryStore : ICredentialStore
        {
            public string InitialValue;
            public readonly Dictionary<string,string> Values=new Dictionary<string,string>();
            public string Read(string key)=>Values.TryGetValue(key,out var value)?value:InitialValue;
            public void Write(string key,string value){Values[key]=value;}
            public void Delete(string key){Values.Remove(key);InitialValue=null;}
        }
        sealed class FakeClub
        {
            public readonly List<string> Requests=new List<string>(),Bearers=new List<string>(),Bodies=new List<string>();
            public readonly Dictionary<string,Func<string,object>> Routes=new Dictionary<string,Func<string,object>>();
            public Task<ServiceReply> Send(string method,string path,string body,string bearer)
            {
                string key=method+" "+path;Requests.Add(key);Bearers.Add(bearer);Bodies.Add(body);
                if(!Routes.TryGetValue(key,out var route))return Task.FromResult(new ServiceReply{Status=404,Body="{\"error\":\"NOT_FOUND\"}"});
                var result=route(body);
                return Task.FromResult(result as ServiceReply??new ServiceReply{Status=200,Body=JsonUtility.ToJson(result)});
            }
            public static ServiceReply Fault(long status,string code)=>new ServiceReply{Status=status,Body="{\"error\":\""+code+"\"}"};
            public bool Sent(string request)=>Requests.Contains(request);
            public bool TouchedGuestRoute=>Requests.Any(r=>r.Contains("/v1/auth/guest"));
        }
        static object Get(GameHud hud,string name)=>typeof(GameHud).GetField(name,Flags).GetValue(hud);
        static void Set(GameHud hud,string name,object value)=>typeof(GameHud).GetField(name,Flags).SetValue(hud,value);
        static object Call(GameHud hud,string name)=>typeof(GameHud).GetMethod(name,Flags,null,Type.EmptyTypes,null).Invoke(hud,null);
        static Button Button(string name)=>UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.name==name);
        static bool AnyText(Func<string,bool> match)=>UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>match(t.text));
        static bool LobbyShown()=>Button("PLAY")!=null;
        static bool WelcomeShown()=>GameObject.Find("Welcome")!=null&&Button("CONTINUE WITH GOOGLE")!=null;
        static Task boot;
        // What a real launch does: Home() refreshes the lobby, and that refresh calls ConnectService,
        // the single gate between the player and the club.
        static IEnumerator Boot(GameHud hud)
        {
            boot=(Task)Call(hud,"ConnectService");
            for(int frames=0;!boot.IsCompleted&&frames<600;frames++)yield return null;
            Assert.IsTrue(boot.IsCompleted,"ConnectService did not finish.");
            yield return Settle(hud);
        }
        static IEnumerator Settle(GameHud hud)
        {
            int frames=0;
            do yield return null; while(((bool)Get(hud,"serviceBusy")||Get(hud,"signIn")!=null)&&frames++<600);
            yield return null;
        }
        // Installs the scripted club and providers on the live HUD, and puts everything back after.
        sealed class Rig : IDisposable
        {
            public MatchDirector Game;public GameHud Hud;public GameServiceClient Client;
            public readonly MemoryStore Store=new MemoryStore();public readonly FakeClub Club=new FakeClub();
            static readonly string[] Seams={"service","authConfigured","authAvailable","authSignIn","accountInfo","deletion","sessionChecked","linkOffered"};
            readonly Dictionary<string,object> previous=new Dictionary<string,object>();
            public IEnumerator Start()
            {
                Game=MatchDirector.Instance;if(!Game)Game=new GameObject("Welcome flow game").AddComponent<MatchDirector>();
                yield return null;Game.GoHome();yield return null;Hud=Game.Hud;while(Hud.IsLobbyLoading)yield return null;
                foreach(var seam in Seams)previous[seam]=Get(Hud,seam);
                Client=new GameServiceClient("https://welcome-flow.invalid",Store){Transport=Club.Send};
                Set(Hud,"service",Client);
                Set(Hud,"authConfigured",(Func<bool>)(()=>true));
                Set(Hud,"authAvailable",(Func<SupabaseProvider,bool>)(p=>p==SupabaseProvider.Google));
                Set(Hud,"authSignIn",(Func<SupabaseProvider,CancellationToken,Task<string>>)((p,ct)=>Task.FromException<string>(new SupabaseAuthException("PROVIDER_ERROR"))));
                Set(Hud,"accountInfo",null);Set(Hud,"deletion",null);Set(Hud,"sessionChecked",false);Set(Hud,"linkOffered",false);Set(Hud,"serviceBusy",false);
                // A neutral page underneath: the lobby's own refresh would read the store before the
                // test has scripted it, and would hide whether Boot itself drew anything.
                Hud.Settings();yield return null;
            }
            public void SignInReturns(string token)=>Set(Hud,"authSignIn",(Func<SupabaseProvider,CancellationToken,Task<string>>)((p,ct)=>Task.FromResult(token)));
            public void RestorableAccount(string provider,bool needsNickname=false)
            {
                Store.InitialValue=SavedGuest();
                Club.Routes["POST /v1/auth/refresh"]=_=>Session();
                Club.Routes["GET /v1/me"]=_=>Profile("Pip");
                Club.Routes["GET /v1/account"]=_=>new AccountInfo{provider=provider,providers=string.IsNullOrEmpty(provider)?new string[0]:new[]{provider},needsNickname=needsNickname,identityDeletionAvailable=false};
            }
            public void Dispose()
            {
                foreach(var seam in Seams)Set(Hud,seam,previous[seam]);
                Set(Hud,"serviceBusy",false);Client.Dispose();Game.GoHome();
            }
        }

        [UnityTest] public IEnumerator BootingWithoutASessionShowsWelcomeAndNeverCreatesAGuest()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                yield return Boot(rig.Hud);yield return null;
                Assert.IsFalse(rig.Club.TouchedGuestRoute,"Startup must never call /v1/auth/guest.");
                Assert.IsEmpty(rig.Club.Requests,"Without a saved session startup must not talk to the club at all.");
                Assert.IsFalse(rig.Client.SignedIn);Assert.IsNull(rig.Client.PlayerId);Assert.IsNull(rig.Client.Profile);
                Assert.IsEmpty(rig.Store.Values,"Nothing may be persisted before the player signs in.");
                Assert.IsTrue(WelcomeShown(),"Welcome must be the first screen without a session.");
                Assert.IsFalse(LobbyShown(),"The lobby must stay behind welcome.");
                Assert.IsTrue(Button("CONTINUE WITH GOOGLE").interactable);
                Assert.IsNull(Button("CONTINUE WITH APPLE"),"Apple is absent, not disabled, where the provider is unavailable.");
                Assert.IsNull(GameObject.Find("Session curtain"),"The curtain is removed once the session is known.");
            }
        }

        [UnityTest] public IEnumerator ARestorableAccountSessionSkipsWelcome()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                rig.RestorableAccount("google");
                yield return Boot(rig.Hud);yield return null;
                Assert.AreEqual(TaskStatus.RanToCompletion,boot.Status,"A valid saved session must connect without interruption.");
                Assert.IsTrue(rig.Club.Sent("POST /v1/auth/refresh"));Assert.IsFalse(rig.Club.TouchedGuestRoute);
                Assert.IsTrue(rig.Client.SignedIn);Assert.AreEqual(PlayerId,rig.Client.PlayerId);Assert.AreEqual("Pip",rig.Client.Profile.name);
                Assert.IsFalse(WelcomeShown(),"A restorable session never shows welcome.");
                rig.Hud.Home();yield return null;Assert.IsTrue(LobbyShown());
            }
        }

        [UnityTest] public IEnumerator ARejectedSavedSessionReturnsToWelcomeWithoutAGuest()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                rig.Store.InitialValue=SavedGuest();
                rig.Club.Routes["POST /v1/auth/refresh"]=_=>FakeClub.Fault(401,"SESSION_EXPIRED");
                yield return Boot(rig.Hud);yield return null;
                Assert.IsFalse(rig.Client.SignedIn);Assert.IsTrue(rig.Client.NeedsSessionRecovery);
                Assert.IsFalse(rig.Club.TouchedGuestRoute,"An expired session must not be replaced by a guest.");
                Assert.IsTrue(WelcomeShown());Assert.IsTrue(AnyText(t=>t.Contains("expired")));
                Assert.IsTrue(Button("CONTINUE WITH GOOGLE").interactable,"The player can sign in again straight away.");
            }
        }

        [UnityTest] public IEnumerator AppleIsOfferedOnlyWhereAvailableAndNothingSignsInUnconfigured()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                Set(rig.Hud,"authAvailable",(Func<SupabaseProvider,bool>)(p=>p==SupabaseProvider.Google));
                Call(rig.Hud,"WelcomeScreen");yield return null;
                Assert.IsNull(Button("CONTINUE WITH APPLE"));Assert.IsNotNull(Button("CONTINUE WITH GOOGLE"));
                Set(rig.Hud,"authAvailable",(Func<SupabaseProvider,bool>)(p=>true));
                Call(rig.Hud,"WelcomeScreen");yield return null;
                Assert.IsNotNull(Button("CONTINUE WITH APPLE"));Assert.IsTrue(Button("CONTINUE WITH APPLE").interactable);
                // No Supabase project yet: the buttons are visible but dead, and say why.
                Set(rig.Hud,"authConfigured",(Func<bool>)(()=>false));rig.SignInReturns(SupabaseToken);
                Call(rig.Hud,"WelcomeScreen");yield return null;
                Assert.IsFalse(Button("CONTINUE WITH APPLE").interactable);Assert.IsFalse(Button("CONTINUE WITH GOOGLE").interactable);
                Assert.IsTrue(AnyText(t=>t.Contains("isn't set up yet")));
                Button("CONTINUE WITH GOOGLE").onClick.Invoke();yield return Settle(rig.Hud);
                Assert.IsEmpty(rig.Club.Requests);Assert.IsFalse(rig.Client.SignedIn);Assert.IsTrue(WelcomeShown());
            }
        }

        [UnityTest] public IEnumerator CancellingTheProviderReturnsToWelcomeWithLiveButtonsAndNoSession()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                // A provider that only ever answers when the attempt is cancelled, like a browser nobody comes back from.
                Set(rig.Hud,"authSignIn",(Func<SupabaseProvider,CancellationToken,Task<string>>)((p,ct)=>{
                    var pending=new TaskCompletionSource<string>();ct.Register(()=>pending.TrySetCanceled(ct));return pending.Task;}));
                Call(rig.Hud,"WelcomeScreen");yield return null;
                Button("CONTINUE WITH GOOGLE").onClick.Invoke();yield return null;
                Assert.IsNotNull(Button("CANCEL"));Assert.IsFalse(WelcomeShown());
                Button("CANCEL").onClick.Invoke();yield return Settle(rig.Hud);
                Assert.IsTrue(WelcomeShown(),"Cancelling returns to welcome.");
                Assert.IsTrue(Button("CONTINUE WITH GOOGLE").interactable);
                Assert.IsFalse((bool)Get(rig.Hud,"serviceBusy"));Assert.IsNull(Get(rig.Hud,"signIn"));
                Assert.IsFalse(rig.Client.SignedIn);Assert.IsEmpty(rig.Club.Requests);Assert.IsEmpty(rig.Store.Values);
                Assert.IsFalse(AnyText(t=>t.Contains("try again")),"Cancelling is not an error and gets no error message.");
                // A provider failure, by contrast, is explained in plain words on the same screen.
                Set(rig.Hud,"authSignIn",(Func<SupabaseProvider,CancellationToken,Task<string>>)((p,ct)=>Task.FromException<string>(new SupabaseAuthException("SIGN_IN_TIMEOUT"))));
                Button("CONTINUE WITH GOOGLE").onClick.Invoke();yield return Settle(rig.Hud);
                Assert.IsTrue(WelcomeShown());Assert.IsTrue(AnyText(t=>t.Contains("timed out")));
                Assert.IsTrue(Button("CONTINUE WITH GOOGLE").interactable);Assert.IsFalse(rig.Client.SignedIn);Assert.IsEmpty(rig.Club.Requests);
            }
        }

        [UnityTest] public IEnumerator AFirstSignInGoesThroughTheNicknameStepBeforeTheLobby()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                rig.SignInReturns(SupabaseToken);
                rig.Club.Routes["POST /v1/auth/supabase"]=_=>new SupabaseSession{playerId=PlayerId,accessToken=Token('a'),refreshToken=Token('r'),expiresIn=900,provider="google",needsNickname=true};
                rig.Club.Routes["GET /v1/me"]=_=>Profile("Courier");
                Call(rig.Hud,"WelcomeScreen");yield return null;
                Button("CONTINUE WITH GOOGLE").onClick.Invoke();yield return Settle(rig.Hud);
                int exchange=rig.Club.Requests.IndexOf("POST /v1/auth/supabase");
                Assert.GreaterOrEqual(exchange,0,"The Supabase token is exchanged for a game session.");
                Assert.IsTrue(rig.Club.Bodies[exchange].Contains(SupabaseToken));
                Assert.IsNull(rig.Club.Bearers[exchange],"A fresh sign-in carries no game bearer, so nothing can be linked by accident.");
                Assert.IsFalse(rig.Club.TouchedGuestRoute);
                Assert.IsTrue(rig.Client.SignedIn);Assert.AreEqual(PlayerId,rig.Client.PlayerId);
                Assert.IsTrue(rig.Store.Values.Values.Any(v=>v.Contains(Token('r'))),"The game refresh token is what gets stored.");
                Assert.IsFalse(rig.Store.Values.Values.Any(v=>v.Contains(SupabaseToken)),"The Supabase token must never be persisted.");
                Assert.IsNotNull(Button("LET’S GO!"),"needsNickname routes to the nickname step.");Assert.IsFalse(LobbyShown());
                // Client-side validation stops a bad name before it is sent.
                var entry=UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single();
                entry.text="!";Button("LET’S GO!").onClick.Invoke();yield return Settle(rig.Hud);
                Assert.IsFalse(rig.Club.Sent("POST /v1/auth/nickname"));Assert.IsNotNull(Button("LET’S GO!"));
                rig.Club.Routes["POST /v1/auth/nickname"]=_=>new NicknameResponse{name="Pip"};
                rig.Club.Routes["GET /v1/me"]=_=>Profile("Pip");
                entry.text=" Pip ";Button("LET’S GO!").onClick.Invoke();yield return Settle(rig.Hud);
                int named=rig.Club.Requests.IndexOf("POST /v1/auth/nickname");
                Assert.GreaterOrEqual(named,0);Assert.IsTrue(rig.Club.Bodies[named].Contains("\"name\":\"Pip\""),"The name is trimmed before it is sent.");
                Assert.IsTrue(LobbyShown(),"After the nickname step the lobby opens.");Assert.AreEqual("Pip",rig.Client.Profile.name);
            }
        }

        [UnityTest] public IEnumerator ARestoredSessionStillWaitingForANameIsNotStuckWhenAlreadyOnboarded()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                rig.RestorableAccount("google",needsNickname:true);
                yield return Boot(rig.Hud);yield return null;
                Assert.IsNotNull(Button("LET’S GO!"),"A restored player who never chose a name lands on the nickname step.");
                Assert.IsFalse(LobbyShown());
                // Another device named the courier first: the club says so, and the player carries on with that name.
                rig.Club.Routes["POST /v1/auth/nickname"]=_=>FakeClub.Fault(409,"ALREADY_ONBOARDED");
                UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single().text="Pip";
                Button("LET’S GO!").onClick.Invoke();yield return Settle(rig.Hud);
                Assert.IsTrue(rig.Club.Sent("POST /v1/auth/nickname"));Assert.IsTrue(LobbyShown());Assert.IsTrue(rig.Client.SignedIn);
            }
        }

        [UnityTest] public IEnumerator ASavedGuestIsOfferedALinkAndDecliningLeavesItUntouched()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                rig.RestorableAccount("");
                yield return Boot(rig.Hud);yield return null;
                Assert.IsNotNull(GameObject.Find("Link offer"),"A restored guest is offered a link.");
                Assert.IsTrue(AnyText(t=>t.Contains("progress moves to your account")));
                Assert.IsNotNull(Button("NOT NOW"));Assert.IsFalse(LobbyShown());
                Button("NOT NOW").onClick.Invoke();yield return Settle(rig.Hud);
                Assert.IsTrue(LobbyShown());Assert.AreEqual(PlayerId,rig.Client.PlayerId);
                Assert.IsFalse(rig.Club.Sent("POST /v1/auth/supabase"),"Declining sends nothing.");
                // Linking later from the account screen sends the guest's bearer with the link flag.
                rig.SignInReturns(SupabaseToken);
                rig.Club.Routes["POST /v1/auth/supabase"]=_=>new SupabaseSession{playerId=PlayerId,accessToken=Token('b'),refreshToken=Token('s'),expiresIn=900,provider="google",needsNickname=false};
                Call(rig.Hud,"AccountScreen");yield return null;
                Assert.IsNotNull(Button("CONTINUE WITH GOOGLE"));
                Button("CONTINUE WITH GOOGLE").onClick.Invoke();yield return Settle(rig.Hud);
                int exchange=rig.Club.Requests.IndexOf("POST /v1/auth/supabase");
                Assert.GreaterOrEqual(exchange,0);
                Assert.AreEqual(Token('a'),rig.Club.Bearers[exchange],"Linking presents the guest's game bearer.");
                Assert.IsTrue(rig.Club.Bodies[exchange].Contains("\"link\":true"));
                Assert.AreEqual(PlayerId,rig.Client.PlayerId);Assert.IsTrue(LobbyShown());
                Assert.IsTrue(rig.Store.Values.Values.Any(v=>v.Contains(Token('s'))));
                Assert.IsFalse(rig.Store.Values.Values.Any(v=>v.Contains(SupabaseToken)));
            }
        }

        [UnityTest] public IEnumerator DeletionThatLeavesTheIdentityBehindSaysSo()
        {
            var rig=new Rig();yield return rig.Start();
            using(rig)
            {
                rig.RestorableAccount("google");
                rig.Club.Routes["DELETE /v1/account"]=_=>new DeletionResult{gameDataDeleted=true,identityRevoked=true,identityDeleted=false};
                yield return Boot(rig.Hud);yield return null;
                Call(rig.Hud,"ConfirmDeleteAccount");yield return Settle(rig.Hud);
                int removal=rig.Club.Requests.IndexOf("DELETE /v1/account");
                Assert.GreaterOrEqual(removal,0);Assert.IsTrue(rig.Club.Bodies[removal].Contains("\"confirm\":\"DELETE\""));
                Assert.IsFalse(rig.Client.SignedIn);Assert.IsEmpty(rig.Store.Values,"The local session is destroyed with the account.");
                Assert.IsTrue(AnyText(t=>t=="GAME DATA DELETED"));
                Assert.IsTrue(AnyText(t=>t.Contains("Google sign-in identity still exists")),"A surviving identity is stated plainly.");
                Assert.IsFalse(AnyText(t=>t.Contains("ACCOUNT DELETED")||t.Contains("Nothing of this account remains")),"Partial deletion is never worded as full deletion.");
                Button("CONTINUE").onClick.Invoke();yield return null;
                Assert.IsTrue(WelcomeShown(),"There is no session to return to after deletion.");
                // Only when the club removed the identity too does the screen say the account is gone.
                Set(rig.Hud,"accountInfo",new AccountInfo{provider="google"});
                Set(rig.Hud,"deletion",new DeletionResult{gameDataDeleted=true,identityRevoked=true,identityDeleted=true});
                Call(rig.Hud,"DeletionResultScreen");yield return null;
                Assert.IsTrue(AnyText(t=>t=="ACCOUNT DELETED"));Assert.IsFalse(AnyText(t=>t.Contains("still exists")));
            }
        }
    }
}
