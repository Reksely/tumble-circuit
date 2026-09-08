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
            var game=MatchDirector.Instance;
            if(int.TryParse(Environment.GetEnvironmentVariable("TC_ART_COURSE"),out int course)&&course>=0&&course<GameCatalog.Courses.Length)
            {
                game.StartMatch(PlayMode.Practice,course,15);
                for(int i=0;i<2;i++)yield return null;
                if(game.Course.BlockDash)game.Course.BlockDash.Advance(6,false);
                var pond=game.Course.Root.transform.Find("Pond garden");
                if(pond)foreach(var r in pond.GetComponentsInChildren<Renderer>())Debug.Log("TC_POND_BOUND "+r.name+" center="+r.bounds.center+" size="+r.bounds.size);
                game.Camera.transform.position=game.Course.Kind==CourseKind.Survival?new Vector3(15,16,-22):new Vector3(17,16,-20);
                game.Camera.transform.LookAt(new Vector3(0,0,game.Course.Kind==CourseKind.Survival?1:25));
                // Freeze the follow camera while capturing the authored course overview.
                game.enabled=false;
            }
            else game.GoHome();
            if(Environment.GetEnvironmentVariable("TC_LOBBY_CONNECT")=="1")
            {
                double deadline=Time.realtimeSinceStartupAsDouble+20;
                while(game.Hud.IsLobbyLoading&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                game.Hud.Home();
            }
            bool character=Environment.GetEnvironmentVariable("TC_ART_CHARACTER")=="1";
            if(character)
            {
                if(Environment.GetEnvironmentVariable("TC_ART_BODY")=="body_mallow")game.PreviewCosmetic(new TumbleCircuit.Services.CosmeticItem{id="body_mallow",slot="body"});
                game.Camera.transform.position=new Vector3(2.3f,2.5f,-6);
                game.Camera.transform.LookAt(new Vector3(2.3f,1.65f,0));
                game.enabled=false;
            }
            yield return null;
            var target=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);target.Create();
            var camera=game.Camera;camera.targetTexture=target;camera.aspect=1600f/900;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
                if(character){canvas.gameObject.SetActive(false);continue;}
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();if(scaler)scaler.enabled=false;
                canvas.scaleFactor=1;
            }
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
