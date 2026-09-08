using System;
using System.Runtime.InteropServices;
using System.Text;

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
        static void Check(int status) { if (status == -25293) throw new ServiceException("SECURE_STORAGE_ACCESS_DENIED",0); if (status != 0) throw new ServiceException("SECURE_STORAGE_UNAVAILABLE", 0); }
        public string Read(string key)
        {
            var data = new byte[4096]; int result = TCKeychainRead(key, data, data.Length);
            if (result == -25300) return null; // Apple's errSecItemNotFound.
            Check(result); int length = Array.IndexOf(data, (byte)0); return Encoding.UTF8.GetString(data, 0, length < 0 ? data.Length : length);
        }
        public void Write(string key, string value) { Check(TCKeychainWrite(key, value)); }
        public void Delete(string key) { Check(TCKeychainDelete(key)); }
    }
}
