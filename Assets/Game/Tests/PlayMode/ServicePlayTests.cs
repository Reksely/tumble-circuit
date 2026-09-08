using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;

namespace TumbleCircuit.Tests
{
    public sealed class ServicePlayTests
    {
        sealed class MemoryCredentials : ICredentialStore
        {
            public string InitialValue;
            readonly Dictionary<string,string> values=new Dictionary<string,string>();
            public string Read(string key) => values.TryGetValue(key,out var value)?value:InitialValue;
            public void Write(string key,string value) {values[key]=value;}
            public void Delete(string key) {values.Remove(key);InitialValue=null;}
        }
        [UnityTest] public IEnumerator TwoUnityClientsShareBackendRosterAndPersistTheirIdentity()
        {
            var operation=SharedParty();
            while(!operation.IsCompleted)yield return null;
            operation.GetAwaiter().GetResult();
        }
        async Task SharedParty()
        {
            string endpoint=Environment.GetEnvironmentVariable("TC_TEST_API_URL");
            if(string.IsNullOrEmpty(endpoint)) {Assert.Ignore("Set TC_TEST_API_URL to an explicitly selected running development backend.");return;}
            var saved=new MemoryCredentials();
            using(var a=new GameServiceClient(endpoint,saved))
            using(var b=new GameServiceClient(endpoint,new MemoryCredentials()))
            {
                await a.Connect("Test Host");await b.Connect("Test Joiner");
                try {
                    Assert.IsNull(await a.CurrentParty(),"A JSON null party must remain null.");
                    string identity=a.PlayerId;
                    var social=await a.Social();string friendCode=social.friend_code;
                    Assert.AreEqual(a.PlayerId,(await b.SearchFriends(friendCode)).players.Single().id);
                    await a.RequestFriend(b.PlayerId);
                    Assert.AreEqual(a.PlayerId,(await b.Social()).incoming.Single().id);
                    await b.AcceptFriend(a.PlayerId);await b.SocialPresence();
                    Assert.AreEqual("online",(await a.Social()).friends.Single().presence);
                    var created=await a.CreateParty(new PartyOptions());
                    await a.InviteFriend(b.PlayerId);var invitation=(await b.Social()).invites.Single();
                    Assert.IsNull(b.Party,"Receiving an invitation must not join automatically.");
                    await b.AcceptInvitation(invitation.id);await a.PollParty();
                    Assert.AreEqual(0,(await b.Social()).invites.Length);
                    await a.Heartbeat();await b.Heartbeat();
                    Assert.AreEqual(2,a.Party.members.Length);Assert.IsTrue(a.Party.members.Any(x=>x.id==b.PlayerId));
                    await b.Ready(true);await a.PollParty();Assert.IsTrue(a.Party.members.Single(x=>x.id==b.PlayerId).ready);
                    await a.EditParty(new PartyOptions{playlist=new[]{5,4},maxPlayers=16});await b.PollParty();
                    CollectionAssert.AreEqual(new[]{5,4},b.Party.playlist);Assert.IsFalse(b.Party.members.Single(x=>x.id==b.PlayerId).ready);
                    var catalog=await a.Catalog();Assert.GreaterOrEqual(catalog.cosmetics.Length,6);
                    await a.Equip("paint_tangerine");Assert.IsTrue(a.Profile.equipment.Any(x=>x.cosmetic_id=="paint_tangerine"));
                    var events=await a.Events();Assert.IsNotNull(events.serverTime);Assert.IsNotNull(events.events);
                    using(var restored=new GameServiceClient(endpoint,saved)) {
                        await restored.Connect("Ignored New Name");Assert.AreEqual(identity,restored.PlayerId);
                        await restored.CurrentParty();Assert.AreEqual(created.id,restored.Party.id);
                        Assert.AreEqual(friendCode,(await restored.Social()).friend_code);
                        Assert.AreEqual(b.PlayerId,(await restored.Social()).friends.Single().id);
                    }
                    await Task.WhenAll(b.PollParty(),b.LeaveParty(),b.PollParty());
                    Assert.IsNull(b.Party,"A queued poll must not resurrect membership after leaving.");
                    Assert.IsNull(await b.CurrentParty());
                    await b.BlockPlayer(a.PlayerId);
                    Assert.AreEqual(0,(await a.Social()).friends.Length);
                    Assert.AreEqual(a.PlayerId,(await b.Social()).blocked.Single().id);
                    await b.UnblockPlayer(a.PlayerId);Assert.AreEqual(0,(await b.Social()).blocked.Length);
                    Debug.Log("BACKEND_UNITY_INTEGRATION: two clients, roster, readiness, playlist, inventory, events and restored identity verified.");
                }
                finally {
                    if(b.Party!=null)await b.LeaveParty();if(a.Party!=null)await a.LeaveParty();
                }
            }
        }
        [UnityTest] public IEnumerator InvalidSavedSessionRequiresExplicitRecovery()
        {
            var operation=SessionRecovery();
            while(!operation.IsCompleted)yield return null;
            operation.GetAwaiter().GetResult();
        }
        async Task SessionRecovery()
        {
            string endpoint=Environment.GetEnvironmentVariable("TC_TEST_API_URL");
            if(string.IsNullOrEmpty(endpoint)) {Assert.Ignore("Set TC_TEST_API_URL to a running development backend.");return;}
            foreach(string invalid in new[]{"{broken",JsonUtility.ToJson(new RefreshCredentials{playerId=Guid.NewGuid().ToString(),refreshToken=new string('x',43)})}) {
                var saved=new MemoryCredentials{InitialValue=invalid};
                using(var client=new GameServiceClient(endpoint,saved)) {
                    try {await client.Connect("Recovery Test");Assert.Fail("Invalid saved identity unexpectedly connected.");}
                    catch(ServiceException) {Assert.IsTrue(client.NeedsSessionRecovery);}
                    Assert.AreEqual(invalid,saved.InitialValue,"Failed authentication must not silently discard saved identity.");
                    await client.ResetInvalidSession();Assert.IsFalse(client.NeedsSessionRecovery);
                    await client.Connect("Recovery Test");Assert.IsNotEmpty(client.PlayerId);Assert.IsNull(await client.CurrentParty());
                    try {await client.ResetInvalidSession();Assert.Fail("A valid identity must not be discarded by recovery.");}
                    catch(ServiceException e) {Assert.AreEqual("SESSION_RESET_NOT_REQUIRED",e.Code);}
                }
            }
        }
        [Test] public void NativeCredentialRoundTripUsesAnIsolatedKeychainItem()
        {
            var store=new DeviceCredentials();string key="unity-test-"+Guid.NewGuid().ToString("N");
            try {store.Write(key,"sample");Assert.AreEqual("sample",store.Read(key));store.Write(key,"updated");Assert.AreEqual("updated",store.Read(key));}
            finally {store.Delete(key);}
            Assert.IsNull(store.Read(key));
        }
    }
}
