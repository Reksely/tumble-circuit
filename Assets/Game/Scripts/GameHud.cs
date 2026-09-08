using System.Linq;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value;
        public RectTransform Knob;
        int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e) { if (pointer != int.MinValue) return; pointer = e.pointerId; OnDrag(e); }
        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var point);
            Value = Vector2.ClampMagnitude(point / 65, 1); Knob.anchoredPosition = Value * 55;
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) ResetStick(); }
        void OnDisable() { ResetStick(); }
        void ResetStick() { pointer = int.MinValue; Value = Vector2.zero; if (Knob) Knob.anchoredPosition = Vector2.zero; }
    }

    public sealed class PressAction : MonoBehaviour, IPointerDownHandler
    {
        public Action Press;
        public void OnPointerDown(PointerEventData e) { Press?.Invoke(); }
    }

    public sealed partial class GameHud : MonoBehaviour
    {
        MatchDirector game;
        RectTransform safe, page, overlay;
        Font font;
        Text toast, clockText, counterText, countdownText, raceLabel, dashText, runnerTag;
        RectTransform tagRect;
        TouchStick stick;
        bool jump, dash;
        float toastUntil;
        int selectedCourse, selectedBots = 15, selectedRounds = 3;
        Rect lastSafe;
        Vector2 lastCanvasSize;
        static readonly Color ink = GameCatalog.Ink, cream = GameCatalog.Cream, mint = GameCatalog.Mint, orange = GameCatalog.Orange;

        public void Initialize(MatchDirector director)
        {
            game = director; font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGO = new GameObject("Festival UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            safe = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>(); safe.SetParent(canvasGO.transform, false);
            Fit(safe); page = Container("Page", safe); overlay = Container("Overlay", safe);
            if (!FindFirstObjectByType<EventSystem>()) new GameObject("Input Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var toastRect = Box(overlay, 420, 118, 760, 54, ink);
            toast = Label(toastRect, "", 0, 0, 760, 54, 22, cream, TextAnchor.MiddleCenter);
            toastRect.gameObject.SetActive(false); Canvas.ForceUpdateCanvases(); UpdateSafe();
        }
        static void Fit(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static RectTransform Container(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); Fit(r); return r;
        }
        RectTransform Rect(Transform parent, float x, float y, float w, float h, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        RectTransform Box(Transform parent, float x, float y, float w, float h, Color c)
        {
            var r = Rect(parent, x, y, w, h, "Panel"); var image = r.gameObject.AddComponent<RoundedPanel>(); image.Radius=(w>=1500||h<=12)?0:20; image.color = c; image.raycastTarget = false; return r;
        }
        Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color c, TextAnchor align = TextAnchor.UpperLeft)
        {
            var r = Rect(parent, x, y, w, h, value.Length > 24 ? value.Substring(0, 24) : value);
            var text = r.gameObject.AddComponent<Text>(); text.font = font; text.text = value; text.fontSize = size; text.fontStyle=size>=29?FontStyle.Bold:FontStyle.Normal; text.color = c;
            text.alignment = align; text.supportRichText = false; text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }
        Button Button(Transform parent, string title, float x, float y, float w, float h, Color color, Action onClick, int size = 24)
        {
            var r = Box(parent, x, y, w, h, color); r.name = title; r.GetComponent<Image>().raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = r.GetComponent<Image>();
            var colors = b.colors; colors.highlightedColor = new Color(.88f, .96f, .98f); colors.pressedColor = new Color(.7f, .84f, .88f); b.colors = colors;
            Label(r, title, 10, 0, w - 20, h, size, color == ink ? cream : ink, TextAnchor.MiddleCenter);
            b.onClick.AddListener(() => { game.Sound.Play(SoundCue.Click); onClick(); }); return b;
        }
        void Clear()
        {
            servicePage = ServicePage.None; navigationVersion++;
            for (int i = page.childCount - 1; i >= 0; i--) { page.GetChild(i).gameObject.SetActive(false); Destroy(page.GetChild(i).gameObject); }
            clockText = counterText = countdownText = raceLabel = dashText = runnerTag = null; tagRect = null; stick = null; jump = dash = false;
        }
        void Header(string section)
        {
            Box(page, 0, 0, 1600, 95, ink);
            Label(page, "TC / TUMBLE CIRCUIT", 50, 30, 550, 48, 27, cream);
            Label(page, section, 560, 36, 400, 36, 17, mint);
            var account=service?.Profile;
            Label(page,account!=null?"LV "+(1+account.xp/250)+"  /  "+account.bolts+" BOLTS":"LOCAL PLAYTEST",1110,32,440,45,23,cream,TextAnchor.UpperRight);
        }
        void Footer(string value)
        {
            Box(page, 0, 850, 1600, 50, ink);
            Label(page, value, 50, 863, 1495, 30, 16, cream);
        }
        void FullPage(string title, string subtitle)
        {
            Clear(); Box(page, 0, 0, 1600, 900, ink); Header(title);
            Label(page, title, 65, 135, 1400, 70, 48, cream);
            Label(page, subtitle, 67, 210, 1400, 55, 21, mint);
            Button(page, "← BACK", 65, 772, 200, 58, cream, Home, 21);
        }
        public void CourseSelect()
        {
            FullPage("PICK YOUR ROUTE", "Choose a course, practice with bots, or run a three-round Grand Prix.");
            for (int i = 0; i < GameCatalog.Courses.Length; i++)
            {
                int index = i; var c = GameCatalog.Courses[i]; float x = 65 + (i % 4) * 370, y = 294 + (i / 4) * 165;
                var tile = Box(page, x, y, 348, 143, selectedCourse == i ? c.Color : new Color(.16f, .25f, .35f));
                Label(tile, (i + 1).ToString("00") + " / " + c.Kind.ToString().ToUpperInvariant(), 22, 17, 420, 25, 16, selectedCourse == i ? ink : mint);
                Button(tile, c.Name, 12, 52, 324, 65, selectedCourse == i ? c.Color : cream, () => { selectedCourse = index; CourseSelect(); }, 22);
            }
            Button(page, "BOTS: " + selectedBots, 65, 654, 270, 60, cream, () => { selectedBots = selectedBots == 0 ? 7 : selectedBots == 7 ? 15 : selectedBots == 15 ? 31 : 0; CourseSelect(); });
            Button(page, "PRACTICE →", 380, 654, 350, 60, mint, () => game.StartMatch(PlayMode.Practice, selectedCourse, selectedBots));
            Button(page, "GRAND PRIX →", 770, 654, 350, 60, orange, () => game.StartMatch(PlayMode.GrandPrix, selectedCourse, selectedBots, selectedRounds));
            Button(page, "ROUNDS: " + selectedRounds, 1160, 654, 350, 60, cream, () => { selectedRounds = selectedRounds % 3 + 1; CourseSelect(); });
            Button(page,"TEAM PRACTICE →",1110,773,410,65,mint,()=>game.StartMatch(PlayMode.Teams,selectedCourse,Mathf.Max(3,selectedBots),1),23);
            Footer("LOCAL ROUTES  /  Practice and Grand Prix don't award online progression. Grand Prix scores placement across its playlist.");
        }
        public void Garage()
        {
            FullPage("THE GARAGE", "Choose your courier's paint. Every finish brings more bolts. All paints have identical movement.");
            for (int i = 0; i < 6; i++)
            {
                int index = i; float x = 65 + (i % 3) * 493, y = 300 + (i / 3) * 185;
                var tile = Box(page, x, y, 466, 160, GameCatalog.Paints[i]);
                Label(tile, GameCatalog.PaintNames[i], 24, 20, 420, 45, 29, ink);
                string action = game.Profile.selectedPaint == i ? "EQUIPPED" : game.Profile.OwnsPaint(i) ? "EQUIP" : "UNLOCK / 150 BOLTS";
                Button(tile, action, 22, 84, 422, 53, cream, () =>
                {
                    if (!game.Profile.OwnsPaint(index) && !game.Profile.BuyPaint(index)) { Toast("Earn 150 bolts by playing Knockout or Grand Prix."); return; }
                    game.Profile.selectedPaint = index; game.RefreshPaint(); Garage();
                }, 20);
            }
            Footer("Original robot model, original paint collection. No paid boosts or random loot boxes.");
        }
        public void Tutorial()
        {
            FullPage("FIRST DELIVERY?", "A quick briefing before you hit the course.");
            string[] titles = { "01 / MOVE", "02 / JUMP + DIVE", "03 / DASH", "04 / QUALIFY" };
            string[] details = { "Use WASD, arrow keys, a controller stick, or the touch stick.\nSteer toward the next checkpoint.", "Press Space / A / JUMP to leap.\nPress again in the air to dive forward.\nJump a little before the platform ends.", "Shift / X / DASH gives a short burst.\nRecharge over time or cross a white charge pad.\nSave it for an open lane.", "Pass every checkpoint and cross the finish.\nFall in a race: respawn and keep going.\nFall in survival: spectate the survivors." };
            for (int i = 0; i < 4; i++)
            {
                float x = 65 + i % 2 * 755, y = 292 + i / 2 * 200;
                Label(page, titles[i], x, y, 700, 50, 28, orange); Label(page, details[i], x, y + 58, 700, 128, 23, cream);
            }
            Button(page, "TRY SKYPORT →", 1140, 772, 380, 58, mint, () => game.StartMatch(PlayMode.Practice, 0, 0));
        }
        public void Settings()
        {
            FullPage("SETTINGS", "Make yourself comfortable.");
            Label(page, "SOUND EFFECTS", 65, 315, 700, 60, 30, cream);
            Button(page, game.Profile.sound > 0 ? "ON — TAP TO MUTE" : "MUTED — TAP TO ENABLE", 840, 305, 640, 65, mint, () => { game.Profile.sound = game.Profile.sound > 0 ? 0 : .7f; game.Sound.SetVolume(game.Profile.sound); ProfileStore.Save(game.Profile); Settings(); });
            Label(page, "REDUCED CAMERA MOTION", 65, 430, 700, 60, 30, cream);
            Button(page, game.Profile.reducedMotion ? "ON" : "OFF", 840, 420, 640, 65, cream, () => { game.Profile.reducedMotion = !game.Profile.reducedMotion; ProfileStore.Save(game.Profile); Settings(); });
            Label(page, "Your club account saves online.\nSound and camera preferences stay on this device.", 65, 560, 1300, 120, 23, mint);
            Button(page,"HOW TO PLAY",65,723,420,64,mint,Tutorial,24);
            Footer("Build 0.1 / Unity 6 LTS / Original game content");
        }
        public void Daily()
        {
            game.Profile.RefreshDaily(DateTime.UtcNow.ToString("yyyy-MM-dd"));
            FullPage("DAILY ROUTE", "A fresh delivery goal each day. Resets at midnight UTC.");
            Label(page, "MAKE THREE DELIVERIES", 65, 340, 1350, 70, 45, cream);
            Label(page, Mathf.Min(3, game.Profile.dailyFinishes) + " / 3 FINISHES     →     100 BOLTS", 65, 445, 1350, 70, 34, mint);
            Button(page, game.Profile.dailyClaimed ? "REWARD CLAIMED" : "CLAIM REWARD", 65, 570, 640, 85, orange, () => { if (game.Profile.ClaimDaily()) { ProfileStore.Save(game.Profile); Daily(); } else Toast(game.Profile.dailyClaimed ? "Come back tomorrow for a new route." : "Finish 3 races in Knockout or Grand Prix first."); });
        }
        public void Race()
        {
            Clear();
            var a = Box(page, 35, 28, 550, 83, ink);
            Label(a, game.IsEndless?"ENDLESS · KEEP GOING!":game.IsTeamRace?"FINISH TO SCORE FOR YOUR TEAM":game.IsTeamMatch?"KEEP YOUR TEAM IN!":game.Course.Kind == CourseKind.Race ? "RACE TO THE FINISH" : "STAY ON THE PLATFORM", 20, 12, 520, 34, 26, cream);
            Label(a, "ROUND " + game.RoundNumber + " / " + game.RoundCount + "   ·   " + GameCatalog.Courses[game.Course.Index].Name, 20, 50, 520, 26, 15, mint);
            var b = Box(page, 1165, 28, 400, 83, ink);
            counterText = Label(b, "", 18, 12, 362, 36, 27, cream, TextAnchor.MiddleCenter);
            clockText = Label(b, "", 18, 49, 362, 26, 17, mint, TextAnchor.MiddleCenter);
            countdownText = Label(page, "", 450, 270, 700, 180, 120, cream, TextAnchor.MiddleCenter);
            raceLabel = Label(page, "", 500, 790, 600, 50, 22, cream, TextAnchor.MiddleCenter);
            var touch = Box(page, 55, 650, 170, 170, new Color(.08f, .18f, .27f, .55f)); touch.GetComponent<Image>().raycastTarget = true;
            touch.pivot = new Vector2(.5f, .5f); touch.anchoredPosition = new Vector2(140, -735);
            stick = touch.gameObject.AddComponent<TouchStick>();
            var knob = Box(touch, 0, 0, 65, 65, cream); knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(.5f, .5f); knob.anchoredPosition = Vector2.zero; stick.Knob = knob;
            var j = Button(page, "JUMP / DIVE", 1290, 688, 260, 128, cream, () => {}, 24); j.gameObject.AddComponent<PressAction>().Press = () => jump = true;
            var d = Button(page, "", 1055, 726, 205, 90, mint, () => {}); d.gameObject.AddComponent<PressAction>().Press = () => dash = true;
            dashText = Label(d.transform, "DASH", 0, 0, 205, 90, 24, ink, TextAnchor.MiddleCenter);
            Button(page, "II", 760, 30, 80, 60, ink, Pause, 25);
            tagRect = Box(page, 0, 0, 140, 29, ink); runnerTag = Label(tagRect, "YOU", 0, 0, 140, 29, 15, cream, TextAnchor.MiddleCenter);
        }
        public RunnerCommand ReadInput()
        {
            var cmd = new RunnerCommand { Move = stick ? stick.Value : Vector2.zero, Jump = jump, Dash = dash }; jump = dash = false; return cmd;
        }
        public void Pause()
        {
            // Local matches keep running, matching the future online interruption model.
            var modal = Box(page, 390, 250, 820, 400, ink); modal.GetComponent<Image>().raycastTarget = true;
            Label(modal, "TAKE A BREATHER", 45, 40, 730, 65, 44, cream);
            Label(modal, "The match keeps running while this menu is open.", 45, 125, 730, 70, 23, mint);
            Button(modal, "KEEP PLAYING", 45, 245, 350, 80, mint, () => Destroy(modal.gameObject));
            Button(modal, "LEAVE MATCH", 425, 245, 350, 80, cream, game.GoHome);
        }
        public void RoundResults()
        {
            Clear(); var panel = Box(page, 250, 180, 1100, 555, ink);
            bool passed = game.IsTeamRace ? game.Player&&game.Player.Qualified : game.Standings.IsQualified(game.LocalPlayerId);
            Label(panel, passed ? "DELIVERY COMPLETE" : "ROUND COMPLETE", 40, 42, 1020, 90, 59, passed ? mint : cream, TextAnchor.MiddleCenter);
            Label(panel, game.IsTeamRace?game.Runners.Count(r=>r.Qualified)+" COURIERS ADVANCE WITH THEIR TEAM":game.Standings.FinishOrder.Count + " COURIERS QUALIFIED", 40, 151, 1020, 52, 27, orange, TextAnchor.MiddleCenter);
            string names = game.IsTeamRace?game.TeamRaceSummary():string.Join("  /  ", game.Standings.FinishOrder.ConvertAll(id => game.NameOf(id)));
            Label(panel, names, 60, 235, 980, 110, 22, cream, TextAnchor.MiddleCenter);
            Button(panel, "HOME", 70, 410, 300, 85, cream, game.GoHome);
            if(game.IsOnline)Label(panel,"NEXT ROUND STARTS AUTOMATICALLY",410,410,620,85,25,mint,TextAnchor.MiddleCenter);
            else Button(panel, passed || game.Mode == PlayMode.GrandPrix ? "NEXT ROUND →" : "SPECTATE NEXT →", 410, 410, 620, 85, mint, game.NextRound);
        }
        public void Podium()
        {
            if(game.IsEndless){EndlessPodium();return;}
            Clear(); var panel = Box(page, 270, 155, 1060, 610, ink);
            bool win = game.IsTeamMatch?game.WinningTeam==game.TeamOf(game.LocalPlayerId):game.Winner == game.LocalPlayerId;
            Label(panel, game.Mode == PlayMode.Practice ? "PRACTICE COMPLETE" : win ? "SPECIAL DELIVERY!" : "THAT'S A WRAP", 30, 40, 1000, 90, 56, win ? mint : cream, TextAnchor.MiddleCenter);
            Label(panel, game.Winner < 0 ? "NO FINISHERS THIS TIME" : game.IsTeamMatch?"1ST / TEAM "+MatchDirector.TeamName(game.WinningTeam):"1ST / " + game.NameOf(game.Winner).ToUpperInvariant(), 40, 159, 980, 60, 35, orange, TextAnchor.MiddleCenter);
            Label(panel,game.IsTeamRace?game.TeamRaceSummary():game.IsOnline?"ONLINE MATCH COMPLETE":"LOCAL RUN COMPLETE",40,260,980,70,37,cream,TextAnchor.MiddleCenter);
            Label(panel,game.IsOnline?"Return to your party to check the saved match and start the next race.":"Practice runs don't award online progression. Keep refining your route.",40,350,980,70,22,mint,TextAnchor.MiddleCenter);
            Button(panel, "HOME", 60, 475, 310, 85, cream, game.GoHome);
            if(!game.IsOnline)Button(panel, "ANOTHER DELIVERY →", 410, 475, 590, 85, mint, () => game.StartMatch(game.Mode, selectedCourse, selectedBots, selectedRounds));
        }
        public void Toast(string text, float seconds = 2.6f)
        {
            if (!toast) return; toast.text = text; toastUntil = Time.unscaledTime + seconds; toast.transform.parent.gameObject.SetActive(true);
        }
        void UpdateSafe()
        {
            lastSafe = Screen.safeArea;
            safe.anchorMin = new Vector2(lastSafe.x / Screen.width, lastSafe.y / Screen.height);
            safe.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            // Design coordinates are uniformly fitted inside the physical safe area.
            var rect = safe.rect;
            lastCanvasSize = rect.size;
            float scale = Mathf.Min(rect.width / 1600, rect.height / 900);
            foreach (var child in new[] { page, overlay })
            {
                child.anchorMin = child.anchorMax = child.pivot = new Vector2(.5f, .5f);
                child.sizeDelta = new Vector2(1600, 900); child.anchoredPosition = Vector2.zero; child.localScale = Vector3.one * scale;
            }
        }
        void Update()
        {
            TickServices();
            if (!safe) return;
            if (Screen.safeArea != lastSafe || safe.rect.size != lastCanvasSize || page.localScale.x == 0) UpdateSafe();
            if (toast && Time.unscaledTime > toastUntil) toast.transform.parent.gameObject.SetActive(false);
            if (!clockText) return;
            counterText.text = game.Course.Kind == CourseKind.Race ? "QUALIFIED " + game.Standings.FinishOrder.Count + " / " + game.Standings.Capacity : "LEFT " + game.Standings.ActiveCount;
            clockText.text = game.IsEndless?"SURVIVED "+MatchDirector.SurvivalTime(game.SurvivalTicks(game.LocalPlayerId)):"TIME " + Mathf.CeilToInt(game.TimeLeft) + "s";
            if(game.IsTeamRace)counterText.text="FINISHED "+game.Standings.FinishOrder.Count+" / "+game.Runners.Count;
            if(game.Teams)counterText.text="TEAMS LEFT "+game.Teams.ActiveTeams;
            if(game.Course.BlockDash&&game.Course.Kind==CourseKind.Survival&&game.Course.BlockDash.WaveNumber>0)counterText.text += " · WAVE "+game.Course.BlockDash.WaveNumber;
            countdownText.text = game.Phase == MatchPhase.Countdown ? Mathf.CeilToInt(game.Countdown).ToString() : "";
            var p = game.Player;
            raceLabel.text = p && p.Active ? "WASD / MOVE     SPACE / JUMP + DIVE     SHIFT / DASH" : "SPECTATING " + (game.CameraTarget ? game.CameraTarget.DisplayName : "");
            if(game.IsTeamRace)raceLabel.text=game.TeamRaceSummary();
            else if(game.IsTeamMatch&&p)raceLabel.text="TEAM "+MatchDirector.TeamName(game.TeamOf(p.Id))+" · "+(p.Active?"COLLECT ORBS TO REVIVE YOUR TEAM":"WAITING FOR A TEAMMATE’S REVIVAL ORB");
            if (dashText && p) dashText.text = p.DashCooldown > 0 ? "DASH " + Mathf.CeilToInt(p.DashCooldown) + "s" : "DASH";
            if (tagRect && p)
            {
                Vector3 screen = game.Camera.WorldToScreenPoint(p.transform.position + Vector3.up * 2.4f);
                tagRect.gameObject.SetActive(screen.z > 0 && p.Active);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screen, null, out var local);
                tagRect.anchoredPosition = new Vector2(local.x + 800 - 70, local.y - 450 + 35);
            }
        }
    }
}
