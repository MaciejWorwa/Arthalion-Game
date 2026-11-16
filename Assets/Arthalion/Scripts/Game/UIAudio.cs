// Arthalion RPG - wybór muzyki i tła do sytuacji oraz dźwięki wynikające ze zmian stanu gry (monety, łupy, zadania…).
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        float combatHold;
        int sndGold = -1, sndItems = -1, sndLog = -1;
        Panel sndPanel;

        static readonly string[] MusTravel = { "travel", "travel_road", "travel_far" };
        static readonly string[] MusCombat = { "combat", "combat_2", "combat_3" };
        static readonly string[] MusDungeon = { "dungeon", "dungeon_deep", "dungeon_crypt" };

        /// <summary>Utwór z charakterem królestwa – w jego osadach gra częściej.</summary>
        static string KingdomTheme(string kingdom)
        {
            switch (kingdom)
            {
                case "galithia": return "village_dwarf";
                case "antryian": return "village_desert";
                case "mardania": return "village_elf";
                default: return "village_folk";
            }
        }

        static string[] WildPool(string biome)
        {
            if (biome.Contains("mountain") || biome.Contains("tundra") || biome.Contains("ice") || biome.Contains("pass") || biome.Contains("highland") || biome.Contains("glacier")) return new[] { "wild_cold", "wild" };
            if (biome.Contains("desert") || biome.Contains("savanna") || biome.Contains("steppe") || biome.Contains("bone") || biome.Contains("volcan")) return new[] { "wild_desert", "wild" };
            if (biome.Contains("swamp") || biome.Contains("marsh") || biome.Contains("corrupt") || biome.Contains("heath") || biome.Contains("ash")) return new[] { "wild_dark", "wild" };
            return new[] { "wild", "wild_meadow" };
        }

        static int PlaceHash(string s)
        {
            int h = 17;
            if (s != null) foreach (char c in s) h = h * 31 + c;
            return h & 0x7fffffff;
        }

        void UpdateAudioContext(float dt)
        {
            string mus = "menu", amb = null;
            string key = "menu"; string[] pool = null; int prefer = 0; bool rests = false;
            if (screen == Screen2.Game && game?.state != null)
            {
                bool night = Calendar.Daylight(game.state.time) < 0.25f;
                if (game.state.mode == "world") { mus = "travel"; amb = night ? "amb_night" : "amb_wind"; key = "travel"; pool = MusTravel; prefer = -1; rests = true; }
                else if (game.level != null)
                {
                    var lv = game.level;
                    if (game.InCombat) combatHold = 6f; else combatHold = Mathf.Max(0, combatHold - dt);
                    string biome = lv.biome ?? "";
                    string loc = game.state.location;
                    var ld = db.Location(loc);
                    if (lv.isDeathRealm) { mus = "death"; amb = "amb_wind"; }
                    else if (combatHold > 0)
                    {
                        bool boss = false;
                        foreach (var a in lv.actors) if (a is MonsterActor bm && !bm.dead && bm.aware && bm.def.tags.Contains("boss") && P2.Cheb(bm.Pos, game.player.Pos) <= 12) { boss = true; break; }
                        mus = "combat"; amb = lv.dark ? "amb_dungeon" : null;
                        key = boss ? "combat_boss" : "combat"; pool = boss ? new[] { "combat_boss" } : MusCombat; prefer = -1;
                    }
                    else if (lv.dark)
                    {
                        mus = "dungeon"; amb = "amb_dungeon";
                        key = "dungeon@" + loc; pool = MusDungeon; rests = true;
                        prefer = ld?.dungeon?.theme == "crypt" ? 2 : PlaceHash(loc) % 2;
                    }
                    else if (lv.settlement)
                    {
                        bool city = ld != null && (ld.type == "city" || ld.type == "capital");
                        mus = city ? "city" : "village";
                        amb = night ? "amb_night" : (ld != null && (ld.port || ld.type == "port") ? "amb_sea" : "amb_town");
                        string theme = KingdomTheme(ld?.kingdom);
                        // utwór z charakterem królestwa dwa razy w puli – w jego osadach gra najczęściej
                        pool = city ? new[] { theme, "city", "city_court", "city_market" } : new[] { theme, theme, "village", "village_calm" };
                        key = "settle@" + loc; prefer = PlaceHash(loc); rests = true;
                    }
                    else
                    {
                        mus = "wild";
                        pool = WildPool(biome); key = "wild@" + loc; prefer = PlaceHash(loc); rests = true;
                        bool windy = biome.Contains("mountain") || biome.Contains("tundra") || biome.Contains("ice") || biome.Contains("pass") || biome.Contains("highland") || biome.Contains("desert");
                        amb = windy ? "amb_wind" : night ? "amb_night" : biome.Contains("coast") ? "amb_sea" : "amb_day";
                    }
                }
                if (panel == Panel.Death) mus = "death";
                if (mus == "death") { key = "death"; pool = new[] { "death" }; prefer = 0; rests = false; }
            }
            if (pool == null) { key = mus; pool = new[] { mus }; prefer = 0; }
            audioManager.SetMusicPool(key, pool, prefer, rests);
            audioManager.SetAmbience(amb);
            // otwarcie/zamknięcie okna
            if (panel != sndPanel)
            {
                if (screen == Screen2.Game && panel != Panel.Dialogue && panel != Panel.Death && panel != Panel.TravelEvent)
                {
                    if (panel == Panel.Altar || panel == Panel.KainerAltar) audioManager.Play("pray", 0.7f);
                    else if (panel == Panel.Book || panel == Panel.LearnFragment) audioManager.Play("page", 0.8f);
                    else audioManager.Play("ui_open", 0.45f, 0.04f);
                }
                sndPanel = panel;
            }
        }

        /// <summary>Dźwięki ze zmian stanu: złoto, nowe przedmioty, ważne komunikaty w dzienniku.</summary>
        void SoundsFromState()
        {
            if (audioManager == null || game?.state == null) return;
            var c = game.state.pc;
            int items = 0; foreach (var s in c.inventory) items += s.count;
            if (sndGold >= 0 && c.gold > sndGold) audioManager.Play("coins", 0.7f);
            else if (sndItems >= 0 && items > sndItems) audioManager.Play("pickup", 0.6f);
            sndGold = c.gold; sndItems = items;
            if (sndLog < 0 || sndLog > game.log.Count) sndLog = game.log.Count;
            for (int i = sndLog; i < game.log.Count; i++)
            {
                var m = game.log[i]; var t = m.text ?? "";
                if (m.type == MsgType.Quest) audioManager.Play("quest", 0.7f, 0.02f, 0.5f);
                else if (t.StartsWith("Wpadasz w pułapkę")) audioManager.Play("trap", 0.9f);
                else if (t.StartsWith("Zjadasz") || t.StartsWith("Jesz")) audioManager.Play("eat", 0.7f);
                else if (t.StartsWith("Wytwarzasz") || t.StartsWith("Wykuwasz") || t.StartsWith("Kujesz")) audioManager.Play(craftStation == "alchemy" ? "brew" : "craft", 0.8f);
                else if (t.StartsWith("Udało ci się otworzyć zamek")) audioManager.Play("unlock", 0.8f);
                else if (t.StartsWith("Modlisz")) audioManager.Play("pray", 0.6f, 0.02f, 1f);
            }
            sndLog = game.log.Count;
        }

        /// <summary>Dźwięk użycia przedmiotu (jedzenie, napój, księga…).</summary>
        public void UseSound(ItemDef d)
        {
            if (audioManager == null || d == null) return;
            if (d.tags.Contains("drink")) audioManager.Play("drink", 0.7f);
            else if (d.type == "food") audioManager.Play("eat", 0.7f);
            else if (d.type == "book") audioManager.Play("page", 0.8f);
            else if (d.type == "consumable" && d.use != null && string.IsNullOrEmpty(d.use.throwAbility)) audioManager.Play("drink", 0.7f);
            else if (!string.IsNullOrEmpty(d.slot)) audioManager.Play("pickup", 0.5f);
        }
    }
}
