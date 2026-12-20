using BepInEx;
using Comfort.Common;
using EFT;
using EFT.Animations;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Hawks.Chauchat
{
    [BepInPlugin("hawks.chauchat.movement", "Chauchat movement", "0.1.0")]
    public sealed class Movement : BaseUnityPlugin
    {
        private const string Gun = "ac618f538976cef4a6d5800e";
        private Track running, transition, sprint;
        private sealed class Gait
        {
            public float Phase, Blend, Strength;
        }

        private readonly Dictionary<Player, Gait> carriers = new Dictionary<Player, Gait>();
        private readonly List<Player> removed = new List<Player>();
        private readonly Gait local = new Gait();

        private sealed class Track
        {
            private readonly Vector3[] positions, angles;
            public float Length => (positions.Length - 1) / 30f;

            public Track(BinaryReader reader)
            {
                int count = reader.ReadInt32();
                positions = new Vector3[count];
                angles = new Vector3[count];
                for (int i = 0; i < count; ++i)
                {
                    positions[i] = ReadVector(reader);
                    angles[i] = ReadVector(reader) * Mathf.Rad2Deg;
                }
            }

            private static Vector3 ReadVector(BinaryReader reader) =>
                new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

            public void Sample(float seconds, out Vector3 position, out Vector3 angle)
            {
                float frame = Mathf.Clamp(seconds * 30f, 0, positions.Length - 1);
                int i = Mathf.Min((int)frame, positions.Length - 2);
                position = Vector3.Lerp(positions[i], positions[i + 1], frame - i);
                angle = Vector3.Lerp(angles[i], angles[i + 1], frame - i);
            }
        }

        private float nextFeedCheck;
        private void Update()
        {
            if (Time.unscaledTime < nextFeedCheck) return;
            nextFeedCheck = Time.unscaledTime + .5f;
            var world = Singleton<GameWorld>.Instance;
            if (world == null || world.AllAlivePlayersList == null)
            {
                carriers.Clear();
                return;
            }
            removed.Clear();
            foreach (var actor in carriers.Keys)
                if (!actor || actor == world.MainPlayer || actor.HealthController?.IsAlive != true ||
                    actor.HandsController?.Item?.StringTemplateId != Gun || !world.AllAlivePlayersList.Contains(actor))
                    removed.Add(actor);
            foreach (var actor in removed) carriers.Remove(actor);
            removed.Clear();
            foreach (var actor in world.AllAlivePlayersList)
            {
                if (!(actor is Player player) || !player) continue;
                var hands = player.HandsController;
                if (hands?.Item?.TemplateId.ToString() != Gun) continue;
                if (player != world.MainPlayer && !carriers.ContainsKey(player)) carriers.Add(player, new Gait());
                var root = hands.ControllerGameObject;
                if (root) CrescentFeed.Discover(root);
            }
        }

        private void Awake()
        {
            using (var reader = new BinaryReader(typeof(Movement).Assembly.GetManifestResourceStream("movement.bin")))
            {
                running = new Track(reader);
                transition = new Track(reader);
                sprint = new Track(reader);
            }
        }

        // Keep each carrier on their own stride; the full-body controller still owns locomotion.
        private void FixedUpdate()
        {
            var world = Singleton<GameWorld>.Instance;
            var p = world == null ? null : world.MainPlayer;
            if (p != null && p.HandsController?.Item?.StringTemplateId == Gun)
                Animate(p, local);
            else local.Phase = local.Blend = local.Strength = 0f;
            if (world == null) return;
            foreach (var pair in carriers)
            {
                var actor = pair.Key;
                if (actor && actor != p && actor.PointOfView == EPointOfView.ThirdPerson &&
                    actor.HandsController?.Item?.StringTemplateId == Gun && actor.HealthController?.IsAlive == true)
                    Animate(actor, pair.Value);
            }
        }

        private void Animate(Player p, Gait gait)
        {
            ref float phase = ref gait.Phase;
            ref float blend = ref gait.Blend;
            ref float strength = ref gait.Strength;
            var anim = p.ProceduralWeaponAnimation;
            var hands = anim?.HandsContainer;
            if (hands == null || anim.IsAiming)
            {
                strength = blend = 0f;
                return;
            }
            var velocity = p.Velocity;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            float dt = Time.fixedDeltaTime;
            strength = Mathf.MoveTowards(strength, Mathf.InverseLerp(1.25f, 2.6f, speed), dt * 5f);
            if (strength == 0f) { phase = blend = 0f; return; }
            bool fast = p.IsSprintEnabled && speed > 1.25f;
            float previous = blend;
            blend = Mathf.MoveTowards(blend, fast ? 1f : 0f, dt / transition.Length);
            phase += dt;
            if (previous < 1f && blend >= 1f) phase = 0f;
            running.Sample(phase % running.Length, out var pos, out var rot);
            transition.Sample(blend * transition.Length, out var offset, out var turn);
            sprint.Sample(phase % sprint.Length, out var sp, out var sr);
            sprint.Sample(0f, out var start, out var angle);
            pos = offset + pos * (1f - blend) + (sp - start) * blend;
            rot = turn + rot * (1f - blend) + (sr - angle) * blend;
            Drive(hands.HandsPosition, pos * (.5f * strength));
            Drive(hands.HandsRotation, rot * (.5f * strength));
        }

        private static void Drive(Spring spring, Vector3 displacement)
        {
            if (spring == null || spring.InputIntensity <= 0.0001f) return;
            spring.AddAcceleration(displacement * (spring.ReturnSpeed / spring.InputIntensity));
        }
    }
}
