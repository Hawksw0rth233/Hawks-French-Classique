using BepInEx;
using Comfort.Common;
using EFT;
using EFT.InputSystem;
using UnityEngine;
using Result = EFT.InputSystem.InputNode.ETranslateResult;

namespace Hawks.Rsc
{
    [BepInPlugin("hawks.rsc1917.clip", "RSC 1917 clip reload", "0.1.0")]
    public sealed class ClipReload : BaseUnityPlugin, IHandsInputTranslator
    {
        private const string Rsc = "13fe973dfa1d4c6f5d24745a";
        private PlayerOwner owner;
        private Player.FirearmController rifle;
        private FirearmHandsInputTranslator native;

        private void Update()
        {
            var world = Singleton<GameWorld>.Instance;
            var player = world == null ? null : world.MainPlayer;
            var hands = player ? player.HandsController as Player.FirearmController : null;
            if (owner && ReferenceEquals(hands, rifle) && ReferenceEquals(owner.HandsInputTranslator, this)) return;
            if (native != null) Detach();
            if (hands?.Item?.StringTemplateId != Rsc) return;
            var input = player.GetComponent<PlayerOwner>();
            if (!input || !(input.HandsInputTranslator is FirearmHandsInputTranslator original)) return;
            owner = input;
            native = original;
            rifle = hands;
            owner.HandsInputTranslator = this;
        }

        public Result TranslateCommand(ECommand command)
        {
            // Vanilla quick reload already stops if there is no spare magazine.
            // Normal reload would remove the empty clip and try a loose round.
            if (command != ECommand.ReloadWeapon || rifle.Item.StringTemplateId != Rsc)
                return native.TranslateCommand(command);
            var movement = owner.Player.MovementContext;
            if (movement.IsInMountedState) movement.StartExitingMountedState();
            native.ReloadExternalMagazine(rifle.Item, rifle.ShouldForceQuickReload());
            return Result.Block;
        }

        public void TranslateAxes(ref float[] axes) => native.TranslateAxes(ref axes);

        private void Detach()
        {
            if (owner && ReferenceEquals(owner.HandsInputTranslator, this)) owner.HandsInputTranslator = native;
            owner = null;
            rifle = null;
            native = null;
        }

        private void OnDisable() => Detach();
    }
}
