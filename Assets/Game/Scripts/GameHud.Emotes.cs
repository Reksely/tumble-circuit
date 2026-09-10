using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        RectTransform emoteTray;
        Button emoteButton;
        float nextEmote;
        // Picker order: the friendliest first, so the top row is what a new player taps.
        static readonly CourierEmote[] EmoteChoices={CourierEmote.Wave,CourierEmote.Hop,CourierEmote.Cheer,CourierEmote.Twirl,CourierEmote.Hug,CourierEmote.Shy};
        // Tray geometry. It fills the right-hand column between the Emotes button (bottom 266)
        // and the jump control (top 650): three 156px tiles a thumb can hit, in two rows, none
        // of them over the course centre, the timer or the jump/dash cluster.
        const float EmoteTrayX=1040,EmoteTrayY=288,EmoteTrayWidth=520,EmoteTrayHeight=346,EmoteTileWidth=156,EmoteTileHeight=152;
        const int EmoteBubbleCount=6;
        sealed class EmoteBubble { public RectTransform Rect;public CanvasGroup Group;public RectTransform[] Stickers; }
        EmoteBubble[] emoteBubbles;
        readonly List<RunnerMotor> performers=new List<RunnerMotor>();
        Vector3 bubbleEye;
        System.Comparison<RunnerMotor> bubbleDepth;

        // One tint per emote, shared by the picker tile, the speech bubble and the world burst,
        // so a performance reads as the same thing wherever it is seen.
        public static Color EmoteTint(CourierEmote emote)=>emote switch {
            CourierEmote.Wave=>lobbyBlue, CourierEmote.Hop=>mint, CourierEmote.Cheer=>lobbyYellow,
            CourierEmote.Twirl=>lobbyPurple, CourierEmote.Hug=>orange, CourierEmote.Shy=>ink, _=>cream };

        void CreateEmotes()
        {
            emoteButton=CircleControl(page,"Emotes",1448,154,112,HudSymbol.Shape.Smile,ToggleEmotes);
            emoteTray=Box(page,EmoteTrayX,EmoteTrayY,EmoteTrayWidth,EmoteTrayHeight,hudBackground);
            emoteTray.name="Emote selector";
            for(int i=0;i<EmoteChoices.Length;i++) {
                var emote=EmoteChoices[i];
                var tile=LobbyButton(emoteTray,"",14+i%3*168,14+i/3*166,EmoteTileWidth,EmoteTileHeight,EmoteTint(emote),()=>ChooseEmote(emote));
                tile.name=emote.ToString();
                EmoteSticker(tile.transform,emote,36,8,84);
                LobbyText(tile.transform,emote.ToString().ToUpperInvariant(),0,98,EmoteTileWidth,46,26);
            }
            emoteTray.gameObject.SetActive(false);
            emoteBubbles=new EmoteBubble[EmoteBubbleCount];
            for(int i=0;i<EmoteBubbleCount;i++)emoteBubbles[i]=BuildEmoteBubble(i);
        }
        public void ToggleEmotes()
        {
            if(emoteTray && emoteButton && emoteButton.gameObject.activeInHierarchy)
                emoteTray.gameObject.SetActive(!emoteTray.gameObject.activeSelf);
        }
        void ChooseEmote(CourierEmote emote)
        {
            emoteTray.gameObject.SetActive(false);
            if(Time.unscaledTime < nextEmote || !Online.NetworkRace.CanEmote(game.Player,emote)) return;
            nextEmote = Time.unscaledTime + 3;
            if(game.IsOnline) game.NetworkRace.RequestEmote(emote);
            else game.Player.Visual?.GetComponent<CourierAnimation>()?.PlayEmote(emote);
        }
        void UpdateEmotes()
        {
            if(!emoteButton) return;
            bool visible = game.Player && game.Player.Active && game.Phase == MatchPhase.Playing;
            emoteButton.gameObject.SetActive(visible);
            emoteButton.interactable = Time.unscaledTime >= nextEmote;
            if(!visible) emoteTray.gameObject.SetActive(false);
            UpdateEmoteBubbles();
        }

        // A sticker is a little character portrait composed from the HUD's own primitives: a cream
        // face with the Smile symbol, plus whatever makes the emote unmistakable at a glance.
        // Box, Symbol and Label all leave raycastTarget off, so no part of a sticker can ever
        // swallow a tap meant for the tile or control beneath it.
        RectTransform EmoteSticker(Transform parent,CourierEmote emote,float x,float y,float size)
        {
            var root=Rect(parent,x,y,size,size,emote+" sticker");
            float u=size/100f;
            void Dot(float dx,float dy,float d,Color c){var dot=Box(root,dx*u,dy*u,d*u,d*u,c);dot.GetComponent<RoundedPanel>().Radius=d*u*.5f;}
            void Bar(float dx,float dy,float w,float h,float angle,float radius,Color c)
            {
                var bar=Box(root,0,0,w*u,h*u,c);bar.GetComponent<RoundedPanel>().Radius=radius*u;
                bar.pivot=new Vector2(.5f,.5f);bar.anchoredPosition=new Vector2((dx+w*.5f)*u,-(dy+h*.5f)*u);bar.localRotation=Quaternion.Euler(0,0,angle);
            }
            void Face(float dx,float dy,float d){Dot(dx,dy,d,cream);Symbol(root,"Face",HudSymbol.Shape.Smile,dx*u,dy*u,d*u,ink);}
            void Sparkle(float cx,float cy,float d,Color c){Bar(cx-d*.5f,cy-d*.1f,d,d*.2f,0,d*.1f,c);Bar(cx-d*.5f,cy-d*.1f,d,d*.2f,90,d*.1f,c);}
            // Two circles on the upper edges of a square turned 45 degrees: the classic heart.
            void Heart(float dx,float dy,float d,Color c){Dot(dx,dy,d*.586f,c);Dot(dx+d*.414f,dy,d*.586f,c);Bar(dx+d*.207f,dy+d*.207f,d*.586f,d*.586f,45,d*.05f,c);}
            switch(emote) {
                case CourierEmote.Wave: Face(4,32,58);Dot(66,14,26,cream);Symbol(root,"Wave motion",HudSymbol.Shape.Ring,58*u,6*u,42*u,Color.white);break;
                case CourierEmote.Hop: Face(21,2,58);Symbol(root,"Hop arrow",HudSymbol.Shape.Jump,30*u,60*u,40*u,mint);Sparkle(12,82,16,mint);Sparkle(88,82,16,mint);break;
                case CourierEmote.Cheer: Face(21,32,58);Dot(2,10,22,cream);Dot(76,10,22,cream);Sparkle(50,12,22,lobbyYellow);Sparkle(12,46,12,lobbyYellow);Sparkle(88,46,12,lobbyYellow);break;
                case CourierEmote.Twirl: Symbol(root,"Twirl ring",HudSymbol.Shape.Ring,2*u,2*u,96*u,Color.white);Face(24,24,52);Dot(78,8,16,lobbyPurple);Sparkle(12,84,16,Color.white);break;
                case CourierEmote.Hug: Face(2,26,56);Heart(58,6,38,orange);Heart(66,58,26,orange);break;
                case CourierEmote.Shy: Face(14,16,64);Dot(18,46,13,orange);Dot(61,46,13,orange);Dot(36,58,28,cream);Symbol(root,"Shy hand",HudSymbol.Shape.Ring,34*u,56*u,32*u,ink);break;
                default: Face(21,21,58);break;
            }
            return root;
        }

        // A cream speech bubble that floats over whoever is performing, so a remote player's
        // emote is announced even when their courier is a few pixels tall. All six stickers are
        // built once and toggled, so nothing is allocated while the race runs.
        EmoteBubble BuildEmoteBubble(int index)
        {
            var rect=Box(page,0,0,120,120,cream);rect.name="Emote bubble "+index;rect.GetComponent<RoundedPanel>().Radius=32;
            rect.pivot=new Vector2(.5f,1);
            var tail=Box(rect,0,0,26,26,cream);tail.name="Bubble tail";tail.GetComponent<RoundedPanel>().Radius=4;
            tail.pivot=new Vector2(.5f,.5f);tail.anchoredPosition=new Vector2(60,-116);tail.localRotation=Quaternion.Euler(0,0,45);
            var group=rect.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
            var stickers=new RectTransform[EmoteChoices.Length];
            for(int i=0;i<stickers.Length;i++){stickers[i]=EmoteSticker(rect,EmoteChoices[i],14,14,92);stickers[i].gameObject.SetActive(false);}
            rect.gameObject.SetActive(false);
            return new EmoteBubble{Rect=rect,Group=group,Stickers=stickers};
        }

        void UpdateEmoteBubbles()
        {
            if(emoteBubbles==null)return;
            performers.Clear();
            if(game.Camera)
                foreach(var runner in game.Runners)
                    if(runner&&runner.Visual&&runner.Visual.GetComponent<CourierAnimation>() is CourierAnimation animation&&animation.PlayingEmote!=CourierEmote.None)performers.Add(runner);
            // Nearest first, like the nameplates: when bubbles run out, the courier you can
            // actually see keeps its announcement.
            if(performers.Count>1) {
                bubbleEye=game.Camera.transform.position;
                bubbleDepth??=(a,b)=>(a.transform.position-bubbleEye).sqrMagnitude.CompareTo((b.transform.position-bubbleEye).sqrMagnitude);
                performers.Sort(bubbleDepth);
            }
            for(int i=0;i<emoteBubbles.Length;i++)
                if(i>=performers.Count||!PlaceEmoteBubble(emoteBubbles[i],performers[i]))emoteBubbles[i].Rect.gameObject.SetActive(false);
        }

        // Test seam. A headless run has no screen to project into, so a fixed anchor stands in
        // for the projection and everything else the bubble does can still be exercised.
        System.Func<RunnerMotor,Vector2?> emoteAnchor;
        bool EmoteAnchor(RunnerMotor runner,out Vector2 anchor)
        {
            anchor=default;
            if(emoteAnchor!=null){var fixedAnchor=emoteAnchor(runner);if(fixedAnchor==null)return false;anchor=fixedAnchor.Value;return true;}
            // Projected from a point above the nameplate's anchor so the bubble sits over the
            // name and scales away with distance the way the courier does.
            var screen=game.Camera.WorldToScreenPoint(runner.transform.position+Vector3.up*3.1f);
            if(screen.z<=0||!RectTransformUtility.ScreenPointToLocalPointInRectangle(page,screen,null,out var point))return false;
            anchor=new Vector2(point.x+800,point.y-450);
            // NaN from a zero-sized canvas fails every comparison here, which is the right answer.
            return anchor.x>=60&&anchor.x<=1540&&anchor.y<=0&&anchor.y>=-900;
        }

        bool PlaceEmoteBubble(EmoteBubble bubble,RunnerMotor runner)
        {
            var animation=runner.Visual.GetComponent<CourierAnimation>();
            int index=System.Array.IndexOf(EmoteChoices,animation.PlayingEmote);
            if(index<0||!EmoteAnchor(runner,out var anchor))return false;
            float elapsed=animation.EmoteElapsed,weight=animation.EmoteWeight;
            // Pops on the first beat and shrinks away with the performance, so it reads as part
            // of the act rather than a label that happens to be nearby.
            float pop=elapsed<.28f?Mathf.Sin(elapsed/.28f*Mathf.PI)*.18f:0;
            bubble.Rect.anchoredPosition=new Vector2(anchor.x,anchor.y+136+Mathf.Sin(elapsed*4)*4);
            bubble.Rect.localScale=Vector3.one*((1+pop)*Mathf.Lerp(.6f,1,weight));
            bubble.Group.alpha=weight;
            for(int i=0;i<bubble.Stickers.Length;i++)
                if(bubble.Stickers[i].gameObject.activeSelf!=(i==index))bubble.Stickers[i].gameObject.SetActive(i==index);
            if(!bubble.Rect.gameObject.activeSelf)bubble.Rect.gameObject.SetActive(true);
            return true;
        }
    }
}
