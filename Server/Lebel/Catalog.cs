using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;


namespace Hawks.Lebel;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 11)]
public sealed class Catalog(CustomItemService custom, TemplateTable templates, GlobalTable globals, TradersTable traders, BotTable bots, LocaleTable locales) : IOnLoad
{
    const string Host = "5bfd297f0db834001a669119";
    const string PoudreB = "eb205ecde783370cbc353bc3";
    const string Ammo = "34db9424a4d12d42948dd2ac";
    const string Caliber = "Caliber8x50RLebel";
    internal static string Key(string name) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes("Hawks.Lebel." + name)))[..24].ToLowerInvariant();

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var shop = traders.GetTrader("5c0647fdd443bc2504c2d371")!.Assort;
        void Add(string name, string donor, int price, string shortName, string en, string ch, string jp,
            string desc, string zh, string ja, string bundle)
        {
            string category = donor;
            var result = custom.CreateItemFromClone(new NewItemFromCloneDetails
            {
                ItemTplToClone = donor,
                NewId = Key(name),
                NewItemName = "hawks_lebel_" + name,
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

        if (!templates.Items.ContainsKey(Ammo))
            throw new InvalidDataException("Lebel requires the Balle D cartridge from Hawks's Chauchat.");

        Add("gun", Host, 32500, "Lebel 1886", "Fusil Mle 1886 M93 Lebel 8x50mmR bolt-action rifle", "勒贝尔 Mle 1886 M93 8x50mmR 栓动步枪", "ルベル Mle 1886 M93 8x50mmR ボルトアクションライフル",
            "Adopted by France in 1886, the Lebel was the first standard infantry rifle to use smokeless powder. The 1893 revision added a gas shield to the bolt head. Beneath the long walnut fore-end, an eight-round magazine feeds the action through a pivoting carrier.",
            "法国于 1886 年采用了勒贝尔步枪，它是首款使用无烟火药弹的制式步兵步枪。1893 年改型在枪机头部增设了挡气凸缘。修长的胡桃木护木内藏有八发管状弹仓，子弹经由摆动式托弹板逐发升至膛口。",
            "1886年にフランス軍が採用した、無煙火薬を用いる世界初の制式歩兵銃。1893年の改修で遊底頭にガスよけが加わった。長いクルミ材の先台に収まる8連管状弾倉から、給弾板が実包を一発ずつ持ち上げる。", "weapon_hawks_lebel_container");
        Add("mag", "5ae0973a5acfc4001562206c", 3100, "Lebel 8", "Lebel 8x50mmR 8-round tubular magazine", "勒贝尔 8x50mmR 8 发管状弹仓", "ルベル 8x50mmR 8連管状弾倉",
            "An eight-round magazine tube housed in the walnut fore-end of the Lebel Mle 1886 M93. The cartridges lie nose to base beneath the barrel. A spring-loaded follower pushes them back toward the carrier in the receiver.",
            "勒贝尔 Mle 1886 M93 步枪的八发管状弹仓，藏在枪管下方的胡桃木护木内。弹药首尾相接，弹簧推动托弹塞，将子弹依次向后送至机匣内的托弹板。",
            "ルベル Mle 1886 M93の先台に収まる8連管状弾倉。銃身の下に実包が前後一列に並び、ばねの力で後方の機関部にある給弾板へと送られる。", "mag_hawks_lebel_8");
        Add("barrel", "5ae09bff5acfc4001562219d", 14300, "Lebel 800", "Lebel 800 mm barrel assembly", "勒贝尔 800 毫米枪管总成", "ルベル 800mm 銃身一式",
            "The 800 mm barrel of the Lebel Mle 1886 M93, complete with its walnut fore-end and bayonet lug. Folding the ladder forward exposes the battle notch. Raised, the ladder carries graduations out to 2,400 metres.",
            "勒贝尔 Mle 1886 M93 步枪的 800 毫米枪管总成，带胡桃木护木和刺刀座。表尺向前折下即可使用战斗照门，竖起后可见最高 2400 米的分划。",
            "クルミ材の先台と着剣装置を備えたルベル Mle 1886 M93用の800mm銃身。表尺を前に倒すと常用照門が現れ、起こすと最大2400mまでの目盛りが使える。", "barrel_hawks_lebel");
        Add("bay", "5bffdc370db834001d23eca8", 6200, "Mle 1886", "Épée-baïonnette Mle 1886", "Mle 1886 十字剑刺刀", "Mle 1886 銃剣",
            "French infantrymen nicknamed the Mle 1886 sword bayonet Rosalie. A narrow cruciform blade extends from the metal grip. The guard ring slips over the muzzle and the hilt locks onto the lug under the barrel.",
            "法国步兵把 Mle 1886 剑形刺刀昵称为“罗莎莉”。细长的剑身截面呈十字形。护手上的套环套住枪口，金属刀柄则锁在枪管下方的刺刀座上。",
            "フランス兵が「ロザリー」と呼んだMle 1886銃剣。金属の柄から断面が十字形の細い刀身が伸びる。鍔の環を銃口に通し、柄を銃身下の着剣装置に固定する。", "weapon_hawks_rosalie_container");

        Add("scope", "5b3f7c1c5acfc40dc5296b1d", 28600, "Lebel 3.5x", "Lebel 3.5x telescopic sight with mounts", "勒贝尔 3.5 倍光学瞄准镜（带镜座）", "ルベル用 3.5倍照準眼鏡（マウント付き）",
            "A fixed 3.5-power sight for the Lebel Mle 1886 M93. Two mounting feet support the long, narrow tube above the action. Fine crosshairs leave the centre of the sight picture unobstructed.",
            "勒贝尔 Mle 1886 M93 步枪用的 3.5 倍定倍瞄准镜。前后两座镜架将细长的镜筒支在机匣上方，纤细的十字分划便于辨认远处的小目标。",
            "ルベル Mle 1886 M93用の固定3.5倍照準眼鏡。前後の脚で細長い鏡筒を機関部の上に支え、細い十字線で遠くの小さな目標を捉える。", "scope_hawks_lebel");
        var scope = templates.Items[Key("scope")].Properties!;
        scope.Weight = .48;
        scope.Width = 2;
        scope.Height = 1;
        scope.Ergonomics = -4;
        scope.ConflictingItems = [];
        scope.Slots = [];
        scope.SightingRange = 600;
        scope.CalibrationDistances = [[50, 100, 150, 200, 250, 300, 400, 500, 600]];
        var mag = templates.Items[Key("mag")].Properties!;
        mag.Weight = .24;
        mag.Width = 4;
        mag.ExtraSizeDown = 0;
        mag.VisibleAmmoRangesString = "1-8";
        mag.Ergonomics = 0;
        mag.CheckTimeModifier = 0;
        mag.LoadUnloadModifier = 0;
        mag.MalfunctionChance = .01;
        mag.ConflictingItems = [];
        var stack = mag.Cartridges!.Single();
        stack.Id = Key("stack");
        stack.Parent = Key("mag");
        stack.MaxCount = 8;
        stack.Properties!.Filters!.Single().Filter = [Ammo, PoudreB];

        var blade = templates.Items[Key("bay")].Properties!;
        blade.KnifeHitSlashDam = 14;
        blade.KnifeHitStabDam = 43;
        blade.PrimaryDistance = .62;
        blade.SecondryDistance = .79;
        blade.KnifeHitRadius = .4;
        blade.Slots = [];
        blade.Weight = .47;
        blade.Width = 1;
        blade.Height = 3;
        blade.ExtraSizeLeft = 2;
        blade.ExtraSizeForceAdd = true;
        blade.Recoil = 0;
        blade.Ergonomics = -2;
        var barrel = templates.Items[Key("barrel")].Properties!;
        barrel.Weight = 2.05;
        barrel.ConflictingItems = [];
        barrel.Ergonomics = -10;
        barrel.Velocity = 0;
        barrel.Recoil = -8;
        barrel.Accuracy = 0;
        barrel.Width = 5;
        barrel.ExtraSizeLeft = 4;
        barrel.Slots = [barrel.Slots!.Single(s => s.Name == "mod_muzzle")];
        var lug = barrel.Slots.Single();
        lug.Id = Key("lug");
        lug.Parent = Key("barrel");
        lug.Required = false;
        lug.Properties!.Filters!.Single().Filter = [Key("bay")];

        var gun = templates.Items[Key("gun")].Properties!;
        gun.WeapClass = "sniperRifle";
        gun.AmmoCaliber = Caliber;
        gun.DefAmmo = Ammo;
        gun.DefMagType = Key("mag");
        gun.Weight = 1.89;
        gun.Width = 3;
        gun.Height = 1;
        gun.Ergonomics = 44;
        gun.Velocity = 10;
        gun.CenterOfImpact = .029;
        gun.RecoilForceUp = 178;
        gun.RecoilForceBack = 535;
        gun.IronSightRange = 2400;
        gun.SightingRange = 2400;
        gun.EffectiveDistance = 800;
        var chamber = gun.Chambers!.Single();
        chamber.Id = Key("chamber");
        chamber.Parent = Key("gun");
        chamber.Properties!.Filters!.Single().Filter = [Ammo, PoudreB];
        var optic = gun.Slots!.Single(s => s.Name == "mod_stock");
        optic.Name = "mod_scope";
        optic.Parent = Key("gun");
        optic.Id = Key("mod_scope");
        optic.Required = false;
        optic.Properties!.Filters!.Single().Filter = [Key("scope")];
        gun.Slots = [.. gun.Slots!.Where(s => s.Name is "mod_magazine" or "mod_barrel")];
        var preset = Key("preset");
        var root = Key("root");
        var items = new List<Item> { new() { Id = root, Template = Key("gun") } };
        foreach (var slot in gun.Slots)
        {
            string part = slot.Name == "mod_magazine" ? "mag" : "barrel";

            slot.Parent = Key("gun");
            slot.Id = Key(slot.Name!);
            slot.Required = true;
            slot.Properties!.Filters!.Single().Filter = [Key(part)];
            items.Add(new() { Id = Key("preset." + part), ParentId = root, SlotId = slot.Name, Template = Key(part) });
            shop.Items.Add(new() { Id = Key("fitted." + part), ParentId = Key("offer.gun"), SlotId = slot.Name, Template = Key(part) });
        }
        gun.Slots = [.. gun.Slots, optic];
        globals.ItemPresets[preset] = new Preset
        {
            Id = preset,
            Name = "Lebel 1886",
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
        // The bolt-action objectives enumerate individual rifles. Match the common
        // Mosin, SV-98 and DVL family together, never a single-model or caliber task.
        foreach (var quest in templates.Quests.Values)
            foreach (var goal in quest.Conditions?.AvailableForFinish ?? [])
                foreach (var rule in goal.Counter?.Conditions ?? [])
                {
                    if (rule.Weapon is not { } weapons || rule.WeaponCaliber is { Count: > 0 }) continue;
                    if (weapons.Contains(Host) && weapons.Contains("55801eed4bdc2d89578b4588")
                        && weapons.Contains("588892092459774ac91d4b11"))
                        weapons.Add(Key("gun"));
                }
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
                    ["mod_barrel"] = [Key("barrel")]
                };
                if (!inv.Ammo.TryGetValue(Caliber, out var rounds))
                    inv.Ammo[Caliber] = rounds = new();
                rounds[Ammo] = 3;
                rounds[PoudreB] = 1;
            }
        }
        return Task.CompletedTask;
    }
}
