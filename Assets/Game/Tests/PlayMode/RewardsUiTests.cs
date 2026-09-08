using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Services;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class RewardsUiTests
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static Button Button(string name)=>UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name==name);
        static void Set(GameHud hud,string name,object value)=>typeof(GameHud).GetField(name,Flags).SetValue(hud,value);
        static void Show(GameHud hud,string name)=>typeof(GameHud).GetMethod(name,Flags).Invoke(hud,null);
        static void Capture(MatchDirector game,string name)
        {
            string directory=Environment.GetEnvironmentVariable("TC_UI_CAPTURE");if(string.IsNullOrEmpty(directory))return;
            var canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c=>c.name=="Festival UI");
            var camera=game.Camera;var original=camera.targetTexture;var mode=canvas.renderMode;var worldCamera=canvas.worldCamera;
            float plane=canvas.planeDistance;var target=new RenderTexture(1600,900,24);var previous=RenderTexture.active;
            try {
                camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
                Directory.CreateDirectory(directory);File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
            }finally{camera.targetTexture=original;canvas.renderMode=mode;canvas.worldCamera=worldCamera;canvas.planeDistance=plane;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);}
        }
        [UnityTest] public IEnumerator RewardsShowRealInventoryReachableTiersAndSeparateMissionPeriods()
        {
            var game=MatchDirector.Instance;if(!game)game=new GameObject("Rewards UI game").AddComponent<MatchDirector>();yield return null;game.GoHome();yield return null;
            var hud=game.Hud;while(hud.IsLobbyLoading)yield return null;
            var previous=typeof(GameHud).GetField("service",Flags).GetValue(hud);
            using(var client=new GameServiceClient("https://rewards-ui.invalid",new DeviceCredentials())) {
                typeof(GameServiceClient).GetProperty("Profile").SetValue(client,new ServiceProfile{name="Rookie",bolts=400,xp=420,inventory=new[]{"body_cloud","body_mallow","paint_tangerine"},equipment=new[]{new EquippedItem{slot="body",cosmetic_id="body_cloud"},new EquippedItem{slot="paint",cosmetic_id="paint_tangerine"}}});
                var catalog=new CatalogResponse{cosmetics=new[]{
                    new CosmeticItem{id="body_cloud",name="Cloud",slot="body",rarity="standard"},new CosmeticItem{id="body_mallow",name="Mallow",slot="body",rarity="standard"},
                    new CosmeticItem{id="paint_lilac",name="Lilac",slot="paint",rarity="rare",price=150},new CosmeticItem{id="head_orbit",name="Orbit Audio",slot="head",rarity="rare",price=250},
                    new CosmeticItem{id="back_jets",name="Twin Thrusters",slot="back",rarity="rare",price=300},new CosmeticItem{id="head_crown",name="Signal Crown",slot="head",rarity="epic",price=500}}};
                Set(hud,"service",client);Set(hud,"serviceBusy",true);Set(hud,"serviceCatalog",catalog);
                try {
                    Set(hud,"wardrobeShop",true);Set(hud,"wardrobeSlot","featured");Set(hud,"previewCosmetic",null);Show(hud,"OnlineGarageScreen");for(int f=0;f<8;f++)yield return null;
                    Assert.IsNotNull(Button("BUY · 150 BOLTS"));Assert.IsNotNull(Button("Cosmetic head_crown"));Capture(game,"shop");
                    var pass=new PassResponse{season="2026-09",title="Garden Pass",serverTime="2026-09-08T12:00:00Z",endsAt="2026-10-01T00:00:00Z",xp=420,level=2,cost=800,tiers=Enumerable.Range(1,12).Select(t=>new PassTier{tier=t,xp=t*150,freeBolts=40,premiumBolts=65,cosmetic=t==3?"paint_lilac":t==6?"head_orbit":t==9?"back_jets":t==12?"head_crown":null,freeClaimed=t==1}).ToArray()};
                    Set(hud,"seasonPass",pass);Set(hud,"passPage",0);Show(hud,"PassScreen");for(int f=0;f<6;f++)yield return null;
                    Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Count(b=>b.name=="CLAIM"&&b.interactable));Capture(game,"pass-free");
                    Button("›").onClick.Invoke();yield return null;Button("›").onClick.Invoke();yield return null;
                    Assert.IsFalse(Button("›").interactable);Assert.IsNotNull(GameObject.Find("Tier 12 premium"));Capture(game,"pass-final");
                    Show(hud,"PassUnlockScreen");for(int f=0;f<6;f++)yield return null;Capture(game,"pass-unlock");
                    Set(hud,"missions",new MissionsResponse{serverTime=pass.serverTime,missions=Enumerable.Range(0,6).Select(i=>new MissionItem{id="mission"+i,period=i<3?"daily":"weekly",title=i%3==0?"Play 3 matches":i%3==1?"Reach the final":"Win a match",metric=i%3==0?"matches":i%3==1?"finishes":"wins",progress=i%3,target=3,bolts=40,xp=80,endsAt=pass.endsAt}).ToArray()});
                    Set(hud,"missionPeriod","daily");Show(hud,"MissionsScreen");yield return null;
                    Assert.AreEqual(3,UnityEngine.Object.FindObjectsByType<LobbyPanel>(FindObjectsSortMode.None).Count(p=>p.name.StartsWith("Mission ")));Capture(game,"missions");
                    Button("WEEKLY").onClick.Invoke();yield return null;Assert.IsNotNull(GameObject.Find("Mission mission5"));
                    Set(hud,"serviceEvents",new EventsResponse{events=Enumerable.Range(0,4).Select(i=>new EventItem{id="event"+i,title=i==0?"Petal Party":i==1?"Block Festival":"Prism Picnic",starts_at="2026-09-01T00:00:00Z",ends_at=pass.endsAt,metric="matches",target=3,progress=i,reward_bolts=100,playlist=new[]{i==0?10:i==1?4:9}}).ToArray()});
                    Set(hud,"eventServerTime",new DateTime(2026,9,8,12,0,0,DateTimeKind.Utc));Set(hud,"eventsReceivedAt",Time.realtimeSinceStartupAsDouble);Show(hud,"EventsScreen");yield return null;
                    Capture(game,"events");Assert.AreEqual(3,UnityEngine.Object.FindObjectsByType<LobbyPanel>(FindObjectsSortMode.None).Count(p=>p.name.StartsWith("Event event")));
                    Button("›").onClick.Invoke();yield return null;Assert.IsNotNull(GameObject.Find("Event event3"));
                    Show(hud,"ModeHub");yield return null;Capture(game,"modes");
                    foreach(string title in new[]{"CLASSIC","TEAMS","GRAND PRIX","ENDLESS BLOCKS","SURVIVAL","BLOOM BATTLE"})Assert.IsNotNull(Button(title));
                }finally{Set(hud,"service",previous);Set(hud,"serviceBusy",false);game.GoHome();}
            }
            yield return null;
        }
    }
}
