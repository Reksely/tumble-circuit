using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;
using TumbleCircuit.Services;

[assembly: InternalsVisibleTo("TumbleCircuit.PlayTests")]
namespace TumbleCircuit
{
    public enum SupabaseProvider { Apple, Google }
    public sealed class SupabaseAuthException : Exception
    {
        public string Code { get; }
        public SupabaseAuthException(string code,string detail=null):base(string.IsNullOrEmpty(detail)?code:code+": "+detail){Code=code;}
    }
    // Provider sign-in against Supabase Auth. Use on Unity's main thread; continuations stay on
    // UnitySynchronizationContext like GameServiceClient. Returns only the Supabase ACCESS token:
    // the refresh token in Supabase's response is dropped on purpose because the game exchanges
    // the access token for its own session and never keeps a Supabase secret at rest.
    // Codes: AUTH_NOT_CONFIGURED, PROVIDER_UNAVAILABLE, SIGN_IN_BUSY, SIGN_IN_TIMEOUT, STATE_MISMATCH,
    // CALLBACK_INVALID, PROVIDER_ERROR, TOKEN_EXCHANGE_FAILED, CONNECTION_FAILED, INVALID_AUTH_RESPONSE,
    // WEB_AUTH_FAILED, WEB_AUTH_UNAVAILABLE, APPLE_SIGN_IN_FAILED, APPLE_SIGN_IN_TIMEOUT, APPLE_DEVICE_REQUIRED.
    // User cancellation is OperationCanceledException, never one of these.
    public static class SupabaseAuth
    {
        public const string UrlVariable="TC_SUPABASE_URL", KeyVariable="TC_SUPABASE_PUBLISHABLE_KEY";
        public const string NativeScheme="com.courierclub.tumblecircuit";
        public const string NativeCallback=NativeScheme+"://auth-callback";
        public const string LoopbackPath="/auth/callback";
        internal static TimeSpan BrowserTimeout=TimeSpan.FromMinutes(5);
        // Seams for tests, which must never reach a real browser or provider. Production keeps the defaults.
        internal static Action<string> OpenBrowser=Application.OpenURL;
        internal static Func<string,string,string,CancellationToken,Task<string>> Post=PostJson;
        static int inFlight;

