// Arthalion RPG - oswajanie zwierząt i towarzysze: próba oswojenia, więź, tryby zachowania, podążanie między miejscami,
// gwizd, rany i legowisko (dom albo świątynia), premie gatunków (wycie, ryk, pułapki, światło, unik i krytyki, wzrok i skradanie).
using System;
using System.Collections.Generic;

namespace Arthalion
{
    /// <summary>Zwierzę, które da się oswoić: bazowa szansa, przysmaki (pierwszy – ulubiony) z premią do szansy, czy walczy.</summary>
    public class TameDef
    {
        public string species, kind;
        public int baseChance;
        public bool fighter;
        public List<KeyValuePair<string, int>> treats = new List<KeyValuePair<string, int>>();
        public string[] names;
        public string Favorite => treats[0].Key;
        public int TreatBonus(string item) { foreach (var t in treats) if (t.Key == item) return t.Value; return int.MinValue; }
    }

    public static class Companions
    {
        public const float StartBond = 20f;
        public const float DeathBondLoss = 15f;
        public const int TreatGain = 2, FavoriteTreatGain = 3;
        public const int TameRange = 3;        // z ilu pól można rzucić przysmak
        public const int PackRadius = 6;       // inne agresywne zwierzę bliżej – oswajanie niemożliwe
        public const int AuraRange = 8;        // premie działają, gdy towarzysz jest najwyżej tyle pól od gracza
        public const int LeashRange = 6;       // tryb ofensywny: nie odchodzi dalej od gracza
        public const int TameMin = 1, TameCap = 90;   // górna granica tylko jako bezpiecznik – w praktyce rośnie z Ogładą
        public const int RecallTurns = 30;
        public const int OglPoint = 3;         // punkty procentowe szansy za punkt Ogłady ponad 5
        public const int UnnoticedBonus = 8;   // zwierzę cię nie zauważyło (skradanie, sen)
        public const int PansusBonus = 10;     // liściopiór i wyznawca Pansusa

        static TameDef T(string id, string kind, int baseChance, bool fighter, string[] names, params (string item, int bonus)[] treats)
        {
            var d = new TameDef { species = id, kind = kind, baseChance = baseChance, fighter = fighter, names = names };
            foreach (var t in treats) d.treats.Add(new KeyValuePair<string, int>(t.item, t.bonus));
            return d;
        }

        public static readonly Dictionary<string, TameDef> Table = new Dictionary<string, TameDef>
        {
            // premie przysmaków liczone od 0: najsłabszy przysmak tylko pozwala oswajać, lepsze dodają punkty procentowe
            ["wild_dog"] = T("wild_dog", "Pies", 13, true, new[] { "Kruczek", "Bystrzak", "Raban", "Szajba", "Faron", "Harna", "Torka", "Zadra", "Kropka", "Łapek" }, ("cooked_meat", 5), ("dried_meat", 2), ("raw_meat", 0)),
            ["wolf"] = T("wolf", "Wilk", 9, true, new[] { "Boran", "Arka", "Kiera", "Wadra", "Sorn", "Popiel", "Kieł", "Bury", "Runa", "Skarn" }, ("raw_meat", 6), ("dried_meat", 2), ("cooked_meat", 0)),
            ["bear"] = T("bear", "Niedźwiedź", 1, true, new[] { "Borun", "Bruma", "Garna", "Krępak", "Burdan", "Morga", "Orda", "Miodek", "Mruk", "Kudłacz" }, ("honey", 7), ("smoked_fish", 3), ("raw_meat", 0)),
            ["peszak"] = T("peszak", "Peszak", 9, false, new[] { "Bursztyn", "Figiel", "Ogonek", "Trzpiotek", "Firka", "Kiwka", "Rudy", "Szurka", "Psotek", "Gryzek" }, ("dates", 5), ("dried_czerwiec", 2), ("apple", 0)),
            ["lisciopior"] = T("lisciopior", "Liściopiór", 3, true, new[] { "Szelest", "Listek", "Kora", "Pazur", "Drenka", "Sara", "Wrzosek", "Paprotka", "Olcha", "Szyszka" }, ("raw_meat", 5), ("dried_meat", 0)),
            ["blyskolot"] = T("blyskolot", "Błyskolot", 12, false, new[] { "Iskra", "Migot", "Zorza", "Płomyk", "Ognik", "Luma", "Iskierka", "Mira", "Fira", "Łuna" }, ("dried_czerwiec", 0)),
        };

        public static TameDef Of(string id) => id != null && Table.TryGetValue(id, out var d) ? d : null;
        public static int Tier(float bond) => bond >= 70 ? 2 : bond >= 30 ? 1 : 0;
        public static string TierName(int tier) => tier == 2 ? "Wierny" : tier == 1 ? "Zaufany" : "Oswojony";
        public static int TierFloor(int tier) => tier == 2 ? 70 : tier == 1 ? 30 : 0;

        /// <summary>Premie dla gracza (mody postaci), gdy towarzysz jest blisko i zdrowy.</summary>
        public static Dictionary<string, float> AuraMods(string species, int tier)
        {
            var m = new Dictionary<string, float>();
            switch (species)
            {
                case "peszak": m["evasion"] = 2 + 2 * tier; m["crit"] = 2 + 2 * tier; break;
                case "lisciopior": m["sight"] = tier == 2 ? 2 : 1; if (tier >= 1) m["skill_stealth"] = tier == 2 ? 10 : 5; break;
            }
            return m;
        }

        public static int LightRadius(string species, int tier) => species == "blyskolot" ? 2 + tier : 0;
        /// <summary>Pies: o ile łatwiej dostrzec pułapkę (×) i z ilu pól.</summary>
        public static float TrapSpotBonus(string species, int tier) => species != "wild_dog" ? 0 : tier == 2 ? 0.5f : tier == 1 ? 0.3f : 0;
        public static int TrapSpotRange(string species, int tier) => species == "wild_dog" && tier == 2 ? 4 : 3;
        /// <summary>Pies: istoty w zasadzce i kamuflażu widzisz z tylu pól dalej.</summary>
        public static int RevealBonus(string species) => species == "wild_dog" ? 2 : 0;

