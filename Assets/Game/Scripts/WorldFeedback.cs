using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    public enum FeedbackBurst { Jump, Land, Dive, Impact, Pickup, Qualify, Departure }

    // Two reusable systems per course; presentation never changes physics or gameplay RNG.
    public sealed class WorldFeedback : MonoBehaviour
    {
        public const int ParticlesPerSystem=96;
        readonly ParticleSystem[] systems=new ParticleSystem[2];
        readonly Material[] materials=new Material[2];
        public int BurstCount {get;private set;}
        public int LiveParticles=>(systems[0]?systems[0].particleCount:0)+(systems[1]?systems[1].particleCount:0);
        public static bool Available=>SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null
            &&(!Application.isBatchMode||Environment.GetEnvironmentVariable("TC_ART_EFFECTS")=="1")
            &&!(MatchDirector.Instance?.Profile?.reducedMotion??false);

        public static void Show(FeedbackBurst kind,Vector3 position,Color color,float strength=1,bool local=false)
        {
            var game=MatchDirector.Instance;
            if(!Available||!game||game.Course?.Root==null||!game.Course.Root.activeInHierarchy)return;
            if(!local&&game.Camera&&(game.Camera.transform.position-position).sqrMagnitude>45*45)return;
            var world=game.Course.Root.GetComponent<WorldFeedback>();
            if(!world)world=game.Course.Root.AddComponent<WorldFeedback>();
            world.Emit(kind,position,color,strength,local);
        }
        ParticleSystem System(int shape)
        {
            if(systems[shape])return systems[shape];
            var shader=Resources.Load<Shader>("GardenFeedback");if(!shader)return null;
            var go=new GameObject(shape==0?"Soft dust particles":"Star particles");go.transform.SetParent(transform,false);
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.playOnAwake=false;main.loop=true;main.duration=1;main.startSpeed=0;
            main.startLifetime=.6f;main.maxParticles=ParticlesPerSystem;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=shape==0?-.08f:.35f;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(8123+shape);
            var emission=ps.emission;emission.enabled=false;var form=ps.shape;form.enabled=false;
            var colors=ps.colorOverLifetime;colors.enabled=true;
            var fade=new Gradient();fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.65f,.55f),new GradientAlphaKey(0,1)});
            colors.color=fade;
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.55f),new Keyframe(.3f,1),new Keyframe(1,.2f)));
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            materials[shape]=new Material(shader){name=shape==0?"Soft cream dust":"Pastel star glints"};materials[shape].SetFloat("_Shape",shape);
            renderer.sharedMaterial=materials[shape];renderer.maxParticleSize=.035f;
            systems[shape]=ps;ps.Play();
            var camera=MatchDirector.Instance?.Camera;if(camera)camera.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            return ps;
        }
        void Emit(FeedbackBurst kind,Vector3 position,Color color,float strength,bool local)
        {
            bool star=kind==FeedbackBurst.Impact||kind==FeedbackBurst.Pickup||kind==FeedbackBurst.Qualify;
            var ps=System(star?1:0);if(!ps)return;
            int count=kind==FeedbackBurst.Qualify?12:kind==FeedbackBurst.Jump?3:kind==FeedbackBurst.Departure?8:6;
            if(!local)count=Mathf.Max(2,count/2);
            if(!local&&ps.particleCount>ParticlesPerSystem-count)return;
            BurstCount++;strength=Mathf.Clamp(strength,.5f,1.3f);
            for(int i=0;i<count;i++) {
                float angle=i*Mathf.PI*2/count+BurstCount*2.39996f;
                var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                bool departure=kind==FeedbackBurst.Departure;
                float height=star?1.15f:departure?.65f:.12f;
                var particle=new ParticleSystem.EmitParams {
                    position=position+Vector3.up*height+radial*(star?.8f:.45f),
                    velocity=radial*(star?1.1f:.75f)*strength+Vector3.up*(star?1.5f:departure?.6f:.15f),
                    startLifetime=star?.7f:departure?.55f:.4f,
                    startSize=(star?.23f:departure?.5f:.35f)*strength,
                    startColor=star?Color.Lerp(color,GameCatalog.Cream,(i%3)*.2f):new Color(1,.95f,.85f,.55f),
                    rotation=angle*Mathf.Rad2Deg,randomSeed=(uint)(BurstCount*31+i+1)
                };
                ps.Emit(particle,1);
            }
        }
        void OnDestroy(){foreach(var material in materials)if(material)Destroy(material);}
    }
}
