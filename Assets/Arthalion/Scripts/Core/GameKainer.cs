// Arthalion RPG - ołtarze Kainera: modlitwa, ofiara krwi i przyjęcie Piętna w zamian za mroczne dary,
// Woń grobu (herezja, gdy wyczują ją kapłani, strażnicy, inkwizytorzy), Dług wobec Kainera (szybsze cienie
// w Ostatniej Podróży, kwestia przy Wrotach) i pokuta u ołtarza własnego boga.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        public const int KainerPrayerFaith = 10, KainerBloodFaith = 20, KainerMarkFaith = 30;
        public const int KainerGiftTurns = 2880;      // doba (30 s na turę)
        public const int GraveScentTurns = 5760;      // 2 doby
        public const float KainerBloodCost = 0.3f;    // ofiara krwi: 30% maks. zdrowia
        public const float KainerLifesteal = 0.15f, KainerDmgVsLiving = 0.15f;
        public const float KainerDebtShadeSpeed = 0.05f;   // każdy punkt Długu – cienie w Ostatniej Podróży szybsze o 5%
        public const int KainerShadowGiftTurns = 15, ScentHeresy = 10, KainerMaxPactMarks = 2;
        public static readonly string[] KainerGifts = { "drain", "breath", "shadow" };
        public static readonly string[] KainerGiftNames = { "Wyssanie życia", "Nieumarły oddech", "Cień Kainera" };

        public int KainerDebt => Var("kainer_debt");
        long realmStart;   // początek Ostatniej Podróży (dar „Cień Kainera”)

        /// <summary>Ołtarz Kainera przyjmuje jeden dar (potem można go tylko zniszczyć). Null = można.</summary>
        public string KainerRiteBlocker(MapObject altar, string rite)
        {
            var c = state.pc;
            if (altar == null) return "Brak ołtarza.";
            if (altar.used) return "Ołtarz jest rozbity.";
            if (altar.open) return "Ten ołtarz przyjął już twój dar.";
            if (rite == "blood" && c.hp <= BloodCost() + 1) return "Za mało krwi w żyłach – najpierw się podlecz.";
            if (rite == "mark")
            {
                if (c.kainerMarks >= KainerMaxPactMarks) return "„Trzecie Piętno wezmę sam, gdy przyjdzie czas.” Ołtarz milczy.";
                if (KainerGiftsLeft().Count == 0) return "Kainer dał ci już wszystko, co obiecał.";
            }
            return null;
        }

        public int BloodCost() => Math.Max(1, (int)Math.Round(stats.MaxHp * KainerBloodCost));

        public List<string> KainerGiftsLeft()
        {
            var l = new List<string>();
            foreach (var g in KainerGifts) if (!state.pc.kainerGifts.Contains(g)) l.Add(g);
            return l;
        }

        /// <summary>Wspólne skutki rytuału: wiara, znika łaska patrona, Woń grobu, Dług, ołtarz przyjął dar.</summary>
        void KainerRite(MapObject altar, int faithLoss, int debt)
        {
            var c = state.pc;
            if (!string.IsNullOrEmpty(c.god))
            {
                var g = db.God(c.god);
                if (g != null && !string.IsNullOrEmpty(g.blessing) && player.Has(g.blessing)) { RemoveStatus(player, g.blessing); Msg(db.God(c.god).name + " odwraca od ciebie wzrok – łaska gaśnie.", MsgType.Bad); }
                ChangeFaith(-faithLoss);
            }
            SetVar("scent_id", Var("scent_id") + 1);
            AddStatus(player, "grave_scent", GraveScentTurns);
            SetVar("kainer_debt", KainerDebt + debt);
            SetVar("kainer_rites", Var("kainer_rites") + 1);
            altar.open = true;
            SaveObjectState(altar);
        }

        public void KainerPray(MapObject altar)
        {
            var why = KainerRiteBlocker(altar, "pray");
            if (why != null) { Msg(why, MsgType.Bad); return; }
            Msg("Klękasz przed czarnym kamieniem. Chłód wpełza pod skórę – i zostaje.", MsgType.Lore);
            KainerRite(altar, KainerPrayerFaith, 1);
            AddStatus(player, "grave_chill", KainerGiftTurns);
            EndPlayerAction(300);
        }

        public void KainerBlood(MapObject altar)
        {
            var why = KainerRiteBlocker(altar, "blood");
            if (why != null) { Msg(why, MsgType.Bad); return; }
            int cost = BloodCost();
            state.pc.hp = Math.Max(1, state.pc.hp - cost);
            Fx("dmg", player.Pos, player.Pos, cost.ToString(), "#b07cff");
            Msg("Rozcinasz dłoń nad ołtarzem. Kamień pije krew (−" + cost + " PZ) – i coś pije z tobą.", MsgType.Lore);
            AddStatus(player, "bleed", 6, 1, "ofiara krwi");
            KainerRite(altar, KainerBloodFaith, 2);
            AddStatus(player, "kainer_grace", KainerGiftTurns);
            SetVar("kainer_ward", 1);
            SetVar("kainer_blood", 1);   // przy Wrotach Kainer przypomni krew na ołtarzu
            EndPlayerAction(300);
        }

        public void KainerMark(MapObject altar, string gift)
        {
            var why = KainerRiteBlocker(altar, "mark");
            if (why != null) { Msg(why, MsgType.Bad); return; }
            if (Array.IndexOf(KainerGifts, gift) < 0 || state.pc.kainerGifts.Contains(gift)) { Msg("Tego daru już nie otrzymasz.", MsgType.Bad); return; }
            var c = state.pc;
            c.kainerMarks++;
            c.kainerGifts.Add(gift);
            Msg("Przykładasz czoło do kamienia. Lodowate palce zaciskają się na twojej duszy – Piętno Kainera (" + c.kainerMarks + "/3).", MsgType.Bad);
            switch (gift)
            {
                case "drain":
                    if (!c.abilities.Contains("kainer_drain")) c.abilities.Add("kainer_drain");
                    Msg("Poznajesz zaklęcie: Wyssanie życia. To magia śmierci – każde użycie to grzech, a przy świadkach herezja.", MsgType.Magic);
                    break;
                case "breath": Msg("Twój oddech chłodnieje. W ciemności rany zabliźniają się szybciej, a trucizna w tobie gaśnie.", MsgType.Magic); break;
                case "shadow": Msg("W Wymiarze Umarłych cienie przez chwilę wezmą cię za swojego.", MsgType.Magic); break;
            }
            KainerRite(altar, KainerMarkFaith, 2);
            stats.Recalc();
            EndPlayerAction(300);
        }

        // -------------------------------------------------- skutki darów
        /// <summary>Kultyści nie atakują pierwsi, póki trwa Łaska Kainera (chyba że ich sprowokujesz).</summary>
        public bool KainerSpares(Actor a) => a is MonsterActor m && m.def.tags.Contains("cultist") && !m.provoked && player != null && player.Has("kainer_grace");

        /// <summary>„Nieumarły oddech”: nocą i w podziemiach zdrowie wraca o połowę szybciej.</summary>
        public bool KainerBreathActive => state.pc.kainerGifts.Contains("breath") && level != null && (level.dark || Calendar.IsNight(state.time));

        /// <summary>Raz na Łaskę Kainera cios, który by cię zabił, zostawia cię z 1 PZ.</summary>
        bool KainerWard()
        {
            if (!player.Has("kainer_grace") || Var("kainer_ward") == 0) return false;
            SetVar("kainer_ward", 0);
            state.pc.hp = 1;
            Msg("Lodowata dłoń zatrzymuje twoją duszę na progu. „Jeszcze nie” – szepcze Kainer.", MsgType.Magic);
            Fx("text", player.Pos, player.Pos, "Odroczenie", "#b07cff");
            return true;
        }

        /// <summary>Cienie Kainera szybsze o 5% za punkt Długu; z darem „Cień Kainera” przez pierwsze 15 tur stoją.</summary>
        int ShadeSpeed(Actor a, int s)
        {
            if (level == null || !level.isDeathRealm || !(a is MonsterActor m) || m.def.id != "shade_of_kainer") return s;
            return (int)Math.Round(s * (1 + KainerDebt * KainerDebtShadeSpeed));
        }
        bool ShadeWaits(MonsterActor m) => level != null && level.isDeathRealm && m.def.id == "shade_of_kainer" && state.pc.kainerGifts.Contains("shadow") && now - realmStart < KainerShadowGiftTurns * TurnTicks;

        // -------------------------------------------------- Woń grobu
        /// <summary>Kapłan, strażnik albo inkwizytor, który zobaczy cię z Wonią grobu, podnosi herezję (raz na osadę na każdą Woń).</summary>
        void CheckGraveScent()
        {
            if (level == null || !level.settlement || !player.Has("grave_scent")) return;
            string key = "scent_seen_" + level.locationId;
            if (Var(key) == Var("scent_id")) return;
            foreach (var a in level.actors)
            {
                if (!(a is NpcActor n) || n.dead || n.hostile) continue;
                bool watcher = n.role == "priest" || n.role == "guard" || (n.npcId ?? "").StartsWith("inquisitor");
                if (!watcher || n.Has("sleep") || n.Has("stun")) continue;
                if (P2.Cheb(n.Pos, player.Pos) > 4 || !Fov.LineOfSight(level, n.Pos, player.Pos)) continue;
                SetVar(key, Var("scent_id"));
                state.pc.heresy = Math.Min(100, state.pc.heresy + ScentHeresy);
                Msg(n.name + " marszczy nos i mierzy cię wzrokiem – czuje od ciebie woń grobu. (Herezja +" + ScentHeresy + ")", MsgType.Bad);
                Fx("say", n.Pos, n.Pos, n.role == "priest" ? "Czuć od ciebie Kainera…" : "Skąd ten trupi zapach?", "#ffffff");
                return;
            }
        }

        /// <summary>Kapłan nie służy komuś, od kogo czuć ołtarz Kainera.</summary>
        public bool ScentRefused(NpcActor npc)
        {
            if (npc == null || npc.role != "priest" || !player.Has("grave_scent")) return false;
            Msg(npc.name + " cofa się o krok: „Czuć od ciebie grób. Najpierw się oczyść – woda święcona albo pokuta.”", MsgType.Bad);
            return true;
        }

        /// <summary>Obmycie wodą święconą zmywa Woń grobu.</summary>
        bool WashGraveScent(ItemStack s)
        {
            if (s == null || s.id != "holy_water" || !player.Has("grave_scent")) return false;
            RemoveItem("holy_water", 1);
            RemoveStatus(player, "grave_scent");
            AddItem(EmptyVial, 1, false);
            Msg("Obmywasz twarz i dłonie wodą święconą. Woń grobu znika. Zostaje pusta fiolka.", MsgType.Good);
            EndPlayerAction(100);
            return true;
        }

        // -------------------------------------------------- pokuta
        public bool PenanceNeeded => KainerDebt > 0 || player.Has("grave_scent") || Var("mark_lost") > 0 || (!string.IsNullOrEmpty(state.pc.god) && state.pc.faith < 50);
        public int PenanceCost => 50 + 25 * KainerDebt + (Var("mark_lost") > 0 ? 100 : 0);
        public const int PenanceMinutes = 1440;

        /// <summary>Pokuta przy ołtarzu własnego boga w świątyni: doba postu i modlitwy, opłata dla świątyni.</summary>
        public string PenanceBlocker(MapObject altar)
        {
            var c = state.pc;
            if (altar == null || string.IsNullOrEmpty(c.god) || altar.data != c.god) return "Pokutę odprawisz tylko przy ołtarzu swojego boga.";
            if (level == null || !level.settlement) return "Pokuta wymaga świątyni i kapłana – przy przydrożnej kapliczce się nie da.";
            if (!PenanceNeeded) return "Nie masz z czego się spowiadać.";
            if (c.gold < PenanceCost) return "Świątynia oczekuje " + Money(PenanceCost) + ".";
            if (InCombatVisibleEnemy()) return "Nie teraz – w pobliżu jest wróg.";
            return null;
        }

        public void Penance(MapObject altar)
        {
            var why = PenanceBlocker(altar);
            if (why != null) { Msg(why, MsgType.Bad); return; }
            var c = state.pc;
            int cost = PenanceCost;
            Msg("Oddajesz " + Money(cost) + " świątyni i zaczynasz dobę postu i modlitwy.", MsgType.Info);
            float done = WorkFor(PenanceMinutes);
            if (done < 0.999f) { Msg("Pokuta przerwana – zacznij od nowa, gdy będzie spokojnie.", MsgType.Bad); return; }
            c.gold -= cost;
            RemoveStatus(player, "grave_scent");
            if (c.faith < 50) ChangeFaith(50 - c.faith);
            SetVar("kainer_debt", Math.Max(0, KainerDebt - 2));
            var g = db.God(c.god);
            if (Var("mark_lost") > 0 && g != null && !string.IsNullOrEmpty(g.element))
            {
                if (!c.licences.Contains(g.element)) c.licences.Add(g.element);
                SetVar("mark_lost", 0);
                Msg("Kapłan kreśli na twoim czole znak " + db.GodGen(g.id) + ". Odzyskujesz Znamię kapłańskie.", MsgType.Good);
            }
            Msg(g != null ? g.name + " przyjmuje skruchę. Czujesz się lżej." : "Czujesz się lżej.", MsgType.Good);
        }

        /// <summary>Kapłan traci Znamię, gdy jego wiara spadnie do zera (odzyska je pokutą).</summary>
        void CheckPriestMark()
        {
            var c = state.pc;
            if (c.faith > 0 || string.IsNullOrEmpty(c.god)) return;
            if (!db.professions.TryGetValue(c.profession, out var p) || !p.needsGod) return;
            var g = db.God(c.god);
            if (g == null || string.IsNullOrEmpty(g.element) || !c.licences.Contains(g.element)) return;
            c.licences.Remove(g.element);
            SetVar("mark_lost", 1);
            Msg(g.name + " odwraca się od ciebie. Znamię kapłańskie na twoim czole blednie i znika – czarowanie przy świadkach to teraz herezja. (Odzyskasz je pokutą w świątyni.)", MsgType.Bad);
        }
    }
}
