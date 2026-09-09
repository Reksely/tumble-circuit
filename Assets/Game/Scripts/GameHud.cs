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
        RectTransform safe, page, overlay;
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
            clockText = counterText = countdownText = raceLabel = null; tagRect = null; stick = null; jump = dash = false;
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
            Clear(); Box(page, 0, 0, 1600, 900, ink); Header(title);
            Label(page, title, 65, 135, 1400, 70, 48, cream);
            Label(page, subtitle, 67, 210, 1400, 55, 21, mint);
            Button(page, "← BACK", 65, 772, 200, 58, cream, Home, 21);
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
            PartyHeader("SETTINGS",Home);
            LobbyText(page,"SOUND",250,220,660,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,game.Profile.sound>0?"ON":"OFF",1040,220,300,70,lobbyBlue,()=>{game.Profile.sound=game.Profile.sound>0?0:.7f;game.Sound.SetVolume(game.Profile.sound);ProfileStore.Save(game.Profile);Settings();});
            LobbyText(page,"REDUCED CAMERA MOTION",250,340,740,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,game.Profile.reducedMotion?"ON":"OFF",1040,340,300,70,lobbyBlue,()=>{game.Profile.reducedMotion=!game.Profile.reducedMotion;ProfileStore.Save(game.Profile);Settings();});
            LobbyText(page,"TOUCH CONTROLS",250,460,660,70,32,TextAnchor.MiddleLeft);
            LobbyButton(page,previewTouchControls?"PREVIEW":"AUTO",1040,460,300,70,lobbyBlue,()=>{previewTouchControls=!previewTouchControls;Settings();});
            LobbyButton(page,"HOW TO PLAY",535,665,530,80,lobbyYellow,Tutorial,30);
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
            if(stick)stick.ResetStick();
            if(game.Player)game.Player.ClearCommand();
        }
        public void Pause()
        {
            // Local matches keep running, matching the future online interruption model.
            var modal = Box(page, 390, 250, 820, 400, ink); modal.GetComponent<Image>().raycastTarget = true;
            Label(modal, "TAKE A BREATHER", 45, 40, 730, 65, 44, cream);
            Label(modal, "The match keeps running while this menu is open.", 45, 125, 730, 70, 23, mint);
            Button(modal, "KEEP PLAYING", 45, 245, 350, 80, mint, () => Destroy(modal.gameObject));
            Button(modal, "LEAVE MATCH", 425, 245, 350, 80, cream, LeaveCurrentMatch);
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
            UpdateRace();
        }
    }
}
