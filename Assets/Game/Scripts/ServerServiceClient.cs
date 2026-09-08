using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using TumbleCircuit.Services;

namespace TumbleCircuit.Online
{
    // Credentials are supplied to a dedicated process by its allocator, never by client assets.
    public sealed class ServerServiceClient
    {
        readonly string url,key;readonly CancellationToken lifetime;
        public ServerServiceClient(string endpoint,string serverKey,CancellationToken token) {
            if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))throw new ArgumentException("Invalid server API endpoint");
            bool allowed=uri.Scheme=="https";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            allowed|=uri.Scheme=="http"&&uri.IsLoopback;
#endif
            if(!allowed||string.IsNullOrEmpty(serverKey)||serverKey.Length<32)throw new ArgumentException("Secure server configuration required");
            url=endpoint.TrimEnd('/');key=serverKey;lifetime=token;
        }
        public async Task<T> Post<T>(string path,object body) where T:class {
            using(var req=new UnityWebRequest(url+path,"POST")) {
                req.downloadHandler=new DownloadHandlerBuffer();req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Authorization","Bearer "+key);req.timeout=12;req.redirectLimit=0;
                var op=req.SendWebRequest();while(!op.isDone){if(lifetime.IsCancellationRequested){req.Abort();lifetime.ThrowIfCancellationRequested();}await Task.Yield();}
                if(req.result==UnityWebRequest.Result.ConnectionError)throw new ServiceException("CONNECTION_FAILED",0);
                if(req.responseCode<200||req.responseCode>=300)throw new ServiceException("SERVER_REQUEST_REJECTED",req.responseCode);
                return JsonUtility.FromJson<T>(req.downloadHandler.text)??throw new ServiceException("INVALID_SERVICE_RESPONSE",req.responseCode);
            }
        }
    }
}
