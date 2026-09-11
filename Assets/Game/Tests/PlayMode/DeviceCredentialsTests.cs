using System;
using System.Text;
using NUnit.Framework;
using TumbleCircuit.Services;

namespace TumbleCircuit.Tests
{
    public sealed class DeviceCredentialsTests
    {
        const string Key="session-test";
        const int ItemNotFound=-25300,AuthFailed=-25293,InvalidOwnerEdit=-25244,InteractionNotAllowed=-25308,DuplicateItem=-25299;
        Func<string,byte[],int,int> savedRead;Func<string,string,int> savedWrite;Func<string,int> savedDelete;
        [SetUp] public void Save()
        {
            savedRead=DeviceCredentials.ReadNative;savedWrite=DeviceCredentials.WriteNative;savedDelete=DeviceCredentials.DeleteNative;
        }
        [TearDown] public void Restore()
        {
            DeviceCredentials.ReadNative=savedRead;DeviceCredentials.WriteNative=savedWrite;DeviceCredentials.DeleteNative=savedDelete;
        }
        static Func<string,byte[],int,int> ReadReturning(int status,string value=null)=> (account,buffer,capacity)=>{
            if(value==null) return status;
            var bytes=Encoding.UTF8.GetBytes(value);Array.Copy(bytes,buffer,bytes.Length);buffer[bytes.Length]=0;return status;
        };
        static void ExpectCode(string code,TestDelegate action)
        {
            var error=Assert.Throws<ServiceException>(action);
            Assert.AreEqual(code,error.Code);
        }

        [Test]public void ASavedValueIsReturnedWhenTheKeychainIsHealthy()
        {
            DeviceCredentials.ReadNative=ReadReturning(0,"stored-refresh-token");
            Assert.AreEqual("stored-refresh-token",new DeviceCredentials().Read(Key));
        }
        [Test]public void NothingSavedYetReadsAsNoSession()
        {
            bool deleted=false;
            DeviceCredentials.ReadNative=ReadReturning(ItemNotFound);
            DeviceCredentials.DeleteNative=account=>{deleted=true;return 0;};
            Assert.IsNull(new DeviceCredentials().Read(Key));
            Assert.IsFalse(deleted,"An empty slot is not a stale entry and must not be cleared.");
        }
        [Test]public void AnEntryFromAnotherSigningIdentityReadsAsNoSessionAndIsCleared()
        {
            string cleared=null;
            DeviceCredentials.ReadNative=ReadReturning(AuthFailed);
            DeviceCredentials.DeleteNative=account=>{cleared=account;return 0;};
            Assert.IsNull(new DeviceCredentials().Read(Key),"A stale entry must not surface as an error the player cannot act on.");
            Assert.AreEqual(Key,cleared);
        }
        [Test]public void AStaleEntryThatRefusesToBeClearedStillReadsAsNoSession()
        {
            DeviceCredentials.ReadNative=ReadReturning(InvalidOwnerEdit);
            DeviceCredentials.DeleteNative=account=>InvalidOwnerEdit;
            Assert.IsNull(new DeviceCredentials().Read(Key));
        }
        [Test]public void ALockedDeviceIsReportedAndTheSavedSessionIsKept()
        {
            bool deleted=false;
            DeviceCredentials.ReadNative=ReadReturning(InteractionNotAllowed);
            DeviceCredentials.DeleteNative=account=>{deleted=true;return 0;};
            ExpectCode("SECURE_STORAGE_UNAVAILABLE",()=>new DeviceCredentials().Read(Key));
            Assert.IsFalse(deleted,"A locked device is transient; discarding the saved session there would sign the player out for good.");
        }
        [Test]public void WritingRecoversOnceTheStaleEntryIsCleared()
        {
            int attempts=0;string stored=null;
            DeviceCredentials.WriteNative=(account,value)=>{attempts++;if(attempts==1)return AuthFailed;stored=value;return 0;};
            DeviceCredentials.DeleteNative=account=>0;
            Assert.DoesNotThrow(()=>new DeviceCredentials().Write(Key,"fresh-session"));
            Assert.AreEqual(2,attempts);
            Assert.AreEqual("fresh-session",stored);
        }
        [Test]public void WritingReportsAccessDeniedWhenTheStaleEntrySurvives()
        {
            DeviceCredentials.WriteNative=(account,value)=>AuthFailed;
            DeviceCredentials.DeleteNative=account=>InvalidOwnerEdit;
            ExpectCode("SECURE_STORAGE_ACCESS_DENIED",()=>new DeviceCredentials().Write(Key,"fresh-session"));
        }
        [Test]public void WritingReportsAccessDeniedWhenTheStaleEntryBlocksReplacement()
        {
            int attempts=0;
            DeviceCredentials.WriteNative=(account,value)=>++attempts==1?AuthFailed:DuplicateItem;
            DeviceCredentials.DeleteNative=account=>InvalidOwnerEdit;
            ExpectCode("SECURE_STORAGE_ACCESS_DENIED",()=>new DeviceCredentials().Write(Key,"fresh-session"));
        }
        [Test]public void SigningOutIgnoresAnEntryTheAppCannotRemove()
        {
            DeviceCredentials.DeleteNative=account=>InvalidOwnerEdit;
            Assert.DoesNotThrow(()=>new DeviceCredentials().Delete(Key),"Signing out locally must not depend on a record the app no longer owns.");
        }
        [Test]public void AGenuineStorageFaultIsStillReported()
        {
            DeviceCredentials.ReadNative=ReadReturning(-34018);
            ExpectCode("SECURE_STORAGE_UNAVAILABLE",()=>new DeviceCredentials().Read(Key));
        }
    }
}
