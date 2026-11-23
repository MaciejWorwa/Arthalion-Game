// Arthalion RPG - własny dom: zakup w wybranych osadach, wyposażenie (kominek, skrzynia, kowadło, stół alchemiczny), sen we własnym łóżku.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public class FurnitureInfo
        {
            public string id, name, spot, kind, sprite, data, requires, desc;
        }

        /// <summary>Wyposażenie domu w kolejności, w jakiej pokazuje je tabliczka. Łóżko jest w każdym domu od początku.</summary>
        public static readonly List<FurnitureInfo> Furniture = new List<FurnitureInfo>
        {
            new FurnitureInfo { id = "chest", name = "Skrzynia", spot = "chest", kind = "chest", sprite = "trunk", desc = "Schowek na " + HouseChestSlots + " przedmiotów (stos liczy się jako jeden) – rzeczy w skrzyni nie obciążają postaci." },
            new FurnitureInfo { id = "chest2", name = "Okuta skrzynia", requires = "chest", desc = "Okucia i drugie dno: skrzynia mieści " + HouseChest2Slots + " przedmiotów." },
            new FurnitureInfo { id = "fireplace", name = "Kominek", spot = "fireplace", kind = "station", sprite = "fireplace", data = "cooking", desc = "Gotowanie w domu i ciepłe światło nocą." },
            new FurnitureInfo { id = "alchemy", name = "Stół alchemiczny", spot = "alchemy", kind = "station", sprite = "alchemy_table", data = "alchemy", desc = "Warzenie mikstur i eksperymenty bez zestawu alchemika." },
            new FurnitureInfo { id = "anvil", name = "Kowadło", spot = "anvil", kind = "station", sprite = "anvil", data = "forge", desc = "Kucie, naprawa, ulepszenia i runy we własnym domu." },
        };
        public const int HouseChestSlots = 24, HouseChest2Slots = 48;

        public static FurnitureInfo FurnitureById(string id) => Furniture.Find(f => f.id == id);

        HouseDef HouseHere => db.Location(state.location)?.house;
        public bool HouseOwned(string loc) => !string.IsNullOrEmpty(loc) && Var("house_" + loc) > 0;
        public bool HasFurniture(string loc, string id) => HouseOwned(loc) && Var("house_" + loc + "_" + id) > 0;

        /// <summary>Cena domu w bieżącej osadzie: cena bazowa × ceny wg reputacji w królestwie, zaokrąglona do 10.</summary>
        public int HousePrice(string loc)
        {
            var h = db.Location(loc)?.house;
            if (h == null) return 0;
            return Math.Max(10, (int)Math.Round(h.price * RepPriceFactor(U.GetOr(state.reputation, db.Location(loc).kingdom ?? "")) / 10f, MidpointRounding.AwayFromZero) * 10);
        }

        public int FurniturePrice(string loc, string id)
        {
            var h = db.Location(loc)?.house;
            if (h == null || !h.furniture.TryGetValue(id, out var p)) return 0;
            return Math.Max(5, (int)Math.Round(p * RepPriceFactor(U.GetOr(state.reputation, db.Location(loc).kingdom ?? "")) / 5f, MidpointRounding.AwayFromZero) * 5);
        }

        /// <summary>Dlaczego nie możesz teraz kupić domu (null = możesz).</summary>
        public string HouseBlocker(string loc)
        {
            var ld = db.Location(loc);
            var h = ld?.house;
            if (h == null) return "Tu nikt nie sprzedaje domu.";
            if (HouseOwned(loc)) return "Ten dom już jest twój.";
            if (ld.kingdom != null && Var("wanted_" + ld.kingdom) > 0) return "Z listem gończym w tym królestwie nikt nie sprzeda ci domu.";
            int rep = U.GetOr(state.reputation, ld.kingdom ?? "");
            if (rep < h.rep) return "Rada sprzedaje dom tylko komuś, komu ufa: potrzebujesz reputacji " + h.rep + " w królestwie " + KingdomName(ld.kingdom) + " (masz " + rep + ").";
            int price = HousePrice(loc);
            if (state.pc.gold < price) return "Dom kosztuje " + Money(price) + " – brakuje ci " + Money(price - state.pc.gold) + ".";
            return null;
        }

        public string FurnitureBlocker(string loc, string id)
        {
            var f = FurnitureById(id);
            if (f == null || db.Location(loc)?.house == null) return "Nie ma takiego wyposażenia.";
            if (!HouseOwned(loc)) return "Najpierw kup dom.";
            if (HasFurniture(loc, id)) return f.name + " już stoi w twoim domu.";
            if (f.requires != null && !HasFurniture(loc, f.requires)) return "Najpierw potrzebujesz: " + FurnitureById(f.requires).name + ".";
            int price = FurniturePrice(loc, id);
            if (state.pc.gold < price) return f.name + " kosztuje " + Money(price) + " – brakuje ci " + Money(price - state.pc.gold) + ".";
            return null;
        }

        public bool BuyHouse()
        {
            string loc = state.location;
            var why = HouseBlocker(loc);
            if (why != null) { Msg(why, MsgType.Bad); return false; }
            int price = HousePrice(loc);
            state.pc.gold -= price;
            NoteHousePurchase(loc);
            SetVar("house_" + loc, 1);
            var h = HouseHere;
            Msg("Kupujesz dom: " + h.name + " (" + Money(price) + "). Rada wręcza ci klucz – łóżko już stoi, resztę możesz zamówić przy tabliczce.", MsgType.Good);
            Journal("Mam własny dom w osadzie " + LocName(loc) + ": " + h.name + ".");
            ApplyHouse();
            CheckAchievement(HousesAchievement);
            return true;
        }

        public bool BuyFurniture(string id)
        {
            string loc = state.location;
            var why = FurnitureBlocker(loc, id);
            if (why != null) { Msg(why, MsgType.Bad); return false; }
            int price = FurniturePrice(loc, id);
            state.pc.gold -= price;
            SetVar("house_" + loc + "_" + id, 1);
            Msg(FurnitureById(id).name + " stoi już w twoim domu (" + Money(price) + ").", MsgType.Good);
            ApplyHouse();
            return true;
        }

        /// <summary>Dom w bieżącej mapie: tabliczka i podpis wg własności, wyposażenie jako obiekty (dokładane na końcu listy – zapis go nie dotyczy).</summary>
        void ApplyHouse()
        {
            if (level == null || level.depth != 0 || level.houseSpots.Count == 0) return;
            string loc = level.locationId;
            var h = db.Location(loc)?.house;
            if (h == null) return;
            bool owned = HouseOwned(loc);
            foreach (var o in level.objects) if (o.script == "dialogue:dlg_house") o.name = owned ? "Twój dom" : "Dom na sprzedaż";
            if (level.houseLabel != null) level.houseLabel.text = owned ? "Twój dom" : h.name + " (na sprzedaż)";
            if (!owned) return;
            bool added = false;
            foreach (var f in Furniture)
            {
                if (f.spot == null || !HasFurniture(loc, f.id) || !level.houseSpots.TryGetValue(f.spot, out var p)) continue;
                if (level.objects.Exists(o => o.data2 == "home" && o.x == p.x && o.y == p.y)) continue;
                var o2 = level.AddObject(f.kind, p.x, p.y, f.sprite, true, false);
                o2.data = f.data; o2.data2 = "home"; o2.name = f.name;
                added = true;
            }
            foreach (var o in level.objects)
                if (o.kind == "chest" && o.data2 == "home") { bool big = HasFurniture(loc, "chest2"); o.sprite = big ? "strongbox" : "trunk"; o.name = big ? "Okuta skrzynia" : "Skrzynia"; }
            if (added) level.InvalidateLights();
        }

        // ------------------------------------------------------------------ łóżko i skrzynia
        void UseHouseBed()
        {
            if (!HouseOwned(state.location)) { Msg("To łóżko należy do domu na sprzedaż. Tabliczka wisi przy drzwiach.", MsgType.Info); return; }
            StartScriptDialogue("dlg_home_bed");
        }

        /// <summary>Noc we własnym łóżku: jak w karczmie (pełne zdrowie i energia, wypoczęcie, Piętno −15), bez opłaty i bez posiłku.
        /// Wróg w pobliżu nie pozwala zasnąć.</summary>
        public bool SleepAtHome()
        {
            if (!HouseOwned(state.location) || level == null) return false;
            var why = RestBlocker();
            if (why != null) { Msg(why, MsgType.Bad); return false; }
            var pc = state.pc;
            int turns = 8 * 60 * 60 / db.config.secondsPerTurn;
            for (int i = 0; i < turns && !gameOver; i++) EndPlayerAction(100);
            pc.fatigue = 0;
            bool hearth = HasFurniture(state.location, "fireplace");
            stats.Recalc();
            pc.hp = stats.MaxHp; pc.energy = stats.MaxEnergy;
            foreach (var el in GameDB.Elements) pc.strain[el] = Math.Max(0, U.GetOr(pc.strain, el) - 15);
            Msg("Budzisz się we własnym łóżku" + (hearth ? ", w cieple dogasającego kominka" : "") + ". " + Calendar.ClockString(state.time) + ", " + Calendar.DateString(state.time) + ".", MsgType.Good);
            stats.Recalc();
            return true;
        }

        string RestBlocker()
        {
            foreach (var a in level.actors)
                if (!a.dead && a != player && IsHostileToPlayer(a) && P2.Cheb(a.Pos, player.Pos) <= 12 && Fov.LineOfSight(level, a.Pos, player.Pos))
                    return "Nie zaśniesz, gdy w pobliżu czai się " + a.name + ".";
            return null;
        }

        public List<ItemStack> HouseStorage(string loc)
        {
            if (!state.houseStorage.TryGetValue(loc ?? "", out var l)) state.houseStorage[loc ?? ""] = l = new List<ItemStack>();
            return l;
        }

        public int HouseStorageCapacity(string loc) => HasFurniture(loc, "chest2") ? HouseChest2Slots : HasFurniture(loc, "chest") ? HouseChestSlots : 0;

        public string storageLoc;   // skrzynia otwarta w oknie „Skrzynia”

        void OpenHomeStorage()
        {
            if (!HouseOwned(state.location)) return;
            storageLoc = state.location;
            OnOpenScreen?.Invoke("storage");
        }

        /// <summary>Odkłada cały stos z plecaka do skrzyni (łączy z takim samym stosem do limitu). Rzeczy do zadań zostają przy postaci.</summary>
        /// <summary>Odkłada do skrzyni cały stos albo podaną liczbę sztuk (count ≤ 0 – wszystko).</summary>
        public bool StoreItem(int invIndex, int count = 0)
        {
            var inv = state.pc.inventory;
            if (storageLoc == null || invIndex < 0 || invIndex >= inv.Count) return false;
            var s = inv[invIndex];
            var d = db.Item(s.id);
            if (d == null) return false;
            if (d.type == "quest") { Msg("Rzeczy potrzebne do zadań lepiej mieć przy sobie.", MsgType.Info); return false; }
            var box = HouseStorage(storageLoc);
            int cap = HouseStorageCapacity(storageLoc);
            int limit = Math.Max(1, d.stack);
            int want = count <= 0 ? s.count : Math.Min(count, s.count);
            int left = want;
            foreach (var b in box)
            {
                if (left <= 0) break;
                if (!b.Stacks(s) || b.count >= limit) continue;
                int n = Math.Min(left, limit - b.count);
                b.count += n; left -= n;
            }
            while (left > 0 && box.Count < cap)
            {
                var part = s.Clone(); part.count = Math.Min(left, limit);
                box.Add(part); left -= part.count;
            }
            if (left == want) { Msg("Skrzynia jest pełna (" + cap + " miejsc).", MsgType.Bad); return false; }
            if (left > 0) Msg("Do skrzyni zmieściła się tylko część: " + db.ItemName(s.id) + ".", MsgType.Info);
            s.count -= want - left;
            if (s.count <= 0) inv.RemoveAt(invIndex);
            stats.Recalc();
            return true;
        }

        /// <summary>Wyjmuje ze skrzyni cały stos albo podaną liczbę sztuk (count ≤ 0 – wszystko).</summary>
        public bool TakeFromStorage(int index, int count = 0)
        {
            if (storageLoc == null) return false;
            var box = HouseStorage(storageLoc);
            if (index < 0 || index >= box.Count) return false;
            var s = box[index];
            int want = count > 0 ? Math.Min(count, s.count) : s.count;
            int fit = FitCount(s);
            if (fit <= 0) { Msg("Więcej nie uniesiesz (limit " + CarryLimit.ToString("0") + " kg).", MsgType.Bad); return false; }
            if (fit < want) { Msg("Uniesiesz tylko " + fit + " szt.", MsgType.Info); count = fit; }
            if (count > 0 && count < s.count)
            {
                var part = s.Clone(); part.count = count;
                s.count -= count;
                AddStack(part, false);
                stats.Recalc();
                return true;
            }
            box.RemoveAt(index);
            AddStack(s, false);
            stats.Recalc();
            return true;
        }

        // ------------------------------------------------------------------ podstawienia w dialogu tabliczki
        string SubstituteHouse(string t)
        {
            string loc = state.location;
            var h = HouseHere;
            if (h == null) return t;
            t = t.Replace("{housename}", h.name).Replace("{housedesc}", h.desc ?? "").Replace("{housenote}", h.note ?? "").Replace("{houseowneddesc}", h.ownedDesc ?? h.desc ?? "")
                 .Replace("{houseprice}", Money(HousePrice(loc))).Replace("{houserep}", h.rep.ToString())
                 .Replace("{housecap}", HouseStorageCapacity(loc).ToString());
            if (t.Contains("{houseblock}")) { var why = HouseBlocker(loc); t = t.Replace("{houseblock}", why ?? "Masz dość talorów i zaufanie rady."); }
            for (int i = t.IndexOf("{furnprice:", StringComparison.Ordinal); i >= 0; i = t.IndexOf("{furnprice:", StringComparison.Ordinal))
            {
                int e = t.IndexOf('}', i); if (e < 0) break;
                t = t.Substring(0, i) + Money(FurniturePrice(loc, t.Substring(i + 11, e - i - 11))) + t.Substring(e + 1);
            }
            for (int i = t.IndexOf("{furndesc:", StringComparison.Ordinal); i >= 0; i = t.IndexOf("{furndesc:", StringComparison.Ordinal))
            {
                int e = t.IndexOf('}', i); if (e < 0) break;
                t = t.Substring(0, i) + (FurnitureById(t.Substring(i + 10, e - i - 10))?.desc ?? "") + t.Substring(e + 1);
            }
            return t;
        }
    }
}
