using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class SupabaseAuthTests
    {
        const string FakeUrl="https://example.invalid", FakeKey="sb_publishable_test_only";
        string savedUrl,savedKey;Action<string> savedBrowser;Func<string,string,string,CancellationToken,Task<string>> savedPost;TimeSpan savedTimeout;Func<ServiceConfig> savedShipped;
        [SetUp] public void Save()
        {
            savedUrl=Environment.GetEnvironmentVariable(SupabaseAuth.UrlVariable);savedKey=Environment.GetEnvironmentVariable(SupabaseAuth.KeyVariable);
            savedBrowser=SupabaseAuth.OpenBrowser;savedPost=SupabaseAuth.Post;savedTimeout=SupabaseAuth.BrowserTimeout;savedShipped=SupabaseAuth.Shipped;
            // The project ships a real ServiceConfig asset; a test that leaves it in place would be
            // configured by something other than the values it just set.
            SupabaseAuth.Shipped=()=>null;
            // No test may reach a real browser or a real Supabase project.
            SupabaseAuth.OpenBrowser=url=>throw new InvalidOperationException("Browser opened unexpectedly: "+url);
            SupabaseAuth.Post=(url,body,key,ct)=>throw new InvalidOperationException("Network reached unexpectedly: "+url);
        }
        [TearDown] public void Restore()
        {
            Environment.SetEnvironmentVariable(SupabaseAuth.UrlVariable,savedUrl);Environment.SetEnvironmentVariable(SupabaseAuth.KeyVariable,savedKey);
            SupabaseAuth.OpenBrowser=savedBrowser;SupabaseAuth.Post=savedPost;SupabaseAuth.BrowserTimeout=savedTimeout;SupabaseAuth.Shipped=savedShipped;
        }
        static void Configure(string url=FakeUrl,string key=FakeKey){Environment.SetEnvironmentVariable(SupabaseAuth.UrlVariable,url);Environment.SetEnvironmentVariable(SupabaseAuth.KeyVariable,key);}

        [Test]public void VerifierIsRfc7636CompliantAndChallengeMatchesTheKnownVector()
        {
            string verifier=Pkce.NewVerifier();
            Assert.IsTrue(Pkce.ValidVerifier(verifier),verifier);Assert.AreEqual(64,verifier.Length);
            Assert.IsFalse(Pkce.ValidVerifier(new string('a',42)));Assert.IsFalse(Pkce.ValidVerifier(new string('a',129)));Assert.IsFalse(Pkce.ValidVerifier(new string('a',50)+"+"));
            // RFC 7636 appendix B.
            Assert.AreEqual("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM",Pkce.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"));
            Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",Pkce.Sha256Hex("abc"),"Supabase compares the Apple nonce as lowercase hex SHA-256.");
            Assert.AreEqual(43,Pkce.Challenge(verifier).Length);Assert.IsTrue(Pkce.Challenge(verifier).All(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'));
        }
        [Test]public void VerifiersAndStatesAreUniqueAndSpreadAcrossTheAlphabet()
        {
            const int n=2000;var verifiers=new HashSet<string>();var states=new HashSet<string>();var histogram=new Dictionary<char,int>();
            for(int i=0;i<n;i++)
            {
                string verifier=Pkce.NewVerifier(),state=Pkce.NewState();
                Assert.IsTrue(verifiers.Add(verifier));Assert.IsTrue(states.Add(state));Assert.AreEqual(32,state.Length);Assert.IsTrue(Pkce.ValidState(state));
                foreach(char c in verifier)histogram[c]=histogram.TryGetValue(c,out int count)?count+1:1;
            }
            // 64 symbols over 128k samples: a biased or seeded source would show a dominant symbol.
            Assert.GreaterOrEqual(histogram.Count,60);Assert.Less(histogram.Values.Max(),n*64/20);
        }
        [Test]public void AppleIsAvailableOnlyOnIosAndGoogleEverywhere()
        {
            bool ios=Application.platform==RuntimePlatform.IPhonePlayer;
            Assert.AreEqual(ios,SupabaseAuth.Available(SupabaseProvider.Apple));
            if(Application.platform==RuntimePlatform.OSXPlayer||Application.platform==RuntimePlatform.OSXEditor)Assert.IsFalse(SupabaseAuth.Available(SupabaseProvider.Apple),"Mac is Google only.");
            Assert.IsTrue(SupabaseAuth.Available(SupabaseProvider.Google));
        }
        [Test]public void ConfigurationRequiresBothValuesAndNeverAcceptsASecret()
        {
            Configure(null,null);Assert.IsFalse(SupabaseAuth.Configured);
            Configure(FakeUrl,null);Assert.IsFalse(SupabaseAuth.Configured);
            Configure(null,FakeKey);Assert.IsFalse(SupabaseAuth.Configured);
            Configure("http://example.invalid",FakeKey);Assert.IsFalse(SupabaseAuth.Configured,"Only https.");
            Configure(FakeUrl+"/",FakeKey);Assert.IsTrue(SupabaseAuth.Configured);
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("secret"));
            Configure(FakeUrl,"sb_secret_should_never_be_here");Assert.IsFalse(SupabaseAuth.Configured);
            Assert.IsTrue(SupabaseAuth.LooksSecret("sb_secret_x"));Assert.IsFalse(SupabaseAuth.LooksSecret("sb_publishable_x"));
            // Legacy JWT keys carry their role in the payload; anon is fine, service_role is not.
            Assert.IsTrue(SupabaseAuth.LooksSecret("eyJhbGciOiJIUzI1NiJ9."+Base64Url("{\"role\":\"service_role\"}")+".sig"));
            Assert.IsFalse(SupabaseAuth.LooksSecret("eyJhbGciOiJIUzI1NiJ9."+Base64Url("{\"role\":\"anon\"}")+".sig"));
        }
        static string Base64Url(string s)=>Pkce.Base64Url(System.Text.Encoding.UTF8.GetBytes(s));
        // A shipped build has no environment variables, so the Resources asset is the only path that
        // can configure sign-in on a device, and this asserts the asset Unity actually ships carries
        // it. This is the defect that left TestFlight testers with "sign-in isn't set up yet".
        [Test]public void TheShippedServiceConfigAssetCanConfigureSignIn()
        {
            Configure(null,null);
            SupabaseAuth.Shipped=SupabaseAuth.ReadShippedConfig;
            var shipped=SupabaseAuth.ReadShippedConfig();
            Assert.IsNotNull(shipped,"Resources/ServiceConfig.json must exist; it is how a shipped build learns its endpoints.");
            StringAssert.StartsWith("https://",shipped.supabaseUrl??string.Empty);
            Assert.IsTrue(SupabaseAuth.Configured,"Nothing but the shipped asset configures this build.");
        }
        [Test]public void ShippedConfigurationIsAcceptedAndTheEnvironmentStillOverridesIt()
        {
            ServiceConfig shipped()=>new ServiceConfig{supabaseUrl=FakeUrl,supabasePublishableKey=FakeKey};
            Configure(null,null);SupabaseAuth.Shipped=shipped;
            Assert.IsTrue(SupabaseAuth.Configured,"The shipped asset configures a build with no environment.");
            Configure("http://example.invalid",FakeKey);SupabaseAuth.Shipped=shipped;
            Assert.IsFalse(SupabaseAuth.Configured,"A development override must win over the shipped asset.");
            SupabaseAuth.Shipped=()=>new ServiceConfig{supabaseUrl=FakeUrl,supabasePublishableKey="sb_secret_never_ships"};
            Configure(null,null);
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("secret"));
            Assert.IsFalse(SupabaseAuth.Configured,"A secret in the shipped asset disables sign-in instead of being sent anywhere.");
            SupabaseAuth.Shipped=()=>new ServiceConfig{supabaseUrl=FakeUrl};
            Assert.IsFalse(SupabaseAuth.Configured,"Half a configuration is no configuration.");
        }
        [UnityTest]public IEnumerator UnconfiguredSignInThrowsAndSignsNobodyIn()
        {
            Configure(null,null);
            foreach(var provider in new[]{SupabaseProvider.Google,SupabaseProvider.Apple})
            {
                var task=SupabaseAuth.SignIn(provider,CancellationToken.None);
                yield return Await(task);
                Assert.IsTrue(task.IsFaulted,provider.ToString());
                Assert.AreEqual("AUTH_NOT_CONFIGURED",Code(task),provider.ToString());
            }
        }
        [Test]public void AuthorizeUrlCarriesTheDocumentedPkceParameters()
        {
            string url=SupabaseAuth.AuthorizeUrl(FakeUrl,"google","http://127.0.0.1:5000/auth/callback?state=abc","CHALLENGE");
            var query=SupabaseAuth.Query(new Uri(url).Query);
            StringAssert.StartsWith(FakeUrl+"/auth/v1/authorize?",url);
            Assert.AreEqual("google",query["provider"]);Assert.AreEqual("CHALLENGE",query["code_challenge"]);Assert.AreEqual("s256",query["code_challenge_method"]);
            Assert.AreEqual("http://127.0.0.1:5000/auth/callback?state=abc",query["redirect_to"]);
        }
        [Test]public void CallbackRejectsStateMismatchWrongTargetAndProviderErrors()
        {
            var expected=new Uri("http://127.0.0.1:5000/auth/callback?state=good");
            Assert.AreEqual("c0de",SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/auth/callback?state=good&code=c0de"),expected,"good"));
            Assert.AreEqual("STATE_MISMATCH",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/auth/callback?state=evil&code=c0de"),expected,"good")).Code);
            Assert.AreEqual("STATE_MISMATCH",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/auth/callback?code=c0de"),expected,"good")).Code,"Missing state is a mismatch.");
            Assert.AreEqual("STATE_MISMATCH",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/auth/callback?state=evil&error=access_denied"),expected,"good")).Code,"State is checked before the provider's verdict.");
            Assert.AreEqual("CALLBACK_INVALID",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5001/auth/callback?state=good&code=c0de"),expected,"good")).Code,"Another port is another attempt.");
            Assert.AreEqual("CALLBACK_INVALID",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/other?state=good&code=c0de"),expected,"good")).Code);
            Assert.AreEqual("CALLBACK_INVALID",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/auth/callback?state=good"),expected,"good")).Code,"No code, no session.");
            Assert.AreEqual("PROVIDER_ERROR",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/auth/callback?state=good&error=server_error&error_description=x"),expected,"good")).Code);
            Assert.Throws<OperationCanceledException>(()=>SupabaseAuth.ParseCallback(new Uri("http://127.0.0.1:5000/auth/callback?state=good&error=access_denied"),expected,"good"),"Declining consent is a cancellation, not a failure.");
            var native=new Uri(SupabaseAuth.NativeCallback+"?state=good");
            Assert.AreEqual("c0de",SupabaseAuth.ParseCallback(new Uri(SupabaseAuth.NativeCallback+"?code=c0de&state=good"),native,"good"));
            Assert.AreEqual("CALLBACK_INVALID",Assert.Throws<SupabaseAuthException>(()=>SupabaseAuth.ParseCallback(new Uri("com.courierclub.tumblecircuit://elsewhere?code=c0de&state=good"),native,"good")).Code);
        }

        [UnityTest]public IEnumerator LoopbackListenerReleasesThePortAfterSuccess()
        {
            if(Application.platform==RuntimePlatform.IPhonePlayer)Assert.Ignore("Loopback is the macOS path.");
            var receiver=new LoopbackReceiver();int port=receiver.Port;
            try {
                Assert.IsTrue(receiver.Listening);Assert.Greater(port,0);
                Assert.Throws<SocketException>(()=>Bind(port),"The receiver must actually hold the port while waiting.");
                var wait=receiver.WaitAsync(CancellationToken.None);
                var page=Hit(receiver.Redirect+"?code=abc&state=xyz");
                yield return Await(wait);yield return Await(page);
                Assert.AreEqual("abc",SupabaseAuth.Query(wait.Result.Query)["code"]);StringAssert.Contains("close this window",page.Result);
            } finally{receiver.Dispose();}
            Assert.IsFalse(receiver.Listening);Bind(port);
        }
        [UnityTest]public IEnumerator LoopbackListenerReleasesThePortAfterCancellation()
        {
            if(Application.platform==RuntimePlatform.IPhonePlayer)Assert.Ignore("Loopback is the macOS path.");
            var receiver=new LoopbackReceiver();int port=receiver.Port;var cancel=new CancellationTokenSource();
            var wait=receiver.WaitAsync(cancel.Token);
            yield return null;cancel.Cancel();
            yield return Await(wait);
            Assert.IsTrue(wait.IsCanceled||wait.Exception?.InnerException is OperationCanceledException,"Cancellation must not look like a failure.");
            Assert.IsFalse(receiver.Listening);Bind(port);receiver.Dispose();
        }
        [UnityTest]public IEnumerator LoopbackListenerReleasesThePortAfterTimeout()
        {
            if(Application.platform==RuntimePlatform.IPhonePlayer)Assert.Ignore("Loopback is the macOS path.");
            Configure();SupabaseAuth.BrowserTimeout=TimeSpan.FromMilliseconds(300);int port=0;
            SupabaseAuth.OpenBrowser=url=>port=RedirectOf(url).Port;
            var task=SupabaseAuth.SignIn(SupabaseProvider.Google,CancellationToken.None);
            yield return Await(task);
            Assert.IsTrue(task.IsFaulted);Assert.AreEqual("SIGN_IN_TIMEOUT",Code(task));
            Assert.Greater(port,0);Bind(port);
        }
        [UnityTest]public IEnumerator CancelledSignInRaisesOperationCanceledAndReleasesThePort()
        {
            if(Application.platform==RuntimePlatform.IPhonePlayer)Assert.Ignore("Loopback is the macOS path.");
            Configure();int port=0;var cancel=new CancellationTokenSource();
            SupabaseAuth.OpenBrowser=url=>port=RedirectOf(url).Port;
            var task=SupabaseAuth.SignIn(SupabaseProvider.Google,cancel.Token);
            while(port==0)yield return null;
            cancel.Cancel();
            yield return Await(task);
            Assert.IsTrue(task.IsCanceled||task.Exception?.InnerException is OperationCanceledException,"Cancellation must surface as OperationCanceledException, got "+task.Exception?.InnerException);
            Assert.IsFalse(task.Exception?.InnerException is SupabaseAuthException);
            Bind(port);
        }
        [UnityTest]public IEnumerator StateMismatchOnTheCallbackFailsTheSignInWithoutAnExchange()
        {
            if(Application.platform==RuntimePlatform.IPhonePlayer)Assert.Ignore("Loopback is the macOS path.");
            Configure();Uri redirect=null;
            SupabaseAuth.OpenBrowser=url=>redirect=RedirectOf(url);
            var task=SupabaseAuth.SignIn(SupabaseProvider.Google,CancellationToken.None);
            while(redirect==null)yield return null;
            var page=Hit(redirect.GetLeftPart(UriPartial.Path)+"?state=forged&code=c0de");
            yield return Await(task);yield return Await(page);
            Assert.IsTrue(task.IsFaulted);Assert.AreEqual("STATE_MISMATCH",Code(task));
            Bind(redirect.Port);
        }
        [UnityTest]public IEnumerator SuccessfulCallbackExchangesTheCodeWithTheMatchingVerifier()
        {
            if(Application.platform==RuntimePlatform.IPhonePlayer)Assert.Ignore("Loopback is the macOS path.");
            Configure();Uri redirect=null;string challenge=null,postUrl=null,postBody=null,postKey=null;
            SupabaseAuth.OpenBrowser=url=>{var query=SupabaseAuth.Query(new Uri(url).Query);challenge=query["code_challenge"];redirect=new Uri(query["redirect_to"]);};
            SupabaseAuth.Post=(url,body,key,ct)=>{postUrl=url;postBody=body;postKey=key;return Task.FromResult("{\"access_token\":\"tok\",\"token_type\":\"bearer\",\"refresh_token\":\"never-kept\"}");};
            var task=SupabaseAuth.SignIn(SupabaseProvider.Google,CancellationToken.None);
            while(redirect==null)yield return null;
            string state=SupabaseAuth.Query(redirect.Query)["state"];
            var page=Hit(redirect.GetLeftPart(UriPartial.Path)+"?state="+state+"&code=c0de");
            yield return Await(task);yield return Await(page);
            Assert.IsTrue(task.IsCompleted&&!task.IsFaulted,task.Exception?.ToString());Assert.AreEqual("tok",task.Result);
            Assert.AreEqual(FakeUrl+"/auth/v1/token?grant_type=pkce",postUrl);Assert.AreEqual(FakeKey,postKey);
            var grant=JsonUtility.FromJson<Grant>(postBody);
            Assert.AreEqual("c0de",grant.auth_code);Assert.IsTrue(Pkce.ValidVerifier(grant.code_verifier));
            Assert.AreEqual(challenge,Pkce.Challenge(grant.code_verifier),"The verifier sent must be the one behind the challenge Supabase saw.");
            Bind(redirect.Port);
        }
        [Serializable] sealed class Grant { public string auth_code,code_verifier; }

        static Uri RedirectOf(string authorizeUrl)=>new Uri(SupabaseAuth.Query(new Uri(authorizeUrl).Query)["redirect_to"]);
        static string Code(Task task)=>(task.Exception?.InnerException as SupabaseAuthException)?.Code??task.Exception?.InnerException?.GetType().Name;
        static Task<string> Hit(string url)=>Task.Run(async()=>{using(var client=new HttpClient{Timeout=TimeSpan.FromSeconds(10)})return await client.GetStringAsync(url);});
        // A fresh listener can bind the port only once nothing else listens on it. ReuseAddress
        // lets a connection the test itself left in TIME_WAIT be ignored.
        static void Bind(int port){var probe=new TcpListener(IPAddress.Loopback,port);probe.Server.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);try{probe.Start();}finally{probe.Stop();}}
        static IEnumerator Await(Task task,float seconds=10)
        {
            float deadline=Time.realtimeSinceStartup+seconds;
            while(!task.IsCompleted&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsTrue(task.IsCompleted,"Timed out waiting for the task.");
        }
    }
}
