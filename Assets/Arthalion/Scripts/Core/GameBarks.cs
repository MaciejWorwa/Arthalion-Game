// Arthalion RPG - krótkie kwestie mieszkańców wypowiadane „w przelocie” (dymki nad głową).
// Teksty: texts.json, klucze bark_<rola>_N, bark_night_N, bark_morning_N, bark_evening_N, bark_season_<bóg>_N,
// bark_rain…, oraz reakcje na gracza: bark_race_<rasa>_N, bark_prof_<profesja>_N, bark_heretic_N, bark_wanted_N,
// bark_hurt_N, bark_famous_N, bark_loc_<lokacja>_N, bark_npc_<id postaci>_N. Działają też warianty „A||B” i {g:on|ona}.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        readonly Dictionary<int, long> barkCooldown = new Dictionary<int, long>();
        long lastBarkTurn = -100;
        NpcActor barkNpc;
        readonly Dictionary<int, string> lastBarkByNpc = new Dictionary<int, string>();

        /// <summary>Wywoływane po każdej akcji gracza: czasem ktoś z widocznych mieszkańców coś powie.</summary>
        public void MaybeBark()
        {
            if (level == null || state == null || level.isEncounter || level.isDeathRealm || dialogue != null || player == null || player.dead) return;
            if (ArenaCrowdBark()) return;   // arena: w czasie walki krzyczą trybuny
            long turn = now / 100;
            if (turn - lastBarkTurn < 7) return;
            if (!rng.Chance(0.16)) return;
            var cands = new List<NpcActor>();
            foreach (var a in level.actors)
            {
                if (!(a is NpcActor n) || n.dead || n.hostile || n.role == "king" || n.role == "bandit") continue;
                if (!CanSee(n) || P2.Cheb(n.Pos, player.Pos) > 7 || P2.Cheb(n.Pos, player.Pos) < 1) continue;
                if (barkCooldown.TryGetValue(n.uid, out var t) && turn - t < 45) continue;
                cands.Add(n);
            }
            if (cands.Count == 0) return;
            var npc = rng.Pick(cands);
            string line = BarkLine(npc);
            if (string.IsNullOrEmpty(line)) return;
            lastBarkTurn = turn;
            barkCooldown[npc.uid] = turn;
            Fx("say", npc.Pos, npc.Pos, line, "#ffffff");
            Msg(npc.name + ": „" + line + "”", MsgType.Info);
        }

        void CollectTexts(List<string> into, string prefix, int max = 16)
        {
            for (int i = 1; i <= max; i++) if (db.texts.TryGetValue(prefix + i, out var t)) into.Add(t);
        }

        public string BarkLine(NpcActor npc)
        {
            var pc = state.pc;
            var react = new List<string>();
            var local = new List<string>();
            var lines = new List<string>();
            // reakcje na gracza – mają pierwszeństwo, bo mówią coś o nim
            if (pc.heresy >= 30) CollectTexts(react, "bark_heretic_");
            var loc = db.Location(state.location);
            if (loc != null && loc.kingdom != null && Regicide(loc.kingdom)) CollectTexts(react, "bark_regicide_");
            else if (loc != null && loc.kingdom != null && Var("wanted_" + loc.kingdom) > 0) CollectTexts(react, "bark_wanted_");
            if (pc.hp < stats.MaxHp * 0.4f) CollectTexts(react, "bark_hurt_");
            if (pc.level >= 8) CollectTexts(react, "bark_famous_");
            if (pc.kainerMarks > 0) CollectTexts(react, "bark_kainer_");
            if (rng.Chance(0.35)) CollectTexts(react, "bark_race_" + pc.race + "_");
            if (rng.Chance(0.35)) CollectTexts(react, "bark_prof_" + pc.profession + "_");
            if (!string.IsNullOrEmpty(npc.npcId)) CollectTexts(local, "bark_npc_" + npc.npcId + "_");
            // wieści po zadaniu dopiero od następnego dnia (stamp przy rozliczeniu) – w dniu rozmowy ludzie jeszcze się szykują
            if (loc?.id == "przylesie" && CheckCond("questdone:sq_torfun"))
                CollectTexts(local, Var("torfun_bypass") > 0 ? (CheckCond("since:torfun_done<1") ? "bark_local_torfun_prep_" : "bark_local_torfun_bypass_") : "bark_local_torfun_hunt_");
            else if (loc?.id == "granndil")
            {
                if (CheckCond("questdone:sq_zmijorosl"))
                    CollectTexts(local, CheckCond("since:zmij_done<1") ? "bark_local_granndil_prep_" : Var("zmij_trail_berries") > 0 ? "bark_local_granndil_bypass_" : "bark_local_granndil_safe_");
                else if (Var("tamir_first") > 0) CollectTexts(local, "bark_local_granndil_water_");
            }
            else if (loc?.id == "lipowy_gaj" || loc?.id == "walenhall")
            {
                int ending = Var("story_ending");
                if (ending > 0) CollectTexts(local, ending == 1 ? "bark_local_seal_" : ending == 2 ? "bark_local_keep_" : "bark_local_dark_");
            }
            if (npc.generic || string.IsNullOrEmpty(npc.npcId))
            {
                CollectTexts(lines, "bark_" + (npc.role ?? "villager") + "_");
                CollectTexts(lines, "bark_any_");
                int h = Calendar.Hour(state.time);
                if (Calendar.IsNight(state.time)) CollectTexts(lines, "bark_night_");
                else if (h < 10) CollectTexts(lines, "bark_morning_");
                else if (h >= 18) CollectTexts(lines, "bark_evening_");
                CollectTexts(lines, "bark_season_" + Calendar.SeasonGodId(state.time) + "_");
                if (loc != null) { if (local.Count == 0) CollectTexts(local, "bark_loc_" + loc.id + "_"); if (loc.kingdom != null) CollectTexts(lines, "bark_kingdom_" + loc.kingdom + "_"); }
                if (Calendar.FullMoon(state.time)) CollectTexts(lines, "bark_fullmoon_");
                var fest = CurrentFestival();
                if (fest != null) { CollectTexts(lines, "bark_festival_"); CollectTexts(lines, "bark_festival_" + fest.id + "_"); }
                if (FairHere) CollectTexts(local, "bark_fair_");
                if (Var("capital_done") > 0) CollectTexts(lines, "bark_story1_");
                if (loc?.id == "aethren")
                {
                    if (DragonDefeated("wild_blue_dragon")) CollectTexts(local, "bark_story_dragon_slain_");
                    else if (Var("dragon_peace") > 0) CollectTexts(local, "bark_story_dragon_peace_");
                }
            }
            // podsłuchana wieść-trop: mieszkańcy rozmawiają między sobą o tym, co się stało – ktoś bystry może z tego coś mieć
            if (rng.Chance(0.4) && npc.role != "guard")
            {
                var lead = PickLead(out var leadKey);
                if (lead != null)
                {
                    barkNpc = npc;
                    try { HearLead(leadKey, npc); return Substitute(lead); }
                    finally { barkNpc = null; }
                }
            }
            List<string> pool = local.Count > 0 && (lines.Count == 0 || rng.Chance(0.6)) ? local
                : react.Count > 0 && (lines.Count == 0 || rng.Chance(0.25)) ? react : lines;
            if (lastBarkByNpc.TryGetValue(npc.uid, out var previous)) pool.Remove(previous);
            if (pool.Count == 0) return null;
            barkNpc = npc;
            try
            {
                string raw = rng.Pick(pool);
                lastBarkByNpc[npc.uid] = raw;
                return Substitute(PickVariant(raw));
            }
            finally { barkNpc = null; }
        }

        /// <summary>„A||B||C” – losuje jeden z wariantów tekstu.</summary>
        public string PickVariant(string t)
        {
            if (string.IsNullOrEmpty(t) || t.IndexOf("||", StringComparison.Ordinal) < 0) return t;
            var parts = t.Split(new[] { "||" }, StringSplitOptions.None);
            return parts[rng.Next(parts.Length)].Trim();
        }
    }
}
