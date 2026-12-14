// Arthalion RPG - pułapki: rodzaje (kolce, strzałki, gaz, ogień, runy piorunów i mrozu, kwas, sidła, obryw),
// wykrywanie (Percepcja i Skradanie), ostrzeżenie przed wejściem, rozbrajanie i skutki.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public class TrapDef
    {
        public string id, name, desc, dmgType, status, sprite;
        public float dmgMult = 1f, statusChance = 1f;
        public int statusTurns, statusPower = 1, radius;
        public bool rune;                  // po rozbrojeniu może zostawić kamień lub runę
        public TrapDef(string id, string name, string desc, string dmgType, float mult, string status, int turns, float chance = 1f, int power = 1, int radius = 0, bool rune = false)
        {
            this.id = id; this.name = name; this.desc = desc; this.dmgType = dmgType; dmgMult = mult; this.status = status;
            statusTurns = turns; statusChance = chance; statusPower = power; this.radius = radius; this.rune = rune; sprite = "trap_" + id;
        }
    }

    public partial class Game
    {
        public const int DisarmFailureTriggerPercent = 50;

        public static readonly Dictionary<string, TrapDef> Traps = new Dictionary<string, TrapDef>
        {
            ["spikes"] = new TrapDef("spikes", "Kolce", "Płyta w podłodze – nadepnięta wypycha żelazne kolce.", "pierce", 1.0f, "bleed", 6, 0.35f),
            ["darts"] = new TrapDef("darts", "Zatrute strzałki", "Otwory w ścianie – nacisk na płytę wystrzeliwuje strzałki nasączone jadem.", "pierce", 0.5f, "poison", 12, 0.9f, 2),
            ["gas"] = new TrapDef("gas", "Trujący gaz", "Spod kratki bucha duszący, zielonkawy opar – truje każdego dookoła.", "poison", 0.35f, "poison", 12, 1f, 2, 1),
            ["fire"] = new TrapDef("fire", "Strumień ognia", "Ukryta dysza z olejem – iskra i słup ognia.", "fire", 1.0f, "burning", 3, 0.8f),
            ["lightning"] = new TrapDef("lightning", "Runa piorunów", "Wyryty znak Buaana – wyładowanie przeskakuje na wszystkich obok.", "air", 0.9f, "shocked", 3, 0.8f, 1, 1, true),
            ["frost"] = new TrapDef("frost", "Runa mrozu", "Znak Orillana – lodowy podmuch skuwa nogi.", "ice", 0.8f, "frozen", 4, 0.9f, 1, 0, true),
            ["acid"] = new TrapDef("acid", "Kwasowa pułapka", "Pęknięty zbiornik pod płytą – żrąca ciecz przeżera buty i pancerz.", "acid", 0.7f, "corroded", 10, 1f),
            ["snare"] = new TrapDef("snare", "Sidła", "Pętla z drutu i kolców ukryta w trawie – łapie za nogę.", "pierce", 0.4f, "root", 3, 1f),
            ["rockfall"] = new TrapDef("rockfall", "Obryw skalny", "Podpiórka puszcza i ze stropu sypią się kamienie.", "blunt", 1.2f, "stun", 1, 0.4f),
            // tylko w Sztolni Prochmistrza (korytarz rusznic) – nie ma go w tabelach losowych pułapek
            ["musket"] = new TrapDef("musket", "Samopał", "Linka pod płytą zwalnia kurek rusznicy ukrytej we wnęce ściany – kula leci na wysokości piersi.", "pierce", 2.0f, "bleed", 6, 0.85f),   // celowo dotkliwy: na poziomie 15 to ok. 70 obrażeń i krwawienie
        };

        /// <summary>Jakie pułapki zastawia się w podziemiach danego rodzaju (waga).</summary>
        public static readonly Dictionary<string, Dictionary<string, float>> TrapsByTheme = new Dictionary<string, Dictionary<string, float>>
        {
            ["crypt"] = new Dictionary<string, float> { ["spikes"] = 3, ["darts"] = 2, ["gas"] = 2, ["fire"] = 1 },
            ["lanar"] = new Dictionary<string, float> { ["lightning"] = 3, ["frost"] = 2, ["fire"] = 2 },
            ["ice"] = new Dictionary<string, float> { ["frost"] = 3, ["spikes"] = 1, ["lightning"] = 1 },
            ["cave"] = new Dictionary<string, float> { ["rockfall"] = 2, ["gas"] = 2, ["snare"] = 1, ["spikes"] = 1 },
            ["mine"] = new Dictionary<string, float> { ["rockfall"] = 3, ["gas"] = 1, ["fire"] = 1 },
            ["ruins"] = new Dictionary<string, float> { ["spikes"] = 2, ["darts"] = 2, ["snare"] = 1, ["acid"] = 1 },
            ["volcano"] = new Dictionary<string, float> { ["fire"] = 3, ["acid"] = 2, ["gas"] = 1 },
            ["camp"] = new Dictionary<string, float> { ["snare"] = 3, ["darts"] = 1, ["fire"] = 1 },
            // gobliny Krwawych Piór: sidła na podejściach, zatrute strzałki i garnki z olejem, które podpala szaman
            ["goblin"] = new Dictionary<string, float> { ["snare"] = 3, ["darts"] = 2, ["fire"] = 2, ["spikes"] = 1 },
            // Murahini: pętle z pajęczego jedwabiu, runy mrozu szamanów Orillana i kadzie z jadem
            ["murahin"] = new Dictionary<string, float> { ["snare"] = 3, ["frost"] = 2, ["gas"] = 1, ["darts"] = 1 },
        };

        /// <summary>Jakie pułapki zastawia się w danym miejscu – liczy się rodzaj podziemi, ale bardziej to, kto je zastawia.</summary>
        public static Dictionary<string, float> TrapTable(LocationDef def, int depth)
        {
            var mons = depth > 0 && def.dungeon != null ? def.dungeon.monsters : def.monsters;
            bool gob = false, mur = false;
            if (mons != null)
                foreach (var k in mons.Keys)
                {
                    if (k.StartsWith("goblin") || k.StartsWith("krwawe_piora")) gob = true;
                    if (k.StartsWith("murahin") || k == "spider_rider" || k == "scorpion_rider") mur = true;
                }
            if (gob) return TrapsByTheme["goblin"];
            if (mur) return TrapsByTheme["murahin"];
            if (depth > 0 && def.dungeon != null && TrapsByTheme.TryGetValue(def.dungeon.theme ?? "cave", out var t)) return t;
            return depth > 0 ? TrapsByTheme["cave"] : TrapsByTheme["camp"];
        }

        /// <summary>Limit pułapek na poziomie lochu, wyższy w kryptach i ruinach Lanaru oraz na większej głębokości.</summary>
        public static int TrapBudget(string theme, int depth)
        {
            int budget = theme == "crypt" || theme == "lanar" ? 4 : theme == "ruins" ? 3 : 2;
            return budget + (depth >= 3 ? 1 : 0);
        }

        static P2 OPos(MapObject o) => new P2(o.x, o.y);

        public static string TrapColor(TrapDef t)
        {
            switch (t.dmgType)
            {
                case "fire": return "#ff7a2a"; case "ice": return "#aeeeff"; case "air": return "#fff36b";
                case "poison": return "#8bd450"; case "acid": return "#c8d040"; default: return "#d0c0a0";
            }
        }

        public static TrapDef TrapOf(MapObject o) => o == null || o.kind != "trap" ? null : Traps.TryGetValue(o.data ?? "spikes", out var t) ? t : Traps["spikes"];

        /// <summary>Czy pułapkę widać na mapie: wykryta albo już nieczynna (rozbrojona, uruchomiona).</summary>
        public static bool TrapVisible(MapObject o) => o != null && o.kind == "trap" && (o.open || o.used);

        static bool ArmedTrap(MapObject o) => o != null && o.kind == "trap" && !o.used;

        /// <summary>Pułapki odnawiają się jak potwory: rozbrojona lub uruchomiona zostaje na mapie jako nieczynna, a po 5–9 dniach
        /// w tym samym miejscu (a więc bez przekraczania limitu lokacji) znów jest uzbrojona i ukryta.</summary>
        int TrapRespawnDay() => state.time.day + 5 + rng.Next(5);

        /// <summary>Przy wczytaniu poziomu: zużyta pułapka po terminie znów jest uzbrojona i ukryta, przed terminem zostaje nieczynna.</summary>
        void RespawnOrHideTrap(MapObject o, LevelState ls)
        {
            if (!o.used) return;
            if (o.data == "musket" && (Var("powdermaster_dead") > 0 || Var("powdermaster_peace") > 0)) return;   // nikt już nie nabije samopałów
            if (o.regrowDay < 0) { o.regrowDay = TrapRespawnDay(); SaveObjectState(o); }   // dawne zapisy: odliczanie od teraz
            if (state.time.day >= o.regrowDay) { o.used = false; o.open = false; o.data2 = null; o.regrowDay = -1; ls.objects.Remove(o.id); }
        }

        /// <summary>Uzbrojona pułapka, którą widać (wykryta, jeszcze nie zadziałała).</summary>
        public static bool TrapKnown(MapObject o) => ArmedTrap(o) && o.open;

        P2? trapWarned;   // pole, przed którym ostrzeżono – drugi krok w to samo miejsce wchodzi świadomie

        /// <summary>Szansa zauważenia pułapki na turę. Trudność rośnie wraz z poziomem postaci.</summary>
        public float TrapSpotChance(int dist)
        {
            float p = 0.02f + 0.018f * (stats.Attr("percepcja") - 5) + stats.Skill("stealth") / 650f;
            if (player.Has("stealth")) p += 0.03f;
            if (dist <= 1) p *= 1.5f;
            p *= 1 + CompanionTrapBonus;   // pies-towarzysz węszy
            float difficulty = 1f + 0.06f * Math.Max(0, state.pc.level - 1);
            return U.Clamp(p / difficulty, 0.005f, 0.4f);
        }

        public const int MusketSpotRange = 2;
        public const float MusketSpotFactor = 0.33f;

        /// <summary>Co turę: czy dostrzegasz pułapki do 3 pól (z linią wzroku).</summary>
        internal void DetectTraps()
        {
            if (level == null || player == null || player.dead) return;
            foreach (var o in level.objects)
            {
                if (o.kind != "trap" || o.used || o.open) continue;
                int d = P2.Cheb(OPos(o), player.Pos);
                if (d > CompanionTrapRange || d == 0 || !Fov.LineOfSight(level, player.Pos, OPos(o))) continue;
                float spot = TrapSpotChance(d);
                if (o.data == "musket")   // samopały Prochmistrza są świetnie zamaskowane: widać je dopiero z bliska i rzadko
                {
                    if (d > MusketSpotRange) continue;
                    spot *= MusketSpotFactor;
                }
                if (!rng.Chance(spot)) continue;
                o.open = true;
                SaveObjectState(o);
                var t = TrapOf(o);
                Msg("Dostrzegasz pułapkę: " + t.name + ". (PPM – rozbrój)", MsgType.Info);
                Fx("text", OPos(o), OPos(o), "!", "#ffb040");
            }
        }

        /// <summary>Ostrzeżenie przed wejściem na znaną pułapkę (także w marszu po kliknięciu). True – zatrzymaj ruch.</summary>
        bool WarnKnownTrap(P2 np)
        {
            var o = level.ObjectAt(np.x, np.y);
            if (!TrapKnown(o)) { trapWarned = null; return false; }
            if (trapWarned.HasValue && trapWarned.Value == np) { trapWarned = null; return false; }
            trapWarned = np;
            autoPath = null;
            Msg("Tam jest pułapka: " + TrapOf(o).name + ". Następny krok na to pole ją uruchomi. PPM – rozbrój (" + DisarmChance(o) + "%).", MsgType.Bad);
            return true;
        }

        /// <summary>Pola znanych, uzbrojonych pułapek – marsz po kliknięciu je omija.</summary>
        public HashSet<int> KnownTrapCells() => TrapCells(true);

        HashSet<int> TrapCells(bool knownOnly)
        {
            HashSet<int> s = null;
            if (level == null) return null;
            foreach (var o in level.objects)
                if (ArmedTrap(o) && (!knownOnly || o.open)) (s ?? (s = new HashSet<int>())).Add(level.map.I(o.x, o.y));
            return s;
        }

        /// <summary>Rozbrojenie zależy od Zręczności oraz trudności pułapki.</summary>
        public int DisarmChance(MapObject o)
        {
            var t = TrapOf(o);
            if (t == null) return 0;
            int chance = 25 + 7 * (stats.Attr("zrecznosc") - 5) - 4 * (level?.depth ?? 0);
            if (t.id == "snare") chance += 10;
            if (t.rune) chance -= 5;
            return U.Clamp(chance, 5, 90);
        }

        public string DisarmBlocker(MapObject o)
        {
            if (!TrapKnown(o)) return "Nie widzisz tu uzbrojonej pułapki.";
            if (P2.Cheb(OPos(o), player.Pos) > 1) return "Podejdź do pułapki.";
            return null;
        }

        public void DisarmTrap(MapObject o)
        {
            var why = DisarmBlocker(o);
            if (why != null) { Msg(why, MsgType.Bad); return; }
            var t = TrapOf(o);
            int ch = DisarmChance(o);
            int diff = 20 + (level?.depth ?? 0) * 15 + (t.rune ? 15 : 0);
            if (rng.Next(100) < ch)
            {
                o.used = true; o.data2 = "disarmed"; o.regrowDay = TrapRespawnDay();
                SaveObjectState(o);
                Msg("Rozbrajasz pułapkę: " + t.name + ".", MsgType.Good);
                TrainSkill("stealth", 0.8f, diff);
                GainXp(8 + 6 * (level?.depth ?? 0), "rozbrojenie pułapki");
                if (t.rune && rng.Chance(0.25)) AddItem("rune_stone", 1, true);
                // ostrożnie zdjęta runa żywiołu czasem daje się zachować w całości
                if (t.rune && rng.Chance(0.06 + stats.Skill("magic") / 1000f)) AddItem(t.id == "frost" ? "rune_frost" : "rune_storm", 1, true);
                if (t.id == "musket") AddItem("powder_shot", 2 + rng.Next(3), true);   // ładunek wyjęty z samopału
                EndPlayerAction(200);
                return;
            }
            if (!rng.Chance(DisarmFailureTriggerPercent / 100.0))
            {
                Msg("Nie udaje ci się rozbroić pułapki (" + t.name + "), ale jej nie uruchamiasz. Możesz spróbować jeszcze raz.", MsgType.Info);
                EndPlayerAction(150);
                return;
            }
            Msg("Coś klika pod palcami – pułapka się uruchamia!", MsgType.Bad);
            TriggerTrap(o, player);
            if (!player.dead) EndPlayerAction(100);
        }

        /// <summary>Uruchomienie pułapki: obrażenia jej rodzaju (z odpornościami) i stan; gaz i runa piorunów sięgają sąsiadów.</summary>
        internal bool TriggerTrap(MapObject o, Actor victim)
        {
            if (!ArmedTrap(o)) return false;
            var t = TrapOf(o);
            o.used = true; o.regrowDay = TrapRespawnDay();
            SaveObjectState(o);
            int dmg = (int)Math.Round((rng.Range(6, 12) + level.depth * 3 + state.pc.level * 2) * t.dmgMult);
            string col = TrapColor(t);
            if (victim == player) Msg("Wpadasz w pułapkę! " + t.name + ".", MsgType.Bad);
            else if (CanSee(victim)) Msg(victim.name + " wpada w pułapkę: " + t.name + ".", MsgType.Good);
            Fx("spell", OPos(o), OPos(o), null, col, t.radius);
            var hit = new List<Actor> { victim };
            if (t.radius > 0)
                foreach (var a in level.actors.ToArray())
                    if (!a.dead && a != victim && P2.Cheb(a.Pos, OPos(o)) <= t.radius) hit.Add(a);
            foreach (var a in hit)
            {
                if (a.dead) continue;
                int dd = a == victim ? dmg : dmg / 2;
                if (dd > 0 && t.dmgType != null) ApplyDamage(a, dd, t.dmgType, null, 0.5f);
                if (a == player && t.dmgType == "acid") WearArmorOnHit(dd, "acid", false);
                if (!a.dead && !string.IsNullOrEmpty(t.status) && rng.Chance(t.statusChance)) AddStatus(a, t.status, t.statusTurns, t.statusPower, "pułapka");
            }
            return true;
        }

        // ------------------------------------------------------------------ lawa
        // Pole niechodliwe dla generatora, tras i SI (więc przeciwnicy i marsz po kliknięciu je omijają),
        // ale gracz może wejść celowo (krok obok, z ostrzeżeniem), a odrzut może wepchnąć tam każdego.
        P2? hazardWarned;

        public bool HazardAt(int x, int y) => level != null && level.map.In(x, y) && level.map.G(x, y).hazard != null && (!level.map.HasF(x, y) || level.map.F(x, y).walk);

        bool HazardEnterable(int x, int y)
        {
            if (!HazardAt(x, y)) return false;
            var o = level.ObjectAt(x, y);
            return (o == null || !o.blocks) && level.ActorAt(x, y) == null;
        }

        static bool Hovers(Actor a) => a is MonsterActor m && m.def.tags.Contains("flying");

        /// <summary>Obrażenia od ognia za turę w lawie (przed odpornością): 5 + 1/8 zdrowia + 2 za poziom podziemi.</summary>
        public int HazardDamage(Actor a) => 5 + (a == player ? stats.MaxHp : a.maxHp) / 8 + (level?.depth ?? 0) * 2;

        /// <summary>Wejście (krok, odrzut) w lawę: komunikat i podpalenie; obrażenia co turę w <see cref="HazardTick"/>.</summary>
        internal void HazardEnter(Actor a)
        {
            if (a.dead || Hovers(a) || !HazardAt(a.x, a.y)) return;
            if (a == player) Msg("Wchodzisz w lawę – ogień pali cię żywcem! Wyjdź jak najszybciej.", MsgType.Bad);
            else if (CanSee(a)) Msg(a.name + " ląduje w lawie!", MsgType.Good);
            Fx("hit", a.Pos, a.Pos, null, "#ff7a20");
            TryApply(a, new EffectRef { status = "burning", duration = 3, chance = 1f }, null);
        }

        /// <summary>Co turę: kto stoi w lawie, płonie (obrażenia od ognia, odporność działa; latający unoszą się nad nią).</summary>
        internal void HazardTick(Actor a)
        {
            if (a.dead || Hovers(a) || !HazardAt(a.x, a.y)) return;
            var t = level.map.G(a.x, a.y);
            if (a == player) deathCause = "lawa";
            Fx("hit", a.Pos, a.Pos, null, "#ff7a20");
            ApplyDamage(a, HazardDamage(a), t.hazard, null, 1f);
            if (!a.dead) TryApply(a, new EffectRef { status = "burning", duration = 3, chance = 1f }, null);
        }

        /// <summary>Pierwszy krok w lawę tylko ostrzega; drugi w to samo miejsce – świadomie. Z lawy na lawę bez ostrzeżeń.</summary>
        bool WarnHazard(P2 np)
        {
            if (HazardAt(player.x, player.y)) return false;
            if (hazardWarned.HasValue && hazardWarned.Value == np) { hazardWarned = null; return false; }
            hazardWarned = np;
            autoPath = null;
            Msg("Tam jest lawa – podpali cię i będzie parzyć co turę. Następny krok na to pole wejdzie w nią świadomie.", MsgType.Bad);
            return true;
        }
    }
}
