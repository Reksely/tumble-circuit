using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace TumbleCircuit.Services
{
    public interface ICredentialStore { string Read(string key); void Write(string key, string value); void Delete(string key); }
    public sealed class DeviceCredentials : ICredentialStore
    {
#if UNITY_IOS && !UNITY_EDITOR
        const string Library = "__Internal";
#else
        const string Library = "CircuitKeychain";
#endif
        [DllImport(Library)] static extern int TCKeychainWrite(string account, string value);
        [DllImport(Library)] static extern int TCKeychainRead(string account, [Out] byte[] buffer, int capacity);
        [DllImport(Library)] static extern int TCKeychainDelete(string account);
        // The Apple status codes this store has to tell apart.
        const int ItemNotFound=-25300;          // errSecItemNotFound: nothing saved yet.
        const int AuthFailed=-25293;            // errSecAuthFailed: saved by another signing identity.
        const int InvalidOwnerEdit=-25244;      // errSecInvalidOwnerEdit: cannot be rewritten or removed.
        const int DuplicateItem=-25299;         // errSecDuplicateItem: an entry we cannot replace already exists.
        // Seams for tests, which must never reach a real Keychain. Production keeps the native calls.
        internal static Func<string,byte[],int,int> ReadNative=(account,buffer,capacity)=>TCKeychainRead(account,buffer,capacity);
        internal static Func<string,string,int> WriteNative=(account,value)=>TCKeychainWrite(account,value);
        internal static Func<string,int> DeleteNative=account=>TCKeychainDelete(account);
        // An entry left by an earlier build signed with a different identity is reachable by nobody:
        // this build can neither read it, overwrite it, nor remove it, so the slot it occupies stays
        // poisoned until someone clears it from outside the app. Dropping the entry is only a best
        // effort, but reading and writing past it keeps sign-in working instead of failing on a record
        // the player cannot reach either. Locked-device errors are deliberately not in this set: those
        // are transient, and treating them as poison would throw away a perfectly good saved session.
        static bool Foreign(int status)=>status==AuthFailed||status==InvalidOwnerEdit;
        static void Check(int status) { if (status != 0) throw new ServiceException("SECURE_STORAGE_UNAVAILABLE", 0); }
        static void DropForeign(string key,int status)
        {
            int removed=DeleteNative(key);
            Debug.LogWarning("Ignoring an unreadable saved sign-in (status "+status+"); clearing it returned "+removed+".");
        }
        public string Read(string key)
        {
            var data = new byte[4096]; int result = ReadNative(key, data, data.Length);
            if (result == ItemNotFound) return null; // Apple's errSecItemNotFound.
            if (Foreign(result)) { DropForeign(key,result); return null; }
            Check(result); int length = Array.IndexOf(data, (byte)0); return Encoding.UTF8.GetString(data, 0, length < 0 ? data.Length : length);
        }
        public void Write(string key, string value)
        {
            int result=WriteNative(key,value);
            if (Foreign(result))
            {
                DropForeign(key,result);
                result=WriteNative(key,value);
                // The stale entry survived the clear, so the value has nowhere to go. Report that
                // plainly instead of letting a duplicate-item code read as an unrelated storage fault.
                if (Foreign(result)||result==DuplicateItem) throw new ServiceException("SECURE_STORAGE_ACCESS_DENIED",0);
            }
            Check(result);
        }
        public void Delete(string key)
        {
            int result=DeleteNative(key);
            if (Foreign(result)) { Debug.LogWarning("A saved sign-in could not be removed (status "+result+"); continuing without it."); return; }
            Check(result);
        }
    }
}
