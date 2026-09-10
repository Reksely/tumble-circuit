using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TumbleCircuit.Online;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TumbleCircuit.Tests
{
    public sealed class EmotePresentationTests
    {
        static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly CourierEmote[] PlayerEmotes={CourierEmote.Wave,CourierEmote.Hop,CourierEmote.Cheer,CourierEmote.Twirl,CourierEmote.Hug,CourierEmote.Shy};
        static MatchDirector Director(){var game=MatchDirector.Instance;return game?game:new GameObject("Emote presentation test").AddComponent<MatchDirector>();}
        static void Set(MatchDirector target,string property,object value)=>typeof(MatchDirector).GetProperty(property).SetValue(target,value);
        static void Refresh(MatchDirector game)=>typeof(GameHud).GetMethod("UpdateRace",Private).Invoke(game.Hud,null);
        static RectTransform[] Rects(string prefix)=>Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.name.StartsWith(prefix,System.StringComparison.Ordinal)).ToArray();

        [UnityTest] public IEnumerator ChosenEmoteHoldsFullWeightWhilePlayingAndReleasesAfterwards()
        {
            var holder=new GameObject("Emote weight root");
            var model=Object.Instantiate(Resources.Load<GameObject>("CourierBuddy"),holder.transform);
            try {
                var hand=model.GetComponentsInChildren<Transform>().First(t=>t.name=="LeftArm");
                var animation=model.AddComponent<CourierAnimation>();animation.ManualPreview=true;animation.Initialize();
                animation.RenderPose(CourierPose.Idle,0,.5f);var rest=hand.localPosition;var restTurn=hand.localRotation;
                Assert.That(animation.EmoteWeight,Is.EqualTo(0));
                float start=Time.unscaledTime;animation.PlayEmote(CourierEmote.Wave);
                Assert.AreEqual(CourierEmote.Wave,animation.PlayingEmote);
                float duration=animation.EmoteDuration(CourierEmote.Wave);Assert.That(duration,Is.GreaterThan(1.8f));
                while(Time.unscaledTime-start<.3f)yield return null;
                animation.RenderPose(CourierPose.Idle,0,.5f);
                Assert.That(animation.EmoteWeight,Is.EqualTo(1).Within(.001f),"A chosen emote plays at full weight, not faded under the idle pose");
                Assert.That(Quaternion.Angle(hand.localRotation,restTurn),Is.GreaterThan(45),"The wave must visibly raise the arm");
                // Still full weight mid-clip: the old blend dipped under the pose on every beat.
                while(Time.unscaledTime-start<duration*.5f)yield return null;
                animation.RenderPose(CourierPose.Idle,0,.5f);
                Assert.That(animation.EmoteWeight,Is.EqualTo(1).Within(.001f));
                Assert.AreEqual(CourierEmote.Wave,animation.PlayingEmote);
                // Past the clip and its settle the layer is gone and nothing is left behind.
                while(Time.unscaledTime-start<duration+.6f)yield return null;
                animation.RenderPose(CourierPose.Idle,0,.5f);
                Assert.AreEqual(CourierEmote.None,animation.PlayingEmote,"A finished performance releases on its own");
                Assert.That(animation.EmoteWeight,Is.EqualTo(0));
                Assert.That(Quaternion.Angle(hand.localRotation,restTurn),Is.LessThan(.5f));
                Assert.That(Vector3.Distance(hand.localPosition,rest),Is.LessThan(.00001f));
            } finally {Object.DestroyImmediate(holder);}
        }

        [UnityTest] public IEnumerator OneFramePoseFlickerDoesNotCancelButAHitStillReleases()
        {
            var holder=new GameObject("Emote flicker root");
            var model=Object.Instantiate(Resources.Load<GameObject>("CourierBuddy"),holder.transform);
            try {
                var animation=model.AddComponent<CourierAnimation>();animation.ManualPreview=true;animation.Initialize();
                float start=Time.unscaledTime;animation.PlayEmote(CourierEmote.Hug);
                while(Time.unscaledTime-start<.3f)yield return null;
                animation.RenderPose(CourierPose.Idle,0,.5f);
                // isGrounded dropping for one frame renders a Fall frame between two idle frames.
                animation.RenderPose(CourierPose.Fall,0,.5f);
                animation.RenderPose(CourierPose.Idle,0,.5f);
                Assert.AreEqual(CourierEmote.Hug,animation.PlayingEmote,"A one-frame pose flicker must not cancel the performance");
                Assert.That(animation.EmoteWeight,Is.EqualTo(1).Within(.001f));
                animation.RenderPose(CourierPose.Stunned,0,.5f);
                float hit=Time.unscaledTime;while(Time.unscaledTime-hit<.3f)yield return null;
                animation.RenderPose(CourierPose.Stunned,0,.5f);
                Assert.AreEqual(CourierEmote.None,animation.PlayingEmote,"A hit releases the performance");
                Assert.That(animation.EmoteWeight,Is.EqualTo(0));
            } finally {Object.DestroyImmediate(holder);}
        }

        [UnityTest] public IEnumerator RespawnClearsTheChosenEmote()
        {
            var game=Director();yield return null;
            try {
                game.StartMatch(PlayMode.Practice,0,0);yield return null;
                var animation=game.Player.Visual.GetComponent<CourierAnimation>();
                animation.PlayEmote(CourierEmote.Hop);Assert.AreEqual(CourierEmote.Hop,animation.PlayingEmote);
                game.Player.Teleport(game.Player.transform.position);
                Assert.AreEqual(CourierEmote.None,animation.PlayingEmote);Assert.That(animation.EmoteWeight,Is.EqualTo(0));
            } finally {game.GoHome();}
        }

        [UnityTest] public IEnumerator ReplicaRunnerPlaysARemoteEmoteAtFullWeight()
        {
            var game=Director();yield return null;
            try {
                game.ConfigureOnline(new RaceAllocation{matchId="emote-presentation",mode="knockout",maxPlayers=2,playlist=new[]{0},
                    players=new[]{new RacePlayer{id="host",name="Host"},new RacePlayer{id="guest",name="Guest"}}},1,false);
                game.ApplyRace(new RaceSnapshot{Tick=1,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=0,Capacity=1,Winner=-1,Mode=PlayMode.Knockout,FinishOrder=new byte[0],
                    Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=new Vector3(0,.2f,0)},new RaceRunnerState{Slot=1,Flags=8,Position=new Vector3(2,.2f,0)}}});
                var remote=game.Runners.Single(r=>r.Id==0);Assert.AreNotSame(game.Player,remote,"Slot 0 is the other player on this client");
                Assert.IsNotNull(game.NetworkRace);
                Assert.IsTrue(game.NetworkRace.PresentEmote(0,CourierEmote.Hug),"The server's emote event must reach the replica");
                var animation=remote.Visual.GetComponent<CourierAnimation>();Assert.IsNotNull(animation);
                Assert.AreEqual(CourierEmote.Hug,animation.PlayingEmote);
                animation.ManualPreview=true;animation.RenderPose(CourierPose.Idle,0,.5f);
                Assert.That(animation.EmoteWeight,Is.EqualTo(1).Within(.001f),"A remote emote plays at the same readable weight as a local one");
                // Locomotion, unknown slots and inactive runners are refused without disturbing the performance.
                Assert.IsFalse(game.NetworkRace.PresentEmote(0,CourierEmote.Run));
                Assert.IsFalse(game.NetworkRace.PresentEmote(0,CourierEmote.None));
                Assert.IsFalse(game.NetworkRace.PresentEmote(7,CourierEmote.Wave));
                Assert.AreEqual(CourierEmote.Hug,animation.PlayingEmote);
                // A snapshot that moves the replica far away is a respawn: the performance ends there.
                game.ApplyRace(new RaceSnapshot{Tick=2,Phase=MatchPhase.Playing,Round=1,Rounds=1,Course=0,Capacity=1,Winner=-1,Mode=PlayMode.Knockout,FinishOrder=new byte[0],
                    Runners=new[]{new RaceRunnerState{Slot=0,Flags=8,Position=new Vector3(0,.2f,30)},new RaceRunnerState{Slot=1,Flags=8,Position=new Vector3(2,.2f,0)}}});
                Assert.AreEqual(CourierEmote.None,animation.PlayingEmote,"A replica respawn clears its emote like Teleport() does on the authority");
            } finally {game.GoHome();}
        }

        [UnityTest] public IEnumerator PickerOffersExactlyTheSixPlayerEmotesOnThumbSizedTilesClearOfTheJumpControl()
        {
            var game=Director();yield return null;bool wasEnabled=game.enabled;
            try {
                game.StartMatch(PlayMode.Practice,0,0);yield return null;
                // Frozen like GameplayHudTests does, so the director's own loop cannot rebuild
                // the page or advance the round while the picker is being inspected.
                game.enabled=false;Set(game,"Phase",MatchPhase.Playing);Refresh(game);
                var tray=Rects("Emote selector").Single();
                Assert.IsFalse(tray.gameObject.activeSelf,"The tray starts closed");
                game.Hud.ToggleEmotes();Assert.IsTrue(tray.gameObject.activeSelf);
                var tiles=tray.GetComponentsInChildren<Button>(true);
                CollectionAssert.AreEquivalent(PlayerEmotes.Select(e=>e.ToString()),tiles.Select(b=>b.name),"Exactly the six player emotes, no locomotion entry");
                Assert.IsFalse(tiles.Any(b=>b.name==CourierEmote.Run.ToString()||b.name==CourierEmote.None.ToString()));
                foreach(var tile in tiles) {
                    var rect=(RectTransform)tile.transform;
                    Assert.GreaterOrEqual(rect.rect.width,140,tile.name+" is too narrow for a thumb");
                    Assert.GreaterOrEqual(rect.rect.height,140,tile.name+" is too short for a thumb");
                    Assert.IsTrue(rect.GetComponentsInChildren<RectTransform>(true).Any(r=>r.name==tile.name+" sticker"),tile.name+" has no portrait");
                    Assert.IsTrue(rect.GetComponentsInChildren<Text>(true).Any(t=>t.text==tile.name.ToUpperInvariant()),tile.name+" has no name");
                }
                // Inside the 1600x900 page, below the Emotes button (bottom 266), above the jump control (top 650).
                Assert.GreaterOrEqual(tray.anchoredPosition.x,0);
                Assert.LessOrEqual(tray.anchoredPosition.x+tray.rect.width,1600);
                Assert.GreaterOrEqual(-tray.anchoredPosition.y,266);
                Assert.LessOrEqual(-tray.anchoredPosition.y+tray.rect.height,650);
                // Every graphic in the tray that is not a tile's own face is decoration and must never take a tap.
                foreach(var graphic in tray.GetComponentsInChildren<Graphic>(true))
                    if(!graphic.GetComponent<Button>())Assert.IsFalse(graphic.raycastTarget,graphic.name+" would intercept input");
                Assert.IsFalse(tray.GetComponent<Graphic>().raycastTarget,"The tray panel itself must not swallow the look gesture");
                // Choosing closes the tray; toggling reopens it.
                tiles.First(b=>b.name==CourierEmote.Wave.ToString()).onClick.Invoke();
                Assert.IsFalse(tray.gameObject.activeSelf);
                game.Hud.ToggleEmotes();Assert.IsTrue(tray.gameObject.activeSelf);
                game.Hud.ToggleEmotes();Assert.IsFalse(tray.gameObject.activeSelf);
            } finally {game.enabled=wasEnabled;game.GoHome();}
        }

        [UnityTest] public IEnumerator EmoteBubbleFollowsThePerformerAndNeverInterceptsInput()
        {
            var game=Director();yield return null;bool wasEnabled=game.enabled;
            try {
                // Two live frames let the camera snap behind the new courier before the director is frozen.
                game.StartMatch(PlayMode.Practice,0,0);yield return null;yield return null;
                game.enabled=false;Set(game,"Phase",MatchPhase.Playing);Refresh(game);
                var bubbles=Rects("Emote bubble");
                Assert.That(bubbles.Length,Is.GreaterThan(0),"Bubbles are built with the race HUD");
                Assert.IsFalse(bubbles.Any(b=>b.gameObject.activeSelf),"No performer, no bubble");
                foreach(var graphic in bubbles.SelectMany(b=>b.GetComponentsInChildren<Graphic>(true)))
                    Assert.IsFalse(graphic.raycastTarget,graphic.name+" would intercept input");
                foreach(var bubble in bubbles) {
                    var group=bubble.GetComponent<CanvasGroup>();Assert.IsNotNull(group);Assert.IsFalse(group.blocksRaycasts);
                    Assert.AreEqual(PlayerEmotes.Length,bubble.GetComponentsInChildren<RectTransform>(true).Count(r=>r.name.EndsWith(" sticker",System.StringComparison.Ordinal)));
                }
                // A headless run has no screen to project into, so the placement is pinned to a
                // known anchor first; everything else the bubble does is proven here regardless.
                var seam=typeof(GameHud).GetField("emoteAnchor",Private);Assert.IsNotNull(seam);
                var performer=game.Player;
                seam.SetValue(game.Hud,new System.Func<RunnerMotor,Vector2?>(r=>r==performer?new Vector2(800,-300):(Vector2?)null));
                var animation=performer.Visual.GetComponent<CourierAnimation>();
                animation.PlayEmote(CourierEmote.Cheer);Refresh(game);
                var shown=bubbles.Where(b=>b.gameObject.activeSelf).ToArray();
                Assert.AreEqual(1,shown.Length,"One bubble for the one performer");
                Assert.That(shown[0].anchoredPosition.x,Is.EqualTo(800).Within(.01f),"The bubble sits over its performer");
                Assert.That(shown[0].anchoredPosition.y,Is.EqualTo(-300+136).Within(5),"The bubble floats just above the performer's anchor");
                var stickers=shown[0].GetComponentsInChildren<RectTransform>(true).Where(r=>r.name.EndsWith(" sticker",System.StringComparison.Ordinal)).ToArray();
                Assert.IsTrue(stickers.Single(r=>r.name==CourierEmote.Cheer+" sticker").gameObject.activeSelf,"The bubble shows the emote being performed");
                Assert.AreEqual(1,stickers.Count(r=>r.gameObject.activeSelf),"Only the performed emote's sticker is visible");
                Assert.That(shown[0].GetComponent<CanvasGroup>().alpha,Is.EqualTo(1).Within(.001f));
                foreach(var graphic in shown[0].GetComponentsInChildren<Graphic>(false))Assert.IsFalse(graphic.raycastTarget,graphic.name+" would intercept input while shown");
                // A performer the placement cannot anchor gets no bubble rather than a stray one.
                seam.SetValue(game.Hud,new System.Func<RunnerMotor,Vector2?>(r=>null));Refresh(game);
                Assert.IsFalse(shown[0].gameObject.activeSelf,"An unplaceable performer shows no bubble");
                // The real projection gate must agree with an independent projection, whichever way it goes
                // on this machine: hidden when the courier cannot be framed, shown when it can.
                seam.SetValue(game.Hud,null);Refresh(game);
                var page=Rects("Page").Single(r=>r.parent&&r.parent.name=="Safe Area");
                var screen=game.Camera.WorldToScreenPoint(performer.transform.position+Vector3.up*3.1f);
                bool reachable=screen.z>0&&RectTransformUtility.ScreenPointToLocalPointInRectangle(page,screen,null,out var point)
                    &&point.x+800>=60&&point.x+800<=1540&&point.y-450<=0&&point.y-450>=-900;
                Assert.AreEqual(reachable,shown[0].gameObject.activeSelf,"The projected bubble shows exactly when the performer can be framed on screen");
                animation.ClearEmote();Refresh(game);
                Assert.IsFalse(bubbles.Any(b=>b.gameObject.activeSelf),"The bubble leaves with the performance");
            } finally {game.enabled=wasEnabled;game.GoHome();}
        }
    }
}
