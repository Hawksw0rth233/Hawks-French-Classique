using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;


namespace Hawks.Chauchat;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 10)]
public sealed class Catalog(CustomItemService custom, TemplateTable templates, GlobalTable globals, TradersTable traders, BotTable bots, LocaleTable locales) : IOnLoad
{
    const string Host = "6410733d5dd49d77bd07847e";
    const string Lmg = "5beed0f50db834001c062b12";
    const string Caliber = "Caliber8x50RLebel";
    internal static string Key(string name) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes("Hawks.Chauchat." + name)))[..24].ToLowerInvariant();

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var shop = traders.GetTrader("5c0647fdd443bc2504c2d371")!.Assort;
        void Add(string name, string donor, int price, string shortName, string en, string ch, string jp,
            string desc, string zh, string ja, string bundle)
        {
            string category = donor == Host ? Lmg : donor;
            var result = custom.CreateItemFromClone(new NewItemFromCloneDetails
            {
                ItemTplToClone = donor,
                NewId = Key(name),
                NewItemName = "hawks_chauchat_" + name,
                ParentId = templates.Items[category].Parent,
                HandbookParentId = templates.Handbook.Items.First(x => x.Id == category).ParentId,
                HandbookPriceRoubles = price,
                FleaPriceRoubles = price * 1.06,
                AddToHandbook = true,
                AddToFleaPriceDb = true,
                Locales = new()
                {
                    ["en"] = new() { Name = en, ShortName = shortName, Description = desc },
                    ["ch"] = new() { Name = ch, ShortName = shortName, Description = zh },
                    ["jp"] = new() { Name = jp, ShortName = shortName, Description = ja }
                }
            });
            if (!result.Success) throw new InvalidDataException(string.Join(", ", result.Errors));
            var p = templates.Items[Key(name)].Properties!;
            p.Name = en;
            p.ShortName = shortName;
            p.Description = desc;
            p.Prefab = p.Prefab! with { Path = bundle + ".bundle" };
            // Prevent untranslated clients from displaying the donor cartridge.
            var prefix = Key(name) + " ";
            foreach (var (language, table) in locales.Global)
                table.AddTransformer(data =>
                {
                    if (data == null) return data;
                    data[prefix + "Name"] = language switch { "ch" => ch, "jp" => jp, _ => en };
                    data[prefix + "ShortName"] = shortName;
                    data[prefix + "Description"] = language switch { "ch" => zh, "jp" => ja, _ => desc };
                    return data;
                });
            var id = Key("offer." + name);
            shop.Items.Add(new Item
            {
                Id = id,
                Template = Key(name),
                ParentId = "hideout",
                SlotId = "hideout",
                Upd = new() { UnlimitedCount = true, StackObjectsCount = 999999 }
            });
            shop.BarterScheme[id] = [[new() { Template = "5449016a4bdc2d6f028b456f", Count = price }]];
            shop.LoyalLevelItems[id] = 2;
        }

        Add("ammo", "5887431f2459777e1612938f", 315, "Balle D", "8x50mmR Lebel Balle D", "8x50mmR 勒贝尔 D 型弹", "8x50mmR ルベル D弾",
            "The 8x50mmR Balle D carries a 12.8 g solid brass projectile. Its pointed nose and tapered base give it a flatter trajectory than the round-nosed Balle M it replaced. A groove around the primer catches the tip of the next round in a tubular magazine.",
            "8x50mmR D 型弹采用重 12.8 克的整体黄铜弹头。尖头和船尾形弹底使弹道比早期的 M 型圆头弹更平直。底火周围有一圈凹槽，供管状弹仓中后一发子弹的弹尖抵靠。",
            "8x50mmR D弾は重量12.8gの黄銅製一体弾頭を持つ。尖った先端と絞り込んだ尾部により、従来の丸頭のM弾より低伸する弾道を得た。雷管の周囲には管状弾倉内で次弾の先端を受ける環状の溝がある。", "patron_hawks_8x50r_balle_d");
        Add("poudre_b", "5887431f2459777e1612938f", 255, "Poudre B", "8x50mmR Lebel Balle M (Poudre B)", "8x50mmR 勒贝尔 M 型弹（Poudre B）", "8x50mmR ルベル M弾（Poudre B）",
            "France adopted this cartridge with the Lebel rifle in 1886. Its charge of Poudre B smokeless powder drove a 15 g lead-core bullet with a cupronickel jacket. The small flat on the nose kept the bullet from bearing directly on the primer of the next cartridge in the tubular magazine.",
            "法国于 1886 年随勒贝尔步枪一同采用的早期制式枪弹。采用 Poudre B 无烟发射药，弹头重 15 克，铅芯外包白铜被甲。弹头前端留有一小块平面，避免在管状弹仓中直接顶住前一发枪弹的底火。",
            "1886年にフランス軍がルベル小銃とともに採用した実包。無煙火薬のPoudre Bと、鉛芯を白銅で覆った15gの弾頭を用いる。管状弾倉内で前の実包の雷管を突かないよう、弾頭の先端は平らに仕上げられている。", "patron_hawks_8x50r_poudre_b");
        Add("mag", "641074a07fd350b98c0b3f96", 4200, "CSRG 20", "Chauchat 8x50mmR 20-round magazine", "绍沙 8x50mmR 20 发弹匣", "ショーシャ 8x50mmR 20連マガジン",
            "A detachable 20-round magazine for the Chauchat light machine gun. A long opening in the side of the crescent-shaped body lets the gunner check the remaining rounds at a glance.",
            "绍沙轻机枪用的 20 发可拆卸式弹匣。半月形匣体侧面开有一道狭长的观察窗，射手无需卸下弹匣就能查看余弹。",
            "ショーシャ軽機関銃用の20連着脱式マガジン。三日月形の本体側面に細長い確認窓があり、装着したまま残弾数を確認できる。", "mag_hawks_chauchat_20");
        // Preserve the installed part's instance ID and inventory slot in existing profiles.
        // The barrel now belongs to the receiver mesh. The removable assembly is the bipod.
        Add("barrel", "6513f037e06849f06c0957d7", 9800, "CSRG bipod", "CSRG Mle 1915 folding bipod", "绍沙 Mle 1915 折叠两脚架", "ショーシャ Mle 1915 折り畳み式二脚",
            "A folding steel bipod mounted on the Chauchat’s barrel jacket. The legs fold back along the gun for transport and swing down to provide a steady rest for prone fire.",
            "安装在绍沙轻机枪枪管护筒上的钢制两脚架。行军时，两条支腿可向后折叠，贴在枪身两侧。卧姿射击时，向下展开即可支撑枪身。",
            "ショーシャ軽機関銃の銃身覆いに取り付ける鋼製の二脚。携行時は両脚を後方に折り畳んで銃の両側に沿わせ、伏射時には下に開いて銃を支える。", "bipod_hawks_chauchat");
        Add("gun", Host, 76400, "Chauchat", "CSRG Mle 1915 Chauchat 8x50mmR light machine gun", "CSRG Mle 1915 绍沙 8x50mmR 轻机枪", "CSRG Mle 1915 ショーシャ 8x50mmR 軽機関銃",
            "The French Army adopted the Chauchat in 1915 to give advancing infantry a source of automatic fire they could carry into an assault. Its long-recoil action gives each burst a distinctive, measured beat. The pronounced taper of the 8x50mmR Lebel cartridge accounts for the sweeping curve of the 20-round magazine.",
            "1915 年，法军采用了绍沙轻机枪，让步兵在冲锋时也能带上自动火力。绍沙采用枪管长后坐式自动原理，连射时每一声枪响都清晰可辨。8x50mmR 勒贝尔弹的弹壳锥度很大，20 发弹药依次排开，便形成了弹匣标志性的半月形轮廓。",
            "突撃する歩兵に随伴できる自動火器として、フランス軍が1915年に採用した軽機関銃。銃身長後座式を採用し、連射時には一発一発の銃声が際立つ独特のリズムを刻む。20連弾倉が三日月形に大きく湾曲しているのは、8x50mmRルベル弾の薬莢のテーパーが大きいためである。", "weapon_hawks_chauchat_container");

        var ammo = templates.Items[Key("ammo")].Properties!;
        ammo.Caliber = Caliber;
        ammo.CasingName = "8x50mmR Lebel";
        ammo.BulletMassGram = 12.8;
        ammo.BulletDiameterMilimeters = 8.33;
        ammo.InitialSpeed = 634;
        ammo.AmmoAccr = 0;
        ammo.AmmoRec = 0;
        ammo.ArmorDamage = 58;
        ammo.FragmentationChance = .08;
        ammo.DurabilityBurnModificator = 1;
        ammo.HeatFactor = 1.6;
        ammo.BallisticCoeficient = .48;
        ammo.Damage = 88;
        ammo.PenetrationPower = 32;
        ammo.Weight = .0275;

        var balleM = templates.Items[Key("poudre_b")].Properties!;
        balleM.Caliber = Caliber;
        balleM.CasingName = "8x50mmR Lebel";
        balleM.BulletMassGram = 15;
        balleM.BulletDiameterMilimeters = 8.33;
        balleM.InitialSpeed = 570;
        balleM.BallisticCoeficient = .29;
        balleM.AmmoAccr = 0;
        balleM.AmmoRec = 3;
        balleM.Damage = 103;
        balleM.PenetrationPower = 21;
        balleM.ArmorDamage = 43;
        balleM.FragmentationChance = .12;
        balleM.DurabilityBurnModificator = 1;
        balleM.HeatFactor = 1.6;
        balleM.Weight = .030;
        var mag = templates.Items[Key("mag")].Properties!;
        mag.Width = 2;
        mag.VisibleAmmoRangesString = "1-20";
        mag.Weight = .30;
        mag.Ergonomics = -4;
        mag.CheckTimeModifier = -15;
        mag.LoadUnloadModifier = 5;
        mag.MalfunctionChance = .05;
        mag.ConflictingItems = [];
        var stack = mag.Cartridges!.Single();
        stack.Parent = Key("mag");
        stack.Id = Key("stack");
        stack.MaxCount = 20;
        stack.Properties!.Filters!.Single().Filter = [Key("ammo"), Key("poudre_b")];
        var bipod = templates.Items[Key("barrel")].Properties!;
        bipod.Width = 1;
        bipod.Height = 4;
        bipod.ExtraSizeDown = 0;
        bipod.ConflictingItems = [];
        bipod.Weight = .34;
        bipod.Ergonomics = -6;
        bipod.Recoil = 0;
        var gun = templates.Items[Key("gun")].Properties!;
        gun.AmmoCaliber = Caliber;
        gun.DefAmmo = Key("ammo");
        gun.DefMagType = Key("mag");
        gun.BFirerate = 400;
        gun.SingleFireRate = 400;
        gun.Ergonomics = 34;
        gun.RecoilForceUp = 109;
        gun.RecoilForceBack = 368;
        gun.RecoilCamera = .038;
        gun.RecoilReturnSpeedHandRotation = 4.7;
        gun.RecoilDampingHandRotation = .79;
        gun.RecoilReturnPathDampingHandRotation = .73;
        gun.RecoilReturnPathOffsetHandRotation = 0;
        gun.RecoilStableIndexShot = 1;
        gun.RecoilStableAngleIncreaseStep = 0;
        gun.HipAccuracyRestorationDelay = .055;
        gun.HipAccuracyRestorationSpeed = 12;
        // EFT uses IronSightRange to solve elevation, independent of the ladder graduations.
        gun.IronSightRange = 100;
        gun.SightingRange = 2000;
        gun.EffectiveDistance = 600;
        gun.CenterOfImpact = .043;
        gun.MountingPosition = new SPTarkov.Server.Core.Models.Eft.Common.Vector3 { X = -.0007f, Y = -.739f, Z = -.021f };
        // One impulse per shot, with 22 ms of neutral time before the next 400 rpm shot.
        var recoil = gun.WeaponRecoilSettings!;
        gun.WeaponRecoilSettings = recoil with
        {
            Values = recoil.Values!.Select(channel => channel with
            {
                Process = channel.Process! with
                {
                    CurveTimeMultiply = 1,
                    TransformationCurve = new WeaponRecoilTransformationCurve
                    {
                        Keys = new[] { (0d, 0d), (.022, 1.5), (.059, .52), (.097, -.07), (.128, 0d) }
                            .Select(k => new WeaponRecoilTransformationCurveKey
                            {
                                Time = k.Item1,
                                Value = k.Item2,
                                InTangent = 0,
                                OutTangent = 0
                            }).ToList()
                    }
                }
            }).ToList()
        };
        gun.HeatFactorByShot = 2.3;
        gun.DurabilityBurnRatio = 1;
        gun.Velocity = 0;
        gun.WeapClass = "machinegun";
        gun.ReloadMode = templates.Items[Lmg].Properties!.ReloadMode;
        gun.Weight = 8.33;
        gun.Width = 7;
        gun.Height = 1;
        var chamber = gun.Chambers!.Single();
        chamber.Id = Key("chamber");
        chamber.Parent = Key("gun");
        chamber.Properties!.Filters!.Single().Filter = [Key("ammo"), Key("poudre_b")];
        gun.Slots = [.. gun.Slots!.Where(s => s.Name is "mod_magazine" or "mod_barrel")];
        var preset = Key("preset");
        var root = Key("root");
        var items = new List<Item> { new() { Id = root, Template = Key("gun") } };
        foreach (var slot in gun.Slots)
        {
            string part = slot.Name == "mod_magazine" ? "mag" : "barrel";
            if (part == "barrel") slot.Name = "mod_bipod";
            slot.Parent = Key("gun");
            slot.Id = Key(slot.Name!);
            slot.Required = false;
            slot.Properties!.Filters!.Single().Filter = [Key(part)];
            items.Add(new() { Id = Key("preset." + part), ParentId = root, SlotId = slot.Name, Template = Key(part) });
            shop.Items.Add(new() { Id = Key("fitted." + part), ParentId = Key("offer.gun"), SlotId = slot.Name, Template = Key(part) });
        }
        globals.ItemPresets[preset] = new Preset
        {
            Id = preset,
            Name = "Chauchat",
            Type = "Preset",
            Parent = root,
            Encyclopedia = Key("gun"),
            Items = items,
            ChangeWeaponName = false
        };
        foreach (var slot in templates.Items["55d7217a4bdc2d86028b456d"].Properties!.Slots!.Where(s => s.Name is "FirstPrimaryWeapon" or "SecondPrimaryWeapon"))
            foreach (var rule in slot.Properties!.Filters!) rule.Filter!.Add(Key("gun"));
        foreach (var language in locales.Global.Values)
            language.AddTransformer(data =>
            {
                if (data != null) data[Caliber] = "8x50R";
                return data;
            });
        foreach (var bot in bots.Types.Values)
        {
            var inv = bot?.BotInventory;
            if (inv?.Equipment == null || inv.Mods == null || inv.Ammo == null) continue;
            foreach (var pool in inv.Equipment.Values)
            {
                if (!pool.TryGetValue(Host, out var weight) || weight <= 0) continue;
                pool[Key("gun")] = Math.Max(1, weight / 5);
                inv.Mods[Key("gun")] = new()
                {
                    ["mod_magazine"] = [Key("mag")],
                    ["mod_bipod"] = [Key("barrel")]
                };
                if (!inv.Ammo.TryGetValue(Caliber, out var rounds))
                    inv.Ammo[Caliber] = rounds = new();
                rounds[Key("ammo")] = 3;
                rounds[Key("poudre_b")] = 1;
            }
        }
        return Task.CompletedTask;
    }
}
