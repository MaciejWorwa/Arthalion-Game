// Arthalion RPG - smaczki otoczenia: manekin treningowy do okładania (niezniszczalny), woda z fontanny, rzeki i jeziora
// (jak ze studni), ogrzanie się przy koksowniku, gotowanie przy palenisku, posiedzenie na ławie, drzemka w sianie
// i krótkie opisy pomników, nagrobków czy stojaków. Bez nowych mechanik – tylko to, co gra już ma.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    /// <summary>Działanie dostępne przy elemencie otoczenia (menu PPM).</summary>
    public class FeatureAction
    {
        public string id, label, tip, blocker;
        public bool danger;
        public bool exhausted;   // chwilowo wyczerpane (np. zeskrobany nalot) – Alt nie podpisuje takiego miejsca
    }

    public partial class Game
    {
        public const string TrainingDummy = "training_dummy";
        public const int BrazierWarmTurns = 120;

        static readonly HashSet<string> SitFeatures = new HashSet<string> { "bench", "chair" };
        static readonly HashSet<string> WarmFeatures = new HashSet<string> { "brazier", "hearth" };

        /// <summary>Krótkie opisy pokazywane po kliknięciu (kilka wariantów – losowany jeden).</summary>
        static readonly Dictionary<string, string[]> FeatureLore = new Dictionary<string, string[]>
        {
            ["statue"] = new[] { "Kamienna postać patrzy ponad dachy. U jej stóp ktoś zostawił kilka polnych kwiatów.", "Pomnik dawnego bohatera – gołębie nie okazują mu należnego szacunku.", "Napis na cokole dawno wytarły deszcze i dłonie przechodniów." },
            ["lanar_statue"] = new[] { "Posąg Lanara. Kamień wygładzony przez wieki, a wciąż wydaje się, że trzecie oko na czole śledzi każdy twój ruch.", "Lanarski posąg – rysy tak obce, że trudno uwierzyć, iż ktoś kiedyś tak wyglądał." },
            ["weathered_statue"] = new[] { "Zwietrzały posąg. Twarz dawno się starła – nie sposób zgadnąć, kogo przedstawiał.",
                "Kamienna postać z ręką urwaną w łokciu. Z napisu na cokole zostało kilka liter, reszta odpadła razem z kamieniem." },
            // opisy zależne od miejsca: „posąg@lokacja” ma pierwszeństwo przed ogólnym
            ["weathered_statue@veymark"] = new[] { "Stary posąg zniesiony do piwnic, kiedy na górze zabrakło dla niego miejsca. Z napisu na cokole da się odczytać tylko „…mark”.",
                "Kamienna figura w zbroi strażnika mostu. Wilgoć ciągnąca od cysterny wyżarła jej twarz i palce." },
            ["weathered_statue@bastion_sepow"] = new[] { "Elficki posąg z czasów, gdy Bastion nosił jeszcze inną nazwę. Gobliny odrąbały mu twarz i wymalowały na piersi sępa.",
                "Smukła kamienna postać z łukiem – elficka robota. Ktoś wydłubał jej oczy i zawiesił na ramieniu sznur z kośćmi." },
            ["menhir"] = new[] { "Prastary kamień porośnięty porostami. Wyryte znaki dawno zatarł wiatr.", "Menhir jest chłodny nawet w słońcu. Ktoś przewiązał go wstążką na szczęście." },
            ["dragon_skull"] = new[] { "Czaszka smoka. W oczodole zmieściłby się dorosły człowiek." },
            ["gravestone"] = new[] { "Zatarte imię i data. Przystajesz na chwilę w ciszy.", "Ktoś niedawno zapalił tu świeczkę – knot jeszcze ciepły.", "Mech zarósł litery. Kimkolwiek był, ktoś o nim pamiętał, skoro postawił kamień." },
            ["weapon_rack"] = new[] { "Drewniane miecze i tępe włócznie do ćwiczeń – w prawdziwej walce na nic.", "Ćwiczebna broń, wyślizgana od rąk rekrutów." },
            ["trough"] = new[] { "Woda w korycie jest dla koni – mętna i pełna siana. Lepiej jej nie pić.", "Koryto z wodą dla koni. Pływa w nim kilka źdźbeł i jeden bardzo zadowolony żuk." },
            ["throne"] = new[] { "Tron nie jest dla ciebie. Lepiej nie kusić losu – ani straży." },
            ["haystack"] = new[] { "Stóg pachnie latem. Kusi, żeby się w nim zdrzemnąć." },
            [GiantMushroom] = new[] { "Grzyb wyższy od człowieka. Spod kapelusza sączy się blady fiolet – podobno takie olbrzymy porastają cały Grzybowy Las na dalekim Południu.",
                "Trzon jest chłodny i wilgotny jak kamień w piwnicy. Zielarze mówią, żeby nie wdychać pyłu spod kapelusza – i nie pytać, kto go tu zasiał.",
                "Blaszki pod kapeluszem świecą jak żarzący się popiół, tylko na fioletowo. Wokół krążą ćmy, jak przy latarni." },
        };

        static readonly string[] DummyLines =
        {
            "Okładasz manekin – słoma sypie się na ziemię.", "Cios w manekin. Słomiany przeciwnik przyjmuje go bez słowa skargi.",
            "Manekin chwieje się i wraca na miejsce – jak zawsze.", "Trafiasz w sam środek namalowanego krzyża.",
            "Manekin zbiera kolejne razy. Nikt jeszcze go nie pokonał.",
        };

        bool HasFeature(P2 p, out string id)
        {
            id = null;
            if (level == null || !level.map.HasF(p.x, p.y)) return false;
            id = level.map.FId(p.x, p.y);
            return id != null;
        }

        public bool IsDummyAt(P2 p) => HasFeature(p, out var f) && f == TrainingDummy;

        // ------------------------------------------------------------------ manekin
        /// <summary>Cios w manekin treningowy: wypad, liczba obrażeń nad manekinem (z bronią w ręku i Siłą), dźwięk – manekin się nie niszczy,
        /// broń się nie tępi, umiejętności nie rosną (to tylko zabawa). Zajmuje turę i przerywa skradanie.</summary>
        public bool StrikeDummy(P2 p)
        {
            if (!PlayerCanAct || !IsDummyAt(p) || P2.Cheb(p, player.Pos) > 1) return false;
            if (p.x != player.x) player.flipX = p.x < player.x;
            var ws = stats.WeaponStats;
            int min = ws.min, max = ws.max; float mult = stats.MeleeMult;
            if (stats.RangedWeapon) { min = 1; max = 3; mult = 1f; }   // łukiem czy kuszą tylko się szturcha
            int dmg = Math.Max(1, (int)Math.Round(rng.Range(min, max) * mult));
            bool crit = !stats.RangedWeapon && rng.Chance(stats.Crit / 100.0);
            if (crit) dmg = (int)Math.Round(dmg * 1.5f);
            Fx("attack", player.Pos, p);
            Fx("dmg", p, p, dmg.ToString(), crit ? "#ffd060" : "#ffffff");
            string line = stats.RangedWeapon ? "Szturchasz manekin " + (ws.cls == "crossbow" ? "kolbą kuszy" : ws.cls == "bow" ? "łęczyskiem" : "kolbą") + " – szkoda strzał na słomę."
                        : crit ? "Celny cios! Manekin aż się obraca – gdyby był żywy, już by nie wstał." : DummyLines[rng.Next(DummyLines.Length)];
            Msg(line + " (" + dmg + ")", MsgType.Info);
            BreakStealth();
            EndPlayerAction(100);
            return true;
        }

        // ------------------------------------------------------------------ woda: fontanna, rzeka, jezioro
        /// <summary>0 – brak wody, 1 – zdatna do picia, 2 – morska (słona), 3 – bagienna lub martwa.</summary>
        public int WaterKindAt(P2 p)
        {
            if (level == null || !level.map.In(p) || level.isDeathRealm) return 0;
            if (HasFeature(p, out var f) && f == "garden_fountain") return 1;
            if (level.map.HasF(p.x, p.y)) return 0;
            var g = level.map.G(p.x, p.y);
            if (!g.water) return 0;
            if (g.id == "swamp_water" || g.id == "black_water") return 3;
            return level.biome == "coast" ? 2 : 1;
        }

        /// <summary>„ z fontanny”, „ z podziemnego źródła” albo nic (rzeka, staw, jezioro).</summary>
        string WaterFrom(P2 p) => HasFeature(p, out var f) && f == "garden_fountain" ? " z fontanny" : level.depth > 0 ? " z podziemnego źródła" : "";

        public string WaterDrinkBlocker(P2 p)
        {
            int k = WaterKindAt(p);
            if (k == 2) return "Morska woda jest słona – nie ugasi pragnienia.";
            if (k == 3) return "Ta woda cuchnie mułem i zgnilizną – lepiej jej nie pić.";
            if (k == 0) return "Tu nie ma wody.";
            return WellDrinkBlocker();
        }

        /// <summary>Płynąca albo stojąca woda nie wyczerpuje się jak studnia – wystarczy pusta fiolka.</summary>
        public string WaterFillBlocker(P2 p)
        {
            int k = WaterKindAt(p);
            if (k == 2) return "Morska woda jest słona – do mikstur się nie nada.";
            if (k == 3) return "Ta woda cuchnie mułem – do mikstur się nie nada.";
            if (k == 0) return "Tu nie ma wody.";
            if (CountItem(EmptyVial) <= 0) return "Potrzebujesz pustej fiolki (kupisz ją u alchemika lub kupca, zostaje też po wypitej miksturze).";
            return null;
        }

        public void DrinkWater(P2 p)
        {
            if (!PlayerCanAct || P2.Cheb(p, player.Pos) > 1) return;
            string why = WaterDrinkBlocker(p);
            if (why != null) { Msg(why, MsgType.Info); return; }
            string from = WaterFrom(p);
            DrinkFresh(from.Length > 0 ? "Pijesz chłodną wodę" + from + " – orzeźwia" : "Nabierasz wody w dłonie i pijesz – orzeźwia");
        }

        public void FillWater(P2 p)
        {
            if (!PlayerCanAct || P2.Cheb(p, player.Pos) > 1) return;
            string why = WaterFillBlocker(p);
            if (why != null) { Msg(why, MsgType.Info); return; }
            int n = Math.Min(WellFillMax, CountItem(EmptyVial));
            RemoveItem(EmptyVial, n);
            AddItem("water", n, false);
            Msg("Napełniasz " + (n == 1 ? "pustą fiolkę" : n + " puste fiolki") + " wodą" + WaterFrom(p) + " (Woda ×" + n + ").", MsgType.Loot);
            EndPlayerAction(150);
        }

        // ------------------------------------------------------------------ działania przy elementach otoczenia
        /// <summary>Wiadro przy studni działa jak sama studnia.</summary>
        MapObject WellNear(P2 p)
        {
            if (level == null) return null;
            MapObject best = null;
            foreach (var o in level.objects) if (o.kind == "well" && P2.Cheb(o.Pos(), p) <= 2 && (best == null || P2.Cheb(o.Pos(), p) < P2.Cheb(best.Pos(), p))) best = o;
            return best;
        }

        /// <summary>Działania dostępne przy polu (menu PPM). Pusta lista – nic szczególnego.</summary>
        public List<FeatureAction> FeatureActions(P2 p)
        {
            var res = new List<FeatureAction>();
            if (level == null || !level.map.In(p) || level.isDeathRealm) return res;
            HasFeature(p, out var f);
            if (f == TrainingDummy) res.Add(new FeatureAction { id = "strike", label = "Atakuj", tip = "<b>Manekin treningowy</b>\nWypróbuj cios – manekin wytrzyma wszystko. Broń się nie tępi.\nSkrót: kliknięcie albo wejście w manekin." });
            if (WaterKindAt(p) != 0)
            {
                string wd = WaterDrinkBlocker(p), wf = WaterFillBlocker(p);
                int vials = CountItem(EmptyVial);
                res.Add(new FeatureAction { id = "drink", label = "Napij się", blocker = wd, tip = wd ?? "<b>Napij się</b>\nWypoczęcie +" + WellDrinkRest + ", Sytość +" + WellDrinkFood + " – jak ze studni.\nPotem przez " + Dur(WellDrinkCooldown) + " nie będzie ci się chciało pić." });
                res.Add(new FeatureAction { id = "fill", label = "Nabierz wody" + (vials > 0 && wf == null ? " (" + Math.Min(vials, WellFillMax) + " fiol.)" : ""), blocker = wf, tip = wf ?? "<b>Nabierz wody</b>\nNapełniasz wodą do " + WellFillMax + " pustych fiolek naraz (masz " + vials + "). Ta woda się nie wyczerpuje." });
            }
            if (f == "well_bucket" && WellNear(p) != null)
            {
                var w = WellNear(p);
                string wd = WellDrinkBlocker(), wf = WellFillBlocker(w);
                res.Add(new FeatureAction { id = "well_drink", label = "Napij się", blocker = wd, tip = wd ?? "<b>Napij się</b>\nWypoczęcie +" + WellDrinkRest + ", Sytość +" + WellDrinkFood + "." });
                res.Add(new FeatureAction { id = "well_fill", label = "Nabierz wody", blocker = wf, tip = wf ?? "<b>Nabierz wody</b>\nDo " + WellFillMax + " pustych fiolek naraz." });
            }
            if (f == "hearth") res.Add(new FeatureAction { id = "cook", label = "Gotuj przy palenisku", tip = "Otwiera gotowanie (Rzemiosło)." });
            if (f != null && WarmFeatures.Contains(f)) res.Add(new FeatureAction { id = "warm", label = "Ogrzej się", tip = "<b>Ogrzej się</b>\nRozgrzanie na ok. " + Dur(BrazierWarmTurns * db.config.secondsPerTurn / 60) + " – odporność na mróz." });
            if (f != null && SitFeatures.Contains(f)) res.Add(new FeatureAction { id = "sit", label = "Usiądź i odpocznij", tip = "Otwiera okno odpoczynku – czekanie albo sen." });
            if (f == "haystack") res.Add(new FeatureAction { id = "nap", label = "Zdrzemnij się w sianie", tip = "Otwiera okno odpoczynku – czekanie albo sen." });
            if (f == GiantMushroom) res.Add(MushroomScrapeAction(p));
            if (f != null && FeatureLore.ContainsKey(f) && f != "haystack") res.Add(new FeatureAction { id = "look", label = "Przyjrzyj się", tip = null });
            return res;
        }

        /// <summary>Wykonuje działanie przy polu (gracz stoi obok albo na nim). false – nic się nie stało.</summary>
        public bool DoFeatureAction(P2 p, string id)
        {
            if (!PlayerCanAct || P2.Cheb(p, player.Pos) > 1) return false;
            HasFeature(p, out var f);
            switch (id)
            {
                case "strike": return StrikeDummy(p);
                case "drink": DrinkWater(p); return true;
                case "fill": FillWater(p); return true;
                case "well_drink": { var w = WellNear(p); if (w == null) return false; DrinkFromWell(w); return true; }
                case "well_fill": { var w = WellNear(p); if (w == null) return false; FillAtWell(w); return true; }
                case "cook": OnOpenScreen?.Invoke("cooking"); return true;
                case "warm":
                    AddStatus(player, "warmth", BrazierWarmTurns);
                    Msg(f == "hearth" ? "Wyciągasz dłonie do paleniska – ciepło rozchodzi się po całym ciele." : "Grzejesz dłonie nad koksownikiem. Od razu lepiej.", MsgType.Info);
                    EndPlayerAction(100);
                    return true;
                case "sit":
                    Msg(f == "chair" ? "Siadasz na chwilę na krześle." : "Siadasz na ławie i rozprostowujesz nogi.", MsgType.Info);
                    OnOpenScreen?.Invoke("rest"); return true;
                case "nap":
                    Msg("Moszczysz sobie legowisko w sianie.", MsgType.Info);
                    OnOpenScreen?.Invoke("rest"); return true;
                case "scrape": return ScrapeMushroom(p);
                case "look":
                    if (f == null || (!FeatureLore.TryGetValue(f + "@" + state.location, out var lines) && !FeatureLore.TryGetValue(f, out lines))) return false;
                    Msg(lines[rng.Next(lines.Length)], MsgType.Lore);
                    return true;
            }
            return false;
        }

        /// <summary>Domyślne działanie po kliknięciu elementu otoczenia, na który nie da się wejść (manekin – cios, fontanna – picie,
        /// palenisko – gotowanie, koksownik – ogrzanie, pomnik – opis). null – kliknięcie zostaje zwykłym marszem.</summary>
        public string FeatureClickAction(P2 p)
        {
            if (level == null || !HasFeature(p, out var f) || level.map.F(p.x, p.y).walk) return null;
            if (f == TrainingDummy) return "strike";
            if (f == "garden_fountain") return "drink";
            if (f == "well_bucket" && WellNear(p) != null) return "well_drink";
            if (f == "hearth") return "cook";
            if (f == "brazier") return "warm";
            if (f == GiantMushroom && !MushroomScraped(p)) return "scrape";
            if (FeatureLore.ContainsKey(f)) return "look";
            return null;
        }

        /// <summary>E bez obiektów i rozmówców obok: fontanna, wiadro, palenisko, koksownik albo opis pomnika (bez manekina – E to nie atak).</summary>
        bool InteractNearbyFeature()
        {
            foreach (var d in P2.Dirs8)
            {
                var p = new P2(player.x + d.x, player.y + d.y);
                string a = FeatureClickAction(p);
                if (a == null || a == "strike") continue;
                return DoFeatureAction(p, a);
            }
            return false;
        }
    }
}