        public static bool Configured=>Configuration(out _,out _);
        public static bool Available(SupabaseProvider p)=>p==SupabaseProvider.Google||(p==SupabaseProvider.Apple&&Application.platform==RuntimePlatform.IPhonePlayer);
        public static async Task<string> SignIn(SupabaseProvider p,CancellationToken ct)
        {
            if(!Configuration(out string url,out string key))throw new SupabaseAuthException("AUTH_NOT_CONFIGURED");
            if(!Available(p))throw new SupabaseAuthException("PROVIDER_UNAVAILABLE");
            ct.ThrowIfCancellationRequested();
            if(Interlocked.CompareExchange(ref inFlight,1,0)!=0)throw new SupabaseAuthException("SIGN_IN_BUSY");
            try{return p==SupabaseProvider.Apple?await SignInApple(url,key,ct):await SignInGoogle(url,key,ct);}
            finally{Interlocked.Exchange(ref inFlight,0);}
        }
        // The shipped build reads Resources/ServiceConfig.json, the way GameServiceClient already
        // resolves its endpoint: an iPhone app cannot be given environment variables, so an env-only
        // lookup left every TestFlight and App Store install with sign-in switched off. The
        // environment stays as a development override, and it wins where it is set.
        internal static Func<ServiceConfig> Shipped=ReadShippedConfig;
        static ServiceConfig shippedConfig;static bool shippedRead;
        internal static ServiceConfig ReadShippedConfig()
        {
            if(shippedRead)return shippedConfig;
            shippedRead=true;
            var asset=Resources.Load<TextAsset>("ServiceConfig");
            if(!asset)return shippedConfig=null;
            try{return shippedConfig=JsonUtility.FromJson<ServiceConfig>(asset.text);}
            catch(Exception error){Debug.LogError("ServiceConfig could not be read: "+error.Message);return shippedConfig=null;}
        }
        static bool Configuration(out string url,out string key)
        {
            var shipped=Shipped();
            url=shipped?.supabaseUrl;key=shipped?.supabasePublishableKey;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            url=Override(UrlVariable,url);key=Override(KeyVariable,key);
#endif
            url=url?.Trim().TrimEnd('/');key=key?.Trim();
            if(string.IsNullOrEmpty(url)||string.IsNullOrEmpty(key))return false;
            if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))return false;
            // Only the publishable key may ever reach the client. A secret key in this variable is
            // a deployment mistake, and the safe response is to refuse it rather than send it anywhere.
            if(LooksSecret(key)){Debug.LogError("The Supabase publishable key holds a secret key; sign-in disabled.");return false;}
            return true;
        }
        static string Override(string variable,string fallback)
        {
            string value=Environment.GetEnvironmentVariable(variable);
            return string.IsNullOrWhiteSpace(value)?fallback:value;
        }
        internal static bool LooksSecret(string key)
        {
            if(key.StartsWith("sb_secret_",StringComparison.Ordinal))return true;
            var parts=key.Split('.');if(parts.Length!=3)return false;
            try{string payload=parts[1].Replace('-','+').Replace('_','/');payload=payload.PadRight(payload.Length+(4-payload.Length%4)%4,'=');return Encoding.UTF8.GetString(Convert.FromBase64String(payload)).Contains("service_role");}
            catch{return false;}
        }

        // Apple: the hashed nonce binds Apple's identity token to this attempt; Supabase re-hashes the
        // raw nonce (lowercase hex SHA-256) and rejects a token minted for any other challenge.
        static async Task<string> SignInApple(string url,string key,CancellationToken ct)
        {
            string nonce=Pkce.NewVerifier();string identityToken;
            try{identityToken=await AppleSignIn.Authorize(Pkce.Sha256Hex(nonce),ct);}
            catch(ServiceException e) when(e.Code=="APPLE_SIGN_IN_CANCELLED"){throw new OperationCanceledException("Apple sign-in cancelled",e,ct);}
            catch(ServiceException e){throw new SupabaseAuthException(e.Code);}
            return await Exchange(url,key,"id_token",new IdTokenGrant{provider="apple",id_token=identityToken,nonce=nonce},ct);
        }
        // Google: OAuth 2.0 authorization code with PKCE (RFC 7636) through the system browser. The
        // state rides in redirect_to's query; Supabase preserves it when it appends the code.
        static async Task<string> SignInGoogle(string url,string key,CancellationToken ct)
        {
            string verifier=Pkce.NewVerifier(),state=Pkce.NewState();
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeout.CancelAfter(BrowserTimeout);Uri callback;Uri redirect;
                try {
#if UNITY_IOS && !UNITY_EDITOR
                    redirect=new Uri(NativeCallback+"?state="+state);
                    callback=await NativeWebAuth.Run(AuthorizeUrl(url,"google",redirect.OriginalString,Pkce.Challenge(verifier)),timeout.Token);
#else
                    using(var receiver=new LoopbackReceiver())
                    {
                        redirect=new Uri(receiver.Redirect+"?state="+state);
                        OpenBrowser(AuthorizeUrl(url,"google",redirect.OriginalString,Pkce.Challenge(verifier)));
                        callback=await receiver.WaitAsync(timeout.Token);
                    }
#endif
                } catch(OperationCanceledException) when(!ct.IsCancellationRequested){throw new SupabaseAuthException("SIGN_IN_TIMEOUT");}
                string code=ParseCallback(callback,redirect,state);
                return await Exchange(url,key,"pkce",new PkceGrant{auth_code=code,code_verifier=verifier},ct);
            }
        }
        internal static string AuthorizeUrl(string url,string provider,string redirect,string challenge)
            =>url+"/auth/v1/authorize?provider="+provider+"&redirect_to="+Uri.EscapeDataString(redirect)+"&code_challenge="+challenge+"&code_challenge_method=s256";
        // Accepts only the exact callback this attempt registered, then the state, then the provider's verdict.
        internal static string ParseCallback(Uri callback,Uri expected,string state)
        {
            if(callback==null||expected==null||callback.Scheme!=expected.Scheme||callback.Host!=expected.Host||callback.Port!=expected.Port||callback.AbsolutePath.TrimEnd('/')!=expected.AbsolutePath.TrimEnd('/'))
                throw new SupabaseAuthException("CALLBACK_INVALID");
            var query=Query(callback.Query);var fragment=Query(callback.Fragment);
            if(!FixedTimeEquals(Value(query,fragment,"state"),state))throw new SupabaseAuthException("STATE_MISMATCH");
            string error=Value(query,fragment,"error");
            if(error=="access_denied")throw new OperationCanceledException("Sign-in was declined in the browser");
            if(!string.IsNullOrEmpty(error))throw new SupabaseAuthException("PROVIDER_ERROR",error+" "+Value(query,fragment,"error_code")+" "+Value(query,fragment,"error_description"));
            string code=Value(query,fragment,"code");
            if(string.IsNullOrEmpty(code))throw new SupabaseAuthException("CALLBACK_INVALID");
            return code;
        }
        static string Value(Dictionary<string,string> query,Dictionary<string,string> fragment,string key)=>query.TryGetValue(key,out var v)?v:fragment.TryGetValue(key,out v)?v:null;
        internal static Dictionary<string,string> Query(string raw)
        {
            var result=new Dictionary<string,string>();if(string.IsNullOrEmpty(raw))return result;
            foreach(string pair in raw.TrimStart('?','#').Split('&'))
            {
                if(pair.Length==0)continue;int eq=pair.IndexOf('=');
                string k=Uri.UnescapeDataString((eq<0?pair:pair.Substring(0,eq)).Replace('+',' ')),v=eq<0?"":Uri.UnescapeDataString(pair.Substring(eq+1).Replace('+',' '));
                if(!result.ContainsKey(k))result[k]=v;
            }
            return result;
        }
        internal static bool FixedTimeEquals(string a,string b)
        {
            if(a==null||b==null||a.Length!=b.Length)return false;
            int diff=0;for(int i=0;i<a.Length;i++)diff|=a[i]^b[i];return diff==0;
        }

        [Serializable] sealed class PkceGrant { public string auth_code,code_verifier; }
        [Serializable] sealed class IdTokenGrant { public string provider,id_token,nonce; }
        [Serializable] sealed class TokenResponse { public string access_token,token_type; }
        [Serializable] sealed class ErrorResponse { public string error,error_code,error_description,msg; }
        static async Task<string> Exchange(string url,string key,string grant,object body,CancellationToken ct)
        {
            string json=await Post(url+"/auth/v1/token?grant_type="+grant,JsonUtility.ToJson(body),key,ct);
            TokenResponse session;try{session=JsonUtility.FromJson<TokenResponse>(json);}catch{session=null;}
            if(string.IsNullOrEmpty(session?.access_token))throw new SupabaseAuthException("INVALID_AUTH_RESPONSE");
            return session.access_token;
        }
        static async Task<string> PostJson(string url,string body,string key,CancellationToken ct)
        {
            using(var req=new UnityWebRequest(url,"POST"))
            {
                req.downloadHandler=new DownloadHandlerBuffer();req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));req.timeout=15;req.redirectLimit=0;
                req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Accept","application/json");req.SetRequestHeader("apikey",key);
                var operation=req.SendWebRequest();
                while(!operation.isDone){if(ct.IsCancellationRequested){req.Abort();ct.ThrowIfCancellationRequested();}await Task.Yield();}
                if(req.result==UnityWebRequest.Result.ConnectionError)throw new SupabaseAuthException("CONNECTION_FAILED");
                if(req.responseCode<200||req.responseCode>=300)
                {
                    string detail=req.responseCode.ToString();
                    try{var error=JsonUtility.FromJson<ErrorResponse>(req.downloadHandler.text);detail+=" "+(error?.error_code??error?.error??error?.msg);}catch{}
                    throw new SupabaseAuthException("TOKEN_EXCHANGE_FAILED",detail);
                }
                return req.downloadHandler.text;
            }
        }
    }

    internal static class Pkce
    {
        const string Unreserved="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~";
        public static string NewVerifier()=>Random(64);
        public static string NewState()=>Random(32);
        // Base64url of 3n random bytes yields exactly 4n unreserved characters with no modulo bias.
        static string Random(int length){var bytes=new byte[length*3/4];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);return Base64Url(bytes);}
        public static string Challenge(string verifier){using(var sha=SHA256.Create())return Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));}
        public static string Sha256Hex(string value){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();}
        public static string Base64Url(byte[] bytes)=>Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');
        public static bool ValidVerifier(string v)=>v!=null&&v.Length>=43&&v.Length<=128&&v.All(c=>Unreserved.IndexOf(c)>=0);
        // OAuth state is a CSRF binding, not a PKCE verifier, so RFC 7636's 43-character floor does not apply; 32 characters of the same alphabet carry 192 bits.
        public static bool ValidState(string v)=>v!=null&&v.Length>=16&&v.Length<=128&&v.All(c=>Unreserved.IndexOf(c)>=0);
    }

    // macOS: receives the OAuth redirect on 127.0.0.1 at a port chosen when the attempt starts.
    internal sealed class LoopbackReceiver : IDisposable
    {
        const string ClosePage="<!doctype html><meta charset=utf-8><title>Tumble Circuit</title><body style=\"font-family:system-ui;text-align:center;padding:3em\"><h1>Signed in</h1><p>You can close this window and return to Tumble Circuit.</p>";
        HttpListener listener;
        public int Port{get;private set;}
        public string Redirect=>"http://127.0.0.1:"+Port+SupabaseAuth.LoopbackPath;
        public bool Listening=>listener!=null&&listener.IsListening;
        public LoopbackReceiver()
        {
            // HttpListener cannot bind port 0 itself, so a throwaway socket picks a free ephemeral
            // port; the small window before HttpListener binds it is covered by retrying.
            for(int attempt=0;;attempt++)
            {
                var probe=new TcpListener(IPAddress.Loopback,0);probe.Start();int port=((IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();
                var candidate=new HttpListener();candidate.Prefixes.Add("http://127.0.0.1:"+port+"/");
                try{candidate.Start();listener=candidate;Port=port;return;}
                catch(HttpListenerException) when(attempt<4){candidate.Close();}
            }
        }
        public async Task<Uri> WaitAsync(CancellationToken ct)
        {
            var current=listener??throw new ObjectDisposedException(nameof(LoopbackReceiver));
            using(ct.Register(Dispose))
            {
                while(true)
                {
                    HttpListenerContext context;
                    try{context=await current.GetContextAsync();}
                    catch(Exception e) when(listener==null){if(ct.IsCancellationRequested)throw new OperationCanceledException(ct);throw new SupabaseAuthException("CALLBACK_INVALID",e.Message);}
                    catch(Exception e){Dispose();throw new SupabaseAuthException("CALLBACK_INVALID",e.Message);}
                    if(ct.IsCancellationRequested){Respond(context,503,"Sign-in ended");throw new OperationCanceledException(ct);}
                    if(context.Request.Url.AbsolutePath!=SupabaseAuth.LoopbackPath){Respond(context,404,"Not found");continue;}
                    Respond(context,200,ClosePage);
                    return context.Request.Url;
                }
            }
        }
        static void Respond(HttpListenerContext context,int status,string html)
        {
            try {
                var bytes=Encoding.UTF8.GetBytes(html);var response=context.Response;
                response.StatusCode=status;response.ContentType="text/html; charset=utf-8";response.ContentLength64=bytes.Length;response.Headers["Cache-Control"]="no-store";
                response.OutputStream.Write(bytes,0,bytes.Length);response.Close();
            } catch(Exception){}
        }
        public void Dispose(){var current=listener;listener=null;if(current==null)return;try{current.Close();}catch(Exception){}}
    }

    // iOS: ASWebAuthenticationSession through Assets/Game/Plugins/iOS/CircuitWebAuth.mm. The
    // session is the system browser's, not an embedded webview, and returns via the app's URL scheme.
    sealed class NativeWebAuth : MonoBehaviour
    {
        static NativeWebAuth instance;
        TaskCompletionSource<Uri> pending;CancellationTokenRegistration cancellation;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TCWebAuthStart(string callbackObject,string url,string callbackScheme);
        [DllImport("__Internal")] static extern void TCWebAuthCancel();
#endif
        public static Task<Uri> Run(string url,CancellationToken ct)
        {
            if(!instance){var root=new GameObject("Web account sign in");DontDestroyOnLoad(root);instance=root.AddComponent<NativeWebAuth>();}
            if(instance.pending!=null)throw new SupabaseAuthException("SIGN_IN_BUSY");
            var completion=new TaskCompletionSource<Uri>();instance.pending=completion;
#if UNITY_IOS && !UNITY_EDITOR
            instance.cancellation=ct.Register(()=>{completion.TrySetCanceled(ct);TCWebAuthCancel();});
            TCWebAuthStart(instance.gameObject.name,url,SupabaseAuth.NativeScheme);
#else
            instance.pending=null;completion.TrySetException(new SupabaseAuthException("WEB_AUTH_UNAVAILABLE"));
#endif
            return completion.Task;
        }
        [Serializable] sealed class Response { public string url,error; }
        [Preserve] public void OnWebAuthorization(string json)
        {
            var completion=pending;pending=null;cancellation.Dispose();
            if(completion==null)return;
            Response response;
            try{response=JsonUtility.FromJson<Response>(json);}catch{completion.TrySetException(new SupabaseAuthException("WEB_AUTH_FAILED"));return;}
            if(response?.error=="WEB_AUTH_CANCELLED"){completion.TrySetCanceled();return;}
            if(!string.IsNullOrEmpty(response?.error)){completion.TrySetException(new SupabaseAuthException(response.error));return;}
            if(!Uri.TryCreate(response?.url,UriKind.Absolute,out var callback)){completion.TrySetException(new SupabaseAuthException("WEB_AUTH_FAILED"));return;}
            completion.TrySetResult(callback);
        }
        void OnDestroy(){var completion=pending;pending=null;cancellation.Dispose();completion?.TrySetCanceled();if(instance==this)instance=null;}
    }
}
