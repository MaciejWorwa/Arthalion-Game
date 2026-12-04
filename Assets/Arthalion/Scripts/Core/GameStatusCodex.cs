// Arthalion RPG - spis stanów (Pomoc → Stany): co robi każdy stan, skąd się bierze, co go usuwa i co przed nim chroni.
// Wszystko liczone z danych (przedmioty, zdolności, istoty, pułapki, rośliny), więc nowe wpisy w JSON trafiają tu same.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    /// <summary>Wpis spisu stanów – gotowe listy nazw do pokazania.</summary>
    public class StatusCodexEntry
    {
        public StatusDef def;
        /// <summary>Grupy źródeł: „Mikstury, maści i jedzenie” → nazwy przedmiotów itd.</summary>
        public List<KeyValuePair<string, List<string>>> sources = new List<KeyValuePair<string, List<string>>>();
        /// <summary>Istoty, które go nakładają, a których postać jeszcze nie pokonała (ich nazw nie zdradzamy).</summary>
        public int unknownMonsters;
        public List<string> cures = new List<string>();      // przedmioty usuwające stan
        public List<string> weakens = new List<string>();    // przedmioty osłabiające stan
        public List<string> rules = new List<string>();      // zasady: odporności, Siła Woli, sumowanie, podróż
    }

    public partial class Game
    {
        /// <summary>Stany widoczne w spisie dopiero wtedy, gdy postać się z nimi zetknie (rytuały Kainera).</summary>
        public static readonly string[] CodexHiddenUntilMet = { "grave_chill", "kainer_grace", "grave_scent" };
        /// <summary>Stany techniczne albo powielone (drugi stopień ryku niedźwiedzia) – nigdy w spisie.</summary>
        public static readonly string[] CodexNever = { "summoned", "bear_roar_2" };
        public const string CodexMetVar = "codex_met_";

        /// <summary>Filtry spisu: 0 – wszystkie, 1 – szkodliwe, 2 – korzystne.</summary>
        public static readonly string[] StatusCodexFilters = { "Wszystkie", "Szkodliwe", "Korzystne" };

        /// <summary>Zapamiętuje zetknięcie z ukrytym stanem (wywoływane, gdy stan trafia na gracza).</summary>
        void NoteStatusMet(string id)
        {
            if (state != null && Array.IndexOf(CodexHiddenUntilMet, id) >= 0 && Var(CodexMetVar + id) == 0) SetVar(CodexMetVar + id, 1);
        }

        public bool StatusInCodex(string id)
        {
            if (string.IsNullOrEmpty(id) || db.Status(id) == null || Array.IndexOf(CodexNever, id) >= 0) return false;
            if (Array.IndexOf(CodexHiddenUntilMet, id) < 0) return true;
            return state != null && Var(CodexMetVar + id) > 0 || (player != null && player.Has(id));
        }

        /// <summary>Wpis spisu, do którego prowadzi dany stan (bear_roar_2 → bear_roar); null – stanu nie ma w spisie.</summary>
        public string CodexIdFor(string id)
        {
            if (id == "bear_roar_2") id = "bear_roar";
            return StatusInCodex(id) ? id : null;
        }

        /// <summary>Stany do spisu: filtr (0/1/2), fragment nazwy; alfabetycznie po polsku.</summary>
        public List<StatusDef> StatusCodexList(int filter, string search)
        {
            var res = new List<StatusDef>();
            string q = (search ?? "").Trim();
            foreach (var sd in db.statuses.Values)
            {
                if (!StatusInCodex(sd.id)) continue;
                if (filter == 1 && sd.good || filter == 2 && !sd.good) continue;
                if (q.Length > 0 && FoldPolish(CodexLabel(sd)).IndexOf(FoldPolish(q), StringComparison.Ordinal) < 0) continue;
                res.Add(sd);
            }
            var pl = PolishCompare;
            res.Sort((a, b) => pl.Compare(CodexLabel(a), CodexLabel(b), System.Globalization.CompareOptions.IgnoreCase));
            return res;
        }

        /// <summary>Małe litery bez polskich znaków – wyszukiwanie „oslep” znajduje „Oślepienie”.</summary>
        public static string FoldPolish(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char c0 in s.ToLowerInvariant())
            {
                int i = "ąćęłńóśźż".IndexOf(c0);
                sb.Append(i >= 0 ? "acelnoszz"[i] : c0);
            }
            return sb.ToString();
        }

        /// <summary>Nazwa na liście; dwa stany o tej samej nazwie (np. „Ochrona przed mrozem”) dostają w nawiasie pierwsze źródło.</summary>
        public string CodexLabel(StatusDef sd)
        {
            if (codexCache == null) BuildStatusCodex();
            foreach (var o in db.statuses.Values)
            {
                if (o == sd || o.name != sd.name || !StatusInCodex(o.id)) continue;
                if (codexCache.TryGetValue(sd.id, out var e)) foreach (var g in e.sources) if (g.Value.Count > 0) return sd.name + " (" + g.Value[0] + ")";
                return sd.name;
            }
            return sd.name;
        }

        Dictionary<string, StatusCodexEntry> codexCache;
        HashSet<string> codexPlayerAbilities, codexMonsterAbilities;

        /// <summary>Wpis spisu dla stanu. Źródła i środki zaradcze liczone raz z danych; istoty – zależnie od bestiariusza.</summary>
        public StatusCodexEntry StatusCodex(string id)
        {
            var sd = db.Status(id);
            if (sd == null) return null;
            if (codexCache == null) BuildStatusCodex();
            var baseEntry = codexCache.TryGetValue(id, out var be) ? be : new StatusCodexEntry { def = sd };
            var e = new StatusCodexEntry { def = sd, cures = baseEntry.cures, weakens = baseEntry.weakens };
            foreach (var g in baseEntry.sources) e.sources.Add(g);
            // istoty: tylko pokonane (jak w bestiariuszu), reszta jako liczba
            if (!sd.good)
            {
                var known = new List<string>();
                foreach (var m in db.monsters.Values)
                {
                    if (!MonsterApplies(m, id)) continue;
                    if (state != null && Kills(m.id) > 0) { if (!known.Contains(m.name)) known.Add(m.name); }
                    else e.unknownMonsters++;
                }
                known.Sort((a, b) => PolishCompare.Compare(a, b, System.Globalization.CompareOptions.IgnoreCase));
                if (known.Count > 0 || e.unknownMonsters > 0) e.sources.Add(new KeyValuePair<string, List<string>>("Istoty", known));
            }
            e.rules = StatusRules(sd);
            return e;
        }

        bool MonsterApplies(MonsterDef m, string id)
        {
            foreach (var x in m.onHit) if (x.status == id) return true;
            foreach (var a in m.abilities)
            {
                var ab = db.Ability(a);
                if (ab == null) continue;
                foreach (var x in ab.effects) if (x.status == id) return true;
                foreach (var x in ab.sneakEffects) if (x.status == id) return true;
            }
            return false;
        }

        void BuildStatusCodex()
        {
            codexCache = new Dictionary<string, StatusCodexEntry>();
            // zdolności postaci: wszystko poza tym, czego używają wyłącznie istoty, rzutami preparatów i darami Kainera
            codexMonsterAbilities = new HashSet<string>();
            foreach (var m in db.monsters.Values) foreach (var a in m.abilities) codexMonsterAbilities.Add(a);
            var playerAb = new HashSet<string>();
            foreach (var p in db.professions.Values) { foreach (var a in p.startAbilities) playerAb.Add(a); foreach (var a in p.talents) playerAb.Add(a); }
            foreach (var g in db.gods.Values) if (!g.forbidden) foreach (var a in g.spells) playerAb.Add(a);
            var throws = new HashSet<string>();
            foreach (var it in db.items.Values)
            {
                if (it.use == null) continue;
                if (!string.IsNullOrEmpty(it.use.teachAbility)) playerAb.Add(it.use.teachAbility);
                if (!string.IsNullOrEmpty(it.use.throwAbility)) throws.Add(it.use.throwAbility);
            }
            foreach (var a in db.abilities.Keys)
                if (!codexMonsterAbilities.Contains(a) && !throws.Contains(a) && !a.StartsWith("kainer_")) playerAb.Add(a);
            codexPlayerAbilities = playerAb;

            StatusCodexEntry E(string sid)
            {
                if (!codexCache.TryGetValue(sid, out var en)) { en = new StatusCodexEntry { def = db.Status(sid) }; codexCache[sid] = en; }
                return en;
            }
            void Src(string sid, string group, string name)
            {
                if (string.IsNullOrEmpty(sid) || string.IsNullOrEmpty(name) || db.Status(sid) == null) return;
                if (sid == "bear_roar_2") sid = "bear_roar";
                var en = E(sid);
                var g = en.sources.Find(k => k.Key == group);
                if (g.Key == null) { g = new KeyValuePair<string, List<string>>(group, new List<string>()); en.sources.Add(g); }
                if (!g.Value.Contains(name)) g.Value.Add(name);
            }
            const string GItems = "Mikstury, maści i jedzenie", GCoat = "Nakładane na broń", GWeapon = "Broń (przy trafieniu)", GThrow = "Preparaty rzucane",
                         GRune = "Runy (przy trafieniu)", GAbility = "Zdolności i zaklęcia", GTrap = "Pułapki", GPlant = "Rośliny (przy zbiorze)", GOther = "Inne";
            // kolejność grup na stałe
            foreach (var sd in db.statuses.Values) E(sd.id);

            foreach (var it in db.items.Values)
            {
                if (it.id.StartsWith("kainer")) continue;
                if (it.use != null)
                {
                    foreach (var x in it.use.statuses)
                        Src(x.status, it.weapon != null ? GWeapon : x.status != null && x.status.StartsWith("coat_") ? GCoat : GItems, it.name);
                    foreach (var c in it.use.cure) if (db.Status(c) != null && !E(c).cures.Contains(it.name)) E(c).cures.Add(it.name);
                    foreach (var kv in it.use.weaken) if (db.Status(kv.Key) != null && !E(kv.Key).weakens.Contains(it.name)) E(kv.Key).weakens.Add(it.name);
                    var ta = string.IsNullOrEmpty(it.use.throwAbility) ? null : db.Ability(it.use.throwAbility);
                    if (ta != null) foreach (var x in ta.effects) Src(x.status, GThrow, it.name);
                }
                if (it.rune != null) foreach (var x in it.rune.onHit) Src(x.status, GRune, it.name);
            }
            foreach (var ab in db.abilities.Values)
            {
                if (!playerAb.Contains(ab.id)) continue;
                foreach (var x in ab.effects) Src(x.status, GAbility, ab.name);
                foreach (var x in ab.selfEffects) Src(x.status, GAbility, ab.name);
                foreach (var x in ab.sneakEffects) Src(x.status, GAbility, ab.name);
            }
            foreach (var t in Traps.Values) Src(t.status, GTrap, t.name);
            foreach (var p in db.plants.Values) Src(p.dangerStatus, GPlant, p.name);
            // źródła zapisane w kodzie, nie w danych
            foreach (var g in db.gods.Values)
                if (!g.forbidden && !string.IsNullOrEmpty(g.blessing)) Src(g.blessing, GOther, "modlitwa przy ołtarzu " + db.GodGen(g.id) + " i błogosławieństwo jego kapłana");
            Src("stealth", GOther, "klawisz X (poza walką)");
            Src("blade_dance", GOther, "talent Taniec ostrzy (po uniku ciosu, strzału albo pocisku czaru)");
            Src("weakened", GOther, "powrót z Ostatniej Podróży");
            Src("wrist_injury", GOther, "nieudana pomoc przy zabezpieczaniu ładunku podczas sztormu");
            Src("confused", GOther, "picie alkoholu po pijanemu");
            Src("pack_call", GOther, "wierny wilk-towarzysz (Zew stada)");
            Src("bear_roar", GOther, "ryk niedźwiedzia-towarzysza");
            Src("hallucination", GOther, "zeskrobywanie świecącego nalotu z olbrzymiego grzyba");
            Src("spores", GOther, "zeskrobywanie świecącego nalotu z olbrzymiego grzyba");

            var pl = PolishCompare;
            Comparison<string> cmp = (a, b) => pl.Compare(a, b, System.Globalization.CompareOptions.IgnoreCase);
            foreach (var en in codexCache.Values)
            {
                foreach (var g in en.sources) if (g.Key != GOther) g.Value.Sort(cmp);
                en.cures.Sort(cmp); en.weakens.Sort(cmp);
                string[] order = { GItems, GCoat, GThrow, GWeapon, GRune, GAbility, GTrap, GPlant, GOther };
                en.sources.Sort((a, b) => Array.IndexOf(order, a.Key).CompareTo(Array.IndexOf(order, b.Key)));
            }
        }

        /// <summary>Nazwy widocznych w spisie stanów, które dają dodatnią wartość modyfikatora (np. resist_fire).</summary>
        List<string> StatusesWithMod(string mod)
        {
            var res = new List<string>();
            foreach (var s in db.statuses.Values)
                if (s.good && StatusInCodex(s.id) && s.mods.TryGetValue(mod, out var v) && v > 0 && !res.Contains(s.name)) res.Add(s.name);
            res.Sort((a, b) => PolishCompare.Compare(a, b, System.Globalization.CompareOptions.IgnoreCase));
            return res;
        }

        string AbilityName(string id) => db.Ability(id)?.name ?? id;

        /// <summary>Zasady działania stanu, których nie widać w samych liczbach: odporności, Siła Woli, sumowanie, podróż.</summary>
        public List<string> StatusRules(StatusDef sd)
        {
            var r = new List<string>();
            string id = sd.id;
            if (sd.dot > 0 || sd.hot > 0)
                r.Add(sd.stack ? "Kolejne dawki sumują się – każda dodaje stopień mocy (najwyżej 10)." : "Kolejna dawka nie sumuje się – najwyżej przedłuża czas działania.");
            else if (sd.stack || sd.scaleModsWithPower) r.Add("Silniejsza dawka (wyższy stopień mocy) działa mocniej.");
            if (id == "bear_roar") r.Add("Zaufany niedźwiedź: −5 celności, wierny: −10 celności.");
            string resist = id == "poison" ? "poison" : id == "burning" ? "fire" : id == "frozen" ? "ice" : null;
            if (resist != null)
            {
                var helps = StatusesWithMod("resist_" + resist);
                string acc = resist == "poison" ? "truciznę" : resist == "fire" ? "ogień" : "lód";
                r.Add("Odporność na " + acc + " daje szansę, że stan w ogóle się nie przyjmie" + (helps.Count > 0 ? " – pomagają m.in.: " + string.Join(", ", helps) : "") + " (także pancerz, runy i talenty).");
            }
            if (id == "paralyze") r.Add("Odporność na truciznę osłabia Jad Hasai na ostrzu.");
            if (id == "drown") r.Add("Płuca głębin (Mikstura Głębin) chronią przed nim całkowicie.");
            if (sd.stun && !sd.good)
            {
                var helps = StatusesWithMod("stun_resist");
                float my = stats != null ? stats.Mod("stun_resist") : 0f;
                r.Add("Odporność na ogłuszenie daje szansę, by go uniknąć" + (helps.Count > 0 ? " – dają ją m.in.: " + string.Join(", ", helps) + ", talenty " + AbilityName("iron_will") + " i " + AbilityName("devotion") : "") + "." + (my > 0 ? " U ciebie: " + (int)Math.Round(my * 100) + "%." : ""));
            }
            if (!sd.good && (sd.fear || id == "confused" || id == "hallucination" || id == "sleep"))
            {
                int mind = stats != null && state != null ? (int)Math.Round(MindResist() * 100) : 0;
                r.Add("Siła Woli daje szansę, by się oprzeć: 5% za każdy punkt powyżej 5, najwyżej 40%." + (stats != null ? " U ciebie: " + mind + "%." : ""));
            }
            if (sd.fear && state != null && (state.pc.abilities.Contains("relentless") || db.professions.TryGetValue(state.pc.profession ?? "", out var pf) && pf.talents.Contains("relentless"))) r.Add("Nie działa na ciebie przy talencie " + AbilityName("relentless") + ", gdy masz mniej niż 30% zdrowia.");
            if (!sd.good && (sd.stun || sd.root || id == "sleep"))
                r.Add("Bezbronnego łatwiej trafić: +30 do szansy trafienia. Bossowie często się opierają.");
            if (sd.root) r.Add("Nadal można walczyć, czarować i czekać – nie da się tylko zrobić kroku.");
            if (id == "poison" || id == "bleed") r.Add("Talent " + AbilityName("herbal_lore") + " skraca go o 30%.");
            if (id.StartsWith("coat_")) r.Add("Działa przy trafieniach w zwarciu, dopóki nie minie.");
            // podróż po mapie świata
            bool blessing = false; foreach (var g in db.gods.Values) if (g.blessing == id) blessing = true;
            if (sd.travel == "elapse") r.Add("W podróży po mapie świata czas działania płynie dalej.");
            else if (sd.travel == "keep" || blessing) r.Add("Przetrwa podróż po mapie świata – w drodze czas działania nie ubywa.");
            else if (id != "stealth") r.Add("Nie przetrwa dnia drogi po mapie świata.");
            return r;
        }
    }
}
