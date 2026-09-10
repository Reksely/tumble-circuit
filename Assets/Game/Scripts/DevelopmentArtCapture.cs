#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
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
            if((Application.isBatchMode||Environment.GetEnvironmentVariable("TC_ART_SCREEN")=="1")&&!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TC_ART_CAPTURE")))new GameObject("Art capture fixture").AddComponent<DevelopmentArtCapture>();
        }
        IEnumerator Start()
        {
            for(int i=0;i<30;i++)yield return null;
            var game=MatchDirector.Instance;
            if(Environment.GetEnvironmentVariable("TC_ART_COURSE")=="all") {
                yield return CaptureCourseCards(game);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(0);
#else
                Application.Quit(0);
#endif
                yield break;
            }
            if(int.TryParse(Environment.GetEnvironmentVariable("TC_ART_COURSE"),out int course)&&course>=0&&course<GameCatalog.Courses.Length)
            {
                game.StartMatch(PlayMode.Practice,course,15);
                for(int i=0;i<2;i++)yield return null;
                if(game.Course.BlockDash)game.Course.BlockDash.Advance(6,false);
                if(game.Course.Prism)game.Course.Prism.Advance(20,false);
                if(game.Course.Battle)game.Course.Battle.AdvanceWaves(6,false);
                var pond=game.Course.Root.transform.Find("Pond garden");
                if(pond)foreach(var r in pond.GetComponentsInChildren<Renderer>())Debug.Log("TC_POND_BOUND "+r.name+" center="+r.bounds.center+" size="+r.bounds.size);
                game.Camera.transform.position=game.Course.Kind!=CourseKind.Race?new Vector3(15,16,-22):new Vector3(17,16,-20);
                game.Camera.transform.LookAt(new Vector3(0,0,game.Course.Kind!=CourseKind.Race?1:25));
                if(game.IsBattle){game.Camera.transform.position=new Vector3(28,31,-37);game.Camera.transform.LookAt(Vector3.zero);}
                if(game.Course.Petal){game.Camera.transform.position=new Vector3(18,23,-26);game.Camera.transform.LookAt(new Vector3(0,4,0));}
                // Freeze the follow camera while capturing the authored course overview.
                game.enabled=false;
            }
            else if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TC_ART_RESULTS"))) {
                bool round=Environment.GetEnvironmentVariable("TC_ART_RESULTS")=="round";
                game.StartMatch(round?PlayMode.GrandPrix:PlayMode.Practice,0,round?15:3,round?2:1);
                while(game.Phase==MatchPhase.Countdown)game.SendMessage("FixedUpdate");
                foreach(var runner in game.Runners.ToArray()){runner.Checkpoint=game.Course.Checkpoints.Count;game.TryFinish(runner);}
                game.enabled=false;
                for(int i=0;i<4;i++)yield return null;
            }
            else game.GoHome();
            if(Environment.GetEnvironmentVariable("TC_LOBBY_CONNECT")=="1")
            {
                double deadline=Time.realtimeSinceStartupAsDouble+20;
                while(game.Hud.IsLobbyLoading&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                game.Hud.Home();
            }
            bool courseDetail=float.TryParse(Environment.GetEnvironmentVariable("TC_ART_FOCUS_Z"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float detailZ)&&game.Course!=null;
            if(courseDetail) {
                game.Camera.transform.position=new Vector3(9,7,detailZ-12);game.Camera.transform.LookAt(new Vector3(0,.7f,detailZ));
                foreach(var hazard in game.Course.Hazards)hazard.ApplyMotion(2.4f);
                game.enabled=false;
            }
            bool effects=Environment.GetEnvironmentVariable("TC_ART_EFFECTS")=="1";
            if(effects&&game.Course!=null) {
                // A staged close-up makes the three cue silhouettes reviewable.
                for(int i=3;i<game.Runners.Count;i++)game.Runners[i].gameObject.SetActive(false);
                var focus=new Vector3(0,.1f,15);
                game.Camera.transform.position=focus+new Vector3(0,3,-8);game.Camera.transform.LookAt(focus+Vector3.up*.65f);
                var kinds=new[]{FeedbackBurst.Land,FeedbackBurst.Impact,FeedbackBurst.Pickup};
                for(int i=0;i<3;i++) {
                    game.Runners[i].Teleport(focus+Vector3.right*(i-1)*2.5f);game.Runners[i].transform.rotation=Quaternion.Euler(0,180,0);
                    WorldFeedback.Show(kinds[i],game.Runners[i].transform.position,i==1?GameCatalog.Orange:GameCatalog.Mint,1.3f,true);
                }
                foreach(var particles in game.Course.Root.GetComponentsInChildren<ParticleSystem>())particles.Simulate(.18f,false,false);
            }
            bool character=Environment.GetEnvironmentVariable("TC_ART_CHARACTER")=="1";
            bool icon=Environment.GetEnvironmentVariable("TC_ART_ICON")=="1";
            if(character)
            {
                if(Environment.GetEnvironmentVariable("TC_ART_BODY")=="body_mallow")game.PreviewCosmetic(new TumbleCircuit.Services.CosmeticItem{id="body_mallow",slot="body"});
                game.Camera.transform.position=new Vector3(2.3f,2.5f,-6);
                game.Camera.transform.LookAt(new Vector3(2.3f,1.65f,0));
                if(icon) {
                    game.Camera.transform.position=new Vector3(2.3f,2.3f,-3.8f);
                    game.Camera.transform.LookAt(new Vector3(2.3f,1.65f,0));
                }
                game.enabled=false;
            }
            yield return null;
            if(character&&Enum.TryParse<CourierPose>(Environment.GetEnvironmentVariable("TC_ART_POSE"),out var pose))
                foreach(var animation in FindObjectsByType<CourierAnimation>(FindObjectsSortMode.None)) {
                    animation.ManualPreview=true;
                    float blink=Environment.GetEnvironmentVariable("TC_ART_BLINK")=="1"?.04f:1;
                    animation.RenderPose(pose,8.6f,1.4f,blink);
                }
            DevelopmentLookPreview.Apply(Environment.GetEnvironmentVariable("TC_LOOK_PREVIEW"),game.Camera);
            if(Environment.GetEnvironmentVariable("TC_ART_SCREEN")=="1") {
                foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if(character||courseDetail)canvas.gameObject.SetActive(false);
                string screenshot=Environment.GetEnvironmentVariable("TC_ART_CAPTURE");
                Directory.CreateDirectory(Path.GetDirectoryName(screenshot));
                // Use the normal camera loop, including its real post-processing and
                // display conversion, for comparable visual-option screenshots.
                for(int i=0;i<12;i++)yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(screenshot);
                for(int i=0;i<12;i++)yield return new WaitForEndOfFrame();
                Debug.Log("TC_ART_CAPTURE_COMPLETE");Application.Quit(0);yield break;
            }
            int width=icon?1024:1600,height=icon?1024:900;
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);target.Create();
            var camera=game.Camera;camera.targetTexture=target;camera.aspect=(float)width/height;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
                if(character||effects||courseDetail){canvas.gameObject.SetActive(false);continue;}
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();if(scaler)scaler.enabled=false;
                canvas.scaleFactor=1;
            }
            Canvas.ForceUpdateCanvases();yield return null;
            bool animate=character&&Environment.GetEnvironmentVariable("TC_ART_ANIMATION")=="1";
            string path=Environment.GetEnvironmentVariable("TC_ART_CAPTURE");Directory.CreateDirectory(Path.GetDirectoryName(path));
            string framesPath=Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-frames");
            if(animate)Directory.CreateDirectory(framesPath);
            var previous=RenderTexture.active;
            var picture=new Texture2D(width,height,TextureFormat.RGB24,false);
            var animations=FindObjectsByType<CourierAnimation>(FindObjectsSortMode.None);
            string emoteRequest=Environment.GetEnvironmentVariable("TC_ART_EMOTE");
            if(!string.IsNullOrEmpty(emoteRequest))
            {
                // The authored clips are covered numerically but had never been looked at.
                // Sample each one at even phases so a whole performance reads from stills.
                CourierEmote[] wanted;
                if(emoteRequest=="all")wanted=new[]{CourierEmote.Hop,CourierEmote.Wave,CourierEmote.Cheer,CourierEmote.Run,CourierEmote.Twirl,CourierEmote.Hug,CourierEmote.Shy};
                else if(Enum.TryParse<CourierEmote>(emoteRequest,out var single))wanted=new[]{single};
                else wanted=new CourierEmote[0];
                int samples=int.TryParse(Environment.GetEnvironmentVariable("TC_ART_EMOTE_SAMPLES"),out int requested)?Mathf.Max(2,requested):8;
                Directory.CreateDirectory(framesPath);
                foreach(var emote in wanted)
                {
                    float duration=animations.Length>0?animations[0].EmoteDuration(emote):0;
                    if(duration<=0){Debug.Log("TC_ART_EMOTE_MISSING "+emote);continue;}
                    for(int step=0;step<samples;step++)
                    {
                        float elapsed=duration*(step+.5f)/samples;
                        foreach(var animation in animations)
                        {
                            animation.ManualPreview=true;
                            animation.RenderPose(CourierPose.Idle,0,1.4f,1,0,false,1);
                            animation.PreviewEmoteAt(emote,elapsed);
                        }
                        yield return null;
                        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                        RenderTexture.active=target;picture.ReadPixels(new Rect(0,0,width,height),0,0);picture.Apply();
                        File.WriteAllBytes(Path.Combine(framesPath,emote+"-"+step.ToString("00")+".png"),picture.EncodeToPNG());
                    }
                    Debug.Log("TC_ART_EMOTE_CAPTURED "+emote+" duration="+duration.ToString("F2")+" samples="+samples);
                }
                RenderTexture.active=previous;camera.targetTexture=null;Destroy(picture);target.Release();Destroy(target);Debug.Log("TC_ART_CAPTURE_COMPLETE");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(0);
#else
                Application.Quit(0);
#endif
                yield break;
            }
            CourierPose[] sequence={CourierPose.Idle,CourierPose.Run,CourierPose.Jump,CourierPose.Dive,CourierPose.Fall,CourierPose.Celebrate,CourierPose.Stunned,CourierPose.Out};
            for(int frame=0;frame<(animate?sequence.Length*30:1);frame++) {
                if(animate)foreach(var animation in animations) {
                    animation.ManualPreview=true;
                    float t=frame/30f,blinkPhase=t%2.4f;
                    float open=blinkPhase<.18f?1-Mathf.Sin(blinkPhase/.18f*Mathf.PI)*.96f:1;
                    animation.RenderPose(sequence[frame/30],8.6f,t+1.4f,open,0,false,1f/30);
                }
                yield return null;
                // Batch mode does not run the normal camera loop. Render any live UI portraits first.
                foreach(var portrait in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                    if(portrait!=camera&&portrait.enabled&&portrait.targetTexture)
                        RenderPipeline.SubmitRenderRequest(portrait,new UniversalRenderPipeline.SingleCameraRequest{destination=portrait.targetTexture});
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                RenderTexture.active=target;picture.ReadPixels(new Rect(0,0,width,height),0,0);picture.Apply();
                File.WriteAllBytes(animate?Path.Combine(framesPath,"frame-"+frame.ToString("000")+".png"):path,picture.EncodeToPNG());
                if(animate&&frame==0)File.WriteAllBytes(path,picture.EncodeToPNG());
            }
            RenderTexture.active=previous;camera.targetTexture=null;Destroy(picture);target.Release();Destroy(target);Debug.Log("TC_ART_CAPTURE_COMPLETE");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit(0);
#endif
        }
        IEnumerator CaptureCourseCards(MatchDirector game)
        {
            string folder=Environment.GetEnvironmentVariable("TC_ART_CAPTURE");Directory.CreateDirectory(folder);
            Vector3[] positions={new Vector3(15,15,0),new Vector3(22,23,-5),new Vector3(14,16,13),new Vector3(15,17,-21),new Vector3(16,15,-19),new Vector3(16,18,16),new Vector3(13,13,18),new Vector3(15,18,-22),new Vector3(28,31,-37),new Vector3(17,22,-25),new Vector3(19,23,-28)};
            Vector3[] targets={new Vector3(0,.5f,34),new Vector3(0,1,50),new Vector3(0,.5f,44),Vector3.zero,new Vector3(0,1,2),new Vector3(0,-1,52),new Vector3(0,1,48),Vector3.zero,Vector3.zero,Vector3.zero,new Vector3(0,4,0)};
            var target=new RenderTexture(768,432,24,RenderTextureFormat.ARGB32);target.Create();
            var picture=new Texture2D(768,432,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try {
                for(int course=0;course<GameCatalog.Courses.Length;course++) {
                    if(int.TryParse(Environment.GetEnvironmentVariable("TC_ART_CARD_ONLY"),out int only)&&course!=only)continue;
                    game.StartMatch(PlayMode.Practice,course,0);game.enabled=false;
                    foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.gameObject.SetActive(false);
                    foreach(var runner in game.Runners)runner.gameObject.SetActive(false);
                    yield return null;
                    foreach(var hazard in game.Course.Hazards)hazard.ApplyMotion(2.4f);
                    if(game.Course.BlockDash)game.Course.BlockDash.Advance(6,false);
                    if(game.Course.Rush)game.Course.Rush.Advance(2.4f,false);
                    if(game.Course.Battle)game.Course.Battle.AdvanceWaves(6,false);
                    if(game.Course.Prism)game.Course.Prism.Advance(27,false);
                    if(game.Course.Barrage)game.Course.Barrage.Advance(47,false);
                    var camera=game.Camera;
                    if(game.Course.Kind==CourseKind.Race) {
                        // Feature the extended route's distinctive encounter, not a
                        // stale departure-only image after the course grows.
                        camera.transform.position=new Vector3(course==0?16:15,15,course>=11?18:156);
                        camera.transform.LookAt(new Vector3(0,1,course>=11?52:course==0?182:184));
                    } else {camera.transform.position=course<positions.Length?positions[course]:new Vector3(16,19,-24);camera.transform.LookAt(course<targets.Length?targets[course]:Vector3.zero);}
                    camera.fieldOfView=52;camera.aspect=16f/9;camera.targetTexture=target;
                    for(int warmup=0;warmup<3;warmup++)yield return null;
                    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                    RenderTexture.active=target;picture.ReadPixels(new Rect(0,0,768,432),0,0);picture.Apply();
                    File.WriteAllBytes(Path.Combine(folder,"Course"+course+".png"),picture.EncodeToPNG());
                    Debug.Log("TC_COURSE_CARD_CAPTURED "+course+" "+GameCatalog.Courses[course].Name);
                    camera.targetTexture=null;
                }
            }finally{RenderTexture.active=previous;game.Camera.targetTexture=null;Destroy(picture);target.Release();Destroy(target);}
        }
    }
}
#endif
