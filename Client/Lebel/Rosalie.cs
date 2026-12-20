using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using BepInEx;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;

namespace Hawks.Lebel
{
    [BepInPlugin("hawks.lebel.rosalie", "Lebel Rosalie", "0.1.0")]
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Rosalie : BaseUnityPlugin
    {
        private const string Blade = "3e1ba66597385f2a5ae6a25c";
        private const string Barrel = "f4a625ef1d8d25d0c7e90f59";
        internal const string Rifle = "56c19aa12b661463f76a384a";
        private static readonly ResourceKey Mounted = new ResourceKey { path = "bayonet_hawks_lebel.bundle", rcid = "" };

        private void Awake()
        {
            gameObject.AddComponent<MountedBayonet>();
            if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("com.fika.core"))
            {
                try
                {
                    var folder = System.IO.Path.GetDirectoryName(typeof(Rosalie).Assembly.Location);
                    var bridge = System.Reflection.Assembly.LoadFrom(System.IO.Path.Combine(folder, "Hawks.Lebel.Fika.dll"));
                    var type = bridge.GetType("Hawks.Lebel.Network.ThrustSync", true);
                    gameObject.AddComponent(type);
                }
                catch (System.Exception ex)
                {
                    Logger.LogWarning("Fika thrust animation unavailable: " + ex.Message);
                }
            }
            var patches = new Harmony("hawks.lebel.rosalie");
            patches.Patch(AccessTools.Method(typeof(ObjectsFactory), nameof(ObjectsFactory.CreateItemAsync)),
                prefix: new HarmonyMethod(typeof(Rosalie), nameof(CreateMountedBlade)));
            patches.Patch(AccessTools.PropertyGetter(typeof(Weapon), nameof(Weapon.ErgonomicsDelta)),
                postfix: new HarmonyMethod(typeof(Rosalie), nameof(MountedWeight)));
        }

        internal static bool OnLug(Item blade) =>
            blade is Knife && blade.StringTemplateId == Blade &&
            blade.CurrentAddress?.Container is Slot slot && slot.ID == "mod_muzzle" &&
            slot.ParentItem?.StringTemplateId == Barrel;

        // A mounted blade is a rigid attachment. Only the standalone knife
        // has a WeaponPrefab and can be initialized as a hands controller.
        private static bool CreateMountedBlade(ObjectsFactory __instance, Item item,
            CancellationToken ct, ref Task<GameObject> __result)
        {
            if (!OnLug(item) || ct.IsCancellationRequested) return true;
            GameObject model;
            try
            {
                model = __instance.PopOrCreate(Mounted, ObjectsFactory.PoolsCategory.Raid);
            }
            catch (System.Exception error)
            {
                // Preserve the original knife factory if a bundle is unavailable.
                Debug.LogWarning("[Rosalie] Mounted model unavailable: " + error.Message);
                return true;
            }
            if (model == null) return true;
            model.transform.localScale = Vector3.one;
            __result = Task.FromResult(model);
            return false;
        }

        // Vanilla sums only Mod subclasses. The removable knife isn't one.
        private static void MountedWeight(Weapon __instance, ref float __result)
        {
            if (__instance.StringTemplateId != Rifle) return;
            foreach (var slot in __instance.AllSlots)
                if (slot.ID == "mod_muzzle" && OnLug(slot.ContainedItem))
                {
                    __result -= 2f / System.Math.Max(1f, __instance.Template.Ergonomics);
                    return;
                }
        }
    }
}
