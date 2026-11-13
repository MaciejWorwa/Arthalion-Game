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

        void UpdateAudioContext(float dt)
        {
            string mus = "menu", amb = null;
            if (screen == Screen2.Game && game?.state != null)
            {
                bool night = Calendar.Daylight(game.state.time) < 0.25f;
                if (game.state.mode == "world") { mus = "travel"; amb = night ? "amb_night" : "amb_wind"; }
                else if (game.level != null)
                {
                    var lv = game.level;
                    if (game.InCombat) combatHold = 6f; else combatHold = Mathf.Max(0, combatHold - dt);
                    string biome = lv.biome ?? "";
                    if (lv.isDeathRealm) { mus = "death"; amb = "amb_wind"; }
                    else if (combatHold > 0) { mus = "combat"; amb = lv.dark ? "amb_dungeon" : null; }
                    else if (lv.dark || lv.depth > 0) { mus = "dungeon"; amb = "amb_dungeon"; }
                    else if (lv.settlement)
                    {
                        var ld = db.Location(game.state.location);
                        mus = ld != null && (ld.type == "city" || ld.type == "capital") ? "city" : "village";
                        amb = night ? "amb_night" : (ld != null && (ld.port || ld.type == "port") ? "amb_sea" : "amb_town");
                    }
                    else
                    {
                        mus = "wild";
                        bool windy = biome.Contains("mountain") || biome.Contains("tundra") || biome.Contains("ice") || biome.Contains("pass") || biome.Contains("highland") || biome.Contains("desert");
                        amb = windy ? "amb_wind" : night ? "amb_night" : biome.Contains("coast") ? "amb_sea" : "amb_day";
                    }
                }
                if (panel == Panel.Death) mus = "death";
            }
            audio.SetMusic(mus);
            audio.SetAmbience(amb);
            // otwarcie/zamknięcie okna
            if (panel != sndPanel)
            {
                if (screen == Screen2.Game && panel != Panel.Dialogue && panel != Panel.Death && panel != Panel.TravelEvent)
                {
                    if (panel == Panel.Altar || panel == Panel.KainerAltar) audio.Play("pray", 0.7f);
                    else if (panel == Panel.Book || panel == Panel.LearnFragment) audio.Play("page", 0.8f);
                    else audio.Play("ui_open", 0.45f, 0.04f);
                }
                sndPanel = panel;
            }
        }

        /// <summary>Dźwięki ze zmian stanu: złoto, nowe przedmioty, ważne komunikaty w dzienniku.</summary>
        void SoundsFromState()
        {
            if (audio == null || game?.state == null) return;
            var c = game.state.pc;
            int items = 0; foreach (var s in c.inventory) items += s.count;
            if (sndGold >= 0 && c.gold > sndGold) audio.Play("coins", 0.7f);
            else if (sndItems >= 0 && items > sndItems) audio.Play("pickup", 0.6f);
            sndGold = c.gold; sndItems = items;
            if (sndLog < 0 || sndLog > game.log.Count) sndLog = game.log.Count;
            for (int i = sndLog; i < game.log.Count; i++)
            {
                var m = game.log[i]; var t = m.text ?? "";
                if (m.type == MsgType.Quest) audio.Play("quest", 0.7f, 0.02f, 0.5f);
                else if (t.StartsWith("Wpadasz w pułapkę")) audio.Play("trap", 0.9f);
                else if (t.StartsWith("Zjadasz") || t.StartsWith("Jesz")) audio.Play("eat", 0.7f);
                else if (t.StartsWith("Wytwarzasz") || t.StartsWith("Wykuwasz") || t.StartsWith("Kujesz")) audio.Play(craftStation == "alchemy" ? "brew" : "craft", 0.8f);
                else if (t.StartsWith("Udało ci się otworzyć zamek")) audio.Play("unlock", 0.8f);
                else if (t.StartsWith("Modlisz")) audio.Play("pray", 0.6f, 0.02f, 1f);
            }
            sndLog = game.log.Count;
        }

        /// <summary>Dźwięk użycia przedmiotu (jedzenie, napój, księga…).</summary>
        public void UseSound(ItemDef d)
        {
            if (audio == null || d == null) return;
            if (d.tags.Contains("drink")) audio.Play("drink", 0.7f);
            else if (d.type == "food") audio.Play("eat", 0.7f);
            else if (d.type == "book") audio.Play("page", 0.8f);
            else if (d.type == "consumable" && d.use != null && string.IsNullOrEmpty(d.use.throwAbility)) audio.Play("drink", 0.7f);
            else if (!string.IsNullOrEmpty(d.slot)) audio.Play("pickup", 0.5f);
        }
    }
}