        /// <summary>Co daje towarzysz na każdym poziomie więzi (opis do dymków).</summary>
        public static string TierEffect(string species, int tier)
        {
            switch (species)
            {
                case "wild_dog":
                    return tier == 0 ? "walczy u twojego boku; istoty w zasadzce i kamuflażu widzisz z 2 pól dalej"
                        : tier == 1 ? "szansa dostrzeżenia pułapki +30% (do 3 pól)" : "szansa dostrzeżenia pułapki +50%, z 4 pól";
                case "wolf":
                    return tier == 0 ? "walczy u twojego boku, szybki"
                        : tier == 1 ? "Wycie co 10 tur walki: wrogowie do 4 pól – 50% szansy na strach (3 tury)"
                        : "po wyciu Zew stada: +10% twoich obrażeń przez 6 tur; gdy wilk stoi przy twoim celu – +5% trafienia krytycznego";
                case "bear":
                    return tier == 0 ? "walczy u twojego boku, wytrzymały"
                        : tier == 1 ? "Ryk co 12 tur walki: wrogowie do 3 pól – celność −5 (4 tury)" : "Ryk: wrogowie do 4 pól – celność −10 (4 tury)";
                case "peszak":
                    return "nie walczy; unik +" + (2 + 2 * tier) + "%, trafienia krytyczne +" + (2 + 2 * tier) + "%";
                case "lisciopior":
                    return tier == 0 ? "walczy u twojego boku; zasięg widzenia +1" : tier == 1 ? "zasięg widzenia +1, Skradanie +5" : "zasięg widzenia +2, Skradanie +10";
                case "blyskolot":
                    return "nie walczy; po zmroku i w podziemiach świeci (promień " + (2 + tier) + ")";
            }
            return "";
        }
    }

    public partial class Game
    {
        public CompanionState Companion => state?.companion;
        P2? companionGoto;           // „Idź tam”: cel wskazany myszą
        bool companionGotoArrived;   // doszedł – czeka na pierwsze działanie gracza
        int companionGotoStuck;
        float companionRegenAcc;
        bool playerWaiting;          // Wait(): czekanie nie kończy rozkazu „Idź tam”

        public MonsterActor CompanionActor
        {
            get
            {
                if (level == null) return null;
                foreach (var a in level.actors) if (a is MonsterActor m && m.companion && !m.dead) return m;
                return null;
            }
        }

        public int CompanionTier => state?.companion == null ? 0 : Companions.Tier(state.companion.bond);
        public bool CompanionGotoActive => companionGoto != null;

        // ================================================================== oswajanie
        /// <summary>Opis oswajania dla zwierzęcia na mapie (null – tego zwierzęcia nie da się oswoić).</summary>
        public TameDef TameOf(Actor a) => a is MonsterActor m && !m.companion && !m.summoned && !m.dead && m.role == null ? Companions.Of(m.def.id) : null;

        bool Unnoticed(MonsterActor m) => m.Has("sleep") || (player.Has("stealth") && !m.aware);

        MonsterActor PackAround(MonsterActor m)
        {
            foreach (var a in level.actors)
                if (a is MonsterActor o && o != m && !o.dead && !o.companion && !o.summoned && o.def.ai == "aggressive"
                    && o.def.tags.Contains("beast") && P2.Cheb(o.Pos, m.Pos) <= Companions.PackRadius) return o;
            return null;
        }

        public string TreatList(TameDef td)
        {
            var names = new List<string>();
            for (int i = 0; i < td.treats.Count; i++) names.Add((db.Item(td.treats[i].Key)?.name ?? td.treats[i].Key) + (i == 0 ? " ★" : ""));
            return string.Join(", ", names);
        }

        /// <summary>Przysmaki z plecaka, które to zwierzę przyjmie (w kolejności ulubienia).</summary>
        public List<string> OwnedTreats(TameDef td)
        {
            var res = new List<string>();
            if (td == null) return res;
            foreach (var t in td.treats) if (CountItem(t.Key) > 0) res.Add(t.Key);
            return res;
        }

        /// <summary>Dlaczego nie można teraz oswoić tego zwierzęcia (zasięgu nie sprawdza – do niego się podchodzi). null = można.</summary>
        public string TameBlocker(MonsterActor m)
        {
            var td = TameOf(m);
            if (td == null) return "Tego zwierzęcia nie da się oswoić.";
            if (level == null || level.isDeathRealm) return "Nie tutaj.";
            if (state.companion != null) return "Masz już towarzysza (" + state.companion.name + ") – wypuść go, żeby oswoić inne zwierzę.";
            if (m.tameBlocked) return "Zaatakowane zwierzę już ci nie zaufa.";
            if (m.tameTried) return "Próba już była – to zwierzę drugi raz nie da się skusić.";
            if (m.def.ai == "aggressive" && PackAround(m) is MonsterActor other)
                return "W pobliżu są inne agresywne zwierzęta (" + other.def.name + ") – najpierw zostań z nim sam na sam.";
            if (OwnedTreats(td).Count == 0) return "Potrzebujesz przysmaku: " + TreatList(td) + ".";
            return null;
        }

        public int TameChance(MonsterActor m, string treat)
        {
            var td = TameOf(m);
            if (td == null) return 0;
            int bonus = td.TreatBonus(treat);
            if (bonus == int.MinValue) return 0;
            float v = td.baseChance + Companions.OglPoint * (stats.Attr("oglada") - 5) + bonus;
            if (Unnoticed(m)) v += Companions.UnnoticedBonus;
            if (m.def.id == "lisciopior" && state.pc.god == "pansus") v += Companions.PansusBonus;
            v += stats.Mod("tame") * 100;
            return U.Clamp((int)Math.Round(v), Companions.TameMin, TameCapNow);
        }

        public int TameCapNow => Companions.TameCap;

