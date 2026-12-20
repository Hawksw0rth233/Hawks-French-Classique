using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;


namespace Hawks.RSC1917;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 11)]
public sealed class Catalog(CustomItemService custom, TemplateTable templates, GlobalTable globals, TradersTable traders, BotTable bots, LocaleTable locales) : IOnLoad
{
    const string Host = "643ea5b23db6f9f57107d9fd";
    const string PoudreB = "eb205ecde783370cbc353bc3";
    const string Ammo = "34db9424a4d12d42948dd2ac";
    const string Caliber = "Caliber8x50RLebel";
    internal static string Key(string name) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes("Hawks.RSC1917." + name)))[..24].ToLowerInvariant();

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
                NewItemName = "hawks_rsc1917_" + name,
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
            throw new InvalidDataException("RSC 1917 requires the Balle D cartridge from Hawks's Chauchat.");

        Add("gun", Host, 52600, "RSC 1917", "Fusil automatique Mle 1917 RSC 8x50mmR semi-automatic rifle",
            "RSC Mle 1917 8x50mmR 半自动步枪", "RSC Mle 1917 8x50mmR 半自動小銃",
            "Ribeyrolles, Sutter and Chauchat adapted the long wooden fore-end of the Lebel to house a gas piston. The Model 1917 feeds from a five-round clip inserted through a hinged cover beneath the receiver.",
            "里贝罗勒、叙泰和绍沙利用勒贝尔步枪的长护木容纳导气活塞。1917 型步枪从机匣下方装填，打开铰接底盖即可插入五发漏夹。",
            "ルベルの長い先台にガスピストンを収めたフランス軍の半自動小銃。機関部の底蓋を開き、下から5発入りのクリップを挿入する。", "weapon_hawks_rsc1917_container");
        Add("mag", "641074a07fd350b98c0b3f96", 1450, "RSC 5", "RSC Mle 1917 8x50mmR 5-round clip", "RSC Mle 1917 8x50mmR 五发漏夹", "RSC Mle 1917 8x50mmR 5連クリップ",
            "A five-round en bloc clip for the RSC Mle 1917. The tapered cases of the 8 mm Lebel rounds fan out inside the steel frame. The entire clip fits into the magazine from below and stays in place as the rifle feeds.",
            "RSC Mle 1917 半自动步枪使用的五发漏夹。五枚锥形的 8 毫米勒贝尔弹壳在钢制夹框内呈扇形排列。装填时从下方将整夹弹药送入弹仓，供弹过程中夹框留在仓内。",
            "RSC Mle 1917半自動小銃用の5連挿弾子。テーパーの強い8mmルベル弾が鋼製の枠の中に扇状に並ぶ。弾倉の下から枠ごと装填し、給弾中も枠は弾倉内に残る。", "mag_hawks_rsc1917_5");

        var mag = templates.Items[Key("mag")].Properties!;
        mag.Weight = .065;
        mag.Width = 1;
        mag.Height = 1;
        mag.ExtraSizeDown = 0;
        mag.VisibleAmmoRangesString = "1-5";
        mag.Ergonomics = 0;
        mag.CheckTimeModifier = 0;
        mag.LoadUnloadModifier = 0;
        mag.MalfunctionChance = .015;
        mag.ConflictingItems = [];
        var stack = mag.Cartridges!.Single();
        stack.Id = Key("stack");
        stack.Parent = Key("mag");
        stack.MaxCount = 5;
        stack.Properties!.Filters!.Single().Filter = [Ammo, PoudreB];

        var gun = templates.Items[Key("gun")].Properties!;
        gun.WeapClass = "assaultCarbine";
        gun.AmmoCaliber = Caliber;
        gun.DefAmmo = Ammo;
        gun.DefMagType = Key("mag");
        gun.Weight = 5.235;
        gun.ReloadMode = templates.Items["5beed0f50db834001c062b12"].Properties!.ReloadMode;
        gun.IsChamberLoad = false;
        gun.MustBoltBeOpennedForInternalReload = false;
        gun.BFirerate = 300;
        gun.SingleFireRate = 300;
        gun.CenterOfImpact = .038;
        gun.RecoilForceUp = 147;
        gun.RecoilForceBack = 481;
        gun.Width = 7;
        gun.Height = 1;
        gun.Ergonomics = 44;
        gun.Velocity = 6;
        gun.IronSightRange = 2400;
        gun.SightingRange = 2400;
        gun.EffectiveDistance = 600;
        var chamber = gun.Chambers!.Single();
        chamber.Id = Key("chamber");
        chamber.Parent = Key("gun");
        chamber.Properties!.Filters!.Single().Filter = [Ammo, PoudreB];
        gun.Slots = [.. gun.Slots!.Where(s => s.Name == "mod_magazine")];
        var preset = Key("preset");
        var root = Key("root");
        var items = new List<Item> { new() { Id = root, Template = Key("gun") } };
        foreach (var slot in gun.Slots)
        {
            const string part = "mag";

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
            Name = "RSC 1917",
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
                    ["mod_magazine"] = [Key("mag")]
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
