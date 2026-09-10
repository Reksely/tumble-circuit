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
            float travel = Mathf.Max(1, (((RectTransform)transform).rect.width - Knob.rect.width) * .5f);
            Value = Vector2.ClampMagnitude(point / travel, 1); Knob.anchoredPosition = Value * travel;
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) ResetStick(); }
        void OnDisable() { ResetStick(); }
        void OnApplicationPause(bool paused) { ResetStick(); }
        void OnApplicationFocus(bool focused) { ResetStick(); }
        public void ResetStick() { pointer = int.MinValue; Value = Vector2.zero; if (Knob) Knob.anchoredPosition = Vector2.zero; }
    }

    public sealed class PressAction : MonoBehaviour, IPointerDownHandler
    {
        public Action Press;
        public void OnPointerDown(PointerEventData e) { Press?.Invoke(); }
    }

    public sealed partial class GameHud : MonoBehaviour
    {
        MatchDirector game;
        RectTransform safe, page, overlay, pauseModal;
        Image menuBackdrop;
        public bool MatchMenuOpen=>pauseModal;
        Font font;
        Text toast, clockText, counterText, countdownText, raceLabel;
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
            var backdrop = new GameObject("Full screen menu backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvasGO.transform, false);
            Fit(backdrop.GetComponent<RectTransform>());
            menuBackdrop = backdrop.GetComponent<Image>();
            menuBackdrop.color = new Color(.09f,.22f,.45f); menuBackdrop.raycastTarget = false;
            backdrop.SetActive(false);
            safe = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>(); safe.SetParent(canvasGO.transform, false);
            Fit(safe); page = Container("Page", safe); overlay = Container("Overlay", safe);
            if (!FindFirstObjectByType<EventSystem>()) new GameObject("Input Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var toastRect = Box(overlay, 450, 128, 700, 54, ink);
            toast = Label(toastRect, "", 0, 0, 700, 54, 22, cream, TextAnchor.MiddleCenter);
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
        // Box() deliberately disables raycasts so panels never swallow input, which makes
        // it the wrong base for a gesture surface. This builds the one element that must
        // receive pointers: fully transparent, stretched over the whole canvas, and added
        // before any control so uGUI hands a gesture to a control whenever one is on top.
        OrbitSurface OrbitLayer(Transform parent, string name, CameraOrbit orbit)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = Vector2.zero; r.sizeDelta = Vector2.zero;
            var image = r.gameObject.AddComponent<Image>();
            image.color = new Color(0, 0, 0, 0); image.raycastTarget = true;
            r.SetAsFirstSibling();
            var surface = r.gameObject.AddComponent<OrbitSurface>(); surface.Orbit = orbit; return surface;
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
            b.onClick.AddListener(() => onClick()); return b;
        }
        void Clear()
        {
            servicePage = ServicePage.None; navigationVersion++;pauseModal=null;
            if(menuBackdrop)menuBackdrop.gameObject.SetActive(false);
            for (int i = page.childCount - 1; i >= 0; i--) { page.GetChild(i).gameObject.SetActive(false); Destroy(page.GetChild(i).gameObject); }
            clockText = counterText = countdownText = raceLabel = null; tagRect = null; ClearNamePlates(); stick = null; jump = dash = false;
            touchControls = spectatorControls = raceIntro = desktopAbility = null;
            if(toast)toast.transform.parent.gameObject.SetActive(false);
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
            PartyHeader(title,Home);
            LobbyText(page,subtitle,65,145,1460,65,25,TextAnchor.MiddleLeft,tint:mint);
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
            PartyHeader("HOW TO PLAY",Home);
            string[] titles={"MOVE","JUMP + DIVE","DASH","QUALIFY"};
            string[] details=Application.isMobilePlatform?new[]{"Drag the left stick.","Tap jump. Tap again to dive.","Tap dash when the ring is full.","Reach the finish or survive."}:new[]{"WASD / arrow keys / left stick","Space / A · again in air to dive","Shift / X · wait for recharge","Reach the finish or survive"};
            HudSymbol.Shape[] icons={HudSymbol.Shape.Ring,HudSymbol.Shape.Jump,HudSymbol.Shape.Dash,HudSymbol.Shape.Ring};
            for(int i=0;i<4;i++) {
                var card=LobbyPlate(page,60+i%2*760,190+i/2*235,720,205,lobbyBlue,titles[i]);
                Symbol(card,titles[i],icons[i],23,50,92,mint);
                LobbyText(card,titles[i],143,30,550,52,32,TextAnchor.MiddleLeft);
                LobbyText(card,details[i],143,93,550,77,24,TextAnchor.MiddleLeft);
            }
            LobbyButton(page,"TRY SKYPORT",1055,785,485,70,lobbyYellow,()=>game.StartMatch(PlayMode.Practice,0,0),30);
        }
        // Four steps rather than a slider: quicker to hit on a phone and impossible to
        // leave stranded at an inaudible value.
        static string VolumeLabel(float value)=>value<=0?"OFF":value<.45f?"LOW":value<.8f?"MEDIUM":"FULL";
        static float StepVolume(float value)=>value<=0?.35f:value<.45f?.7f:value<.8f?1f:0f;
        void ApplyVolumes()
        {
            game.Sound.SetVolume(game.MusicVolume,game.EffectVolume);
            game.Profile.sound=Mathf.Max(game.MusicVolume,game.EffectVolume);
            ProfileStore.Save(game.Profile);
        }
        public void Settings()
        {
            PartyHeader("SETTINGS",Home);
            LobbyText(page,"MUSIC",250,190,660,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,VolumeLabel(game.MusicVolume),1040,190,300,70,lobbyBlue,()=>{
                game.Profile.musicVolume=StepVolume(game.MusicVolume);ApplyVolumes();Settings();});
            LobbyText(page,"SOUND EFFECTS",250,300,660,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,VolumeLabel(game.EffectVolume),1040,300,300,70,lobbyBlue,()=>{
                game.Profile.effectVolume=StepVolume(game.EffectVolume);ApplyVolumes();Settings();});
            LobbyText(page,"REDUCED CAMERA MOTION",250,410,740,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,game.Profile.reducedMotion?"ON":"OFF",1040,410,300,70,lobbyBlue,()=>{game.Profile.reducedMotion=!game.Profile.reducedMotion;ProfileStore.Save(game.Profile);Settings();});
            // Settings is a home page, so applying here never swaps quality mid-match.
            LobbyText(page,"GRAPHICS",250,520,660,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,GraphicsQuality.Label(game.Profile),1040,520,300,70,lobbyBlue,()=>{
                game.Profile.GraphicsTier=GraphicsQuality.Next(game.Profile.GraphicsTier);ProfileStore.Save(game.Profile);GraphicsQuality.Apply(game.Profile);Settings();});
            LobbyText(page,"TOUCH CONTROLS",250,630,660,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,previewTouchControls?"PREVIEW":"AUTO",1040,630,300,70,lobbyBlue,()=>{previewTouchControls=!previewTouchControls;Settings();});
            LobbyButton(page,"ACCOUNT",255,760,530,80,lobbyBlue,OpenAccount,30);
            LobbyButton(page,"HOW TO PLAY",815,760,530,80,lobbyYellow,Tutorial,30);
        }
        public void Daily()
        {
            game.Profile.RefreshDaily(DateTime.UtcNow.ToString("yyyy-MM-dd"));
            FullPage("DAILY ROUTE", "A fresh delivery goal each day. Resets at midnight UTC.");
            Label(page, "MAKE THREE DELIVERIES", 65, 340, 1350, 70, 45, cream);
            Label(page, Mathf.Min(3, game.Profile.dailyFinishes) + " / 3 FINISHES     →     100 BOLTS", 65, 445, 1350, 70, 34, mint);
            Button(page, game.Profile.dailyClaimed ? "REWARD CLAIMED" : "CLAIM REWARD", 65, 570, 640, 85, orange, () => { if (game.Profile.ClaimDaily()) { ProfileStore.Save(game.Profile); Daily(); } else Toast(game.Profile.dailyClaimed ? "Come back tomorrow for a new route." : "Finish 3 races in Knockout or Grand Prix first."); });
        }
        public RunnerCommand ReadInput()
        {
            var cmd = new RunnerCommand { Move = stick ? stick.Value : Vector2.zero, Jump = jump, Dash = dash }; jump = dash = false; return cmd;
        }
        public void ResetInput()
        {
            jump=dash=false;
            // Pause, a modal, backgrounding or a scene change all strand the finger that
            // owns the look gesture: it will never deliver its release.
            game?.Orbit?.ReleaseAll();
            if(stick)stick.ResetStick();
            if(game.Player)game.Player.ClearCommand();
        }
        public void Pause()
        {
            ResetInput();
            if(pauseModal){Destroy(pauseModal.gameObject);pauseModal=null;return;}
            pauseModal=Box(page,0,0,1600,900,new Color(.025f,.075f,.17f,.62f));pauseModal.name="Match menu";
            pauseModal.GetComponent<Image>().raycastTarget=true;
            var modal=LobbyPlate(pauseModal,465,240,670,405,lobbyBlue,"Match menu panel");
            LobbyText(modal,"MATCH MENU",25,25,620,70,43);
            LobbyText(modal,"The race is still running",25,103,620,40,23,tint:mint);
            LobbyButton(modal,"RESUME",45,185,580,74,lobbyYellow,Pause,34);
            LobbyButton(modal,"LEAVE MATCH",45,289,580,66,lobbyPurple,LeaveCurrentMatch,29);
        }
        Text outcomeText; float outcomeUntil;
        // One word, briefly, over the celebration. Deliberately not a banner with a
        // paragraph in it: the courier's own performance carries the moment.
        public void ShowOutcome(bool qualified)
        {
            if (!safe) return;
            if (!outcomeText) {
                var holder = Rect(safe, 300, 250, 1000, 150, "Outcome");
                outcomeText = Label(holder, "", 0, 0, 1000, 150, 96, Color.white, TextAnchor.MiddleCenter);
            }
            outcomeText.text = qualified ? "QUALIFIED" : "ELIMINATED";
            outcomeText.color = qualified ? new Color(.55f, .93f, .62f) : new Color(1, .58f, .58f);
            outcomeUntil = Time.unscaledTime + 2.4f;
            outcomeText.transform.parent.gameObject.SetActive(true);
        }
        void UpdateOutcome()
        {
            if (!outcomeText || !outcomeText.transform.parent.gameObject.activeSelf) return;
            float left = outcomeUntil - Time.unscaledTime;
            if (left <= 0) { outcomeText.transform.parent.gameObject.SetActive(false); return; }
            var colour = outcomeText.color; colour.a = Mathf.Clamp01(left / .6f); outcomeText.color = colour;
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
            UpdateOutcome();
            UpdateRace();
        }
    }
}