        /// <summary>Rozbicie szansy oswojenia (dymek przy przysmaku).</summary>
        public string TameChanceTip(MonsterActor m, string treat)
        {
            var td = TameOf(m);
            if (td == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>Szansa oswojenia: ").Append(TameChance(m, treat)).Append("%</b>");
            sb.Append("\n").Append(td.kind).Append(" – podstawa ").Append(td.baseChance).Append("%");
            int ogl = Companions.OglPoint * (stats.Attr("oglada") - 5);
            sb.Append("\nOgłada ").Append(stats.Attr("oglada")).Append(": ").Append(ogl >= 0 ? "+" : "").Append(ogl);
            int bonus = td.TreatBonus(treat);
            sb.Append("\n").Append(db.Item(treat)?.name ?? treat).Append(treat == td.Favorite && td.treats.Count > 1 ? " (ulubiony)" : "").Append(": +").Append(bonus);
            if (Unnoticed(m)) sb.Append("\nNie zauważyło cię: +").Append(Companions.UnnoticedBonus);
            if (m.def.id == "lisciopior" && state.pc.god == "pansus") sb.Append("\nWyznawca Pansusa: +").Append(Companions.PansusBonus);
            if (stats.Mod("tame") > 0) sb.Append("\nPrzyjaciel zwierząt: +").Append((int)Math.Round(stats.Mod("tame") * 100));
            sb.Append("\nJedna próba na zwierzę; przysmak przepada.");
            return sb.ToString();
        }

        public bool InTameRange(MonsterActor m) => m != null && P2.Cheb(m.Pos, player.Pos) <= Companions.TameRange && Fov.LineOfSight(level, player.Pos, m.Pos);

        /// <summary>Rzut przysmakiem: jedna próba na zwierzę, przysmak przepada, sukces – zwierzę zostaje towarzyszem.</summary>
        public bool TryTame(MonsterActor m, string treat)
        {
            if (!PlayerCanAct || m == null) return false;
            var why = TameBlocker(m);
            if (why != null) { Msg(why, MsgType.Bad); return false; }
            var td = TameOf(m);
            if (td.TreatBonus(treat) == int.MinValue || CountItem(treat) <= 0) { Msg("Nie masz tego przysmaku.", MsgType.Bad); return false; }
            if (!InTameRange(m)) { Msg("Podejdź bliżej – przysmak rzucisz najwyżej na " + Companions.TameRange + " pola.", MsgType.Info); return false; }
            int chance = TameChance(m, treat);
            string food = db.Item(treat)?.name ?? treat;
            RemoveItem(treat, 1);
            m.tameTried = true;
            player.flipX = m.x < player.x;
            Fx("text", m.Pos, m.Pos, food.ToLowerInvariant(), "#f0d890");
            if (rng.Next(100) < chance)
            {
                BecomeCompanion(m);
                Fx("heal", m.Pos, m.Pos, "♥", "#ff8fb0");
                Msg(m.def.name + " ostrożnie bierze przysmak (" + food + ") i przestaje się ciebie bać. Masz towarzysza – " + state.companion.name + "! (Imię zmienisz w ekwipunku albo w jego menu.)", MsgType.Good);
                Journal("Oswoiłem zwierzę: " + m.def.name.ToLowerInvariant() + " – " + state.companion.name + ".");
                GainXp(Math.Max(5, m.def.xp), "oswojenie");
            }
            else if (m.def.ai == "critter")
                Msg(m.def.name + " porywa przysmak (" + food + ") i czmycha. Tego zwierzęcia już nie oswoisz.", MsgType.Info);
            else if (m.def.ai == "neutral" || m.def.ai == "passive")
            {
                Msg(m.def.name + " nie tyka przysmaku (" + food + ") i odsuwa się od ciebie. Tego zwierzęcia już nie oswoisz.", MsgType.Info);
                StepAway(m, player.Pos);
            }
            else
            {
                Msg(m.def.name + " odtrąca przysmak (" + food + ") i dalej szczerzy kły. Tego zwierzęcia już nie oswoisz.", MsgType.Bad);
                m.aware = true; m.lastSeen = player.Pos;
            }
            EndPlayerAction(100);
            return true;
        }

        void BecomeCompanion(MonsterActor m)
        {
            var td = Companions.Of(m.def.id);
            if (m.spawnId >= 0)
            {
                var ls = CurrentLevelState();
                if (!ls.deadSpawns.Contains(m.spawnId)) ls.deadSpawns.Add(m.spawnId);
                ls.respawnDay[m.spawnId] = state.time.day + 5 + rng.Next(5);
            }
            m.spawnId = -1;
            var c = new CompanionState
            {
                species = m.def.id, name = td.names != null && td.names.Length > 0 ? rng.Pick(td.names) : m.def.name, bond = Companions.StartBond, combat = td.fighter ? "offensive" : "defensive",
                tamedDay = state.time.day, lastTreatDay = state.time.day, seenAt = NowMinutes,
                loc = level.locationId, depth = level.depth, x = m.x, y = m.y,
            };
            state.companion = c;
            m.companion = true; m.summoned = true; m.faction = Faction.Player;
            m.aware = false; m.provoked = false; m.fleeing = false; m.pendingAb = null; m.lostTurns = 0; m.abilityCd = 0;
            m.statuses.RemoveAll(s => s.id == "fear" || s.id == "summoned");
            m.name = c.name; m.home = m.Pos;
            ApplyCompanionStats(m, true);
            companionGoto = null;
        }

        // ================================================================== polecenia
        public void RenameCompanion(string name)
        {
            var c = state.companion;
            if (c == null) return;
            name = (name ?? "").Trim();
            if (name.Length == 0) return;
            if (name.Length > 20) name = name.Substring(0, 20);
            c.name = name;
            var m = CompanionActor;
            if (m != null) m.name = name;
        }

        public string CompanionLabel => state.companion == null ? "" : state.companion.name + " (" + (Companions.Of(state.companion.species)?.kind ?? db.Monster(state.companion.species)?.name) + ")";

        public bool CompanionCanFight => Companions.Of(state.companion?.species)?.fighter ?? false;

        public void SetCompanionCombat(string mode)
        {
            var c = state.companion;
            if (c == null) return;
            if (mode == "offensive" && !CompanionCanFight) { Msg(c.name + " nie nadaje się do walki – zawsze trzyma się od niej z dala.", MsgType.Info); return; }
            c.combat = mode == "offensive" ? "offensive" : "defensive";
            Msg(c.combat == "offensive" ? c.name + " będzie walczyć u twojego boku." : c.name + " będzie unikać walki i trzymać się z dala od wrogów.", MsgType.Info);
        }

        /// <summary>Stój / podążaj.</summary>
        public void ToggleCompanionStay()
        {
            var c = state.companion;
            var m = CompanionActor;
            if (c == null) return;
            if (m == null) { Msg(c.name + " nie jest teraz przy tobie.", MsgType.Info); return; }
            if (c.wounded) { Msg(c.name + " jest ranny i nie ruszy się z legowiska, dopóki go nie opatrzysz i nie nakarmisz.", MsgType.Info); return; }
            c.stay = !c.stay;
            companionGoto = null;
            if (c.stay) { c.postX = m.x; c.postY = m.y; Msg(c.name + " zostaje na miejscu.", MsgType.Info); }
            else { c.away = false; c.postX = c.postY = -1; Msg(c.name + " znów idzie za tobą.", MsgType.Info); }
        }

        /// <summary>„Idź tam”: towarzysz idzie na pole; po dojściu czeka, a pierwsze działanie gracza przywraca zwykłe zachowanie.</summary>
        public bool CompanionGoTo(P2 target)
        {
            var c = state.companion;
            var m = CompanionActor;
            if (c == null || m == null) { Msg("Nie masz przy sobie towarzysza.", MsgType.Info); return false; }
            if (c.wounded) { Msg(c.name + " jest ranny i nie ruszy się z legowiska.", MsgType.Info); return false; }
            if (!level.map.In(target) || level.Blocked(target.x, target.y)) { Msg("Tam " + c.name + " nie dojdzie.", MsgType.Info); return false; }
            companionGoto = target; companionGotoArrived = m.Pos == target; companionGotoStuck = 0;
            Fx("text", target, target, "tutaj", "#9fe8a0");
            Msg(c.name + " rusza we wskazane miejsce.", MsgType.Info);
            return true;
        }

        void CompanionPlayerActed()
        {
            if (companionGoto == null || !companionGotoArrived || playerWaiting) return;
            companionGoto = null;
            var c = state.companion; var m = CompanionActor;
            if (c != null && m != null && c.stay) { c.postX = m.x; c.postY = m.y; }
        }

        public static string BondText(float v) => Math.Abs(v - Math.Round(v)) < 0.05f ? ((int)Math.Round(v)).ToString() : v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        bool IsTreatFor(string species, string item) => Companions.Of(species)?.TreatBonus(item) > int.MinValue;

        public string CompanionFeedBlocker()
        {
            var c = state.companion;
            if (c == null) return "Nie masz towarzysza.";
            var m = CompanionActor;
            if (m == null) return c.name + " nie jest przy tobie.";
            if (c.lastTreatDay == state.time.day && !(c.wounded && !c.woundFed)) return c.name + " dostał już dziś przysmak – następny jutro.";
            if (OwnedTreats(Companions.Of(c.species)).Count == 0) return "Nie masz przysmaku, który " + c.name + " lubi: " + TreatList(Companions.Of(c.species)) + ".";
            return null;
        }

        /// <summary>Przysmak raz dziennie: więź +2 (ulubiony +3), leczy 30% zdrowia; rannego – jeden z dwóch kroków do wyleczenia.</summary>
        public bool FeedCompanion(string treat)
        {
            var c = state.companion;
            var m = CompanionActor;
            var why = CompanionFeedBlocker();
            if (why != null) { Msg(why, MsgType.Info); return false; }
            if (!IsTreatFor(c.species, treat) || CountItem(treat) <= 0) { Msg(c.name + " tego nie tknie.", MsgType.Info); return false; }
            if (P2.Cheb(m.Pos, player.Pos) > 2) { Msg("Podejdź bliżej.", MsgType.Info); return false; }
            var td = Companions.Of(c.species);
            RemoveItem(treat, 1);
            bool daily = c.lastTreatDay != state.time.day;
            if (c.wounded) c.woundFed = true;
            string food = db.Item(treat)?.name ?? treat;
            if (daily)
            {
                int before = Companions.Tier(c.bond);
                float gain = (treat == td.Favorite ? Companions.FavoriteTreatGain : Companions.TreatGain) * (1 + stats.Mod("bond_gain"));
                c.bond = Math.Min(100, c.bond + gain);
                c.lastTreatDay = state.time.day;
                Msg(c.name + " zjada przysmak (" + food + "). Więź +" + BondText(gain) + " (" + (int)c.bond + "/100).", MsgType.Good);
                int after = Companions.Tier(c.bond);
                if (after > before) Msg(c.name + " jest teraz " + (after == 2 ? "wierny" : "zaufany") + "! " + Companions.TierEffect(c.species, after) + ".", MsgType.Good);
            }
            else Msg(c.name + " zjada przysmak (" + food + ").", MsgType.Info);
            Heal(m, Math.Max(1, (int)Math.Round(m.maxHp * 0.3f)), true);
            Fx("heal", m.Pos, m.Pos, "♥", "#ff8fb0");
            TryHealWound(m);
            EndPlayerAction(100);
            return true;
        }

        public string CompanionBandageBlocker()
        {
            var c = state.companion;
            var m = CompanionActor;
            if (c == null || m == null) return "Nie masz przy sobie towarzysza.";
            if (c.wounded && c.bandaged) return "Rany są już opatrzone.";
            if (!c.wounded && m.hp >= m.maxHp) return c.name + " nie jest ranny.";
            if (CountItem("bandage") <= 0) return "Potrzebujesz bandaża.";
            return null;
        }

        /// <summary>Bandaż: leczy 40% zdrowia; rannego w legowisku – jeden z dwóch kroków do wyleczenia.</summary>
        public bool BandageCompanion()
        {
            var why = CompanionBandageBlocker();
            if (why != null) { Msg(why, MsgType.Info); return false; }
            var c = state.companion; var m = CompanionActor;
            if (P2.Cheb(m.Pos, player.Pos) > 1) { Msg("Podejdź bliżej.", MsgType.Info); return false; }
            RemoveItem("bandage", 1);
            if (c.wounded) c.bandaged = true;
            Heal(m, Math.Max(1, (int)Math.Round(m.maxHp * 0.4f)), true);
            Msg("Opatrujesz rany: " + c.name + ".", MsgType.Good);
            TryHealWound(m);
            EndPlayerAction(100);
            return true;
        }

        void TryHealWound(MonsterActor m)
        {
            var c = state.companion;
            if (c == null || !c.wounded) return;
            if (!c.bandaged) { Msg("Jeszcze bandaż – i " + c.name + " stanie na nogi.", MsgType.Info); return; }
            if (!c.woundFed) { Msg("Jeszcze przysmak – i " + c.name + " stanie na nogi.", MsgType.Info); return; }
            c.wounded = false; c.bandaged = false; c.woundFed = false;
            c.stay = false; c.away = false; c.postX = c.postY = -1;
            m.hp = m.maxHp;
            Msg(c.name + " staje na nogi i jest gotów ruszyć z tobą.", MsgType.Good);
        }

        bool CanRecallHere => state.mode == "local" && level != null && !level.isDeathRealm && !(state.jail != null && !state.jail.served && !state.jail.escaped && state.jail.loc == level.locationId);

        public bool CompanionHere => CompanionActor != null;

        public string RecallBlocker()
        {
            var c = state.companion;
            if (c == null) return "Nie masz towarzysza.";
            if (c.wounded) return c.name + " jest ranny i czeka w legowisku (" + LocName(c.loc) + ") – trzeba go opatrzyć i nakarmić.";
            if (CompanionHere) return c.name + " jest tutaj.";
            if (!c.away) return c.name + " idzie z tobą.";
            if (c.recallTurns > 0) return "Już go wezwałeś – zaraz tu będzie.";
            if (state.mode == "world") return null;
            if (!CanRecallHere) return "Stąd go nie przywołasz.";
            if (InCombat) return "Nie w trakcie walki.";
            return null;
        }

        /// <summary>Gwizd: towarzysz zostawiony gdzie indziej dociera po ok. 30 turach (w drodze – dołącza w najbliższym miejscu).</summary>
        public bool RecallCompanion()
        {
            var why = RecallBlocker();
            var c = state.companion;
            if (why != null) { Msg(why, MsgType.Info); return false; }
            if (state.mode == "world")
            {
                c.away = false; c.stay = false; c.postX = c.postY = -1;
                Msg("Gwiżdżesz przeciągle. " + c.name + " dołączy do ciebie w najbliższym miejscu postoju.", MsgType.Good);
                return true;
            }
            c.recallTurns = Companions.RecallTurns;
            Msg("Gwiżdżesz przeciągle. " + c.name + " powinien wkrótce cię odnaleźć.", MsgType.Good);
            return true;
        }

        void ArriveRecalled()
        {
            var c = state.companion;
            c.recallTurns = 0; c.away = false; c.stay = false; c.postX = c.postY = -1;
            // zjawia się od strony wejścia na poziom – najbliższego, ale nie tuż obok
            P2? from = null; int best = int.MaxValue;
            foreach (var kv in level.entries)
            {
                int d = P2.Cheb(kv.Value, player.Pos);
                if (d >= 6 && d < best && !level.Blocked(kv.Value.x, kv.Value.y)) { best = d; from = kv.Value; }
            }
            PlaceCompanion(from);
            if (CompanionActor != null) Msg(c.name + " odnajduje cię po zapachu!", MsgType.Good);
        }

        public void ReleaseCompanion()
        {
            var c = state.companion;
            if (c == null) return;
            var m = CompanionActor;
            if (m != null) { m.dead = true; Fx("text", m.Pos, m.Pos, "żegnaj", "#d8d8d8"); }
            Msg(c.name + " jeszcze raz ogląda się za tobą i odchodzi w dzicz.", MsgType.Info);
            Journal("Wypuściłem na wolność towarzysza: " + c.name + ".");
            state.companion = null;
            companionGoto = null;
        }

        // ================================================================== dom i legowisko
        public List<string> OwnedHouses()
        {
            var res = new List<string>();
            foreach (var kv in db.locations) if (kv.Value.house != null && HouseOwned(kv.Key)) res.Add(kv.Key);
            return res;
        }

        /// <summary>Gdzie towarzysz trafia ranny: wybrany dom, inaczej ostatnio kupiony, a bez domu – świątynia, w której budzi się gracz.</summary>
        public string CompanionDenLocation()
        {
            var c = state.companion;
            if (c != null && !string.IsNullOrEmpty(c.den) && HouseOwned(c.den)) return c.den;
            string best = null; int order = -1;
            foreach (var l in OwnedHouses()) { int o = Var("house_order_" + l); if (o > order) { order = o; best = l; } }
            return best ?? state.lastShrine ?? state.location ?? "przylesie";
        }

        public void SetCompanionDen(string loc)
        {
            var c = state.companion;
            if (c == null || !HouseOwned(loc)) return;
            c.den = loc;
            Msg("Legowisko: dom w " + LocName(loc) + ". Tam " + c.name + " wróci, gdy padnie ranny.", MsgType.Info);
        }

        public string DenDescription(string loc) => HouseOwned(loc) ? "twój dom w " + LocName(loc) : "świątynia w " + LocName(loc);

        void NoteHousePurchase(string loc)
        {
            int order = 0;
            foreach (var l in OwnedHouses()) order = Math.Max(order, Var("house_order_" + l));
            SetVar("house_order_" + loc, order + 1);
        }

        /// <summary>Wnętrze legowiska na tym poziomie: twój dom albo świątynia (budynek, w którym budzi się gracz); door – pole przy drzwiach.</summary>
        bool DenArea(out Func<int, int, bool> inside, out P2 door)
        {
            inside = null; door = player != null ? player.Pos : new P2(0, 0);
            if (level == null) return false;
            if (HouseOwned(level.locationId) && level.houseRect != null && level.houseSpots.TryGetValue("door", out var hd))
            {
                var hr = level.houseRect;
                inside = (x, y) => hr.Contains(x, y);
                door = hd;
                return true;
            }
            if (level.entries.TryGetValue("temple", out var t))
            {
                var roof = level.RoofAt(t.x, t.y);
                door = t;
                if (roof != null) { inside = (x, y) => roof.Covers(x, y); return true; }
                inside = (x, y) => P2.Cheb(new P2(x, y), t) <= 4;
                return true;
            }
            return false;
        }

        /// <summary>Wolne pole w legowisku, które nie jest przejściem: z dala od drzwi i od miejsca, w którym budzi się gracz.</summary>
        bool DenTile(Func<int, int, bool> inside, P2 door, int x, int y, Actor self = null)
        {
            if (!level.map.In(x, y) || !inside(x, y) || level.Blocked(x, y)) return false;
            var who = level.ActorAt(x, y);
            if (who != null && who != self) return false;
            var p = new P2(x, y);
            if (P2.Cheb(p, door) < 2) return false;
            foreach (var kv in level.entries) if (P2.Cheb(p, kv.Value) < 2) return false;
            var o = level.ObjectAt(x, y);
            return o == null || (o.kind != "door" && o.kind != "exit" && o.kind != "trap");
        }

        P2 DenSpot()
        {
            if (DenArea(out var inside, out var door))
            {
                var spots = new List<P2>();
                for (int y = 0; y < level.map.h; y++)
                    for (int x = 0; x < level.map.w; x++)
                        if (DenTile(inside, door, x, y)) spots.Add(new P2(x, y));
                if (spots.Count > 0) return spots[rng.Next(spots.Count)];
                return FindFreeSpotNear(door) ?? door;
            }
            if (level.entries.TryGetValue("start", out var s)) return s;
            return player.Pos;
        }

        /// <summary>Gdzie jest towarzysz (opis do interfejsu).</summary>
        public string CompanionWhere()
        {
            var c = state.companion;
            if (c == null) return "";
            if (c.wounded) return "ranny – czeka: " + DenDescription(c.loc);
            if (CompanionHere) return c.stay ? "czeka tutaj (stój)" : "idzie z tobą";
            if (!c.away) return "idzie z tobą";
            if (c.recallTurns > 0) return "biegnie do ciebie";
            string where = LocName(c.loc);
            return "czeka: " + where + (c.depth > 0 ? " (podziemia, poz. " + c.depth + ")" : "");
        }

        // ================================================================== obecność na mapie
        /// <summary>Stawia towarzysza na poziomie: obok gracza (gdy idzie z nim) albo tam, gdzie został (także w legowisku).</summary>
        void PlaceCompanion(P2? arriveFrom = null)
        {
            companionGoto = null; companionGotoArrived = false;
            var c = state.companion;
            if (c == null || level == null || level.isDeathRealm || player == null) return;
            if (CompanionActor != null) return;
            if (Companions.Of(c.species) == null || db.Monster(c.species) == null) return;
            P2 spot;
            if (!c.away)
            {
                if (c.wounded) return;
                spot = arriveFrom ?? player.Pos;
            }
            else
            {
                if (level.isEncounter || scen != null || c.loc != level.locationId || c.depth != level.depth) return;
                spot = !c.wounded && c.x >= 0 && level.map.In(c.x, c.y) ? new P2(c.x, c.y) : DenSpot();
            }
            var m = SpawnMonster(c.species, spot.x, spot.y, true, seekWater: false);
            if (m == null) return;
            m.companion = true; m.summoned = true; m.faction = Faction.Player; m.aware = false;
            m.name = c.name; m.spawnId = -1; m.home = m.Pos; m.tameTried = true;
            ApplyCompanionStats(m, false);
            m.hp = c.hp < 0 ? m.maxHp : U.Clamp(c.hp, 1, m.maxHp);
            if (c.wounded) m.hp = Math.Max(1, Math.Min(m.hp, m.maxHp / 10));
            else if (c.seenAt > 0)
            {
                long elapsed = NowMinutes - c.seenAt;   // poza wzrokiem gracza rany się goją (pełne zdrowie po ok. 8 h)
                if (elapsed > 0) m.hp = (int)Math.Min(m.maxHp, m.hp + m.maxHp * elapsed / 480);
            }
            c.hp = m.hp; c.seenAt = NowMinutes;
            if (c.stay) { c.postX = m.x; c.postY = m.y; }
        }

        /// <summary>Przed opuszczeniem poziomu: zapamiętaj zdrowie i miejsce. Idący z graczem idzie dalej, „stój” i ranny zostają.</summary>
        void SyncCompanionOnLeave()
        {
            var c = state.companion;
            if (c == null || level == null) return;
            var m = CompanionActor;
            if (m == null) return;
            c.hp = m.hp; c.seenAt = NowMinutes;
            if (level.isEncounter || level.isDeathRealm || scen != null || string.IsNullOrEmpty(level.locationId)) { c.away = false; return; }
            c.loc = level.locationId; c.depth = level.depth; c.x = m.x; c.y = m.y;
            c.away = c.stay || c.wounded;
        }

        /// <summary>Po wczytaniu gry: idący z graczem staje obok niego (gracz bywa przesuwany na zapisane pole).</summary>
        void CompanionToPlayerAfterLoad()
        {
            var c = state.companion; var m = CompanionActor;
            if (c == null || m == null || c.away || c.wounded || P2.Cheb(m.Pos, player.Pos) <= 3) return;
            if (!(FindFreeSpotNear(player.Pos) is P2 p)) return;
            m.x = p.x; m.y = p.y; m.home = p;
        }

        void CompanionOnImprison()
        {
            var c = state.companion; var m = CompanionActor;
            if (c == null || m == null || c.wounded) return;
            c.stay = true; c.postX = m.x; c.postY = m.y; companionGoto = null;
        }

        /// <summary>Siła rośnie z postacią: poziom = max(poziom gatunku, poziom postaci − 1); za poziom +10% zdrowia, +5% obrażeń, +1 celności, +1 uniku co 2 poziomy; wierny ×1,1.</summary>
        void ApplyCompanionStats(MonsterActor m, bool keepRatio)
        {
            var c = state.companion;
            var d = m.def;
            int lvl = Math.Max(d.level, state.pc.level - 1);
            int dl = lvl - d.level;
            float tierMult = c != null && Companions.Tier(c.bond) == 2 ? 1.1f : 1f;
            m.levelOverride = lvl;
            int maxHp = Math.Max(1, (int)Math.Round(d.hp * (1 + 0.10f * dl) * tierMult));
            if (m.maxHp != maxHp)
            {
                float ratio = keepRatio && m.maxHp > 0 ? (float)m.hp / m.maxHp : 1f;
                m.maxHp = maxHp;
                m.hp = U.Clamp((int)Math.Round(ratio * maxHp), 1, maxHp);
            }
            m.dmgMult = (1 + 0.05f * dl) * tierMult;
            m.accBonus = dl;
            m.evaBonus = dl / 2;
        }

        /// <summary>Raz na turę: zdrowie i miejsce do stanu, leczenie poza walką, premie dla gracza, gwizd.</summary>
        void CompanionTick()
        {
            stats.companionSpecies = null; stats.companionTier = 0; stats.companionLight = 0;
            var c = state.companion;
            if (c == null || level == null) return;
            var m = CompanionActor;
            if (m != null)
            {
                ApplyCompanionStats(m, true);
                if (!c.wounded && m.hp < m.maxHp && !InCombat)
                {
                    companionRegenAcc += Math.Max(0.05f, m.maxHp / 250f);
                    int r = (int)companionRegenAcc;
                    if (r > 0) { companionRegenAcc -= r; m.hp = Math.Min(m.maxHp, m.hp + r); }
                }
                c.hp = m.hp; c.seenAt = NowMinutes;
                if (!level.isEncounter && !level.isDeathRealm && scen == null && !string.IsNullOrEmpty(level.locationId))
                { c.loc = level.locationId; c.depth = level.depth; c.x = m.x; c.y = m.y; }
                if (!c.wounded && P2.Cheb(m.Pos, player.Pos) <= Companions.AuraRange)
                {
                    int tier = Companions.Tier(c.bond);
                    stats.companionSpecies = c.species; stats.companionTier = tier;
                    stats.companionLight = level.dark || Calendar.Daylight(state.time) < 0.3f ? Companions.LightRadius(c.species, tier) : 0;
                }
            }
            if (c.recallTurns > 0 && c.away && !c.wounded && CanRecallHere && m == null)
            {
                if (--c.recallTurns <= 0) ArriveRecalled();
            }
        }

        string AuraSpecies => stats.companionSpecies;
        int AuraTier => stats.companionTier;

        /// <summary>Wierny wilk przy twoim celu: +5% trafienia krytycznego.</summary>
        int CompanionFlankCrit(Actor target)
        {
            if (AuraSpecies != "wolf" || AuraTier < 2 || target == null) return 0;
            var m = CompanionActor;
            return m != null && P2.Cheb(m.Pos, target.Pos) <= 1 ? 5 : 0;
        }

        float CompanionTrapBonus => AuraSpecies == null ? 0 : Companions.TrapSpotBonus(AuraSpecies, AuraTier);
        int CompanionTrapRange => AuraSpecies == null ? 3 : Companions.TrapSpotRange(AuraSpecies, AuraTier);
        int CompanionRevealBonus => AuraSpecies == null ? 0 : Companions.RevealBonus(AuraSpecies);

        // ================================================================== śmierć
        void CompanionDowned(MonsterActor m)
        {
            m.dead = true; m.hp = 0;
            Fx("death", m.Pos, m.Pos, null, "#ffffff", 0, m.Sprite);
            var c = state.companion;
            companionGoto = null;
            if (c == null) return;
            c.deaths++;
            c.bond = Math.Max(0, c.bond - Companions.DeathBondLoss);
            if (c.bond <= 0)
            {
                Msg(c.name + " pada ranny i ucieka w dzicz. Więź była zbyt słaba – już do ciebie nie wróci.", MsgType.Bad);
                Journal("Straciłem towarzysza: " + c.name + " odszedł w dzicz.");
                state.companion = null;
                return;
            }
            string den = CompanionDenLocation();
            c.wounded = true; c.bandaged = false; c.woundFed = false; c.hp = 1;
            c.away = true; c.stay = false; c.loc = den; c.depth = 0; c.x = c.y = -1; c.recallTurns = 0; c.postX = c.postY = -1;
            Msg(c.name + " pada ciężko ranny i ucieka z pola walki (więź −" + (int)Companions.DeathBondLoss + "). Odnajdziesz go: " + DenDescription(den) + " – trzeba go opatrzyć bandażem i nakarmić przysmakiem.", MsgType.Bad);
            Journal(c.name + " padł ranny – czeka: " + DenDescription(den) + ". Trzeba go opatrzyć i nakarmić.");
            if (level != null && !level.isEncounter && scen == null && level.locationId == den && level.depth == 0) PlaceCompanion();
        }

        // ================================================================== zachowanie
        List<Actor> CompanionThreats(MonsterActor m)
        {
            var res = new List<Actor>();
            foreach (var o in level.actors)
            {
                if (o.dead || o == m || o == player || !IsHostileToPlayer(o)) continue;
                int d = P2.Cheb(o.Pos, m.Pos);
                if (d > m.def.sight + 2) continue;
                bool engaged = !(o is MonsterActor om) || om.aware || d <= 1;   // nieświadomych nie zaczepia – nie psuje skradania
                if (!engaged) continue;
                if (d <= 1 || ActorSees(m, o, m.def.sight + 2)) res.Add(o);
            }
            return res;
        }

        /// <summary>Wycie wilka i ryk niedźwiedzia (od więzi Zaufany).</summary>
        bool TryCompanionCry(MonsterActor m, CompanionState c, List<Actor> threats)
        {
            int tier = Companions.Tier(c.bond);
            if (tier < 1 || m.abilityCd > 0) return false;
            int radius; string what;
            if (c.species == "wolf") { radius = 4; what = "wyje przeciągle"; }
            else if (c.species == "bear") { radius = tier == 2 ? 4 : 3; what = "ryczy ogłuszająco"; }
            else return false;
            var hit = threats.FindAll(t => P2.Cheb(t.Pos, m.Pos) <= radius && t != player);
            if (hit.Count == 0) return false;
            if (CanSee(m)) Msg(c.name + " " + what + "!", MsgType.Combat);
            Fx("spell", m.Pos, m.Pos, null, c.species == "wolf" ? "#c8d0e0" : "#a07850", radius);
            foreach (var t in hit)
            {
                if (c.species == "wolf") TryApply(t, new EffectRef { status = "fear", duration = 3, chance = 0.5f }, m);
                else AddStatus(t, tier == 2 ? "bear_roar_2" : "bear_roar", 4, 1, "@towarzysz");
            }
            if (c.species == "wolf" && tier == 2) AddStatus(player, "pack_call", 6);
            m.abilityCd = c.species == "wolf" ? 10 : 12;
            return true;
        }

        int CompanionTurn(MonsterActor m)
        {
            var c = state.companion;
            if (c == null) { m.dead = true; return 100; }
            if (m.abilityCd > 0) m.abilityCd--;
            if (c.wounded)
            {
                // ranny snuje się po domu albo świątyni – nie staje w drzwiach
                if (c.loc == level.locationId && rng.Chance(0.3) && DenArea(out var inside, out var door))
                {
                    var dir = P2.Dirs8[rng.Next(8)];
                    var p = m.Pos + dir;
                    if (DenTile(inside, door, p.x, p.y) && CanStep(m, p)) StepActor(m, p);
                    else if (!DenTile(inside, door, m.x, m.y, m)) MoveToward(m, DenSpot());   // stoi w przejściu – odchodzi w głąb
                }
                return 100;
            }
            var td = Companions.Of(m.def.id);
            bool fighter = td?.fighter ?? true;
            bool offensive = fighter && c.combat != "defensive";
            var threats = CompanionThreats(m);
            Actor adjacent = threats.Find(t => P2.Cheb(t.Pos, m.Pos) <= 1);

            if (threats.Count > 0 && fighter && TryCompanionCry(m, c, threats)) return 100;

            // „Idź tam”
            if (companionGoto is P2 g)
            {
                if (!companionGotoArrived)
                {
                    if (adjacent != null && offensive) { m.flipX = adjacent.x < m.x; Attack(m, adjacent); return 100; }
                    if (m.Pos == g) { companionGotoArrived = true; return 100; }
                    var before = m.Pos;
                    MoveToward(m, g);
                    if (m.Pos == before && ++companionGotoStuck > 5) companionGotoArrived = true;   // nie dojdzie – czeka najbliżej, jak się da
                    if (m.Pos == g) companionGotoArrived = true;
                    return 100;
                }
                if (adjacent != null && fighter) { m.flipX = adjacent.x < m.x; Attack(m, adjacent); }
                return 100;
            }

            P2 anchor = c.stay && c.postX >= 0 ? new P2(c.postX, c.postY) : player.Pos;
            if (threats.Count > 0)
            {
                if (offensive)
                {
                    Actor target = null; int bd = int.MaxValue;
                    foreach (var t in threats)
                    {
                        int d = P2.Cheb(t.Pos, m.Pos);
                        bool ok = d <= 1 || (!c.stay && P2.Cheb(t.Pos, player.Pos) <= Companions.LeashRange);
                        if (ok && d < bd) { bd = d; target = t; }
                    }
                    if (target != null)
                    {
                        if (bd <= 1) { m.flipX = target.x < m.x; Attack(m, target); return 100; }
                        if (!m.Has("root")) { MoveToward(m, target.Pos); return 100; }
                    }
                }
                else
                {
                    // defensywny: odchodzi na pole najdalej od wrogów, nie dalej niż 6 pól od gracza (posterunku)
                    P2 best = m.Pos; float bs = CompanionSafety(m.Pos, threats, anchor);
                    foreach (var dir in P2.Dirs8)
                    {
                        var p = m.Pos + dir;
                        if (!CanStep(m, p)) continue;
                        float s = CompanionSafety(p, threats, anchor);
                        if (s > bs + 0.01f) { bs = s; best = p; }
                    }
                    if (best != m.Pos) { StepActor(m, best); return 100; }
                    if (adjacent != null && fighter) { m.flipX = adjacent.x < m.x; Attack(m, adjacent); }   // przyparty – broni się
                    return 100;
                }
            }

            if (c.stay)
            {
                if (c.postX >= 0 && m.Pos != new P2(c.postX, c.postY)) MoveToward(m, new P2(c.postX, c.postY));
                return 100;
            }
            int dist = P2.Cheb(m.Pos, player.Pos);
            if (dist > 20 && !CanSee(m) && FindFreeSpotNear(player.Pos) is P2 nearby)
            {
                m.x = nearby.x; m.y = nearby.y;
                return 100;
            }
            if (dist > 3) { MoveToward(m, player.Pos); return 100; }
            if (rng.Chance(0.12))
            {
                var dir = P2.Dirs8[rng.Next(8)];
                var p = m.Pos + dir;
                int pd = P2.Cheb(p, player.Pos);
                if (pd >= 1 && pd <= 3 && CanStep(m, p)) StepActor(m, p);
            }
            return 100;
        }

        static float CompanionSafety(P2 p, List<Actor> threats, P2 anchor)
        {
            int nearest = int.MaxValue;
            foreach (var t in threats) nearest = Math.Min(nearest, P2.Cheb(t.Pos, p));
            float s = Math.Min(nearest, 8);
            int fromAnchor = P2.Cheb(p, anchor);
            if (fromAnchor > Companions.LeashRange) s -= 10 + fromAnchor;
            return s - fromAnchor * 0.05f;
        }
    }
}
