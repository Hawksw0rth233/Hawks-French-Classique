using Comfort.Common;
using EFT;
using EFT.Animations;
using EFT.Ballistics;
using EFT.InputSystem;
using ETranslateResult = EFT.InputSystem.InputNode.ETranslateResult;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Lebel
{
    // Decorate only this rifle’s local input translator. No global command or shot interception.
    public sealed class MountedBayonet : MonoBehaviour, IHandsInputTranslator
    {
        private PlayerOwner owner;
        private FirearmHandsInputTranslator original;
        private Player player;
        private Player.FirearmController rifle;
        private Slot lug;
        private Knife blade;
        private bool selected, resolved;
        private AnimatorPose thrust;
        private ProceduralWeaponAnimation animationHost;
        private int mask;
        private const float Peak = .23f;
        public static event System.Action<Player, bool, float> ThrustChanged;
        public const float End = .58f;
        private float extension;
        private Transform shoulder, grip;
        private float reachLimit;
        private float thrustTime;
        private static readonly AnimationCurve drive = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(.135f, -.10f),
            new Keyframe(.202f, .025f, 2.8f, 2.8f), new Keyframe(Peak, .08f),
            new Keyframe(.307f, .08f), new Keyframe(.464f, .012f, -.24f, -.24f), new Keyframe(End, 0));
        private static readonly AnimationCurve coil = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(.117f, 1), new Keyframe(.224f, 0),
            new Keyframe(.307f, 0), new Keyframe(.446f, .34f), new Keyframe(End, 0));

        private void Awake()
        {
            thrust = ScriptableObject.CreateInstance<AnimatorPose>();
            thrust.name = "Rosalie thrust";
            // Position and rotation have separate timing. Let EFT apply both before its arm IK.
            thrust.Blend = AnimationCurve.Linear(0, 1, End, 1);
            mask = LayerMask.GetMask("HitCollider", "HighPolyCollider", "TransparentCollider", "Water");
        }

        private void Update()
        {
            var world = Singleton<GameWorld>.Instance;
            var current = world == null ? null : world.MainPlayer;
            var hands = current ? current.HandsController as Player.FirearmController : null;
            if (!ReferenceEquals(hands, rifle) || !current || current != player)
            {
                if (rifle != null) Detach();
                if (hands?.Item?.StringTemplateId != Rosalie.Rifle) return;
                var input = current.GetComponent<PlayerOwner>();
                if (!input || !(input.HandsInputTranslator is FirearmHandsInputTranslator native)) return;
                original = native;
                player = current;
                rifle = hands;
                owner = input;
                rifle.OnShot += RememberDischarge;

            }
            if (rifle == null) return;
            if (!owner || (!ReferenceEquals(owner.HandsInputTranslator, this) && owner.HandsInputTranslator != original))
            {
                Detach();
                return;
            }
            if (lug == null || !ReferenceEquals(lug.ParentItem?.CurrentAddress?.Container?.ParentItem, rifle.Item))
            {
                lug = null;
                foreach (var slot in rifle.Item.AllSlots)
                    if (slot.ID == "mod_muzzle") { lug = slot; break; }
            }
            var mounted = lug?.ContainedItem as Knife;
            if (mounted != blade)
            {
                Cancel();
                blade = Rosalie.OnLug(mounted) ? mounted : null;
            }
            // ExtendedPlayerOwner forwards commands directly in the hideout.
            // Keep both routes on the same per-player translator.
            if (blade != null && owner.HandsInputTranslator == original) owner.HandsInputTranslator = this;
            if (blade == null && ReferenceEquals(owner.HandsInputTranslator, this)) owner.HandsInputTranslator = original;
            if (animationHost == null) return;
            if (!Ready()) { Cancel(); return; }

            // EFT can fade a procedural pose when another pose starts. Keep only
            // our own wind-up moving forward until impact, never restart the attack.
            var blends = animationHost.ActiveBlends;
            int index = -1;
            for (int i = 0; i < blends.Count; i++)
                if (blends[i].Pose == thrust) { index = i; break; }
            if (index < 0 || !blends[index].Active)
            {
                if (resolved || rifle.IsInInteraction() || player.MovementContext.IsInMountedState)
                {
                    StopThrust();
                    return;
                }
                thrustTime += Time.deltaTime * animationHost.WeaponFlipSpeed;
                if (index < 0) blends.Add((thrust, thrustTime, true));
                else blends[index] = (thrust, thrustTime, true);
            }
            else thrustTime = Mathf.Max(thrustTime, blends[index].Time);

            PoseAt(Mathf.Min(thrustTime, End));
            if (!resolved && thrustTime >= .195f)
            {
                bool last = thrustTime >= Peak;
                resolved = true;
                if (!Strike(world, last ? extension : -thrust.Position.y)) resolved = last;
            }
            if (thrustTime >= End) StopThrust();
        }

        private bool Ready() => player && owner && player.HandsController == rifle &&
            !player.IsInventoryOpened && player.HealthController.IsAlive &&
            blade != null && lug?.ContainedItem == blade && Rosalie.OnLug(blade);

        public ETranslateResult TranslateCommand(ECommand command)
        {
            if (Handle(command) == ETranslateResult.Block) return ETranslateResult.Block;
            return original?.TranslateCommand(command) ?? ETranslateResult.Ignore;
        }

        private ETranslateResult Handle(ECommand command)
        {
            if (!Ready()) return ETranslateResult.Ignore;
            if (command == ECommand.SelectFirstPrimaryWeapon || command == ECommand.SelectSecondPrimaryWeapon)
            {
                var slot = command == ECommand.SelectFirstPrimaryWeapon ?
                    EquipmentSlot.FirstPrimaryWeapon : EquipmentSlot.SecondPrimaryWeapon;
                if (player.Equipment.GetSlot(slot).ContainedItem != rifle.Item)
                    return ETranslateResult.Ignore;
                if (selected) Cancel();
                else
                {
                    if (rifle.IsAiming) rifle.SetAim(false);
                    if (original._firearmTriggerPressed)
                    {
                        original._firearmTriggerPressed = false;
                        rifle.SetTriggerPressed(false);
                    }
                    selected = true;
                }
                return ETranslateResult.Block;
            }
            if (!selected) return ETranslateResult.Ignore;
            switch (command)
            {
                case ECommand.ToggleShooting:
                    BeginThrust();
                    return ETranslateResult.Block;
                case ECommand.EndShooting:
                    return ETranslateResult.Block;
                case ECommand.ReloadWeapon:
                case ECommand.QuickReloadWeapon:
                case ECommand.CheckAmmo:
                case ECommand.CheckChamber:
                case ECommand.ExamineWeapon:
                case ECommand.UnloadMagazine:
                case ECommand.ChamberUnload:
                case ECommand.CheckFireMode:
                case ECommand.ToggleAlternativeShooting:
                    return animationHost && !resolved ? ETranslateResult.Block : ETranslateResult.Ignore;
                default:
                    return ETranslateResult.Ignore;
            }
        }

        public void TranslateAxes(ref float[] axes) => original?.TranslateAxes(ref axes);

        private void BeginThrust()
        {
            if (animationHost || player.IsSprintEnabled || player.MovementContext.IsInMountedState ||
                !rifle.FirearmsAnimator.IsIdling()) return;
            var host = player.ProceduralWeaponAnimation;
            if (!host) return;
            foreach (var blend in host.ActiveBlends)
                if (blend.Active) return;
            var knife = blade.GetItemComponent<KnifeComponent>();
            if (knife == null) return;
            if (rifle.IsAiming) rifle.SetAim(false);
            thrustTime = 0f;
            MeasureReach(host);
            thrust.Position = Vector3.zero;
            thrust.Rotation = Vector3.zero;
            resolved = false;
            animationHost = host;
            host.AssignAnimatorPose(thrust);
            player.Physical.ConsumeAsMelee(knife.Template.SecondaryConsumption);
            ThrustChanged?.Invoke(player, true, extension);
        }

        private void MeasureReach(ProceduralWeaponAnimation host)
        {
            var links = rifle.HandsHierarchy;
            shoulder = links.GetTransform(ECharacterWeaponBones.HumanLUpperarm);
            var palm = links.GetTransform(ECharacterWeaponBones.HumanLPalm);
            grip = host.HandsContainer.Weapon.Find("weapon_L_IK_marker");
            if (!grip) grip = palm;
            // Sum the actual upper arm and all three forearm segments, not the bent arm chord.
            float length = 0f;
            var joint = palm;
            for (int i = 0; joint && joint != shoulder && joint.parent && i < 8; i++)
            {
                length += Vector3.Distance(joint.position, joint.parent.position);
                joint = joint.parent;
            }
            reachLimit = (joint == shoulder && length > .4f && length < .7f ? length : .54746f) - .027f;
            extension = 0;
            if (!shoulder || !grip) return;
            var root = host.HandsContainer.WeaponRootAnim.parent;
            var delta = grip.position - shoulder.position;
            var axis = root.TransformDirection(Vector3.down);
            float along = Vector3.Dot(delta, axis);
            float radial = Mathf.Max(0, delta.sqrMagnitude - along * along);
            extension = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0, reachLimit * reachLimit - radial)) - along, 0, .08f);
        }

        private void PoseAt(float time) => Sample(thrust, time, extension);

        public static bool HasMountedBlade(Player actor)
        {
            var weapon = actor?.HandsController?.Item as Weapon;
            if (weapon?.StringTemplateId != Rosalie.Rifle) return false;
            foreach (var slot in weapon.AllSlots)
                if (slot.ID == "mod_muzzle" && Rosalie.OnLug(slot.ContainedItem)) return true;
            return false;
        }

        // Remote replicas use this same motion without invoking input, hit tests or stamina.
        public static void Sample(AnimatorPose thrust, float time, float extension)
        {
            float twist = coil.Evaluate(time);
            float offset = drive.Evaluate(time);
            if (offset > 0) offset *= extension / .08f;
            // The stock clears the shoulder before driving forward. No reverse bounce.
            float drop = Mathf.SmoothStep(0, 1, time / .13f) * Mathf.SmoothStep(0, 1, (End - time) / .19f);
            thrust.Position = new Vector3(.047f * twist, -offset, -.043f * drop);
            thrust.Rotation = new Vector3(2.1f * twist, -14f * twist - 3f * drop, 4.6f * twist);
        }

        // OnShot is emitted only after the native projectile path. Effects and audio follow it.
        // If the effect chain aborts, recover only the missing sound, never repeat the shot.
        private static readonly System.Reflection.FieldInfo StartFire =
            HarmonyLib.AccessTools.Field(typeof(WeaponSoundPlayer), "_startFire");
        private Ammo pending;
        private double audioStamp;
        private void RememberDischarge()
        {
            if (!BladeActive() || StartFire == null || !rifle.WeaponSoundPlayer ||
                !(rifle.CurrentOperation is Player.FirearmController.FireOperation fire)) return;
            audioStamp = (double)StartFire.GetValue(rifle.WeaponSoundPlayer);
            pending = fire._singleShotData.AmmoToFire;
        }

        private bool BladeActive() => blade != null && Rosalie.OnLug(blade);

        private void LateUpdate()
        {
            var ammo = pending;
            pending = null;
            if (ammo == null || !Ready() || !rifle.WeaponSoundPlayer) return;
            var sound = rifle.WeaponSoundPlayer;
            if ((double)StartFire.GetValue(sound) != audioStamp || !rifle.CurrentFireport.Original) return;
            rifle.PlayFireBulletSound(sound, ammo, rifle.CurrentFireport.position, rifle.WeaponDirection, false);
        }

        private bool Strike(GameWorld world, float progress)
        {
            var knife = blade.GetItemComponent<KnifeComponent>();
            if (knife == null || world == null) return true;
            var direction = player.LookDirection.normalized;
            var origin = player.MovementContext.RibcagePosition();
            float reach = 1.52f + progress;
            var hits = Physics.SphereCastAll(origin, .046f, direction, reach, mask, QueryTriggerInteraction.Collide);
            RaycastHit nearest = default;
            BallisticCollider target = null;
            foreach (var hit in hits)
            {
                var collider = hit.collider;
                if (!collider || player.HasBodyPartCollider(collider) || hit.distance > reach) continue;
                var part = collider.GetComponent<BallisticCollider>();
                if (part is ArmorPlateCollider || (!part && collider.isTrigger)) continue;
                if (collider.transform.IsChildOf(player.gameObject.transform)) continue;
                nearest = hit;
                reach = hit.distance;
                target = part;
            }
            if (!nearest.collider) return false;
            if (!target) return true;
            DealHit(world, target, nearest.collider, nearest.distance > 0 ? nearest.point : nearest.collider.ClosestPoint(origin),
                nearest.normal, direction);
            return true;
        }

        private void DealHit(GameWorld world, BallisticCollider target, Collider collider, Vector3 point,
            Vector3 normal, Vector3 direction)
        {
            var template = blade.GetItemComponent<KnifeComponent>().Template;
            float damage = template.KnifeHitStabDam;
            if (player.Physical.HandsStamina.Exhausted)
                damage *= Singleton<GlobalConfiguration>.Instance.Stamina.ExhaustedMeleeDamageMultiplier;
            world.HackShot(new DamageInfo
            {
                DamageType = EDamageType.Melee,
                Damage = damage * (1f + (float)player.Skills.StrengthBuffMeleePowerInc),
                PenetrationPower = template.StabPenetration,
                ArmorDamage = 1f,
                Direction = direction,
                HitCollider = collider,
                HitPoint = point,
                Player = world.GetEverExistedBridgeByProfileID(player.ProfileId),
                HittedBallisticCollider = target,
                HitNormal = normal,
                Weapon = blade,
                IsForwardHit = true,
                StaminaBurnRate = template.StaminaBurnRate
            });
            if (target is BodyPartCollider) player.Skills.FistfightAction.Complete();
        }

        private void StopThrust()
        {
            var host = animationHost;
            animationHost = null;
            if (!host) return;
            if (player && thrustTime < Peak) ThrustChanged?.Invoke(player, false, 0f);
            host.ActiveBlends.RemoveAll(x => x.Pose == thrust);
            host.UpdateCustomEffector();
        }

        private void Cancel()
        {
            selected = false;
            StopThrust();
        }

        private void Detach()
        {
            Cancel();
            if (owner && ReferenceEquals(owner.HandsInputTranslator, this)) owner.HandsInputTranslator = original;
            original = null;
            if (rifle != null) rifle.OnShot -= RememberDischarge;
            pending = null;
            owner = null;
            player = null;
            rifle = null;
            blade = null;
            lug = null;
        }

        private void OnDisable() => Detach();
        private void OnDestroy() { Detach(); if (thrust) Destroy(thrust); }
    }
}
