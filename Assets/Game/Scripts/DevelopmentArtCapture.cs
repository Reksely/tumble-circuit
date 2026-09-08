#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    // Explicit opt-in off-screen capture of our own game scene; never enabled in a release build.
    public sealed class DevelopmentArtCapture:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnableFixture()
        {
            if(Application.isBatchMode&&!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TC_ART_CAPTURE")))new GameObject("Art capture fixture").AddComponent<DevelopmentArtCapture>();
        }
        IEnumerator Start()
        {
            for(int i=0;i<30;i++)yield return null;
            var game=MatchDirector.Instance;game.GoHome();yield return null;
            var target=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);target.Create();
            var camera=game.Camera;camera.targetTexture=target;camera.aspect=1600f/900;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;}
            Canvas.ForceUpdateCanvases();yield return null;
            RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
            var previous=RenderTexture.active;RenderTexture.active=target;
            var picture=new Texture2D(1600,900,TextureFormat.RGB24,false);picture.ReadPixels(new Rect(0,0,1600,900),0,0);picture.Apply();
            string path=Environment.GetEnvironmentVariable("TC_ART_CAPTURE");Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,picture.EncodeToPNG());
            RenderTexture.active=previous;camera.targetTexture=null;Destroy(picture);target.Release();Destroy(target);Debug.Log("TC_ART_CAPTURE_COMPLETE");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit(0);
#endif
        }
    }
}
#endif
