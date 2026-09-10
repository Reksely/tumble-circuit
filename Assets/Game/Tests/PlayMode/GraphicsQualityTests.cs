using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit.Tests
{
    public sealed class GraphicsQualityTests
    {
        // iPhone 17 Pro Max as Unity reports it: Metal, 12 GB, 6 cores, 2868x1320.
        static DeviceCapability IPhone17ProMax()=>new DeviceCapability{Mobile=true,SystemMemoryMB=11500,GraphicsMemoryMB=8000,ProcessorCount=6,PixelCount=2868*1320,Api=GraphicsDeviceType.Metal};
        static DeviceCapability BudgetPhone()=>new DeviceCapability{Mobile=true,SystemMemoryMB=2048,GraphicsMemoryMB=512,ProcessorCount=4,PixelCount=1600*720,Api=GraphicsDeviceType.OpenGLES3};
        static DeviceCapability Workstation()=>new DeviceCapability{Mobile=false,SystemMemoryMB=24576,GraphicsMemoryMB=16000,ProcessorCount=10,PixelCount=3456*2234,Api=GraphicsDeviceType.Metal};
        static DeviceCapability OldLaptop()=>new DeviceCapability{Mobile=false,SystemMemoryMB=4096,GraphicsMemoryMB=512,ProcessorCount=2,PixelCount=1366*768,Api=GraphicsDeviceType.OpenGLCore};

        [Test] public void AutoResolvesDeterministicallyFromCapability()
        {
            Assert.AreEqual(GraphicsTier.High,GraphicsQuality.Resolve(Workstation()));
            Assert.AreEqual(GraphicsTier.Low,GraphicsQuality.Resolve(OldLaptop()));
            Assert.AreEqual(GraphicsTier.Low,GraphicsQuality.Resolve(BudgetPhone()));
            Assert.AreEqual(GraphicsTier.Medium,GraphicsQuality.Resolve(IPhone17ProMax()),"A flagship phone is neither pinned to Low nor handed desktop settings.");
            Assert.AreEqual(GraphicsQuality.Resolve(IPhone17ProMax()),GraphicsQuality.Resolve(IPhone17ProMax()),"Same inputs, same answer.");
            Assert.AreNotEqual(GraphicsTier.Auto,GraphicsQuality.Resolve(Workstation()),"Auto always resolves to a concrete tier.");
            var unknown=new DeviceCapability{Mobile=false,Api=GraphicsDeviceType.Direct3D11};
            Assert.AreEqual(GraphicsTier.Low,GraphicsQuality.Resolve(unknown),"A runtime that reports nothing is treated as modest, not as a workstation.");
        }

        [Test] public void AMobileShapedDeviceNeverResolvesAboveTheConservativeCap()
        {
            Assert.Less(GraphicsQuality.MobileAutoCap,GraphicsTier.High,"The cap must exclude the heaviest tier.");
            var apis=new[]{GraphicsDeviceType.Metal,GraphicsDeviceType.Vulkan,GraphicsDeviceType.OpenGLES3};
            foreach(int ram in new[]{1024,3072,6144,12288,32768})foreach(int cores in new[]{2,4,8,12})foreach(int vram in new[]{0,1024,8000,32000})foreach(var api in apis) {
                var device=new DeviceCapability{Mobile=true,SystemMemoryMB=ram,GraphicsMemoryMB=vram,ProcessorCount=cores,PixelCount=2868*1320,Api=api};
                var tier=GraphicsQuality.Resolve(device);
                Assert.LessOrEqual(tier,GraphicsQuality.MobileAutoCap,$"ram {ram} cores {cores} vram {vram} {api}");
                Assert.AreNotEqual(GraphicsTier.Auto,tier);
            }
        }

        [Test] public void MobilePresetsStayConservativeNextToDesktopOnes()
        {
            foreach(var tier in new[]{GraphicsTier.Low,GraphicsTier.Medium,GraphicsTier.High}) {
                var phone=GraphicsQuality.Preset(tier,true);var desktop=GraphicsQuality.Preset(tier,false);
                Assert.LessOrEqual(phone.RenderScale,desktop.RenderScale,tier.ToString());
                Assert.That(phone.TargetFrameRate,Is.InRange(30,60),tier+": a phone is paced at 30 or 60, never at the panel's 120.");
                Assert.AreEqual(0,phone.VSync,tier+": mobile pacing comes from targetFrameRate.");
            }
            var low=GraphicsQuality.Preset(GraphicsTier.Low,true);var medium=GraphicsQuality.Preset(GraphicsTier.Medium,true);var high=GraphicsQuality.Preset(GraphicsTier.High,true);
            Assert.Less(low.RenderScale,medium.RenderScale);Assert.Less(medium.RenderScale,high.RenderScale);
            Assert.Less(low.ShadowDistance,medium.ShadowDistance);Assert.Less(medium.ShadowDistance,high.ShadowDistance);
            Assert.IsFalse(low.PostProcessing);Assert.IsTrue(medium.PostProcessing);Assert.Less(low.Cascades,high.Cascades);Assert.Less(low.Msaa,high.Msaa);
        }

        [Test] public void ExplicitOverrideSurvivesASaveLoadRoundTripAndBeatsAuto()
        {
            string path=ProfileStore.SavePath,backup=path+".test-backup";
            bool existed=File.Exists(path);if(existed)File.Copy(path,backup,true);
            try {
                var profile=ProfileStore.Load();
                profile.GraphicsTier=GraphicsTier.High;Assert.IsTrue(ProfileStore.Save(profile));
                var loaded=ProfileStore.Load();
                Assert.AreEqual(GraphicsTier.High,loaded.GraphicsTier,"The explicit pick survives a restart.");
                Assert.AreEqual(GraphicsTier.High,GraphicsQuality.Effective(loaded,GraphicsTier.Low),"An override beats whatever Auto would have chosen.");
                StringAssert.Contains("\"graphicsQuality\": 3",File.ReadAllText(path));
                profile.GraphicsTier=GraphicsTier.Auto;Assert.IsTrue(ProfileStore.Save(profile));
                loaded=ProfileStore.Load();
                Assert.AreEqual(GraphicsTier.Auto,loaded.GraphicsTier);
                Assert.AreEqual(GraphicsTier.Low,GraphicsQuality.Effective(loaded,GraphicsTier.Low),"Auto follows the resolved tier.");
                StringAssert.Contains("\"graphicsQuality\": 0",File.ReadAllText(path),"Auto is written to disk as a value in its own right.");
                Assert.AreEqual(GraphicsTier.Auto,new ProfileData{graphicsQuality=99}.GraphicsTier,"Garbage on disk falls back to Auto rather than a random tier.");
            }
            finally {
                if(existed)File.Copy(backup,path,true);else if(File.Exists(path))File.Delete(path);
                if(File.Exists(backup))File.Delete(backup);
            }
        }

        [Test] public void ApplyingATierChangesTheRendererValuesItClaimsToChange()
        {
            if(!GraphicsQuality.ReadBack(out var before))Assert.Ignore("No URP asset is active in this test environment.");
            try {
                var low=GraphicsQuality.Apply(GraphicsTier.Low,false);
                Assert.AreEqual(GraphicsTier.Low,GraphicsQuality.Applied);
                Assert.IsTrue(GraphicsQuality.ReadBack(out var now));
                Assert.AreEqual(low.RenderScale,now.RenderScale,.001f);Assert.AreEqual(low.ShadowDistance,now.ShadowDistance,.001f);
                Assert.AreEqual(1,now.Cascades);Assert.AreEqual(1,now.Msaa);Assert.AreEqual(512,now.ShadowmapResolution);Assert.IsFalse(now.Hdr);
                Assert.AreEqual(60,now.TargetFrameRate);Assert.AreEqual(0,now.VSync);
                var high=GraphicsQuality.Apply(GraphicsTier.High,false);
                Assert.AreEqual(GraphicsTier.High,GraphicsQuality.Applied);
                Assert.IsTrue(GraphicsQuality.ReadBack(out now));
                Assert.AreEqual(1,now.RenderScale,.001f);Assert.AreEqual(high.ShadowDistance,now.ShadowDistance,.001f);
                Assert.AreEqual(4,now.Cascades);Assert.AreEqual(4,now.Msaa);Assert.AreEqual(2048,now.ShadowmapResolution);Assert.IsTrue(now.Hdr);
                // Raising the tier must not change how fast the game is paced: every tier holds
                // the 60 the game has always run at, so High cannot quietly double a 120Hz load.
                Assert.AreEqual(60,now.TargetFrameRate,"Desktop High keeps the established 60 pacing.");
                Assert.AreEqual(0,now.VSync,"Pacing comes from targetFrameRate on every tier.");
                var phoneHigh=GraphicsQuality.Apply(GraphicsTier.High,true);
                Assert.IsTrue(GraphicsQuality.ReadBack(out now));
                Assert.AreEqual(60,now.TargetFrameRate,"Even explicit High on a phone stays at 60.");
                Assert.AreEqual(phoneHigh.TargetFrameRate,now.TargetFrameRate);Assert.AreEqual(0,now.VSync);
                Assert.AreNotEqual(low.RenderScale,high.RenderScale,"Tiers differ in what they render, not only in name.");
            }
            finally { GraphicsQuality.Write(before); }
        }
    }
}
