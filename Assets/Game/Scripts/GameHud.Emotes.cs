using UnityEngine;

namespace TumbleCircuit
{
    public sealed partial class GameHud
    {
        RectTransform emoteTray;
        UnityEngine.UI.Button emoteButton;
        float nextEmote;
        void CreateEmotes()
        {
            emoteButton = CircleControl(page,"Emotes",1448,154,112,HudSymbol.Shape.Smile,ToggleEmotes);
            emoteTray = Box(page,1040,282,520,202,hudBackground);
            emoteTray.name = "Emote selector";
            var choices = new[]{CourierEmote.Wave, CourierEmote.Hop, CourierEmote.Cheer,CourierEmote.Twirl,CourierEmote.Hug,CourierEmote.Shy};
            for(int i = 0; i < choices.Length; i++) {
                var emote = choices[i];
                LobbyButton(emoteTray,emote.ToString().ToUpperInvariant(),12+i%3*169,12+i/3*96,157,82,i%2==0?lobbyBlue:lobbyPurple,()=>ChooseEmote(emote),23);
            }
            emoteTray.gameObject.SetActive(false);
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
        }
    }
}
