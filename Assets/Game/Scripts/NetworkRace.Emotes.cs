using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TumbleCircuit.Online
{
    public sealed partial class NetworkRace
    {
        readonly Dictionary<int,float> emoteCooldowns = new Dictionary<int,float>();
        public void RequestEmote(CourierEmote emote)
        {
            if(IsServer || !IsActive || !welcomed || !CanEmote(game.Player, emote)) return;
            using(var writer = new FastBufferWriter(2, Allocator.Temp)) {
                writer.WriteValueSafe((byte)game.RoundNumber); writer.WriteValueSafe((byte)emote);
                manager.CustomMessagingManager.SendNamedMessage("tc/emote-request", NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }
        public static bool CanEmote(RunnerMotor runner, CourierEmote emote) =>
            CourierEmoteLibrary.IsPlayerEmote(emote) && runner && runner.Active && runner.Stun <= 0 &&
            !runner.IsDiving && runner.Grounded && new Vector2(runner.Velocity.x,runner.Velocity.z).sqrMagnitude < .16f;

        void OnEmoteRequest(ulong sender, FastBufferReader reader)
        {
            if(!IsServer || allocation == null || !clients.TryGetValue(sender, out int slot) || reader.Length != 2) return;
            if(emoteCooldowns.TryGetValue(slot, out float next) && Time.unscaledTime < next) return;
            reader.ReadValueSafe(out byte round); reader.ReadValueSafe(out byte value);
            if(round != game.RoundNumber || (game.Phase != MatchPhase.Countdown && game.Phase != MatchPhase.Playing)) return;
            var runner = game.Runners.FirstOrDefault(r => r.Id == slot);
            if(!CanEmote(runner, (CourierEmote)value)) return;
            emoteCooldowns[slot] = Time.unscaledTime + 3;
            using(var writer = new FastBufferWriter(3, Allocator.Temp)) {
                writer.WriteValueSafe(round); writer.WriteValueSafe((byte)slot); writer.WriteValueSafe(value);
                manager.CustomMessagingManager.SendNamedMessageToAll("tc/emote", writer, NetworkDelivery.ReliableSequenced);
            }
        }
        void OnEmote(ulong sender, FastBufferReader reader)
        {
            if(IsServer || !welcomed || sender != NetworkManager.ServerClientId || reader.Length != 3) return;
            reader.ReadValueSafe(out byte round); reader.ReadValueSafe(out byte slot); reader.ReadValueSafe(out byte value);
            if(round != game.RoundNumber) return;
            PresentEmote(slot, (CourierEmote)value);
        }
        // Every courier on a client is a replica, the local player's included, so this is the
        // one place an accepted emote becomes visible. Nothing plays speculatively: the server's
        // broadcast is what starts the performance on every screen, at the same moment.
        public bool PresentEmote(int slot, CourierEmote emote)
        {
            if(!CourierEmoteLibrary.IsPlayerEmote(emote)) return false;
            var runner = game.Runners.FirstOrDefault(r => r.Id == slot);
            if(!runner || !runner.Active) return false;
            var animation = runner.Visual ? runner.Visual.GetComponent<CourierAnimation>() : null;
            if(!animation) return false;
            animation.PlayEmote(emote); return true;
        }
    }
}
