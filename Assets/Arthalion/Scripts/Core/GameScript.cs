// Arthalion RPG - mini-język warunków i akcji (używany w dialogach, zadaniach, zdarzeniach i lokacjach),
// system zadań (etapy, cele), dialogi z NPC oraz kontrakty z tablic ogłoszeń.
//
// WARUNKI (oddzielone ';' – wszystkie muszą być spełnione):
//   flag:X  !flag:X  var:X>=N  quest:Q  quest:Q=etap  !quest:Q  questdone:Q  !questdone:Q  item:ID>=N  gold>=N  level>=N
//   race:R  prof:P  god:G  !god:G  licence:EL  home:H  rep:K>=N  faith>=N  heresy>=N  season:G  night  day  chance:0.5  loc:L  npc:ID
//   since:X>=N (dni od akcji stamp:X)  status:S  wield:KLASA[,KLASA]|none  wieldmat:M  feature:F (budynek w osadzie)
//   kingdom:K (królestwo bieżącej lokacji)  discovered:L (lokacja odkryta)  shopstock:ID (towar u rozmówcy)
//   „A|B” w jednym członie – wystarczy jeden z wariantów (np. flag:dragon_peace|flag:dragon_slain)
// AKCJE (oddzielone ';'):
//   flag:X  unflag:X  var:X=N  var:X+=N  give:ID:N  take:ID:N  gold:N  xp:N  quest:Q  stage:Q:S  complete:Q  fail:Q[:powód]
//   rep:K:N  faith:N  heresy:N  shop  shop:ID  inn:CENA  train  initiate:BÓG  heal  heal:N  teach:ZDOLNOŚĆ  recipe:R
//   msg:tekst  lore:tekst  journal:tekst  spawn:POTWÓR:N  discover:LOK  contracts  horse:CENA  cure  bless  teleport:LOK
//   end  endgame:ID  alchemy  setgod:BÓG  licence:EL  sethome  mark:LOK  removeitem:ID  stamp:X (zapamiętuje dzień)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Arthalion
{
    public class DialogueSession
    {
        public DialogueDef def;
        public DialogueNode node;
        public NpcActor npc;
        internal DialogueProfile profile;
        public List<DialogueOption> options = new List<DialogueOption>();
        public readonly HashSet<string> heardRumors = new HashSet<string>();
        public bool enteredStart;
        public string text;
        public string speaker;
        public bool ended;
        /// <summary>Odpowiedź rozmówcy na akcję opcji (np. przekazanie przesyłki) – pokazywana w węźle „@reply”.</summary>
        public string reply;
    }

    public partial class Game
    {
        public DialogueSession dialogue;
        public NpcActor currentNpc;
        /// <summary>Bóg rozmówcy (kapłana), a gdy go nie ma – bóg osady.</summary>
        string NpcGodId => currentNpc?.god ?? db.Location(state.location)?.god;
        /// <summary>Klucz pamięci o konkretnym mieszkańcu: osada, imię i dom (zapisywane z poziomem, więc stałe).</summary>
        string NpcMarkKey(string tag) => "npc_" + tag + "_" + Rng.Hash((state.location ?? "") + "|" + currentNpc.name + "|" + currentNpc.home.x + "," + currentNpc.home.y);

        // ================================================================= warunki
        /// <summary>Stały „los” bieżącego rozmówcy (miejsce + imię, FNV-1a) w zakresie 0…n−1.</summary>
        public int NpcPick(int n)
        {
            string key = (state.location ?? "") + "/" + (currentNpc?.npcId ?? currentNpc?.name ?? "");
            uint h = 2166136261;
            foreach (char ch in key) { h ^= ch; h *= 16777619; }
            return (int)(h % (uint)n);
        }

        /// <summary>Źródła receptur kuźni, o których kowal mówi w rozmowie „Gdzie nauczę się kuć coś lepszego?” (warunek „forgehint:id”), i ich miejsca.</summary>
        public static readonly (string id, string[] locs)[] ForgeHintSources =
        {
            ("born", new[] { "kazalfell" }), ("sun", new[] { "ashdath" }), ("runes", new[] { "kazalfell", "elonhall" }),
            ("durvan", new[] { "durvan" }), ("silver", new[] { "jondur" }), ("zmij", new[] { "granndil" }),
        };
        /// <summary>Waga źródła maleje z odległością: e^(−km/ForgeHintRangeKm) – przy 150 km bliższe o 150 km jest ~2,7× częstsze.</summary>
        public const float ForgeHintRangeKm = 150f;

        /// <summary>Jedno źródło receptur, o którym mówi bieżący kowal (zawsze to samo): losowane wagami – najczęściej to, co blisko osady.
        /// W Jondurze kowal sam uczy srebra, więc o nim nie opowiada.</summary>
        public string ForgeHintSource()
        {
            var here = db.Location(state.location);
            var ws = new List<(string id, double w)>();
            double sum = 0;
            foreach (var (id, locs) in ForgeHintSources)
            {
                if (id == "silver" && state.location == "jondur") continue;
                double km = double.MaxValue;
                foreach (var l in locs)
                {
                    var d = db.Location(l);
                    if (d == null) continue;
                    km = here == null ? 300 : Math.Min(km, Math.Sqrt((d.x - here.x) * (double)(d.x - here.x) + (d.y - here.y) * (double)(d.y - here.y)) * db.config.kmPerPixel);
                }
                if (km == double.MaxValue) continue;
                double w = Math.Exp(-km / ForgeHintRangeKm);
                ws.Add((id, w)); sum += w;
            }
            if (ws.Count == 0) return null;
            double u = NpcPick(1000003) / 1000003.0 * sum;
            foreach (var (id, w) in ws) { if (u < w) return id; u -= w; }
            return ws[ws.Count - 1].id;
        }

        /// <summary>Czy pokazać podpis na mapie: zawsze, chyba że ma warunek – wtedy po jego spełnieniu albo gdy postać zobaczyła obiekt.</summary>
        public bool LabelShown(MapLabel lb) => lb.cond == null || (lb.seen != null && Var(lb.seen) > 0) || CheckCond(lb.cond);

        public bool CheckCond(string cond)
        {
            if (string.IsNullOrWhiteSpace(cond)) return true;
            foreach (var raw in cond.Split(';'))
            {
                string c = raw.Trim();
                if (c.Length == 0) continue;
                if (c.IndexOf('|') > 0)
                {
                    bool any = false;
                    foreach (var alt in c.Split('|')) if (alt.Trim().Length > 0 && CheckOne(alt.Trim())) { any = true; break; }
                    if (!any) return false;
                    continue;
                }
                if (!CheckOne(c)) return false;
            }
            return true;
        }

        bool CheckOne(string c)
        {
            bool neg = c.StartsWith("!");
            if (neg) c = c.Substring(1);
            bool r = EvalOne(c);
            return neg ? !r : r;
        }

        static bool Compare(float a, string op, float b)
        {
            switch (op)
            {
                case ">=": return a >= b; case "<=": return a <= b; case ">": return a > b; case "<": return a < b;
                case "=": case "==": return Math.Abs(a - b) < 0.0001f; case "!=": return Math.Abs(a - b) >= 0.0001f;
            }
            return false;
        }

        static bool SplitOp(string s, out string left, out string op, out float right)
        {
            foreach (var o in new[] { ">=", "<=", "!=", "==", ">", "<", "=" })
            {
                int i = s.IndexOf(o, StringComparison.Ordinal);
                if (i > 0)
                {
                    left = s.Substring(0, i); op = o;
                    float.TryParse(s.Substring(i + o.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out right);
                    return true;
                }
            }
            left = s; op = null; right = 0; return false;
        }

        bool EvalOne(string c)
        {
            string key = c, arg = "";
            int colon = c.IndexOf(':');
            if (colon > 0) { key = c.Substring(0, colon); arg = c.Substring(colon + 1); }
            var pc = state.pc;
            switch (key)
            {
                case "flag": return Var(arg) != 0;
                case "var": { if (SplitOp(arg, out var l, out var op, out var r)) return Compare(Var(l), op, r); return Var(arg) != 0; }
                case "quest":
                    {
                        string q = arg, st = null;
                        int eq = arg.IndexOf('=');
                        if (eq > 0) { q = arg.Substring(0, eq); st = arg.Substring(eq + 1); }
                        if (!state.quests.TryGetValue(q, out var qs) || qs.done || qs.failed) return false;
                        return st == null || qs.stage == st;
                    }
                case "questdone": return state.quests.TryGetValue(arg, out var qd) && qd.done;
                // lekcja u nauczyciela: lesson:umiejętność:cena_bazowa – dziś jeszcze nie było, poniżej 50 i stać cię
                case "lesson": { var la = arg.Split(':'); return LessonOpen(la[0]) && pc.gold >= LessonPrice(la[0], la.Length > 1 ? ParseInt(la[1], 50) : 50); }
                case "lessondone": return LessonToday(arg) && stats.PermanentSkill(arg) < LessonCap;
                case "queststarted": return state.quests.ContainsKey(arg);
                case "item": { if (SplitOp(arg, out var l, out var op, out var r)) return Compare(CountItem(l), op, r); return CountItem(arg) > 0; }
                // „masz przy sobie” – w plecaku, na sobie albo w drugim zestawie broni (np. Oko Lanara noszone jako amulet)
                case "has": { if (SplitOp(arg, out var l, out var op, out var r)) return Compare(CountOwned(l), op, r); return CountOwned(arg) > 0; }
                case "near": return player != null && level != null && level.actors.Exists(a => a is MonsterActor m && !m.dead && m.def.id == arg && P2.Cheb(m.Pos, player.Pos) <= 8);
                case "race": return pc.race == arg;
                case "prof": return pc.profession == arg;
                case "god": return pc.god == arg;
                case "nogod": return string.IsNullOrEmpty(pc.god);
                // npcgod – rozmówca (kapłan, świątynia) służy twojemu bogu; npcblessing – jego bóg udziela łaski
                case "npcgod": return !string.IsNullOrEmpty(pc.god) && NpcGodId == pc.god;
                case "npcblessing": return !string.IsNullOrEmpty(db.God(NpcGodId)?.blessing);
                case "licence": return pc.licences.Contains(arg);
                case "home": return pc.homeland == arg;
                case "rep": { if (SplitOp(arg, out var l, out var op, out var r)) return Compare(U.GetOr(state.reputation, l), op, r); return false; }
                case "season": return Calendar.SeasonGodId(state.time) == arg;
                case "night": return Calendar.IsNight(state.time);
                case "day": return !Calendar.IsNight(state.time);
                case "fullmoon": return Calendar.FullMoon(state.time);
                case "chance": { float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out var p); return rng.Chance(p); }
                case "loc": return state.location == arg;
                case "npc": return currentNpc?.npcId == arg;
                case "discovered": return state.locations.TryGetValue(arg, out var knownLocation) && knownLocation.discovered;
                case "kingdom": return db.Location(state.location)?.kingdom == arg;
                case "shopstock":
                    {
                        string shop = dialogue?.npc?.shop;
                        return !string.IsNullOrEmpty(shop) && ShopStock(shop).Exists(stack => stack.id == arg && stack.count > 0);
                    }
                case "ability": return pc.abilities.Contains(arg);
                case "recipe": return pc.recipes.Contains(arg);
                case "horse": return pc.horse;
                case "hardcore": return state.hardcore;
                case "marks": { if (SplitOp("m" + arg, out var l, out var op, out var r)) return Compare(pc.kainerMarks, op, r); return pc.kainerMarks > 0; }
                case "contract": return HasCompletableContract(arg);
                case "nolicence": return pc.licences.Count == 0;
                case "forgehint": return ForgeHintSource() == arg;   // forgehint:źródło – ten kowal mówi o tym źródle receptur (najczęściej bliskim)
                case "npcpick":   // npcpick:N:k – ten rozmówca (zawsze ten sam) należy do k-tej z N grup, np. który kowal zna które źródło receptur
                    { var pp = arg.Split(':'); return pp.Length == 2 && int.TryParse(pp[0], out int pn) && int.TryParse(pp[1], out int pk) && pn > 0 && NpcPick(pn) == pk; }
                case "npclicence": { var g = db.God(currentNpc?.god); return g != null && pc.licences.Contains(g.element); }
                case "wanted": { var l = db.Location(state.location); return l != null && l.kingdom != null && Var("wanted_" + l.kingdom) > 0; }
                case "killed": return U.GetOr(pc.killsByType, arg) > 0;
                case "bribe": return pc.gold >= FineCost(ParseInt(arg));   // stać cię na łapówkę (po zniżce z Gładkiej mowy)
                // hunter:can – łowcę da się przekupić / przekonać (brak przy królobójstwie); hunter:afford / hunter:poor – stać / nie stać na łapówkę {hunterbribe}
                case "hunter": return arg == "can" ? HunterBribable : arg == "afford" ? HunterBribable && pc.gold >= HunterBribePrice() : arg == "poor" && HunterBribable && pc.gold < HunterBribePrice();
                // Gnyk Błyskotnik: targowanie było już w tym tygodniu; stać cię na rzecz za N świecidełek (po targowaniu)
                case "goblin_haggled": return GoblinHaggledNow;
                case "goblin_afford": return CountItem(GoblinCurrency) >= GoblinPrice(ParseInt(arg));
                case "dead": return Var("dead_" + arg) > 0;
                // npcmark:X – ten konkretny rozmówca (np. uchodźca) został już oznaczony akcją npcmark:X
                case "npcmark": return currentNpc != null && Var(NpcMarkKey(arg)) > 0;
                // since:X>=N – ile pełnych dni minęło od akcji stamp:X (bez stempla zawsze fałsz)
                case "since": { if (SplitOp(arg, out var l, out var op, out var r)) return Var(l) > 0 && Compare(DaysSince(l), op, r); return Var(arg) > 0; }
                case "status": return player != null && player.Has(arg);
                case "house": return HouseOwned(string.IsNullOrEmpty(arg) ? state.location : arg);
                case "festival": { var fe = CurrentFestival(); return fe != null && (string.IsNullOrEmpty(arg) || fe.id == arg); }
                case "fair": return FairHere;
                case "arena_reward": return ArenaRewardPending;   // Amfiteatr: wygrana do odebrania u Mistrza Igrzysk
                case "arena_champion": return ArenaChampion;
                case "arena_heal": return ArenaHealNeeded;
                case "housefurn": return HasFurniture(state.location, arg);
                case "wield":
                    {
                        var w = WieldedWeapon();
                        if (arg == "none") return w == null;
                        return w != null && Array.IndexOf(arg.Split(','), w.weapon.cls) >= 0;
                    }
                case "wieldmat": { var w = WieldedWeapon(); return w != null && w.material == arg; }
                case "feature": { var l = db.Location(state.location); return l != null && l.features.Exists(f => f == arg || f.StartsWith(arg + ":")); }
            }
            // formy z operatorem: gold>=N, level>=N, faith>=N, heresy>=N
            if (SplitOp(c, out var left, out var op2, out var right))
            {
                switch (left)
                {
                    case "gold": return Compare(pc.gold, op2, right);
                    case "level": return Compare(pc.level, op2, right);
                    case "faith": return Compare(pc.faith, op2, right);
                    case "heresy": return Compare(pc.heresy, op2, right);
                    case "day": return Compare(state.time.day, op2, right);
                    case "marks": return Compare(pc.kainerMarks, op2, right);
                    case "crimetier": return Compare(CrimeTier(db.Location(state.location)?.kingdom), op2, right);   // stopień przestępstwa w tym królestwie (0–3)
                    default:
                        if (Array.IndexOf(GameDB.Attributes, left) >= 0) return Compare(stats.Attr(left), op2, right);
                        if (Array.IndexOf(GameDB.Skills, left) >= 0) return Compare(stats.Skill(left), op2, right);
                        break;
                }
            }
            return false;
        }

        /// <summary>Broń w ręku gracza (null – gołe ręce).</summary>
        ItemDef WieldedWeapon()
        {
            if (!state.pc.equip.TryGetValue("weapon", out var e) || e == null) return null;
            var d = db.Item(e.id);
            return d != null && d.weapon != null ? d : null;
        }

        /// <summary>Ile dni minęło od stamp:X.</summary>
        public int DaysSince(string var) => Var(var) > 0 ? state.time.day + 1 - Var(var) : -1;

        // ================================================================= akcje
        public void RunScript(string script, NpcActor npc)
        {
            if (string.IsNullOrWhiteSpace(script)) return;
            foreach (var raw in SplitActions(script))
            {
                string a = raw.Trim();
                if (a.Length == 0) continue;
                try { RunOne(a, npc); }
                catch (Exception e) { Msg("Błąd skryptu '" + a + "': " + e.Message, MsgType.System); }
            }
        }

        /// <summary>Dzieli po ';' ale nie wewnątrz tekstu akcji msg/lore/journal (te biorą resztę do końca segmentu).</summary>
        static List<string> SplitActions(string s)
        {
            var res = new List<string>();
            foreach (var part in s.Split(';')) res.Add(part);
            return res;
        }

        static int ParseInt(string s, int def = 0) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : def; }
        static float ParseFloat(string s, float def = 0) { return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def; }

        void RunOne(string a, NpcActor npc)
        {
            string key = a, arg = "";
            int colon = a.IndexOf(':');
            if (colon > 0) { key = a.Substring(0, colon); arg = a.Substring(colon + 1); }
            var args = arg.Split(':');
            var pc = state.pc;
            switch (key)
            {
                case "flag": SetVar(arg, 1); OnFlagHook(); break;
                case "unflag": SetVar(arg, 0); break;
                case "var":
                    {
                        int pi = arg.IndexOf("+="), mi = arg.IndexOf("-="), ei = arg.IndexOf('=');
                        if (pi > 0) SetVar(arg.Substring(0, pi), Var(arg.Substring(0, pi)) + ParseInt(arg.Substring(pi + 2)));
                        else if (mi > 0) SetVar(arg.Substring(0, mi), Var(arg.Substring(0, mi)) - ParseInt(arg.Substring(mi + 2)));
                        else if (ei > 0) SetVar(arg.Substring(0, ei), ParseInt(arg.Substring(ei + 1)));
                        OnFlagHook();
                        break;
                    }
                // give:przedmiot[:ile[:jakość]] – jakość ★ (np. nagroda wykuta przez mistrza: give:red_steel_helm:1:2)
                case "give": AddItem(args[0], args.Length > 1 ? ParseInt(args[1], 1) : 1, true, args.Length > 2 ? ParseInt(args[2]) : 0); break;
                case "take": case "removeitem":
                    {
                        int n = args.Length > 1 ? ParseInt(args[1], 1) : 1;
                        if (RemoveItem(args[0], n)) Msg("Oddajesz: " + db.ItemName(args[0]) + (n > 1 ? " ×" + n : "") + ".", MsgType.Info);
                        break;
                    }
                case "goblin_haggle": GoblinHaggle(); break;
                case "goblin_buy": GoblinBuy(args[0], args.Length > 1 ? ParseInt(args[1]) : 1); break;
                case "vulture_quest": StartVultureQuest(); break;
                case "bribe":
                    {
                        int b = FineCost(ParseInt(arg));
                        if (pc.gold < b) { Msg("Nie masz tylu pieniędzy.", MsgType.Bad); break; }
                        pc.gold -= b; Msg("Wsuwasz " + Money(b) + ".", MsgType.Info);
                        break;
                    }
                case "hunterbribe": HunterBribe(); break;   // łapówka dla łowcy nagród w drodze (cena {hunterbribe}), następny łowca najwcześniej za 10 dni
                case "defer": SetVar(args[0], Math.Max(Var(args[0]), state.time.day + (args.Length > 1 ? ParseInt(args[1]) : 1))); break;   // defer:zmienna:dni – „nie przed dniem” (np. hunter_next_day)
                case "gold":
                    {
                        int g = ParseInt(arg);
                        pc.gold = Math.Max(0, pc.gold + g);
                        Msg(g >= 0 ? "Otrzymujesz " + g + " " + db.config.currencyShort + "." : "Płacisz " + (-g) + " " + db.config.currencyShort + ".", g >= 0 ? MsgType.Loot : MsgType.Info);
                        break;
                    }
                case "xp": GainXp(ParseInt(arg), "zadanie"); break;
                case "quest": StartQuest(arg, true); break;
                case "stage": SetQuestStage(args[0], args.Length > 1 ? args[1] : null); break;
                case "stageif":   // stageif:zadanie:etap – zmienia etap tylko trwającego zadania (np. z deathScript istoty), nie zaczyna nowego
                    if (args.Length > 1 && state.quests.TryGetValue(args[0], out var stageIfQuest) && !stageIfQuest.done && !stageIfQuest.failed)
                        SetQuestStage(args[0], args[1]);
                    break;
                case "complete": CompleteQuest(arg); break;
                case "fail":
                    {
                        var parts = arg.Split(new[] { ':' }, 2);
                        FailQuest(parts[0], parts.Length > 1 ? parts[1] : null);
                        break;
                    }
                case "rep": AddRep(args[0], RepGain(args.Length > 1 ? ParseInt(args[1]) : 1)); Msg("Reputacja (" + KingdomName(args[0]) + "): " + U.GetOr(state.reputation, args[0]), MsgType.Info); break;
                case "faith": ChangeFaith(ParseFloat(arg)); break;
                case "heresy": pc.heresy = U.Clamp(pc.heresy + ParseFloat(arg), 0, 100); break;
                case "shop": if (ScentRefused(npc)) { EndDialogue(); break; } OnOpenShop?.Invoke(string.IsNullOrEmpty(arg) ? npc?.shop : arg, npc); EndDialogue(); break;
                case "inn": RestAtInn(ParseInt(arg, 10)); EndDialogue(); break;
                case "train": OnOpenScreen?.Invoke("train"); EndDialogue(); break;
                case "alchemy": OnOpenScreen?.Invoke("alchemy"); EndDialogue(); break;
                case "contracts": OnOpenScreen?.Invoke("contracts"); EndDialogue(); break;
                case "initiate": Initiate(arg == "@npc" || arg == "" ? npc?.god : arg); break;
                case "setgod":
                    {
                        string g = arg == "@npc" ? npc?.god : arg;
                        if (string.IsNullOrEmpty(g)) break;
                        pc.god = g; Msg("Twoim patronem zostaje " + (db.God(g)?.name ?? g) + ".", MsgType.Good); break;
                    }
                case "licence": TryGrantPriestMark(arg); break;
                case "heal":
                    if (ScentRefused(npc)) { EndDialogue(); break; }
                    if (string.IsNullOrEmpty(arg)) { pc.hp = stats.MaxHp; Msg("Twoje rany zostają opatrzone.", MsgType.Good); }
                    else Heal(player, ParseInt(arg));
                    break;
                case "cure":
                    // Woń grobu zmywa tylko woda święcona albo pokuta przy ołtarzu własnego boga
                    player.statuses.RemoveAll(s => { var sd = db.Status(s.id); return sd != null && !sd.good && s.id != "grave_scent"; });
                    foreach (var el in GameDB.Elements) pc.strain[el] = Math.Max(0, U.GetOr(pc.strain, el) - 30);
                    Msg("Czujesz się {g:oczyszczony|oczyszczona}.", MsgType.Good); stats.Recalc();
                    break;
                case "teach": LearnAbility(arg, true); break;
                case "deliver": DeliverParcel(arg, npc); break;
                case "glow_trail": GlowTrail(); break;
                case "bond":
                    if (Array.IndexOf(GameDB.Elements, arg) >= 0 && !pc.bonds.Contains(arg))
                    {
                        pc.bonds.Add(arg);
                        pc.attrs["wola"] = U.GetOr(pc.attrs, "wola") + 1;
                        stats.Recalc();
                        Msg("Więź z żywiołem (" + GameDB.ElementName(arg) + ") daje na stałe +1 do Siły Woli. Zaklęcia tego żywiołu kosztują o 20% mniej energii, a Piętno narasta o połowę wolniej.", MsgType.Magic);
                    }
                    break;
                case "recipe":
                    if (LearnRecipe(arg)) Msg("Poznajesz recepturę: " + (db.recipes.TryGetValue(arg, out var rr) ? rr.name : arg) + ".", MsgType.Good);
                    break;
                case "msg": Msg(Substitute(arg), MsgType.Info); break;
                case "lore": Msg(Substitute(arg), MsgType.Lore); break;
                case "journal": Journal(Substitute(arg)); break;
                case "payfine":
                    {
                        var l = db.Location(state.location);
                        if (l == null || l.kingdom == null) break;
                        if (CrimeTier(l.kingdom) >= 2) { Msg("Za zabójstwo nie wystarczy grzywna – musisz oddać się w ręce straży albo uciekać.", MsgType.Bad); break; }
                        int fine = WantedFine(l.kingdom);
                        if (pc.gold < fine) { Msg("Grzywna wynosi " + fine + " " + db.config.currencyShort + ". Nie masz tyle.", MsgType.Bad); break; }
                        pc.gold -= fine; ResetWanted(l.kingdom);
                        if (level != null) foreach (var a2 in level.actors) if (a2 is NpcActor n2 && n2.faction == Faction.Town) n2.hostile = false;
                        Msg("Płacisz grzywnę (" + fine + " " + db.config.currencyShort + "). Twoje imię jest czyste.", MsgType.Good);
                        break;
                    }
                case "despawn":
                    if (level != null) foreach (var a2 in level.actors) if (a2 is MonsterActor m2 && m2.def.id == arg && !m2.dead && !m2.companion)
                        {
                            MarkDead(m2, null);
                            var ls = CurrentLevelState();
                            if (m2.spawnId >= 0) { if (!ls.deadSpawns.Contains(m2.spawnId)) ls.deadSpawns.Add(m2.spawnId); ls.respawnDay[m2.spawnId] = int.MaxValue; }
                        }
                    break;
                case "provoke":
                    if (level != null) foreach (var a2 in level.actors) if (a2 is MonsterActor m2 && m2.def.id == arg) { m2.provoked = true; m2.aware = true; m2.lastSeen = player.Pos; }
                    break;
                case "dialogue": StartScriptDialogue(arg); break;
                case "spawn":
                    {
                        int n = args.Length > 1 ? ParseInt(args[1], 1) : 1;
                        for (int i = 0; i < n && level != null; i++) { var m = SpawnMonster(args[0], player.x + rng.Range(-5, 5), player.y + rng.Range(-5, 5), true); if (m != null) { m.aware = true; m.lastSeen = player.Pos; } }
                        break;
                    }
                // spawnclose:potwór:N – tuż obok, w tym samym pomieszczeniu (z linią wzroku od gracza)
                case "spawnclose":
                    {
                        int n = args.Length > 1 ? ParseInt(args[1], 1) : 1;
                        var spots = new List<P2>();
                        for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++)
                            {
                                var p = new P2(player.x + dx, player.y + dy);
                                if ((dx == 0 && dy == 0) || level == null || !level.map.In(p) || level.Blocked(p.x, p.y) || level.ActorAt(p.x, p.y) != null) continue;
                                if (Fov.LineOfSight(level, player.Pos, p)) spots.Add(p);
                            }
                        for (int i = 0; i < n && spots.Count > 0; i++)
                        {
                            var p = spots[rng.Next(spots.Count)]; spots.Remove(p);
                            var m = SpawnMonster(args[0], p.x, p.y, false);
                            if (m != null) { m.aware = true; m.lastSeen = player.Pos; }
                        }
                        break;
                    }
                case "discover":
                    if (db.locations.ContainsKey(arg) && DiscoverLocation(arg)) Msg("Na mapie pojawia się nowe miejsce: " + LocName(arg) + ".", MsgType.Quest);
                    break;
                case "horse": BuyHorse(ParseInt(arg, 120)); break;
                case "bless": { if (ScentRefused(npc)) { EndDialogue(); break; } var g = db.God(NpcGodId); if (g != null) GiveBlessing(g, g.id == pc.god ? OwnBlessingTurns : ForeignBlessingTurns); break; }
                case "teleport": EndDialogue(); EnterLocation(args[0], args.Length > 1 ? args[1] : "start"); break;
                case "end": EndDialogue(); break;
                case "endgame": EndDialogue(); Victory(arg); break;
                case "duel": EnsureDuelChampion(); break;
                case "release_birds": ReleasePoacherCamp(); break;
                case "take_tiara": ResolveArendaTiara(true); break;
                case "leave_tiara": ResolveArendaTiara(false); break;
                case "buy_house": BuyHouse(); break;
                case "scenario": StartScenario(arg); break;
                case "contest": FairContest(arg); break;
                case "arena": OnOpenScreen?.Invoke(arg == "festival" ? "arena_festival" : "arena"); EndDialogue(); break;
                case "arena_reward": ArenaClaimReward(); break;
                case "arena_heal": ArenaMedic(); break;
                case "buy_furn": BuyFurniture(arg); break;
                case "home_sleep": EndDialogue(); SleepAtHome(); break;
                case "seal_grove": SealArendaGrove(); break;
                case "sethome": if (level != null) state.lastShrine = level.locationId; break;
                case "kill_npc": if (npc != null) MarkDead(npc, null); break;
                case "hostile": if (npc != null) { npc.hostile = true; npc.faction = Faction.Bandit; } EndDialogue(); break;
                case "leave": if (npc != null) { SetVar("gone_" + (npc.npcId ?? npc.name), 1); npc.dead = true; } break;
                case "strain": if (args.Length > 1) pc.strain[args[0]] = Math.Max(0, U.GetOr(pc.strain, args[0]) + ParseFloat(args[1])); break;
                case "attr": if (args.Length > 1) { pc.attrs[args[0]] = U.GetOr(pc.attrs, args[0]) + ParseInt(args[1]); stats.Recalc(); Msg(GameDB.AttrName(args[0]) + " +" + args[1], MsgType.Good); } break;
                case "skill": if (args.Length > 1) TrainSkill(args[0], ParseFloat(args[1])); break;
                case "lesson": Lesson(args[0], args.Length > 1 ? ParseFloat(args[1]) : 4, args.Length > 2 ? ParseInt(args[2], 50) : 50); break;
                case "time": AdvanceTimeMinutes(ParseInt(arg)); break;
                case "stamp": SetVar(arg, state.time.day + 1); break;
                case "lich_orders": TurnInLichOrders(); break;
                case "npcmark": if (currentNpc != null) SetVar(NpcMarkKey(arg), 1); break;
                case "dungeon": ChangeDepth(ParseInt(arg, 1), "stairs_up"); break;
                case "powder_lock": UsePowderLock(arg); break;   // dźwignia bramy-zamka w Sztolni Prochmistrza
                case "screen": OnOpenScreen?.Invoke(arg); break;
                default: Msg("Nieznana akcja: " + key, MsgType.System); break;
            }
        }

        public string KingdomName(string k)
        {
            switch (k) { case "ligort": return "Ligort"; case "galithia": return "Galithia"; case "antryian": return "Ant-Ryian"; case "mardania": return "Mardania"; }
            return k;
        }

        void Victory(string id)
        {
            if (Var("story_ending") > 0) return;
            SetVar("story_ending", id == "seal" ? 1 : id == "keep" ? 2 : 3);
            if (state.quests.TryGetValue("main", out var quest) && quest.done)
                quest.resolution = ResolveQuestEnding(db.Quest(quest.id));
            UpdateDeathGate();
            UpdateVisibility();
            victoryText = Substitute(db.Text("ending_" + id, "Koniec."));
            Journal("Zakończenie: " + id);
            OnOpenScreen?.Invoke("victory");
        }

        // ================================================================= religia: inicjacja kapłańska
        bool TryGrantPriestMark(string element)
        {
            var licences = state.pc.licences;
            if (licences.Count != 0 || string.IsNullOrEmpty(element)) return false;
            licences.Add(element);
            if (Var("mark_lost") > 0) SetVar("mark_lost", 0);
            return true;
        }

        void Initiate(string god)
        {
            var pc = state.pc;
            var g = db.God(god);
            if (g == null) return;
            if (pc.licences.Count > 0 && !pc.licences.Contains(g.element)) { Msg("Masz już Znamię innego boga. Żaden kult nie przyjmie sługi dwóch panów.", MsgType.Bad); return; }
            if (pc.licences.Contains(g.element)) { Msg("Już nosisz Znamię " + db.GodGen(g.id) + ".", MsgType.Info); return; }
            if (!TryGrantPriestMark(g.element)) return;
            pc.god = god;
            pc.faith = Math.Max(pc.faith, 45);
            pc.heresy = Math.Max(0, pc.heresy - 30);
            Msg("Przechodzisz Próbę Żywiołu i otrzymujesz Znamię " + db.GodGen(g.id) + " na lewym przedramieniu. Możesz legalnie władać magią: " + GameDB.ElementName(g.element) + ".", MsgType.Good);
            Journal("Zostałem wyświęcony na kapłana " + db.GodGen(g.id) + ".");
            GainXp(100, "inicjacja");
            OnFlagHook();
        }

        void RestAtInn(int price)
        {
            if (!PlayerCanAct) return;
            var pc = state.pc;
            if (pc.gold < price) { Msg("Nie stać cię na nocleg (" + price + " " + db.config.currencyShort + ").", MsgType.Bad); return; }
            pc.gold -= price;
            const int innFoodRecovery = 35;
            const int dinnerFood = 20;
            float foodBefore = pc.food;
            pc.food = Math.Min(100, pc.food + dinnerFood);
            stats.Recalc();
            Msg("Płacisz za nocleg i wyżywienie. Dostajesz ciepłą kolację.", MsgType.Info);
            int turns = 8 * 3600 / db.config.secondsPerTurn;
            var rest = new RestProgress(pc, true, 1);
            for (int i = 0; i < turns; i++)
            {
                player.nextTime = now + TurnTicks;
                RunUntilPlayer(rest);
                if (!PlayerCanAct) return;
                MaybeBark();
            }
            // Śniadanie uzupełnia ubytek Sytości z nocy i zapewnia zysk netto.
            pc.food = Math.Max(pc.food, Math.Min(100, foodBefore + innFoodRecovery));
            pc.fatigue = 0;
            foreach (var el in GameDB.Elements) pc.strain[el] = Math.Max(0, U.GetOr(pc.strain, el) - 15);
            stats.Recalc();
            pc.hp = stats.MaxHp; pc.energy = stats.MaxEnergy;
            if (level != null) state.lastShrine = state.lastShrine ?? level.locationId;
            Msg("Budzisz się {g:wypoczęty|wypoczęta} i jesz śniadanie. Sytość " + (int)Math.Round(pc.food) + "/100. " + Calendar.ClockString(state.time) + ", " + Calendar.DateString(state.time) + ".", MsgType.Good);
        }

        void BuyHorse(int price)
        {
            var pc = state.pc;
            if (pc.race == "drimhar") { Msg("Żaden koń nie udźwignie olbrzyma.", MsgType.Bad); return; }
            if (pc.horse) { Msg("Masz już konia.", MsgType.Info); return; }
            int p = (int)(price * stats.PriceFactor());
            if (pc.gold < p) { Msg("Koń kosztuje " + p + " " + db.config.currencyShort + ". Nie masz tyle.", MsgType.Bad); return; }
            pc.gold -= p;
            pc.horse = true;
            pc.horseName = rng.Pick(HorseNames); pc.horseCoat = rng.Pick(HorseCoats); pc.horsePrice = p;
            Msg("Kupujesz konia. Wabi się " + pc.horseName + ". Podróże konno są dwa razy szybsze.", MsgType.Good);
            AddItem("horse_feed", 3, true);
        }

        // ================================================================= zadania
        public void StartQuest(string id, bool announce = true)
        {
            var q = db.Quest(id);
            if (q == null || state.quests.ContainsKey(id)) return;
            var qs = new QuestState { id = id, stage = q.stages.Count > 0 ? q.stages[0].id : null, startDay = state.time.day };
            state.quests[id] = qs;
            if (announce)
            {
                int sl = QuestSuggestedLevel(qs);
                Msg("Nowe zadanie: " + q.name + " (sugerowany poziom " + sl + ")", MsgType.Quest);
                if (state.pc.level + 2 < sl) Msg("Zadanie jest aktywne. Może być trudne na twoim poziomie (" + state.pc.level + ").", MsgType.Info);
            }
            if (q.stages.Count > 0) qs.log.Add(q.stages[0].text);
            PrefillPriorKills(qs);
            CheckQuestProgress(qs);
        }

        static string SlainVar(string loc, string monster) => "slain_" + loc + "_" + monster;

        /// <summary>Cele „zabij w tym miejscu” oznaczone prior liczą też tych, których gracz zabił przed przyjęciem zadania.</summary>
        void PrefillPriorKills(QuestState qs)
        {
            var st = CurrentStage(qs);
            if (st == null) return;
            for (int i = 0; i < st.objectives.Count; i++)
            {
                var o = st.objectives[i];
                if (o.type != "kill" || !o.prior || string.IsNullOrEmpty(o.location)) continue;
                int had = Math.Min(o.count, Var(SlainVar(o.location, o.target)));
                if (had > U.GetOr(qs.progress, i.ToString())) qs.progress[i.ToString()] = had;
            }
        }

        /// <summary>Zabicie potwora, na którego czeka cel z prior – zapamiętane na wypadek późniejszego przyjęcia zadania.</summary>
        void RecordPriorKill(MonsterDef md)
        {
            if (level == null || level.isEncounter || string.IsNullOrEmpty(state.location)) return;
            foreach (var q in db.quests.Values)
                foreach (var st in q.stages)
                    foreach (var o in st.objectives)
                        if (o.prior && o.type == "kill" && o.target == md.id && o.location == state.location)
                        { SetVar(SlainVar(state.location, md.id), Var(SlainVar(state.location, md.id)) + 1); return; }
        }

        /// <summary>Sugerowany poziom: najwyższy z poziomu zadania i poziomów etapów do bieżącego włącznie.</summary>
        public int QuestSuggestedLevel(QuestState qs)
        {
            var q = db.Quest(qs?.id);
            if (q == null) return 1;
            int lv = Math.Max(1, q.level);
            foreach (var s in q.stages)
            {
                lv = Math.Max(lv, s.level);
                if (s.id == qs.stage) break;
            }
            return lv;
        }

        /// <summary>Sugerowany poziom zadania, którego jeszcze nie przyjęto (pierwszy etap).</summary>
        public int QuestSuggestedLevel(string questId)
        {
            var q = db.Quest(questId);
            if (q == null) return 1;
            return Math.Max(Math.Max(1, q.level), q.stages.Count > 0 ? q.stages[0].level : 0);
        }

        /// <summary>Opcja rozmowy, która rozpoczyna zadanie, dostaje dopisek z sugerowanym poziomem.</summary>
        DialogueOption WithQuestLevel(DialogueOption o)
        {
            if (o.once || string.IsNullOrEmpty(o.act)) return o;
            foreach (var part in o.act.Split(';'))
            {
                var t = part.Trim();
                if (!t.StartsWith("quest:")) continue;
                string id = t.Substring(6);
                if (db.Quest(id) == null || state.quests.ContainsKey(id)) continue;
                return new DialogueOption { text = "[Zadanie · sugerowany poziom " + QuestSuggestedLevel(id) + "] " + o.text, next = o.next, cond = o.cond, act = o.act, once = o.once };
            }
            return o;
        }

        public QuestStage CurrentStage(QuestState qs)
        {
            var q = db.Quest(qs.id);
            if (q == null) return null;
            foreach (var s in q.stages) if (s.id == qs.stage) return s;
            return null;
        }

        public LocationDef QuestMapLocation(QuestState qs)
        {
            if (qs == null || qs.done || qs.failed) return null;
            var location = db.Location(CurrentStage(qs)?.marker);
            return location?.worldParent != null ? db.Location(location.worldParent) : location;
        }

        void SetQuestStage(string id, string stage)
        {
            var definition = db.Quest(id);
            if (definition == null || !definition.stages.Any(s => s.id == stage)) return;
            if (!state.quests.TryGetValue(id, out var qs)) { StartQuest(id, true); qs = state.quests[id]; }
            if (qs.done || qs.failed || qs.stage == stage) return;
            qs.stage = stage;
            qs.progress.Clear();
            var st = CurrentStage(qs);
            if (st != null) { qs.log.Add(st.text); Msg("Zadanie zaktualizowane: " + db.Quest(id).name, MsgType.Quest); }
            CheckQuestProgress(qs);
        }

        string ResolveQuestEnding(QuestDef q)
        {
            if (q == null) return null;
            foreach (var variant in q.resolutionVariants)
                if (CheckCond(variant.cond)) return Substitute(variant.text);
            return Substitute(q.resolution);
        }

        public string QuestResolution(QuestState qs)
        {
            if (!string.IsNullOrEmpty(qs.resolution)) return qs.resolution;
            if (qs.done) return ResolveQuestEnding(db.Quest(qs.id));
            return qs.failed ? "Brak zapisanego opisu przyczyny niepowodzenia." : null;
        }

        void CompleteQuest(string id)
        {
            if (!state.quests.TryGetValue(id, out var qs) || qs.done) return;
            var q = db.Quest(id);
            qs.done = true;
            Msg("Zadanie ukończone: " + q.name, MsgType.Quest);
            if (q.xp > 0) GainXp(q.xp, q.name);
            if (q.gold > 0) { state.pc.gold += q.gold; Msg("Nagroda: " + q.gold + " " + db.config.currencyShort + ".", MsgType.Loot); }
            foreach (var r in q.rewards) AddItem(r.item, Math.Max(1, r.min), true);
            if (!string.IsNullOrEmpty(q.onComplete)) RunScript(q.onComplete, null);
            qs.resolution = ResolveQuestEnding(q);
            Journal("Ukończono: " + q.name + ".", false);   // komunikat „Zadanie ukończone” już był – tu tylko wpis w dzienniku
            CheckAchievement(QuestsAchievement);
        }

        /// <param name="detail">Krótki powód dopisywany do komunikatu („Zadanie nieudane: X – Y nie żyje”); pełny opis idzie do <c>reason</c>.</param>
        void FailQuest(string id, string reason = null, string detail = null)
        {
            if (!state.quests.TryGetValue(id, out var qs) || qs.done || qs.failed) return;
            qs.failed = true;
            qs.resolution = Substitute(reason);
            Msg("Zadanie nieudane: " + db.Quest(id)?.name + (string.IsNullOrEmpty(detail) ? "" : " – " + detail), MsgType.Bad);
        }

        public string ObjectiveText(QuestState qs, QuestObjective o, int idx)
        {
            int prog = U.GetOr(qs.progress, idx.ToString());
            string t = !string.IsNullOrEmpty(o.text) ? o.text : o.type + " " + o.target;
            if (o.type == "collect") prog = Math.Min(o.count, CountItem(o.target));
            if (o.count > 1 || o.type == "kill" || o.type == "collect") t += " (" + Math.Min(prog, o.count) + "/" + o.count + ")";
            return t;
        }

        bool ObjectiveDone(QuestState qs, QuestObjective o, int idx)
        {
            switch (o.type)
            {
                case "collect": return CountItem(o.target) >= o.count;
                case "flag": return CheckCond(o.target);
                default: return U.GetOr(qs.progress, idx.ToString()) >= o.count;
            }
        }

        void CheckQuestProgress(QuestState qs)
        {
            int guard = 0;
            while (!qs.done && !qs.failed && guard++ < 20)
            {
                var st = CurrentStage(qs);
                if (st == null) return;
                if (st.objectives.Count == 0) return;
                bool all = true;
                for (int i = 0; i < st.objectives.Count; i++) if (!ObjectiveDone(qs, st.objectives[i], i)) { all = false; break; }
                if (!all && (string.IsNullOrEmpty(st.alternative) || !CheckCond(st.alternative))) return;
                // etap ukończony
                string before = qs.stage;
                if (!string.IsNullOrEmpty(st.onComplete)) RunScript(st.onComplete, currentNpc);
                if (qs.done || qs.failed) return;
                if (qs.stage != before) continue;   // skrypt sam zmienił etap
                if (string.IsNullOrEmpty(st.next)) { CompleteQuest(qs.id); return; }
                qs.stage = st.next; qs.progress.Clear();
                var ns = CurrentStage(qs);
                if (ns != null) { qs.log.Add(ns.text); Msg("Zadanie: " + db.Quest(qs.id).name + " – " + ns.text, MsgType.Quest); }
            }
        }

        void ForEachActiveQuest(Action<QuestState, QuestStage> f)
        {
            foreach (var qs in new List<QuestState>(state.quests.Values))
            {
                if (qs.done || qs.failed) continue;
                var st = CurrentStage(qs);
                if (st != null) f(qs, st);
            }
        }

        void OnKillHook(MonsterDef md)
        {
            RecordPriorKill(md);
            ForEachActiveQuest((qs, st) =>
            {
                for (int i = 0; i < st.objectives.Count; i++)
                {
                    var o = st.objectives[i];
                    if (o.type != "kill") continue;
                    bool match = (!string.IsNullOrEmpty(o.tag) && md.tags.Contains(o.tag)) || o.target == md.id;
                    if (!match) continue;
                    if (!string.IsNullOrEmpty(o.location) && state.location != o.location) continue;
                    U.Add(qs.progress, i.ToString(), 1);
                }
                CheckQuestProgress(qs);
            });
            foreach (var c in state.contracts)
                if (c.accepted && !c.done && c.type == "hunt" && CountContractKill(c, md.id) && c.progress >= c.count)
                    Msg("Kontrakt wypełniony: " + c.title + ". Wróć po zapłatę do " + LocName(c.giverLocation) + ".", MsgType.Quest);
        }

        void OnTalkHook(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return;
            ForEachActiveQuest((qs, st) =>
            {
                for (int i = 0; i < st.objectives.Count; i++)
                    if (st.objectives[i].type == "talk" && st.objectives[i].target == npcId) U.Add(qs.progress, i.ToString(), 1);
                CheckQuestProgress(qs);
            });
        }

        void OnReachHook(string locId)
        {
            ForEachActiveQuest((qs, st) =>
            {
                for (int i = 0; i < st.objectives.Count; i++)
                    if (st.objectives[i].type == "reach" && st.objectives[i].target == locId) U.Add(qs.progress, i.ToString(), 1);
                CheckQuestProgress(qs);
            });
            foreach (var c in state.contracts)
                if (c.accepted && !c.done && c.type == "deliver" && c.destLocation == locId && CountItem("parcel") > 0)
                {
                    if (!string.IsNullOrEmpty(c.recipientName))
                    {
                        // dostawa do rąk własnych – przesyłkę przekazuje się w rozmowie z adresatem
                        Msg("Przesyłka do rąk własnych: " + RecipientLabel(c) + ". Odszukaj adresata i porozmawiaj z " + (c.recipientGender == "f" ? "nią" : "nim") + ".", MsgType.Quest);
                        continue;
                    }
                    // dawne zapisy: kontrakt bez adresata kończy się po dotarciu na miejsce
                    RemoveItem("parcel", 1);
                    CloseContract(c, state.time.day, ContractOutcome.Completed);
                    state.pc.gold += c.reward;
                    GainXp(c.xp, "dostawa");
                    Msg("Dostarczasz przesyłkę do " + LocName(locId) + ". Zapłata: " + c.reward + " " + db.config.currencyShort + ".", MsgType.Quest);
                }
        }

        public void OnCollectHook() { if (state == null) return; NoteLegendaries(); ForEachActiveQuest((qs, st) => CheckQuestProgress(qs)); }
        public void OnFlagHook()
        {
            if (state != null) ForEachActiveQuest((qs, st) => CheckQuestProgress(qs));
            UpdateCascadeVisuals();
            UpdateStoryObjectVisuals();
        }

        bool ChampionYielded(MonsterActor m) => m.duelChampion && Var("duel_yielded") > 0 && Var("duel_killed") == 0;

        void EnsureDuelChampion()
        {
            if (level == null || level.depth != 0 || level.locationId != "grody_drimharow"
                || Var("duel_started") == 0 || Var("duel_killed") > 0 || Var("duel_honored") > 0
                || (!CheckCond("quest:sq_skadra=duel") && !CheckCond("quest:sq_skadra=report"))) return;
            if (level.actors.Exists(a => a is MonsterActor m && m.duelChampion && !m.dead)) return;
            foreach (var actor in level.actors)
            {
                if (!(actor is MonsterActor old) || old.dead || old.def.id != "drimhar_warrior" || old.spawnId >= 0) continue;
                old.duelChampion = true;
                old.name = "Harek, czempion Skadry";
                return;
            }
            var spot = level.entries.TryGetValue("gate", out var gate) ? gate : player.Pos;
            var champion = SpawnMonster("drimhar_warrior", spot.x + 2, spot.y, true);
            if (champion == null) return;
            champion.duelChampion = true;
            champion.name = "Harek, czempion Skadry";
            if (ChampionYielded(champion)) champion.hp = Math.Max(1, champion.maxHp / 4);
        }

        bool HandleDuelDamage(MonsterActor champion, int damage, Actor source)
        {
            if (damage <= 0) return false;
            if (ChampionYielded(champion)) return source != player;
            if (champion.hp - damage > champion.maxHp / 4) return false;
            champion.hp = Math.Max(1, champion.maxHp / 4);
            champion.aware = false;
            champion.statuses.Clear();
            RunScript("flag:duel_yielded", null);
            Msg("Harek opuszcza broń. „Dość. Poddaję się.”", MsgType.Lore);
            return true;
        }

        void ResolveArendaTiara(bool take)
        {
            if (level == null || level.locationId != "las_ostatniej_piesni" || Var("arenda_tiara_decided") > 0) return;
            // Starsze zapisy mogły zachować tiarę w skrzyni ze skarbem.
            foreach (var o in level.objects)
            {
                if (o.kind == "chest" && o.items.RemoveAll(s => s.id == "stone_tiara") > 0) SaveObjectState(o);
            }
            RunScript(take ? "flag:arenda_tiara_taken;flag:arenda_tiara_decided;stamp:arenda_tiara_day" : "flag:arenda_tiara_left;flag:arenda_tiara_decided", null);
            if (take && !CheckCond("has:stone_tiara")) AddItem("stone_tiara");
        }

        /// <summary>Tiara zabrana, a pieczęć z kamieni jeszcze nie ułożona: korzenie kamienieją, dreniry w Lesie Ostatniej Pieśni atakują bez prowokacji.</summary>
        public bool ArendaRootsAngry => Var("arenda_roots_stone") > 0 && Var("arenda_seal_done") == 0;

        /// <summary>Po wczytaniu poziomu Lasu Ostatniej Pieśni: przy pierwszym zejściu do Serca Lasu najwcześniej dzień po zabraniu tiary
        /// korzenie zaczynają kamienieć (<c>arenda_roots_stone</c>); od tej chwili wszystkie dreniry w lesie są wrogie aż do pieczęci.</summary>
        void ApplyArendaGrove()
        {
            if (level == null || level.locationId != "las_ostatniej_piesni" || level.isEncounter) return;
            if (Var("arenda_tiara_taken") == 0 || Var("arenda_seal_done") > 0) return;
            if (Var("arenda_roots_stone") == 0)
            {
                // dawne zapisy nie mają dnia zabrania – kamienienie zaczyna się od razu
                bool due = Var("arenda_tiara_day") == 0 || DaysSince("arenda_tiara_day") >= 1;
                if (level.depth == 0 || !due) return;
                SetVar("arenda_roots_stone", 1);
                Msg("Pod stopami chrzęści kamień. Korzenie od miejsca, w którym leżała tiara, zaczęły szarzeć – dreniry nie czekają już, aż je zaczepisz.", MsgType.Bad);
                Journal("Bez tiary korzenie w Sercu Lasu kamienieją. Dreniry w Lesie Ostatniej Pieśni atakują bez ostrzeżenia.");
            }
            foreach (var a in level.actors)
                if (a is MonsterActor m && !m.dead && m.def.id == "drenir") m.provoked = true;
        }

        void SealArendaGrove()
        {
            if (level == null || level.locationId != "las_ostatniej_piesni" || Var("arenda_seal_done") > 0 || CountItem("arenda_seal_stones") == 0) return;
            RunScript("take:arenda_seal_stones;flag:arenda_seal_done", null);
            foreach (var a in level.actors)
                if (a is MonsterActor m && !m.dead && m.def.id == "drenir") m.provoked = false;
            Msg("Kamienie kręgu zapadają się w mech. Szara granica staje, a dreniry cofają się między drzewa.", MsgType.Quest);
        }

        void ReleasePoacherCamp()
        {
            if (Var("poachers_released") > 0) return;
            RunScript("flag:poachers_released;stage:sq_lisciopior:report", null);
        }

        // ================================================================= dialogi
        public void StartDialogue(NpcActor npc)
        {
            if (npc == null || npc.dead || npc.hostile) return;
            currentNpc = npc;
            OnTalkHook(npc.npcId);
            string did = npc.dialogue;
            if (string.IsNullOrEmpty(did) || !db.dialogues.ContainsKey(did)) did = "role_" + (npc.role ?? "villager");
            if (!db.dialogues.ContainsKey(did)) did = "role_villager";
            if (!db.dialogues.TryGetValue(did, out var def)) { Msg(npc.name + " nie ma nic do powiedzenia.", MsgType.Info); return; }
            if (state.pc.heresy >= 30 && (npc.role == "priest" || npc.role == "guard") && !state.pc.licences.Contains("x"))
            {
                Msg(npc.name + " patrzy na ciebie podejrzliwie. „Słyszałem, co o tobie mówią, heretyku.”", MsgType.Bad);
            }
            dialogue = new DialogueSession { def = def, npc = npc, profile = SelectDialogueProfile(def, npc) };
            GotoNode(def.start);
        }

        /// <summary>Dialog bez NPC (np. napis w lochu, smok, Wrota).</summary>
        public void StartScriptDialogue(string id)
        {
            if (!db.dialogues.TryGetValue(id ?? "", out var def)) return;
            currentNpc = null;
            dialogue = new DialogueSession { def = def, profile = SelectDialogueProfile(def, null) };
            GotoNode(def.start);
        }

        int DialoguePick(NpcActor npc, string topic, int count)
        {
            string key = $"{state.seed}|{state.location}|{npc.npcId ?? npc.name}|{npc.home.x},{npc.home.y}|{topic}";
            return new Rng(Rng.Hash(key)).Next(count);
        }

        DialogueProfile SelectDialogueProfile(DialogueDef def, NpcActor npc)
        {
            if (def.profiles == null || def.profiles.Count == 0) return null;
            if (npc == null) return def.profiles[0];
            var saved = def.profiles.Find(p => p.id == npc.dialogueProfile);
            if (saved != null) return saved;

            // Sąsiedzi dostają różne historie, dopóki są wolne profile.
            var assigned = new HashSet<string>();
            if (level != null)
                foreach (var actor in level.actors)
                    if (actor is NpcActor other && other != npc && !other.dead && other.dialogueProfile != null)
                        assigned.Add(other.dialogueProfile);

            int first = DialoguePick(npc, def.id, def.profiles.Count);
            for (int offset = 0; offset < def.profiles.Count; offset++)
            {
                var profile = def.profiles[(first + offset) % def.profiles.Count];
                if (assigned.Contains(profile.id)) continue;
                npc.dialogueProfile = profile.id;
                return profile;
            }
            npc.dialogueProfile = def.profiles[first].id;
            return def.profiles[first];
        }

        string PickDialogueVariant(string text, string nodeId)
        {
            if (dialogue.npc == null || !dialogue.def.id.StartsWith("role_", StringComparison.Ordinal)) return PickVariant(text);
            if (text == null || !text.Contains("||")) return text;
            var variants = text.Split(new[] { "||" }, StringSplitOptions.None);
            return variants[DialoguePick(dialogue.npc, dialogue.def.id + "/" + nodeId, variants.Length)].Trim();
        }

        public void GotoNode(string id)
        {
            if (dialogue == null) return;
            if (id == "end" || string.IsNullOrEmpty(id)) { EndDialogue(); return; }
            DialogueNode node = null;
            foreach (var n in dialogue.def.nodes) if (n.id == id) { node = n; break; }
            if (node == null && id == "@reply")
            {
                if (string.IsNullOrEmpty(dialogue.reply)) { EndDialogue(); return; }
                node = new DialogueNode { id = "@reply", text = dialogue.reply };
                node.options.Add(new DialogueOption { text = "Jeszcze jedno…", next = dialogue.def.start });
                node.options.Add(new DialogueOption { text = "Bywaj.", next = "end" });
                dialogue.reply = null;
            }
            if (node == null && id.StartsWith("@"))
            {
                // przeskok do innego dialogu: @dialog/węzeł
                var parts = id.Substring(1).Split('/');
                if (db.dialogues.TryGetValue(parts[0], out var other))
                {
                    dialogue.def = other;
                    dialogue.profile = SelectDialogueProfile(other, dialogue.npc);
                    GotoNode(parts.Length > 1 ? parts[1] : other.start);
                    return;
                }
            }
            if (node == null) { EndDialogue(); return; }
            dialogue.node = node;
            dialogue.speaker = node.speaker ?? dialogue.npc?.name;
            bool start = node.id == dialogue.def.start;
            string visit = start && node.returnText != null && dialogue.npc?.npcId != null ? "met_" + dialogue.npc.npcId : null;
            bool returning = start && node.returnText != null && (dialogue.enteredStart || (visit != null && Var(visit) > 0));
            string txt = returning ? node.returnText : node.text;
            if (node.alts != null && !(returning && dialogue.enteredStart))
                foreach (var alt in node.alts)
                    if (alt != null && CheckCond(alt.cond)) { txt = alt.text; break; }
            if (start)
            {
                dialogue.enteredStart = true;
                if (visit != null) SetVar(visit, 1);
            }
            dialogue.text = Substitute(PickDialogueVariant(txt, node.id));
            if (!string.IsNullOrEmpty(node.act)) RunScript(node.act, dialogue.npc);
            if (dialogue == null) return;
            dialogue.options.Clear();
            foreach (var o in node.options)
            {
                if (o.once && Var("dlgonce_" + dialogue.def.id + "_" + node.id + "_" + Rng.Hash(o.text)) > 0) continue;
                if (CheckCond(o.cond)) dialogue.options.Add(WithQuestLevel(o));
            }
            // dynamiczne opcje
            InjectDynamicOptions(node);
            if (dialogue.options.Count == 0) dialogue.options.Add(new DialogueOption { text = "[Odejdź]", next = "end" });
            OnDialogue?.Invoke(dialogue);
        }

        void InjectDynamicOptions(DialogueNode node)
        {
            if (node.id != dialogue.def.start || dialogue.npc == null) return;
            var n = dialogue.npc;
            // zadania „porozmawiaj z” dla postaci nazwanych – obsługiwane przez dialogi; tu: handel/trening
            bool hasShop = !string.IsNullOrEmpty(n.shop) && db.shops.ContainsKey(n.shop);
            bool already = false;
            foreach (var o in dialogue.options) if (o.act != null && o.act.StartsWith("shop")) already = true;
            if (hasShop && !already) dialogue.options.Insert(0, new DialogueOption { text = "[Handel] Pokaż, co masz na sprzedaż.", next = "end", act = "shop" });
            if (n.def != null && n.def.teaches.Count > 0) dialogue.options.Insert(0, new DialogueOption { text = "[Nauka] Czego możesz mnie nauczyć?", next = "end", act = "train" });
            // przesyłka z kontraktu – do rąk własnych adresata
            if (CountItem("parcel") > 0)
                foreach (var c in state.contracts)
                    if (c.accepted && !c.done && IsRecipient(c, n))
                        dialogue.options.Insert(0, new DialogueOption { text = "[Przesyłka] Mam dla ciebie paczkę – do rąk własnych.", next = "@reply", act = "deliver:" + c.id });
            bool hasLeave = false; foreach (var o in dialogue.options) if (o.next == "end" && o.act == null) hasLeave = true;
            if (!hasLeave) dialogue.options.Add(new DialogueOption { text = "Bywaj.", next = "end" });
        }

        public void ChooseOption(int i)
        {
            if (dialogue == null || i < 0 || i >= dialogue.options.Count) return;
            var o = dialogue.options[i];
            var npc = dialogue.npc;
            string next = o.next;
            if (o.cond != null && !o.cond.Contains("chance:") && !CheckCond(o.cond))
            {
                GotoNode(dialogue.node.id);
                return;
            }
            if (o.once) SetVar("dlgonce_" + dialogue.def.id + "_" + dialogue.node.id + "_" + Rng.Hash(o.text), 1);
            if (!string.IsNullOrEmpty(o.act)) RunScript(o.act, npc);
            if (dialogue == null) return;
            if (string.IsNullOrEmpty(next)) next = dialogue.node.id;
            GotoNode(next);
        }

        public void EndDialogue()
        {
            if (dialogue != null) dialogue.ended = true;
            dialogue = null;
            OnDialogue?.Invoke(null);
        }

        // -------------------------------------------------- nauka inkantacji
        const string IncantationLesson = "incantation";
        public bool PriestIncantationToday => LessonToday(IncantationLesson);
        public static int IncantationPrice(AbilityDef ability, bool priest)
        {
            int price = 2 * Math.Max(50, ability.price);
            return priest ? (price * 4 + 2) / 3 : price;
        }

        public List<string> TeacherAbilities(NpcActor teacher)
        {
            var offered = new List<string>();
            if (teacher == null || teacher.dead || teacher.hostile) return offered;
            var pc = state.pc;
            var god = db.God(teacher.god);
            if (god != null && pc.licences.Contains(god.element)) offered.AddRange(god.spells);
            if (teacher.def != null)
                foreach (var id in teacher.def.teaches)
                    if (!offered.Contains(id)) offered.Add(id);
            offered.RemoveAll(pc.abilities.Contains);
            return offered;
        }

        public bool LearnFromTeacher(NpcActor teacher, string id)
        {
            var ab = db.Ability(id);
            if (ab == null || !TeacherAbilities(teacher).Contains(id)) return false;
            bool priest = teacher.role == "priest";
            if (priest && PriestIncantationToday)
            {
                Msg("Na dziś dość nauki. Po kolejną inkantację wróć jutro.", MsgType.Info);
                return false;
            }
            var pc = state.pc;
            int price = IncantationPrice(ab, priest);
            if (pc.level < ab.reqLevel || pc.gold < price) return false;
            pc.gold -= price;
            if (priest) SetVar("lesson_" + IncantationLesson, state.time.day + 1);
            LearnAbility(id, true);
            return true;
        }

        // -------------------------------------------------- lekcje u nauczycieli (kowal, nauczyciel walki…)
        /// <summary>Nauczyciel uczy podstaw – do tej wartości umiejętności.</summary>
        public const int LessonCap = 50;
        public const int LessonMinutes = 120;
        /// <summary>Cena lekcji rośnie z umiejętnością: bazowa przy 0, ×2 przy 20, ×3 przy 40 (zaokrąglona do 5).</summary>
        public int LessonPrice(string skill, int basePrice) => Math.Max(5, (int)Math.Round(basePrice * (1 + stats.PermanentSkill(skill) / 20f) / 5f) * 5);
        /// <summary>Lekcja tej umiejętności była już dziś (jedna dziennie – ręka i głowa muszą odpocząć).</summary>
        public bool LessonToday(string skill) => Var("lesson_" + skill) == state.time.day + 1;
        public bool LessonOpen(string skill) => !LessonToday(skill) && stats.PermanentSkill(skill) < LessonCap;

        float LessonGain(string skill, float amount)
        {
            float current = stats.PermanentSkill(skill);
            return U.Clamp(SkillGain(current, amount), 0, Math.Max(0, LessonCap - current));
        }

        public bool Lesson(string skill, float amount, int basePrice)
        {
            var pc = state.pc;
            if (!LessonOpen(skill)) { Msg(LessonToday(skill) ? "Na dziś dość nauki – następna lekcja jutro." : "Podstawy już znasz – dalej ucz się {g:sam|sama}, w praktyce.", MsgType.Info); return false; }
            int price = LessonPrice(skill, basePrice);
            if (pc.gold < price) { Msg("Nie stać cię na lekcję (" + Money(price) + ").", MsgType.Bad); return false; }
            pc.gold -= price;
            float before = stats.PermanentSkill(skill);
            pc.skills[skill] = U.GetOr(pc.skills, skill) + LessonGain(skill, amount);
            float after = stats.PermanentSkill(skill);
            SetVar("lesson_" + skill, state.time.day + 1);
            AdvanceTimeMinutes(LessonMinutes);
            Msg("Lekcja: " + GameDB.SkillName(skill) + " " + (int)before + " → " + (int)after + " (" + Money(price) + "). Następna lekcja jutro.", MsgType.Good);
            return true;
        }

        /// <summary>Podstawienia w tekstach dialogów: {name} {race} {npc} {loc} {god} {season} {date} {rumor}.</summary>
        public string Substitute(string t)
        {
            if (string.IsNullOrEmpty(t)) return t;
            if (t.Contains("{profile:") && dialogue?.profile != null)
                t = Regex.Replace(t, @"\{profile:([a-z0-9_]+)\}", m => dialogue.profile.lines.TryGetValue(m.Groups[1].Value, out var line) ? line : m.Value);
            var pc = state.pc;
            var snpc = dialogue?.npc ?? barkNpc;
            if (t.Contains("{sir}")) t = t.Replace("{sir}", pc.gender == "f" ? "pani" : "panie");
            if (t.Contains("{Sir}")) t = t.Replace("{Sir}", pc.gender == "f" ? "Pani" : "Panie");
            if (t.Contains("{hello}")) t = t.Replace("{hello}", Hello());
            if (t.Contains("{timeofday}")) t = t.Replace("{timeofday}", Calendar.TimeOfDayName(state.time));
            if (t.Contains("{kingdom}")) { var lk = db.Location(state.location)?.kingdom; t = t.Replace("{kingdom}", KingdomName(lk)); }
            if (t.Contains("{name}")) t = t.Replace("{name}", pc.name);
            if (t.Contains("{race}")) t = t.Replace("{race}", db.races.TryGetValue(pc.race, out var r) ? r.name.ToLower() : pc.race);
            if (t.Contains("{npc}")) t = t.Replace("{npc}", snpc?.name ?? "");
            if (t.Contains("{loc}")) t = t.Replace("{loc}", LocName(state.location));
            if (t.Contains("{god}")) t = t.Replace("{god}", db.God(pc.god)?.name ?? "bogowie");
            if (t.Contains("{npcgod_gen}")) t = t.Replace("{npcgod_gen}", db.GodGen(snpc?.god ?? db.Location(state.location)?.god ?? "pansus"));
            if (t.Contains("{npcgod}")) t = t.Replace("{npcgod}", db.God(snpc?.god ?? db.Location(state.location)?.god)?.name ?? "Pansus");
            if (t.Contains("{season}")) t = t.Replace("{season}", Calendar.Season(state.time));
            if (t.Contains("{date}")) t = t.Replace("{date}", Calendar.DateString(state.time));
            // {lessonprice:umiejętność:cena_bazowa} – cena lekcji rośnie z umiejętnością
            for (int li = t.IndexOf("{lessonprice:", StringComparison.Ordinal); li >= 0; li = t.IndexOf("{lessonprice:", StringComparison.Ordinal))
            {
                int le = t.IndexOf('}', li); if (le < 0) break;
                var lp = t.Substring(li + 13, le - li - 13).Split(':');
                t = t.Substring(0, li) + Money(LessonPrice(lp[0], lp.Length > 1 ? ParseInt(lp[1], 50) : 50)) + t.Substring(le + 1);
            }
            // {lessongain:umiejętność:przyrost_bazowy} – rzeczywisty przyrost z uwzględnieniem limitu nauczyciela.
            if (t.Contains("{lessongain:")) t = Regex.Replace(t, @"\{lessongain:([a-z0-9_]+):([^}]+)\}", m =>
            {
                float gain = LessonGain(m.Groups[1].Value, ParseFloat(m.Groups[2].Value));
                return gain > 0 && gain < 0.01f ? "<0,01 pkt" : "+" + gain.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') + " pkt";
            });
            // {rumor} – wieści, {advice} – praktyczna rada na drogę, {secret} – coś mówionego w zaufaniu
            foreach (var kind in RumorKinds)
            {
                string token = "{" + kind + "}";
                int rumorIndex = t.IndexOf(token, StringComparison.Ordinal);
                while (rumorIndex >= 0)
                {
                    string rumor = Rumor(kind);
                    t = t.Substring(0, rumorIndex) + rumor + t.Substring(rumorIndex + token.Length);
                    rumorIndex = t.IndexOf(token, rumorIndex + rumor.Length, StringComparison.Ordinal);
                }
            }
            if (t.Contains("{greeting}")) t = t.Replace("{greeting}", Greeting());
            if (t.Contains("{currency}")) t = t.Replace("{currency}", db.config.currency);
            if (t.Contains("{bribe:")) t = System.Text.RegularExpressions.Regex.Replace(t, @"\{bribe:(\d+)\}", mm => Money(FineCost(int.Parse(mm.Groups[1].Value))));
            if (t.Contains("{hunterbribe}")) t = t.Replace("{hunterbribe}", Money(HunterBribePrice()));
            if (t.Contains("{bounty}")) t = t.Replace("{bounty}", Money(HunterBounty()));
            // Gnyk Błyskotnik: {goblin_haggle} – szansa targowania, {goblin_deal} – wynik, {goblin_price:N} – cena po targowaniu
            if (t.Contains("{goblin_haggle}")) t = t.Replace("{goblin_haggle}", GoblinHaggleChance() + "%");
            if (t.Contains("{goblin_deal}")) t = t.Replace("{goblin_deal}", GoblinDealText());
            if (t.Contains("{goblin_price:")) t = System.Text.RegularExpressions.Regex.Replace(t, @"\{goblin_price:(\d+)\}", mm => TrinketCount(GoblinPrice(int.Parse(mm.Groups[1].Value))));
            if (t.Contains("{arenaheal}")) t = t.Replace("{arenaheal}", Money(ArenaHealPrice()));
            if (t.Contains("{fine}")) { var fl = db.Location(state.location); t = t.Replace("{fine}", fl?.kingdom != null ? Money(WantedFine(fl.kingdom)) : "grzywna"); }
            if (t.Contains("{house") || t.Contains("{furn")) t = SubstituteHouse(t);
            if (t.Contains("{fairnews}")) t = t.Replace("{fairnews}", FairNews());
            if (t.Contains("{locdesc}")) { var ld = db.Location(state.location); t = t.Replace("{locdesc}", ld != null && !string.IsNullOrEmpty(ld.desc) ? ld.desc : "Zwyczajne miejsce, jak wiele innych."); }
            if (t.Contains("{npcgoddesc}")) { var g = db.God(snpc?.god ?? db.Location(state.location)?.god); t = t.Replace("{npcgoddesc}", g != null ? g.desc + (g.tenets.Count > 0 ? " Mówimy: „" + string.Join(" ", g.tenets) + "”" : "") : ""); }
            // Odmiana na końcu, bo plotki i powitania wstawione wyżej też mogą jej używać:
            // {g:forma męska|forma żeńska} – zależnie od płci gracza, {n:…|…} – od płci rozmówcy (mieszkańca).
            if (t.Contains("{g:")) t = GenderForms(t, pc.gender == "f", "{g:");
            if (t.Contains("{n:")) t = GenderForms(t, snpc != null && snpc.gender == "f", "{n:");
            return t;
        }

        static string GenderForms(string t, bool female, string tag)
        {
            var sb = new System.Text.StringBuilder(t.Length);
            int i = 0;
            while (i < t.Length)
            {
                int a = t.IndexOf(tag, i, StringComparison.Ordinal);
                if (a < 0) { sb.Append(t, i, t.Length - i); break; }
                int bar = t.IndexOf('|', a);
                int end = t.IndexOf('}', a);
                if (bar < 0 || end < 0 || bar > end) { sb.Append(t, i, t.Length - i); break; }
                sb.Append(t, i, a - i);
                sb.Append(female ? t.Substring(bar + 1, end - bar - 1) : t.Substring(a + tag.Length, bar - a - tag.Length));
                i = end + 1;
            }
            return sb.ToString();
        }

        string Hello()
        {
            int h = Calendar.Hour(state.time);
            if (h >= 4 && h < 10) return "Dzień dobry";
            if (h >= 18 && h < 22) return "Dobry wieczór";
            if (h >= 22 || h < 4) return "Dobranoc… znaczy, witaj";
            return "Witaj";
        }

        string Greeting()
        {
            var opts = new List<string>();
            var n = dialogue?.npc;
            string race = n?.race ?? "human";
            for (int i = 1; i <= 8; i++) { string k = "greet_" + race + "_" + i; if (db.texts.ContainsKey(k)) opts.Add(db.texts[k]); }
            for (int i = 1; i <= 16; i++) { string k = "greet_" + i; if (db.texts.ContainsKey(k)) opts.Add(db.texts[k]); }
            if (n != null && !string.IsNullOrEmpty(n.role)) for (int i = 1; i <= 6; i++) { string k = "greet_role_" + n.role + "_" + i; if (db.texts.ContainsKey(k)) opts.Add(db.texts[k]); }
            if (n != null && n.race != state.pc.race) for (int i = 1; i <= 4; i++) { string k = "greet_meet_" + state.pc.race + "_" + i; if (db.texts.ContainsKey(k)) opts.Add(db.texts[k]); }
            if (Calendar.IsNight(state.time))
            {
                opts.Clear();
                for (int i = 1; i <= 6; i++) { string k = "greet_night_" + i; if (db.texts.ContainsKey(k)) opts.Add(db.texts[k]); }
                if (db.texts.ContainsKey("greet_night")) opts.Add(db.texts["greet_night"]);
            }
            if (state.pc.heresy >= 30)
            {
                var heretic = new List<string>();
                for (int i = 1; i <= 4; i++) { string k = "greet_heretic_" + i; if (db.texts.ContainsKey(k)) heretic.Add(db.texts[k]); }
                if (heretic.Count > 0) opts = heretic;
            }
            return opts.Count > 0 ? Substitute(PickVariant(rng.Pick(opts))) : "Witaj, wędrowcze.";
        }

        /// <summary>Plotki – fragmenty wiedzy z wiki dopasowane do miejsca i królestwa.</summary>
        /// <summary>Plotka dla bieżącego rozmówcy. Najczęściej mówi o tym, co zna z bliska (własne sprawy, miejsce, fach),
        /// ale sięga też po wieści z królestwa, pory roku i świata – bez powtórzeń w jednej rozmowie.</summary>
        static readonly string[] RumorKinds = { "rumor", "advice", "secret" };

        /// <summary>Plotka, rada albo zwierzenie. Wpis „klucz_if” w tekstach to warunek – wieści, które stan świata
        /// już unieważnił (np. pokonani Równi Żywiołom), przestają krążyć, a ich miejsce zajmują nowe.</summary>
        public string Rumor(string kind = "rumor")
        {
            var ld = db.Location(state.location);
            var npc = dialogue?.npc ?? barkNpc;
            var pool = new List<string>();
            var seen = new HashSet<string>();
            void Collect(string prefix, int weight)
            {
                for (int i = 1; i <= 16; i++)
                {
                    if (!db.texts.TryGetValue(prefix + i, out var t)) continue;
                    if (db.texts.TryGetValue(prefix + i + "_if", out var cond) && !CheckCond(cond)) continue;
                    if (!seen.Add(t)) continue;
                    if (dialogue != null && dialogue.heardRumors.Contains(t)) continue;
                    for (int w = 0; w < weight; w++) pool.Add(t);
                }
            }
            // wieść-trop (zaginiony wóz, gość na jarmarku…) – częściej niż zwykła plotka, raz na zawsze
            if (kind == "rumor")
            {
                var lead = PickLead(out var leadKey);
                if (lead != null && rng.Chance(0.7)) { dialogue?.heardRumors.Add(lead); HearLead(leadKey, npc); return lead; }
            }
            string k = kind + "_";
            if (npc?.npcId != null) Collect(k + "npc_" + npc.npcId + "_", 6);
            if (ld != null && npc?.role != null) Collect(k + ld.id + "_" + npc.role + "_", 5);
            if (ld != null) Collect(k + ld.id + "_", 4);
            if (npc?.role != null) Collect(k + "role_" + npc.role + "_", 3);
            if (ld?.kingdom != null) Collect(k + ld.kingdom + "_", 2);
            if (ld != null && kind == "advice") Collect(k + "biome_" + ld.biome + "_", 3);
            Collect(k + "season_" + Calendar.SeasonGodId(state.time) + "_", 1);
            Collect(k + "any_", 1);
            if (pool.Count == 0) return kind == "rumor" ? "Tyle wiem." : kind == "secret" ? Rumor("rumor") : "Trzymaj się traktu i nie wychodź po zmroku.";
            var line = rng.Pick(pool);
            dialogue?.heardRumors.Add(line);
            return line;
        }

        // ================================================================= kontrakty
        public List<ContractState> BoardContracts(string locId)
        {
            var res = new List<ContractState>();
            int week = state.time.day / 7;
            string key = "board_" + locId + "_" + week;
            if (Var(key) == 0)
            {
                SetVar(key, 1);
                GenerateContracts(locId, 3);
            }
            foreach (var c in state.contracts) if (c.giverLocation == locId && !c.done && (c.accepted || c.deadlineDay >= state.time.day)) res.Add(c);
            return res;
        }

        string TargetName(ContractState c)
        {
            if (c.type == "hunt" && c.goals != null && c.goals.Count > 1) return string.Join(", ", c.goals.Select(g => db.Monster(g.target)?.name ?? g.target));
            if (c.type == "hunt") return db.Monster(c.target)?.name ?? c.target;
            if (c.type == "gather") return db.ItemName(c.target);
            return LocName(c.destLocation);
        }

        public void AcceptContract(ContractState c)
        {
            if (c.accepted) return;
            int active = 0; foreach (var x in state.contracts) if (x.accepted && !x.done) active++;
            if (active >= 5) { Msg("Możesz mieć najwyżej 5 aktywnych kontraktów.", MsgType.Bad); return; }
            c.accepted = true;
            c.deadlineDay = Math.Max(c.deadlineDay, state.time.day + Math.Max(7, c.completionDays));
            if (c.type == "deliver")
            {
                // ogłoszenie sprzed zmiany (bez adresata) – adresat ustalany przy przyjęciu
                if (string.IsNullOrEmpty(c.recipientName))
                {
                    PickRecipient(c);
                    if (!string.IsNullOrEmpty(c.recipientName)) c.text += " Adresat: " + RecipientLabel(c) + ".";
                }
                AddItem("parcel", 1, true);
            }
            Msg("Przyjmujesz kontrakt: " + c.title + (c.type == "deliver" && c.recipientName != null ? " (adresat: " + RecipientLabel(c) + ")" : ""), MsgType.Quest);
            if (c.hintLocs != null) foreach (var hl in c.hintLocs) RunScript("discover:" + hl, null);
        }

        /// <summary>Rezygnacja z przyjętego kontraktu zwalnia miejsce na kolejne zlecenie.</summary>
        public void AbandonContract(ContractState c)
        {
            if (!c.accepted || c.done) return;
            CloseContract(c, state.time.day, ContractOutcome.Unknown);
            c.abandoned = true;
            if (c.type == "deliver") RemoveItem("parcel", 1);
            Msg("Rezygnujesz z kontraktu: " + c.title + ".", MsgType.Info);
        }

        public bool CanTurnIn(ContractState c)
        {
            if (!c.accepted || c.done) return false;
            if (c.type == "hunt") return c.progress >= c.count;
            if (c.type == "gather") return CountItem(c.target) >= c.count;
            return false;
        }

        bool HasCompletableContract(string loc) { foreach (var c in state.contracts) if (c.giverLocation == loc && CanTurnIn(c)) return true; return false; }

        public void TurnInContract(ContractState c)
        {
            if (!CanTurnIn(c)) return;
            if (c.type == "gather") RemoveItem(c.target, c.count);
            CloseContract(c, state.time.day, ContractOutcome.Completed);
            state.pc.gold += c.reward;
            GainXp(c.xp, "kontrakt");
            var ld = db.Location(c.giverLocation);
            if (ld != null && ld.kingdom != null) AddRep(ld.kingdom, 1);
            Msg("Kontrakt rozliczony: " + c.title + " (+" + c.reward + " " + db.config.currencyShort + ").", MsgType.Quest);
        }

        void CloseContract(ContractState c, int day, ContractOutcome outcome)
        {
            c.done = true;
            c.endDay = day;
            c.outcome = outcome;
            if (outcome == ContractOutcome.Completed)
            {
                state.completedContracts++;
                CheckAchievement(ContractsAchievement);
            }
        }

        void RestoreContracts()
        {
            // Starsze zapisy przechowywały wspólną flagę done dla rozliczenia i wygaśnięcia.
            foreach (var c in state.contracts)
            {
                if (!c.done) continue;
                // Bez daty zakończenia termin zlecenia wyznacza najpóźniejszy możliwy dzień rozliczenia.
                if (c.endDay < 0) c.endDay = Math.Min(c.deadlineDay, state.time.day);
                if (c.abandoned || c.outcome != ContractOutcome.Unknown) continue;
                if (state.time.day <= c.deadlineDay) c.outcome = ContractOutcome.Completed;
                else if (c.type == "hunt" && c.progress < c.count) c.outcome = ContractOutcome.Expired;
            }
            if (state.completedContracts < 0)
                state.completedContracts = state.contracts.Count(c => c.done && !c.abandoned && c.outcome == ContractOutcome.Completed);
            CheckContractsDeadline();
        }

        void CheckContractsDeadline()
        {
            foreach (var c in state.contracts)
                if (c.accepted && !c.done && state.time.day > c.deadlineDay)
                {
                    CloseContract(c, c.deadlineDay + 1, ContractOutcome.Expired);
                    if (c.type == "deliver") RemoveItem("parcel", 1);
                    Msg("Minął termin kontraktu „" + c.title + "”.", MsgType.Bad);
                }
            state.contracts.RemoveAll(c => c.done && !c.IsInHistory(state.time.day));
        }

        // ================================================================= rozkazy liczy dla archiwum Durvanu
        public const int LichOrderGold = 70, LichOrderXp = 60;
        /// <summary>Thoren odczytuje i odkupuje wszystkie rozkazy liczy: talory i PD za każdy, reputacja w Galithii (do +10 naraz).</summary>
        void TurnInLichOrders()
        {
            int n = CountItem("lich_orders");
            if (n <= 0) return;
            RemoveItem("lich_orders", n);
            SetVar("lich_orders_first", Var("lich_orders_read") == 0 ? 1 : 0);
            SetVar("lich_orders_read", Var("lich_orders_read") + n);
            state.pc.gold += LichOrderGold * n;
            Msg("Oddajesz Thorenowi rozkazy licza" + (n > 1 ? " (" + n + ")" : "") + ". Otrzymujesz " + Money(LichOrderGold * n) + ".", MsgType.Loot);
            GainXp(LichOrderXp * n, "rozkazy licza");
            RunScript("rep:galithia:" + Math.Min(10, 2 * n), null);
            if (Var("lich_orders_first") > 0) Journal("Thoren z archiwum Durvanu odczytuje rozkazy liczy – to plany przemarszów umarłych. Płaci za każdy pergamin, jaki przyniosę.");
        }
    }
}
