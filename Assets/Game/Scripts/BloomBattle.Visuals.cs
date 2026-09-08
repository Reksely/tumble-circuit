using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit
{
    public sealed partial class BloomBattle
    {
        readonly Transform[,] flowers=new Transform[2,4],petals=new Transform[2,6],bombs=new Transform[2,3];
        readonly GameObject[,] attackRoots=new GameObject[2,7];
        readonly LineRenderer[] twisters=new LineRenderer[2],rings=new LineRenderer[2],beams=new LineRenderer[2];
        readonly LineRenderer[,] bombWarnings=new LineRenderer[2,3],windStreaks=new LineRenderer[2,8];
        readonly Transform[] beamBugs=new Transform[2];
        Transform Flower(string name,Transform owner,Color color,float size)
        {
            var root=new GameObject(name).transform;root.SetParent(owner,false);
            var prefab=Resources.Load<GameObject>("BloomPickup");
            if(prefab) {
                var model=Instantiate(prefab,root,false);model.transform.localScale=Vector3.one*size;
                foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterial=WorldArt.Material(r.name.Contains("Center")?GameCatalog.Cream:color);
            }else WorldArt.Shape(name,PrimitiveType.Sphere,Vector3.zero,Vector3.one*size,color,root,false);
            return root;
        }
        static LineRenderer Line(Transform owner,string name,int points,float width,Color color)
        {
            var go=new GameObject(name);go.transform.SetParent(owner,false);var line=go.AddComponent<LineRenderer>();
            line.useWorldSpace=false;line.positionCount=points;line.startWidth=line.endWidth=width;line.numCapVertices=4;line.numCornerVertices=4;
            line.sharedMaterial=WorldArt.Material(color);line.shadowCastingMode=ShadowCastingMode.Off;return line;
        }
        static void Circle(LineRenderer line,float radius,Vector3 center)
        {
            for(int i=0;i<line.positionCount;i++){float a=i*Mathf.PI*2/(line.positionCount-1);line.SetPosition(i,center+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}
        }
        void BuildVisuals()
        {
            for(int team=0;team<2;team++) {
                for(int id=0;id<4;id++)flowers[team,id]=Flower("Team "+team+" charge flower "+id,transform,id==3?GameCatalog.Hex("FFD45B"):GameCatalog.Hex("DCECF4"),id==3?1.35f:1);
                for(int attack=1;attack<7;attack++) {
                    var root=new GameObject("Team "+team+" "+AttackName((BattleAttack)attack));root.transform.SetParent(transform,false);root.transform.localPosition=Origin(team);root.SetActive(false);attackRoots[team,attack]=root;
                }
                var shower=attackRoots[team,(int)BattleAttack.PetalShower].transform;
                for(int i=0;i<6;i++)petals[team,i]=Flower("Falling slip flower",shower,GameCatalog.Hex("F68FBF"),1.7f);
                twisters[team]=Line(attackRoots[team,(int)BattleAttack.Twister].transform,"Twisting wind",80,.23f,new Color(.65f,.94f,.88f));
                var pollen=attackRoots[team,(int)BattleAttack.PollenBombs].transform;
                for(int i=0;i<3;i++) {
                    bombs[team,i]=WorldArt.Shape("Pollen puff",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.9f,new Color(1,.78f,.24f),pollen,false).transform;
                    bombWarnings[team,i]=Line(pollen,"Burst warning",49,.09f,new Color(1,.45f,.38f));
                }
                var wind=attackRoots[team,(int)BattleAttack.Sidewind].transform;
                for(int i=0;i<8;i++)windStreaks[team,i]=Line(wind,"Sidewind streak",4,.08f,new Color(.65f,.95f,1));
                rings[team]=Line(attackRoots[team,(int)BattleAttack.RibbonRing].transform,"Danger ribbon",97,.22f,new Color(1,.28f,.55f));
                var beamRoot=attackRoots[team,(int)BattleAttack.FireflyBeam].transform;
                beams[team]=Line(beamRoot,"Tracking beam",2,.17f,new Color(1,.89f,.28f));
                beamBugs[team]=Flower("Firefly crown",beamRoot,new Color(.72f,1,.38f),1.4f);
            }
        }
        void RefreshVisuals()
        {
            if(!match||!flowers[0,0])return;
            for(int team=0;team<2;team++) {
                var s=sides[team];float age=match.Elapsed-s.AttackStart-WarningTime;
                for(int id=0;id<4;id++) {
                    var flower=flowers[team,id];flower.gameObject.SetActive(Available(team,id));
                    flower.localPosition=PickupPosition(team,id,s.Cycle)+Vector3.up*(Mathf.Sin(match.Elapsed*3+id)*.12f);
                    flower.localRotation=Quaternion.Euler(0,Mathf.Sin(match.Elapsed*2+id)*25,0);
                }
                for(int attack=1;attack<7;attack++)attackRoots[team,attack].SetActive((int)s.Attack==attack);
                if(s.Attack==BattleAttack.None)continue;
                float t=Mathf.Max(0,age);
                switch(s.Attack) {
                    case BattleAttack.PetalShower:
                        for(int i=0;i<6;i++){var p=ScatterPoint(team,s.AttackSerial,i)-Origin(team);p.y=Mathf.Lerp(9,.18f,Mathf.Clamp01(t/1.3f));petals[team,i].localPosition=p;petals[team,i].localRotation=Quaternion.Euler(t<1.3f?20+t*140:90,i*57+t*25,0);}break;
                    case BattleAttack.Twister:
                        var center=TwisterPoint(team,t)-Origin(team);
                        for(int i=0;i<80;i++){float fraction=i/79f,a=fraction*Mathf.PI*10+t*7,radius=.35f+fraction*1.5f;twisters[team].SetPosition(i,center+new Vector3(Mathf.Cos(a)*radius,fraction*5,Mathf.Sin(a)*radius));}break;
                    case BattleAttack.PollenBombs:
                        for(int i=0;i<3;i++) {
                            float burst=2+i*2;var target=ScatterPoint(team,s.AttackSerial,i)-Origin(team);
                            bool visible=t<burst+.65f;bombs[team,i].gameObject.SetActive(visible);bombWarnings[team,i].gameObject.SetActive(t<burst);
                            Circle(bombWarnings[team,i],3.6f,target);
                            float flight=Mathf.Clamp01((t-(burst-1.8f))/1.8f);var position=Vector3.Lerp(new Vector3(-9,3,10),target+Vector3.up*.5f,flight)+Vector3.up*(Mathf.Sin(flight*Mathf.PI)*5);
                            bombs[team,i].localPosition=position;bombs[team,i].localScale=Vector3.one*(t<burst?.9f:Mathf.Lerp(.9f,7.2f,(t-burst)/.65f));
                        }break;
                    case BattleAttack.Sidewind:
                        for(int i=0;i<8;i++){float x=Mathf.Repeat(t*8+i*2.3f,19)-9;var p=new Vector3(x,.6f+(i%3)*.4f,-7+i*2);
                            var line=windStreaks[team,i];line.SetPosition(0,p+Vector3.left*2);line.SetPosition(1,p);line.SetPosition(2,p+new Vector3(-.6f,0,.4f));line.SetPosition(3,p);}break;
                    case BattleAttack.RibbonRing:
                        for(int i=0;i<97;i++){float a=i*Mathf.PI*2/96;rings[team].SetPosition(i,new Vector3(Mathf.Cos(a)*6.5f,2.1f+Mathf.Sin(a)*2.1f,RingZ(t)));}break;
                    case BattleAttack.FireflyBeam:
                        var point=s.AttackPoint-Origin(team);beams[team].SetPosition(0,point);beams[team].SetPosition(1,point+Vector3.up*7);beamBugs[team].localPosition=point+Vector3.up*7;beamBugs[team].localRotation=Quaternion.Euler(0,t*90,0);break;
                }
            }
        }
    }
}
