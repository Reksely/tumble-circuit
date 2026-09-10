using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        RectTransform touchControls, spectatorControls, raceIntro, desktopAbility;
        Text spectatorName, abilityStatus, matchDetail;
        HudSymbol dashRing;
        Button touchDash, recenterView, spectatorLeave;
        bool previewTouchControls;
        public bool TouchControlsVisible => touchControls && touchControls.gameObject.activeInHierarchy;
        public bool SpectatorControlsVisible => spectatorControls && spectatorControls.gameObject.activeInHierarchy;
        static readonly Color hudBackground = new Color(.07f,.14f,.25f,.70f);

        HudSymbol Symbol(Transform parent, string name, HudSymbol.Shape shape, float x, float y, float size, Color color)
        {
            var rect = Rect(parent,x,y,size,size,name);
            var symbol = rect.gameObject.AddComponent<HudSymbol>();
            symbol.Icon=shape; symbol.color=color; symbol.raycastTarget=false; return symbol;
        }
        Button CircleControl(Transform parent, string name, float x, float y, float size, HudSymbol.Shape shape, System.Action action)
        {
            var button=Button(parent,"",x,y,size,size,hudBackground,action);
            button.name=name;button.GetComponent<RoundedPanel>().Radius=size*.5f;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            Symbol(button.transform,"Outline",HudSymbol.Shape.Ring,0,0,size,new Color(1,1,1,.55f));
            Symbol(button.transform,name+" icon",shape,size*.20f,size*.20f,size*.60f,Color.white);
            return button;
        }
        string RoundObjective => game.Course.Petal ? "Keep a tile beneath you" : game.IsBattle ? "Charge attacks. Survive together" :
            game.IsCollection ? "Collect the most blooms" : game.IsEndless ? "Survive as long as you can" :
            game.IsTeamRace ? "Finish to score for your team" : game.Course.Kind==CourseKind.Race ? "Race to the finish" : "Stay on the platform";

        public void Race()
        {
            if(game.NetworkRace&&game.NetworkRace.IsServer)return;
            Clear();
            // Added before every control: uGUI delivers a gesture to the topmost raycast
            // target, so anything starting on the stick, a button or a panel never reaches
            // this surface, and a second finger on open view still orbits the camera.
            OrbitLayer(page,"Look area",game.Orbit);
            var score=Box(page,32,26,210,82,hudBackground);score.name="Race score";
            counterText=LobbyText(score,"",12,4,186,43,31);
            raceLabel=LobbyText(score,"",12,48,186,24,17);
            var clock=Box(page,1306,26,128,58,hudBackground);
            clockText=LobbyText(clock,"",7,3,114,50,29);
            CircleControl(page,"Pause",1448,26,112,HudSymbol.Shape.Pause,Pause);
            // Recenter sits left of the clock, not on it. At x=1316 its 112px circle covered the
            // 1306..1434 timer panel, which only showed once free look had been used — so the
            // button appeared on top of the digits the moment a player dragged the camera.
            recenterView=CircleControl(page,"Recenter view",1174,26,112,HudSymbol.Shape.Marker,game.Orbit.Recenter);

            raceIntro=Rect(page,360,125,880,150,"Round intro");
            LobbyText(raceIntro,GameCatalog.Courses[game.Course.Index].Name.ToUpperInvariant(),0,0,880,66,49);
            LobbyText(raceIntro,RoundObjective,0,72,880,46,27);
            countdownText=LobbyText(page,"",570,352,460,160,116);
            if(game.IsBattle)BattleMeters();

            touchControls=Container("Touch controls",page);
            var touch=Box(touchControls,0,0,230,230,new Color(.07f,.14f,.25f,.24f));
            touch.name="Move";touch.GetComponent<RoundedPanel>().Radius=115;touch.GetComponent<Image>().raycastTarget=true;
            touch.pivot=new Vector2(.5f,.5f);touch.anchoredPosition=new Vector2(177,-735);
            Symbol(touch,"Stick outline",HudSymbol.Shape.Ring,0,0,230,new Color(1,1,1,.28f));
            stick=touch.gameObject.AddComponent<TouchStick>();
            var knob=Box(touch,0,0,84,84,new Color(1,1,1,.68f));knob.GetComponent<RoundedPanel>().Radius=42;
            knob.anchorMin=knob.anchorMax=knob.pivot=new Vector2(.5f,.5f);knob.anchoredPosition=Vector2.zero;stick.Knob=knob;
            var jumpButton=CircleControl(touchControls,"Jump and dive",1366,650,190,HudSymbol.Shape.Jump,()=>{});
            jumpButton.gameObject.AddComponent<PressAction>().Press=()=>jump=true;
            touchDash=CircleControl(touchControls,"Dash",1188,730,144,HudSymbol.Shape.Dash,()=>{});
            touchDash.gameObject.AddComponent<PressAction>().Press=()=>{if(game.AbilitiesEnabled)dash=true;};
            dashRing=Symbol(touchDash.transform,"Dash recharge",HudSymbol.Shape.Ring,0,0,144,mint);

            desktopAbility=Rect(page,1390,824,172,40,"Desktop ability");
            Symbol(desktopAbility,"Dash",HudSymbol.Shape.Dash,0,0,36,mint);
            abilityStatus=LobbyText(desktopAbility,"",43,0,125,38,23,TextAnchor.MiddleLeft);
            spectatorControls=Rect(page,565,800,470,68,"Spectator controls");
            var panel=Box(spectatorControls,0,0,382,68,hudBackground);
            LobbyText(panel,"WATCHING",12,5,358,20,15,tint:mint);
            spectatorName=LobbyText(panel,"",12,26,358,34,25);
            CircleControl(spectatorControls,"Next player",400,2,64,HudSymbol.Shape.Next,game.CycleSpectator);
            spectatorLeave=LobbyButton(page,"LEAVE MATCH",1180,800,380,68,lobbyPurple,LeaveCurrentMatch,26);
            spectatorLeave.name="Spectator leave";
            matchDetail=LobbyText(page,"",395,840,810,32,22);
            // The local courier used to be flagged with a floating yellow arrow and nobody else was
            // labelled at all. Every active courier now carries its name instead; the local one
            // keeps its own colour so a player can still pick themselves out of a crowd.
            tagRect=BuildNamePlate("Player marker",out tagName);
            otherPlates=new RectTransform[MaxNamePlates];otherPlateNames=new Text[MaxNamePlates];
            for(int i=0;i<MaxNamePlates;i++)otherPlates[i]=BuildNamePlate("Courier nameplate "+i,out otherPlateNames[i]);
            CreateRoundSelection();
            CreateEmotes();
            UpdateRace();
        }

        void UpdateRace()
        {
            if(!clockText || game.Course==null)return;
            UpdateRoundSelection();
            UpdateEmotes();
            var p=game.Player;
            bool live=game.Phase==MatchPhase.Playing;
            bool active=p&&p.Active;
            if(!active){jump=false;dash=false;}
            bool touch=(Application.isMobilePlatform||previewTouchControls)&&active&&live;
            touchControls.gameObject.SetActive(touch);
            touchDash.gameObject.SetActive(game.AbilitiesEnabled);
            bool spectating=!active&&(game.Phase==MatchPhase.Countdown||live);
            spectatorControls.gameObject.SetActive(spectating);
            if(spectatorLeave)spectatorLeave.gameObject.SetActive(spectating);
            if(recenterView)recenterView.gameObject.SetActive(game.Orbit.Adjusted);
            spectatorName.text=game.CameraTarget?game.NameOf(game.CameraTarget.Id):"Waiting for results";
            desktopAbility.gameObject.SetActive(!touch&&active&&live&&game.AbilitiesEnabled);
            if(p){dashRing.Amount=1-p.DashCooldown/6f;abilityStatus.text=p.DashCooldown>0?Mathf.CeilToInt(p.DashCooldown)+"s":"SHIFT";}

            string caption="LEFT";
            string value=game.Standings.ActiveCount.ToString();
            if(game.IsCollection){caption="BLOOMS";value=game.Course.Collection.Points(game.LocalPlayerId).ToString();}
            else if(game.IsTeamRace){caption="FINISHED";value=game.Standings.FinishOrder.Count+" / "+game.Runners.Count;}
            else if(game.Teams){caption="TEAMS LEFT";value=game.Teams.ActiveTeams.ToString();}
            else if(game.Course.Kind==CourseKind.Race){caption="QUALIFIED";value=game.Standings.FinishOrder.Count+" / "+game.Standings.Capacity;}
            counterText.text=value;raceLabel.text=caption;
            int seconds=Mathf.CeilToInt(Mathf.Max(0,game.TimeLeft));
            clockText.text=game.IsEndless?MatchDirector.SurvivalTime(game.SurvivalTicks(game.LocalPlayerId)).Substring(0,5):
                seconds/60+":"+(seconds%60).ToString("00");
            clockText.color=game.TimeLeft<=10&&!game.IsEndless?new Color(1,.65f,.58f):Color.white;
            raceIntro.gameObject.SetActive(game.Phase==MatchPhase.Countdown&&game.Countdown<=MatchDirector.CoursePreviewStart);
            countdownText.text=game.Phase==MatchPhase.Countdown&&game.Countdown<=3?Mathf.CeilToInt(game.Countdown).ToString():live&&game.Elapsed<.7f?"GO!":"";
            if(game.IsBattle)RefreshBattleMeters();
            matchDetail.text=spectating?"":game.IsTeamRace?game.TeamRaceSummary():game.IsCollection?
                "LEADER  "+game.NameOf(game.Course.Collection.Order()[0])+"  "+game.Course.Collection.Points(game.Course.Collection.Order()[0]):"";
            UpdateNamePlates(p,active,live||game.Phase==MatchPhase.Countdown);
        }

        const int MaxNamePlates=31;
        const float NamePlateWidth=196,NamePlateHeight=36;
        RectTransform[] otherPlates;
        Text[] otherPlateNames;
        Text tagName;
        readonly List<Vector2> placedPlates=new List<Vector2>();
        readonly List<RunnerMotor> plateOrder=new List<RunnerMotor>();
        // Cached so the per-frame sort does not allocate a closure on the HUD path.
        Vector3 plateEye;
        System.Comparison<RunnerMotor> plateDepth;

        // Clear() destroys every page child, so the cached plates must be dropped with it or the
        // next race would place names into destroyed objects.
        void ClearNamePlates(){ otherPlates=null;otherPlateNames=null;tagName=null;placedPlates.Clear();plateOrder.Clear(); }

        // No panel behind a name: a pill over every courier turned a crowded start into a wall of
        // boxes. The name is bare text instead, carrying its own outline so it stays readable over
        // pale sky and dark scenery alike. Nothing here takes raycasts, so names never eat a tap.
        RectTransform BuildNamePlate(string name,out Text label)
        {
            var plate=Rect(page,0,0,NamePlateWidth,NamePlateHeight,name);
            label=LobbyText(plate,"",0,0,NamePlateWidth,NamePlateHeight,20);
            // LobbyText outlines down-right only; the opposite offset closes the other two sides so
            // the glyph edge reads against a light background too.
            var back=label.gameObject.AddComponent<Outline>();
            back.effectColor=new Color(.06f,.12f,.26f,.94f);back.effectDistance=new Vector2(-1.8f,1.8f);
            plate.gameObject.SetActive(false);
            return plate;
        }

        void UpdateNamePlates(RunnerMotor local,bool active,bool live)
        {
            if(otherPlates==null)return;
            // Without a camera nothing can be projected, so every plate hides rather than holding
            // its last position on screen.
            if(!game.Camera){
                if(tagRect)tagRect.gameObject.SetActive(false);
                foreach(var plate in otherPlates)if(plate)plate.gameObject.SetActive(false);
                return;
            }
            placedPlates.Clear();
            // The local plate is placed first so it always wins a crowded spot, and it stays the
            // element that disappears when there is no local courier to label.
            if(tagRect)tagRect.gameObject.SetActive(live&&local&&active&&PlaceNamePlate(tagRect,tagName,local,true));
            plateOrder.Clear();
            if(live)
                foreach(var runner in game.Runners)
                    if(runner&&runner!=local&&runner.Active)plateOrder.Add(runner);
            // Nearest first: when two plates collide the closer courier keeps its name rather
            // than losing it to someone further down the course.
            plateEye=game.Camera.transform.position;
            plateDepth??=(a,b)=>(a.transform.position-plateEye).sqrMagnitude.CompareTo((b.transform.position-plateEye).sqrMagnitude);
            plateOrder.Sort(plateDepth);
            int next=0;
            foreach(var runner in plateOrder) {
                if(next>=otherPlates.Length)break;
                if(!PlaceNamePlate(otherPlates[next],otherPlateNames[next],runner,false))continue;
                otherPlates[next].gameObject.SetActive(true);next++;
            }
            for(int i=next;i<otherPlates.Length;i++)if(otherPlates[i])otherPlates[i].gameObject.SetActive(false);
        }

        bool PlaceNamePlate(RectTransform plate,Text label,RunnerMotor runner,bool local)
        {
            if(!plate||!runner)return false;
            var screen=game.Camera.WorldToScreenPoint(runner.transform.position+Vector3.up*2.1f);
            // WorldToScreenPoint mirrors x/y for anything behind the camera, so the depth test has
            // to come before the position is trusted at all.
            if(screen.z<=0)return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(page,screen,null,out var point);
            var anchor=new Vector2(point.x+800,point.y-450);
            if(anchor.x<NamePlateWidth*.5f||anchor.x>1600-NamePlateWidth*.5f)return false;
            if(anchor.y>-NamePlateHeight||anchor.y<-900+NamePlateHeight)return false;
            foreach(var taken in placedPlates)
                if(Mathf.Abs(taken.x-anchor.x)<NamePlateWidth*.72f&&Mathf.Abs(taken.y-anchor.y)<NamePlateHeight)return false;
            placedPlates.Add(anchor);
            // DisplayName is resolved once when the courier spawns — the allocation roster for a
            // human, the stable id-derived handle for a bot — so no name is rebuilt or searched for
            // here. NameOf would rescan the roster for every plate on every frame.
            var name=runner.DisplayName;
            if(label.text!=name)label.text=string.IsNullOrEmpty(name)?game.NameOf(runner.Id):name;
            label.color=local?lobbyYellow:Color.white;
            plate.anchoredPosition=new Vector2(anchor.x-NamePlateWidth*.5f,anchor.y+NamePlateHeight);
            return true;
        }
    }
}
