using System;
using System.Collections.Generic;
using EFT;
using EFT.Animations;
using Fika.Core.Main.Players;
using Fika.Core.Modding;
using Fika.Core.Modding.Events;
using Fika.Core.Networking;
using Fika.Core.Networking.LiteNetLib;
using Fika.Core.Networking.LiteNetLib.Utils;
using UnityEngine;

namespace Hawks.Lebel.Network
{
    // No victim, damage or position is accepted from a remote peer.
    public struct ThrustPacket : INetSerializable
    {
        public int Actor, Sequence;
        public bool Start;
        public float Extension;
        public void Serialize(NetDataWriter w)
        {
            w.Put(Actor); w.Put(Sequence); w.Put(Start); w.Put(Extension);
        }
        public void Deserialize(NetDataReader r)
        {
            Actor = r.GetInt(); Sequence = r.GetInt(); Start = r.GetBool(); Extension = r.GetFloat();
        }
    }

    public sealed class ThrustSync : MonoBehaviour
    {
        private IFikaNetworkManager manager;
        private int sequence;
        private sealed class Motion
        {
            public ObservedPlayer Actor;
            public ProceduralWeaponAnimation Host;
            public AnimatorPose Pose;
            public float Started, Extension;
        }

        private readonly Dictionary<int, Motion> active = new Dictionary<int, Motion>();
        private readonly Dictionary<int, int> seen = new Dictionary<int, int>();
        private readonly List<int> expired = new List<int>();

        private void Awake()
        {
            FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerCreatedEvent>(Created);
            FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerDestroyedEvent>(Closed);
            MountedBayonet.ThrustChanged += Send;
        }

        private void Created(FikaNetworkManagerCreatedEvent ev)
        {
            ResetSession();
            manager = ev.Manager;
            if (manager is FikaServer) manager.RegisterPacket<ThrustPacket, NetPeer>(Relay);
            else manager.RegisterPacket<ThrustPacket>(Receive);
        }

        private void Closed(FikaNetworkManagerDestroyedEvent ev)
        {
            if (ReferenceEquals(manager, ev.Manager)) ResetSession();
        }

        private void OnDestroy()
        {
            MountedBayonet.ThrustChanged -= Send;
            FikaEventDispatcher.UnsubscribeEvent<FikaNetworkManagerCreatedEvent>(Created);
            FikaEventDispatcher.UnsubscribeEvent<FikaNetworkManagerDestroyedEvent>(Closed);
            ResetSession();
        }

        private void ResetSession()
        {
            foreach (var motion in active.Values) Clear(motion);
            active.Clear();
            seen.Clear();
            sequence = 0;
            manager?.UnregisterPacket<ThrustPacket>();
            manager = null;
        }

        private void Send(Player actor, bool start, float extension)
        {
            if (manager == null || !(actor is FikaPlayer p) || !p.IsYourPlayer || p is ObservedPlayer) return;
            var packet = new ThrustPacket { Actor = p.NetId, Start = start, Sequence = ++sequence, Extension = extension };
            try { manager.SendData(ref packet, DeliveryMethod.ReliableOrdered); }
            catch (Exception ex) { Debug.LogWarning("[Rosalie] Could not send pose: " + ex.Message); }
        }

        private void Relay(ThrustPacket packet, NetPeer peer)
        {
            if (Accept(packet, peer))
                manager.SendData(ref packet, DeliveryMethod.ReliableOrdered, peer);
        }

        private void Receive(ThrustPacket packet) => Accept(packet, null);

        private bool Accept(ThrustPacket packet, NetPeer peer)
        {
            var players = manager?.CoopHandler?.Players;
            if (players == null || !players.TryGetValue(packet.Actor, out var player) ||
                !(player is ObservedPlayer actor) || !actor || actor.IsObservedAI ||
                !(packet.Extension >= 0 && packet.Extension <= .08f) || packet.Sequence <= 0) return false;
            if (manager is FikaServer && (!(peer?.Tag is string name) ||
                actor.Profile?.Info?.MainProfileNickname != name)) return false;
            if (seen.TryGetValue(packet.Actor, out int last) && packet.Sequence <= last) return false;
            if (packet.Start && !MountedBayonet.HasMountedBlade(actor)) return false;
            seen[packet.Actor] = packet.Sequence;
            if (active.TryGetValue(packet.Actor, out var old))
            {
                Clear(old);
                active.Remove(packet.Actor);
            }
            var host = actor.ProceduralWeaponAnimation;
            if (!packet.Start || !host || Application.isBatchMode) return true;
            var pose = ScriptableObject.CreateInstance<AnimatorPose>();
            pose.name = "Rosalie remote thrust";
            pose.Blend = AnimationCurve.Linear(0, 1, MountedBayonet.End, 1);
            host.ActiveBlends.Add((pose, 0f, true));
            active.Add(packet.Actor, new Motion
            {
                Actor = actor,
                Host = host,
                Pose = pose,
                Started = Time.time,
                Extension = packet.Extension
            });
            return true;
        }

        private void Update()
        {
            if (active.Count == 0) return;
            expired.Clear();
            foreach (var pair in active)
            {
                var m = pair.Value;
                float elapsed = Time.time - m.Started;
                if (!m.Actor || !m.Host || m.Actor.HealthController?.IsAlive != true ||
                    elapsed >= MountedBayonet.End || !MountedBayonet.HasMountedBlade(m.Actor))
                {
                    Clear(m);
                    expired.Add(pair.Key);
                }
                else MountedBayonet.Sample(m.Pose, elapsed, m.Extension);
            }
            foreach (var id in expired) active.Remove(id);
        }

        private static void Clear(Motion m)
        {
            if (m.Host) m.Host.ActiveBlends.RemoveAll(x => x.Pose == m.Pose);
            if (m.Pose) Destroy(m.Pose);
        }
    }
}
