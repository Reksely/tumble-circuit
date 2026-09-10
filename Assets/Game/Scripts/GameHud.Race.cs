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
            var look=Box(page,0,0,1600,900,new Color(0,0,0,0));look.name="Look area";
            look.gameObject.AddComponent<OrbitSurface>().Orbit=game.Orbit;
            var score=Box(page,32,26,210,82,hudBackground);score.name="Race score";
            counterText=LobbyText(score,"",12,4,186,43,31);
            raceLabel=LobbyText(score,"",12,48,186,24,17);
            var clock=Box(page,1306,26,128,58,hudBackground);
            clockText=LobbyText(clock,"",7,3,114,50,29);
            CircleControl(page,"Pause",1448,26,112,HudSymbol.Shape.Pause,Pause);
            recenterView=CircleControl(page,"Recenter view",1316,26,112,HudSymbol.Shape.Marker,game.Orbit.Recenter);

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
            tagRect=Rect(page,0,0,34,30,"Player marker");
            Symbol(tagRect,"Marker shadow",HudSymbol.Shape.Marker,0,0,34,hudBackground);
            Symbol(tagRect,"Marker",HudSymbol.Shape.Marker,3,1,28,lobbyYellow);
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
            if(tagRect&&!p)tagRect.gameObject.SetActive(false);
            if(tagRect&&p)
            {
                var screen=game.Camera.WorldToScreenPoint(p.transform.position+Vector3.up*2.1f);
                tagRect.gameObject.SetActive(screen.z>0&&active);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(page,screen,null,out var local);
                tagRect.anchoredPosition=new Vector2(local.x+800-17,local.y-450+30);
            }
        }
    }
}
