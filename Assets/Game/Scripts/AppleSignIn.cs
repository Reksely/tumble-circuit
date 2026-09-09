using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting;
using TumbleCircuit.Services;

namespace TumbleCircuit
{
    public sealed class AppleSignIn : MonoBehaviour
    {
        static AppleSignIn instance;
        TaskCompletionSource<string> pending;
        bool nativeInFlight;
        float deadline;
        public static bool Supported => Application.platform == RuntimePlatform.IPhonePlayer;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TCAppleSignIn(string callbackObject,string nonce);
#endif
        public static Task<string> Authorize(string nonce)
        {
            if(!Supported)throw new ServiceException("APPLE_DEVICE_REQUIRED",0);
            if(!instance){var root=new GameObject("Apple account sign in");DontDestroyOnLoad(root);instance=root.AddComponent<AppleSignIn>();}
            if(instance.pending!=null||instance.nativeInFlight)throw new ServiceException("SIGN_IN_BUSY",0);
            instance.pending=new TaskCompletionSource<string>();instance.deadline=Time.realtimeSinceStartup+180;
            var task=instance.pending.Task;
#if UNITY_IOS && !UNITY_EDITOR
            instance.nativeInFlight=true;
            TCAppleSignIn(instance.gameObject.name,nonce);
#else
            instance.CompleteError("APPLE_DEVICE_REQUIRED");
#endif
            return task;
        }
        [Serializable] sealed class AppleResponse { public string identityToken,error; }
        [Preserve] public void OnAppleAuthorization(string json)
        {
            // A timeout does not close Apple's native sheet. Keep a single native
            // attempt in flight until it responds; a late token can never resolve
            // a newer nonce challenge.
            instance.nativeInFlight=false;
            if(pending==null)return;
            AppleResponse response;
            try{response=JsonUtility.FromJson<AppleResponse>(json);}catch{CompleteError("APPLE_SIGN_IN_FAILED");return;}
            if(!string.IsNullOrEmpty(response?.error)){CompleteError(response.error);return;}
            if(string.IsNullOrEmpty(response?.identityToken)){CompleteError("APPLE_SIGN_IN_FAILED");return;}
            var completion=pending;pending=null;completion.TrySetResult(response.identityToken);
        }
        void CompleteError(string error){var completion=pending;pending=null;completion?.TrySetException(new ServiceException(error,0));}
        void Update(){if(pending!=null&&Time.realtimeSinceStartup>=deadline)CompleteError("APPLE_SIGN_IN_TIMEOUT");}
        void OnDestroy(){CompleteError("APPLE_SIGN_IN_CANCELLED");if(instance==this)instance=null;}
    }
}
