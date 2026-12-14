// Arthalion RPG - walka: trafienia, obrażenia, odporności, statusy, zdolności i zaklęcia, Piętno żywiołów, herezja.
using System;
using System.Collections.Generic;

namespace Arthalion
{
    public partial class Game
    {
        // -------------------------------------------------- wrogość
        public bool IsHostileToPlayer(Actor a)
        {
            if (a == player || a.dead) return false;
            if (a is MonsterActor m)
            {
                if (ArenaAttackBlocked(player, m)) return false;
                if (ChampionYielded(m) || (m.summoned && m.faction == Faction.Player)) return false;
                if (IsJondurCampMember(m)) return !JondurCampTruce;
                if (m.def.ai == "neutral" || m.def.ai == "critter" || m.def.ai == "passive") return m.provoked;
                if (KainerSpares(m) || VultureAppeased(m)) return false;
                return true;
            }
            if (a is NpcActor n) return n.hostile;
            return false;
        }

        public bool IsPotentiallyHostileToPlayer(Actor a, bool includeAmbush = true)
            => IsHostileToPlayer(a) || a is MonsterActor m && !(m.summoned && m.faction == Faction.Player) && !IsJondurCampMember(m) && !VultureAppeased(m)
                && (m.def.ai == "aggressive" || (includeAmbush && m.def.ai == "ambush"));

        public bool AreHostile(Actor a, Actor b)
        {
            if (a == b) return false;
            if (a == player) return IsHostileToPlayer(b);
            if (b == player) return IsHostileToPlayer(a);
            // towarzysz gracza: wrogowie gracza (także dzikie zwierzęta) są i jego wrogami
            if (a is MonsterActor ca && ca.companion) return IsHostileToPlayer(b);
            if (b is MonsterActor cb && cb.companion) return IsHostileToPlayer(a);
            bool aTown = a.faction == Faction.Town || (a is MonsterActor am && am.summoned);
            bool bTown = b.faction == Faction.Town || (b is MonsterActor bm && bm.summoned);
            if (a is NpcActor na && na.hostile) aTown = false;
            if (b is NpcActor nb && nb.hostile) bTown = false;
            // mieszkaniec wrogi tylko graczowi (straż po przestępstwie – frakcja Town) nie jest wrogiem innych mieszkańców (król nie bije swoich paladynów);
            // przywołańce gracza walczą z nim nadal
            bool aSummon = a is MonsterActor sa && sa.summoned, bSummon = b is MonsterActor sb && sb.summoned;
            bool aEvil = a.faction == Faction.Monster || a.faction == Faction.Undead || a.faction == Faction.Bandit || (a is NpcActor n1 && n1.hostile && (n1.faction != Faction.Town || bSummon));
            bool bEvil = b.faction == Faction.Monster || b.faction == Faction.Undead || b.faction == Faction.Bandit || (b is NpcActor n2 && n2.hostile && (n2.faction != Faction.Town || aSummon));
            if (aTown && bEvil) return true;
            if (bTown && aEvil) return true;
            return false;
        }

        // -------------------------------------------------- statystyki bojowe istot
        public int ActorAccuracy(Actor a, bool ranged)
        {
            int v;
            if (a == player) v = stats.Accuracy(ranged);
            else if (a is MonsterActor m) v = m.def.acc + m.accBonus;
            else if (a is NpcActor pn && pn.combat != null) v = pn.combat.acc;
            else v = 70 + a.Level * 2;
            if (a != player) v += (int)StatusMod(a, "acc");   // u gracza stany są już w stats.Accuracy (wcześniej np. Dezorientacja liczyła się dwa razy)
            return v;
        }
        public int ActorEvasion(Actor a)
        {
            int v;
            if (a == player) v = stats.Evasion;
            else if (a is MonsterActor m) v = m.def.evasion + m.evaBonus;
            else if (a is NpcActor pn && pn.combat != null) v = pn.combat.evasion;
            else v = 8 + a.Level;
            if (a != player) v += (int)StatusMod(a, "evasion");
            return Math.Max(0, v);
        }
        public int ActorArmor(Actor a)
        {
            if (a == player) return stats.Armor;
            int v = a is MonsterActor m ? m.def.armor : 1;
            if (a is NpcActor n)
            {
                if (n.combat != null) v = n.combat.armor;
                else if (n.def?.combatArmor >= 0) v = n.def.combatArmor;
                else if (n.role == "guard") v = 3 + n.Level / 2;
            }
            return Math.Max(0, v + (int)StatusMod(a, "armor"));
        }
        public float ActorResist(Actor a, string type)
        {
            float r;
            if (a == player) r = stats.Resist(type);
            else
            {
                r = a is MonsterActor m ? U.GetOr(m.def.resist, type) : a is NpcActor cn && cn.combat != null ? U.GetOr(cn.combat.resist, type) : 0;
                if (a is NpcActor n && n.race == "drimhar" && type == "ice" && db.traits.TryGetValue("drimhar_frost", out var frost))
                    r = U.GetOr(frost.mods, "resist_ice");
                r += StatusMod(a, "resist_" + type);
            }
            return U.Clamp(r, -1f, 0.9f);
        }
        float StatusMod(Actor a, string key)
        {
            float v = 0;
            foreach (var s in a.statuses) { var sd = db.Status(s.id); if (sd != null) v += sd.ScaledMod(key, U.GetOr(sd.mods, key), s.power, s.strength); }
            return v;
        }
        public int ActorMaxHp(Actor a) => a == player ? stats.MaxHp : a.maxHp;
        public int ActorHp(Actor a) => a == player ? state.pc.hp : a.hp;

        // -------------------------------------------------- atak bronią
        public class AttackResult { public bool hit, crit, blocked, killed; public int dmg; }

        // -------------------------------------------------- strzał w zwarciu
        /// <summary>Wróg (przytomny), który stoi tuż obok strzelca – łuk czy kuszę trudno wtedy porządnie wymierzyć.</summary>
        public Actor AdjacentThreat(Actor shooter)
        {
            if (level == null || shooter == null) return null;
            foreach (var a in level.actors)
            {
                if (a == shooter || a.dead || P2.Cheb(a.Pos, shooter.Pos) > 1) continue;
                if (a.Has("sleep") || a.Has("stun") || a.Has("paralyze")) continue;
                bool threat = shooter == player
                    ? IsPotentiallyHostileToPlayer(a)
                    : a == player || AreHostile(shooter, a);
                if (threat) return a;
            }
            return null;
        }

        /// <summary>Kara do celności (punkty %) za strzał z wrogiem tuż obok: łuk −25, kusza i arkebuz −15, pistolet −5.</summary>
        public static int CloseShotPenaltyFor(ItemDef w)
        {
            if (w?.weapon == null) return 20;
            if (w.weapon.cls == "bow") return 25;
            return w.weapon.twoHanded ? 15 : 5;
        }
        public int CloseShotPenalty(Actor shooter) => AdjacentThreat(shooter) == null ? 0 : shooter == player ? CloseShotPenaltyFor(stats.Weapon) : 20;

        public bool HasAmmo() { var ws = stats.WeaponStats; return string.IsNullOrEmpty(ws.ammo) || CountAmmo(ws.ammo) > 0; }

        public const int LongShotMinDistance = 7;

        float LongShotDamageMultiplier(Actor target) => P2.Cheb(player.Pos, target.Pos) >= LongShotMinDistance
            ? 1f + stats.Mod("dmg_ranged_distant") : 1f;

        /// <summary>Wróg tuż obok, a w rękach broń dystansowa: strzał z bliska (zużywa amunicję, kara do celności),
        /// a bez amunicji – uderzenie kolbą lub łęczyskiem (słabe, obuchowe).</summary>
        void RangedCloseAttack(Actor t)
        {
            if (ArenaForbids("ranged") is string arenaRule) { Msg(arenaRule, MsgType.Bad); return; }
            if (HasAmmo()) { ShootAt(t.Pos); return; }
            Attack(player, t, null, false, true);
            BreakStealth();
            EndPlayerAction(100);
        }

        /// <summary>Przybliżona szansa trafienia (%) bronią gracza – do podpowiedzi przy celu.</summary>
        public int HitChance(Actor def, bool ranged)
        {
            if (def == null) return 0;
            int hit = ActorAccuracy(player, ranged) - ActorEvasion(def);
            bool unaware = def is MonsterActor dm && !dm.aware;
            bool helpless = def.Has("stun") || def.Has("paralyze") || def.Has("sleep") || def.Has("root");
            if (unaware || helpless) hit += 30;
            if (ranged) { hit -= Math.Max(0, P2.Cheb(player.Pos, def.Pos) - 4) * 3; hit -= CloseShotPenalty(player); hit += db.Item(AmmoInUse(stats.WeaponStats.ammo))?.ammoDef?.acc ?? 0; }
            return U.Clamp(hit, MinRollPercent, MaxRollPercent);
        }

        /// <summary>Cel „bezradny” dla Ciosu w plecy: ogłuszony, sparaliżowany, uśpiony, unieruchomiony albo oślepiony.</summary>
        public static bool IsDefenceless(Actor def) => def != null && (def.Has("stun") || def.Has("paralyze") || def.Has("sleep") || def.Has("root") || def.Has("blind"));

        public AttackResult Attack(Actor att, Actor def, AbilityDef ab = null, bool ranged = false, bool bash = false)
        {
            var res = new AttackResult();
            if (def == null || def.dead || ArenaAttackBlocked(att, def)) return res;
            if (def == player && att != null) TrailSpotted(att);
            NoteFought(att, def);
            if (def is MonsterActor tameTarget && (att == player || att is MonsterActor ally0 && ally0.companion)) tameTarget.tameBlocked = true;   // zaatakowanego zwierzęcia nie oswoisz
            if (att != null && def.x != att.x) att.flipX = def.x < att.x;
            if (att != null && (!ranged || (ab == null && att is MonsterActor dragon && dragon.def.tags.Contains("dragon"))))
                Fx("attack", att.Pos, def.Pos);   // animacja wypadu
            if (level != null && level.isDeathRealm && def == player && att is MonsterActor)
            {
                res.hit = true;
                DeathRealmCaught();
                return res;
            }
            WeaponStats ws = null;
            AmmoDef shot = null;   // odmiana amunicji tego strzału (część 76)
            float mult = 1f;
            int dmin, dmax; string dtype; float pen = 0;
            if (att == player && bash)
            {
                // kolba kuszy, łęczysko łuku – improwizowany obuch, gdy skończyła się amunicja
                dmin = 1; dmax = 3; dtype = "blunt";
                mult = stats.MeleeMult;
                TrainSkill("melee", 0.06f, FoeDifficulty(def));
            }
            else if (att == player)
            {
                ws = stats.WeaponStats;
                dmin = ws.min; dmax = ws.max; dtype = ws.type; pen = ws.armorPen + stats.runePen;
                if (ranged) { shot = TakeShotAmmo(); if (shot != null) { dmin += shot.dmg; dmax += shot.dmg; pen += shot.pen; } }
                mult = ranged ? stats.RangedMult * LongShotDamageMultiplier(def) : stats.MeleeMult;
                TrainSkill(ranged ? "ranged" : "melee", 0.12f, FoeDifficulty(def));   // słabi przeciwnicy uczą coraz mniej
            }
            else if (att is MonsterActor m)
            {
                var damage = ab?.damage ?? m.def.attack;
                dmin = (int)Math.Round(damage.min * m.dmgMult);
                dmax = Math.Max(dmin, (int)Math.Round(damage.max * m.dmgMult));
                dtype = damage.type;
            }
            else if (att is NpcActor pal && pal.combat != null) { dmin = pal.combat.attack.min; dmax = Math.Max(dmin, pal.combat.attack.max); dtype = pal.combat.attack.type; }
            else
            {
                int strengthBonus = att is NpcActor n && n.race == "drimhar" ? 3 : 0;
                dmin = 2 + att.Level + strengthBonus;
                dmax = 5 + att.Level * 2 + strengthBonus;
                dtype = "cut";
            }
            if (att != player) mult *= 1 + StatusMod(att, "dmg");   // u gracza „dmg” ze stanów jest już w MeleeMult/RangedMult
            if (ab != null) mult *= ab.execBelow > 0 && ActorHp(def) < ActorMaxHp(def) * ab.execBelow ? ab.execMult : ab.dmgMult;   // Cios kata dobija rannych
            if (att == player && player.Has("kainer_grace") && !IsUnholy(def)) mult *= 1 + KainerDmgVsLiving;   // Łaska Kainera
            if (att == player && RelentlessActive) mult *= 1 + stats.Mod("relentless");   // Nieustępliwy: ranny bije mocniej
            if (att == player) mult *= UnholyBonus(def);                                  // Jutrzenka: mocniej przeciw nieumarłym i sługom Kainera
            if (att == player && !ranged && !bash && (ab == null || ab.kind == "melee") && stats.Weapon?.tags.Contains("silvered") == true
                && def is MonsterActor undead && undead.def.tags.Contains("undead")) mult *= 1.25f;

            bool unaware = def is MonsterActor dm && !dm.aware;
            bool helpless = def.Has("stun") || def.Has("paralyze") || def.Has("sleep") || def.Has("root");
            int hit = ActorAccuracy(att, ranged) - ActorEvasion(def);
            if (unaware || helpless) hit += 30;
            if (ranged) hit -= Math.Max(0, P2.Cheb(att.Pos, def.Pos) - 4) * 3;
            int close = ranged && (ab == null || ab.kind == "ranged") ? CloseShotPenalty(att) : 0;   // strzał z wrogiem tuż obok
            hit -= close;
            if (shot != null) hit += shot.acc;
            hit = U.Clamp(hit, MinRollPercent, MaxRollPercent);
            // Taniec ostrzy: po uniku następny atak sztyletem trafia na pewno i ma +50% szansy na krytyk
            bool bladeDance = att == player && !ranged && !bash && player.Has("blade_dance") && stats.WeaponStats.cls == "dagger";
            if (bladeDance) { hit = 100; RemoveStatus(player, "blade_dance"); }
            Wake(def, att);
            if (rng.Next(100) >= hit)
            {
                Fx("miss", att.Pos, def.Pos, "pudło", "#bbbbbb");
                if (att == player) Msg("Chybiasz: " + def.name + "." + (close > 0 ? " (Strzał w zwarciu: −" + close + "% celności.)" : ""), MsgType.Combat);
                else if (def == player) { Msg(att.name + " chybia.", MsgType.Combat); PlayerDodged(); }
                return res;
            }
            res.hit = true;
            float dmg = rng.Range(dmin, dmax) * mult;
            int critChance = att == player ? stats.Crit + CompanionFlankCrit(def) + (bladeDance ? BladeDanceCrit : 0) + (shot?.crit ?? 0) : 5;
            if (bladeDance) Msg("Taniec ostrzy!", MsgType.Good);
            if (att == player && unaware && player.Has("stealth")) TrainSkill("stealth", 0.8f, FoeDifficulty(def));
            if (att == player && unaware && (ab?.sneakBonus ?? false)) { dmg *= 2.5f; Msg("Cios z ukrycia!", MsgType.Good); }
            else if (att == player && (ab?.sneakBonus ?? false) && IsDefenceless(def)) { dmg *= 2.5f; Msg("Cios w bezbronnego!", MsgType.Good); }   // ogłuszony, oślepiony, unieruchomiony…
            else if (att == player && unaware) dmg *= 1.4f;
            bool sureCrit = att == player && unaware && ab != null && U.GetOr(ab.passive, "crit_unaware") > 0;   // Strzał w serce
            if (sureCrit || rng.Next(100) < critChance) { dmg *= 1.75f; res.crit = true; }
            // blok tarczą
            if (def == player && stats.Block > 0 && !ranged && rng.Next(100) < stats.Block)
            {
                dmg *= 0.3f; res.blocked = true;
            }
            int final = ApplyDamage(def, dmg, dtype, att, pen, res.blocked);
            if (att is MonsterActor && ab?.damage != null && !string.IsNullOrEmpty(ab.element))
                Fx("spell", att.Pos, def.Pos, null, ElementColor(ab.element));
            res.dmg = final;
            if (att == player && final > 0 && player.Has("kainer_grace")) Heal(player, Math.Max(1, (int)Math.Round(final * KainerLifesteal)), false);
            // zużycie sprzętu i runy na broni
            if (att == player && !bash && stats.Weapon != null && (ab == null || ab.kind != "spell")) { WearWeaponOnHit(ranged, res.crit, def); ApplyWeaponRunes(def, final); }
            if (def == player && (dtype == "cut" || dtype == "pierce" || dtype == "blunt" || dtype == "acid")) WearArmorOnHit(dmg, dtype, res.blocked);
            // efekty przy trafieniu
            if (ab != null) foreach (var e in ab.effects) TryApply(def, e, att);
            if (ab != null && att == player && unaware && !def.dead) foreach (var e in ab.sneakEffects) TryApply(def, e, att);   // z ukrycia (Cios w ścięgno)
            if (att is MonsterActor mm) foreach (var e in mm.def.onHit) TryApply(def, e, att);
            if (att == player)
            {
                var wpn = bash ? null : stats.Weapon;
                if (wpn != null && wpn.use != null && wpn.type == "weapon") foreach (var e in wpn.use.statuses) TryApply(def, e, att);
                if (shot != null && !def.dead) foreach (var e in shot.onHit) TryApply(def, e, att);   // obsydianowy grot: krwawienie
                // nałożona trucizna/olej na broń
                // statusy "coat_X" (trucizna/olej na broni) nakładają status X na trafionego
                foreach (var s in player.statuses.ToArray())
                {
                    if (s.id.StartsWith("coat_") && !ranged)
                    {
                        string status = s.id.Substring(5);
                        int duration = status switch
                        {
                            "poison" => 10 + 2 * s.power,
                            "bleed" => 5 + s.power,
                            "paralyze" => 3,
                            _ => 4 + s.power
                        };
                        float chance = CoatingChance(s.strength);
                        if (status == "paralyze") chance *= 1f - Math.Max(0f, ActorResist(def, "poison"));
                        int statusPower = status == "corroded" ? 1 : s.power;   // moc kwasowej powłoki zwiększa obrażenia, siłę korozji zwiększa Smoczy Kwas
                        TryApply(def, new EffectRef { status = status, duration = duration, chance = chance, power = statusPower }, att, strength: s.strength);
                        if (status == "corroded" && !def.dead) ApplyDamage(def, (rng.Range(2, 4) + 2 * (Math.Max(1, s.power) - 1)) * s.strength, "acid", att);   // Kwasowa powłoka 2–4, Skałożer (moc 2) 4–6
                    }
                }
            }
            TryAbilityKnockback(att, def, ab);
            if (ab != null && ab.pull > 0 && !def.dead) Pull(att, def, ab.pull);
            string critTxt = res.crit && final > 0 ? " Trafienie krytyczne!" : "";
            if (att == player && bash) Msg("Brak amunicji – uderzasz " + (stats.Weapon?.weapon?.cls == "bow" ? "łęczyskiem" : "kolbą") + ": " + def.name + " (" + final + ")." + critTxt, MsgType.Combat);
            else if (att == player) Msg("Trafiasz: " + def.name + " (" + final + ")." + critTxt, MsgType.Combat);
            else if (def == player && final == 0) Msg(att.name + " nie zadaje ci obrażeń.", MsgType.Combat);
            else if (def == player) Msg(att.name + " trafia cię za " + final + (res.blocked ? " (osłabiono tarczą)" : "") + "." + critTxt, MsgType.Damage);
            res.killed = def.dead;
            // Kontratak: po zablokowanym ciosie w zwarciu darmowy cios w napastnika (bronią w ręku, bez kosztu akcji)
            if (def == player && res.blocked && att != null && !att.dead && !ranged && state.pc.hp > 0 && stats.Mod("counter") > 0
                && !stats.RangedWeapon && P2.Cheb(att.Pos, player.Pos) <= 1)
            {
                Msg("Kontratak!", MsgType.Good);
                Attack(player, att);
            }
            return res;
        }

        /// <summary>Taniec ostrzy (Przemytnik): każdy unik – przed ciosem, strzałem albo pociskiem czaru – daje na kilka tur gotowość do pewnego ciosu sztyletem.</summary>
        public const int BladeDanceTurns = 4, BladeDanceCrit = 50;
        void PlayerDodged()
        {
            if (stats.Mod("blade_dance") <= 0 || player.dead) return;
            AddStatus(player, "blade_dance", BladeDanceTurns, 1, PlayerSource);
            Msg("Taniec ostrzy: następny cios sztyletem trafi na pewno" + (stats.WeaponStats.cls == "dagger" ? "." : " (potrzebny sztylet w ręku)."), MsgType.Good);
        }

        /// <summary>Nieustępliwy działa poniżej 30% zdrowia.</summary>
        /// <summary>Mnożnik obrażeń gracza przeciw nieumarłym, demonom i sługom Kainera (mod „dmg_unholy”, np. Jutrzenka).</summary>
        public float UnholyBonus(Actor def) => def != null && IsUnholy(def) ? 1 + Math.Max(0f, stats.Mod("dmg_unholy")) : 1f;
        public bool RelentlessActive => stats != null && stats.Mod("relentless") > 0 && state.pc.hp < stats.MaxHp * 0.3f;

        public const float HolyVsLiving = 0.5f;
        /// <summary>Nieumarli, demony i sługi Kainera – na nich święte obrażenia działają w pełni.</summary>
        public static bool IsUnholy(Actor a) => a is MonsterActor m && (m.def.tags.Contains("undead") || m.def.tags.Contains("demonic") || m.def.tags.Contains("undead_touched") || m.def.tags.Contains("cultist") || (m.def.id ?? "").Contains("kainer"));

        /// <summary>Zadaje obrażenia z uwzględnieniem pancerza i odporności. Zwraca faktyczne obrażenia.</summary>
        public int ApplyDamage(Actor def, float dmg, string type, Actor src, float armorPen = 0)
            => ApplyDamage(def, dmg, type, src, armorPen, shieldBlock: false);

        int ApplyDamage(Actor def, float dmg, string type, Actor src, float armorPen, bool shieldBlock)
        {
            if (def.dead || ArenaAttackBlocked(src, def) || def is NpcActor { npcId: IslandFugitive } && UnseenIslandAmbush) return 0;
            NoteFought(src, def);
            if (state.raid != null && !RaidFightAllowed(src, def)) return 0;   // napad: żadnych strat z dala od gracza
            if (def is MonsterActor hurt && (src == player || src is MonsterActor ally1 && ally1.companion)) hurt.tameBlocked = true;
            bool incomingDamage = dmg > 0;
            float resist = ActorResist(def, type);
            dmg *= 1 - resist;
            if (type == "death" && wards.Count > 0 && !IsUnholy(def)) { var wd = WardAt(def.Pos); if (wd != null) dmg *= 1 - wd.deathResist; }   // Krąg ochronny
            if (type == "holy" && !IsUnholy(def)) dmg *= HolyVsLiving;   // święta moc pali nieumarłych i sługi Kainera, żywym szkodzi słabiej
            bool physical = type == "cut" || type == "pierce" || type == "blunt";
            if (physical)
            {
                // pancerz gracza ma skuteczność zależną od materiału (kolczuga dobra na cięcia, przeszywanica na obuch itd.)
                float arm = def == player ? stats.ArmorVs(type) : ActorArmor(def) * Stats.DefaultArmorFactor(type);
                arm *= 1 - armorPen;
                dmg = Math.Max(dmg * (1 - Stats.ArmorMaxAbsorb), dmg - arm * Stats.ArmorPerPoint);   // pancerz zatrzymuje najwyżej 3/4 ciosu
            }
            if (def.Has("sleep")) RemoveStatus(def, "sleep");
            if (shieldBlock) Fx("block", def.Pos, def.Pos, "blok", "#9fc5ff");
            if (!incomingDamage || resist >= 0.9f)
            {
                if (incomingDamage && !shieldBlock) Fx("text", def.Pos, def.Pos, "odporność", "#9fc5ff");
                return 0;
            }
            int final = Math.Max(1, (int)Math.Round(dmg, MidpointRounding.AwayFromZero));   // zaokrąglenie raz, na końcu; połówki w górę (domyślne „do parzystej” zjadało np. 2,5 → 2)
            // napad: ważni mieszkańcy (postacie nazwane, handlarze, usługi) nie giną od ciosów istot – ani napastników, ani tych, które przy okazji zaatakują
            if (def is NpcActor sheltered && src is MonsterActor raider && !raider.summoned && (raider.raidAttacker || RaidActiveHere) && RaidProtected(sheltered))
            {
                final = Math.Min(final, sheltered.hp - 1);
                if (final <= 0) return 0;
            }
            string col = type == "fire" ? "#ff8a3d" : type == "ice" ? "#9fe8ff" : type == "poison" ? "#8bd450" : type == "air" ? "#fff36b" : type == "water" ? "#4aa3ff" : type == "earth" ? "#c49a5a" : type == "death" ? "#b07cff" : "#ff5050";
            if (def is not MonsterActor { ArenaScoringTarget: true }) Fx("dmg", def.Pos, def.Pos, final.ToString(), col);
            if (def == player)
            {
                if (ArenaResolved && InArenaLevel) return 0;   // walka na arenie rozstrzygnięta – ciosy już nie padają
                state.pc.hp -= final;
                if (ArenaCheckPlayerHp()) return final;        // arena: przy 1 PZ przegrana zamiast śmierci
                if (state.pc.hp <= 0 && !KainerWard()) { state.pc.hp = 0; KillPlayer(src); }
            }
            else
            {
                if (def is MonsterActor arenaFoe && arenaFoe.arena && ArenaDamageHook(arenaFoe, ref final, src)) return final;   // arena: punkty, poddanie się, fazy
                if (def is MonsterActor champion && champion.duelChampion && HandleDuelDamage(champion, final, src)) return final;
                if (def is MonsterActor campMember && IsJondurCampMember(campMember)
                    && (src == player || src is MonsterActor ally && ally.summoned && ally.faction == Faction.Player))
                    BreakJondurCampTruce("Morgrasi zrywają rozejm po twoim ataku!");
                def.hp -= final;
                if (def.hp <= 0) Kill(def, src);
            }
            return final;
        }

        public void DamagePlayerRaw(int dmg, string cause)
        {
            if (dmg <= 0) return;
            state.pc.hp -= dmg;
            Fx("dmg", player.Pos, player.Pos, dmg.ToString(), "#ff5050");
            if (ArenaCheckPlayerHp()) return;
            if (state.pc.hp <= 0) { state.pc.hp = 0; deathCause = cause; KillPlayer(null); }
        }
        string deathCause;

        void TryAbilityKnockback(Actor source, Actor target, AbilityDef ab)
        {
            if (ab == null || ab.knockback <= 0 || target.dead) return;
            if (ab.knockbackChance >= 1f || (ab.knockbackChance > 0f && rng.Chance(ab.knockbackChance)))
                Knockback(source, target, ab.knockback);
        }

        void Knockback(Actor att, Actor def, int dist)
        {
            int dx = Math.Sign(def.x - att.x), dy = Math.Sign(def.y - att.y);
            for (int i = 0; i < dist; i++)
            {
                int nx = def.x + dx, ny = def.y + dy;
                if (def is MonsterActor { arena: true, arenaRole: "chochol" }) nx = def.x;
                // Odrzut poza wodę odpowiednią dla pływaka kończy się zderzeniem.
                if (def is MonsterActor swimmer && Swimmer(swimmer.def))
                {
                    if (!SwimTile(swimmer.def, nx, ny) || level.ActorAt(nx, ny) != null) { ApplyDamage(def, 3, "blunt", att); break; }
                    def.x = nx; def.y = ny;
                    continue;
                }
                // odrzut w głęboką wodę: nurt porywa istotę (nie latającą, nie wodną i nie sprzymierzoną)
                if (level.map.In(nx, ny) && level.map.G(nx, ny).deep && level.ActorAt(nx, ny) == null && def is MonsterActor km
                    && !km.summoned && !km.def.tags.Contains("flying") && !km.def.tags.Contains("aquatic") && !km.def.tags.Contains("boss"))
                {
                    def.x = nx; def.y = ny;
                    if (CanSee(def)) Msg("Nurt porywa: " + km.def.name + "!", MsgType.Good);
                    Fx("hit", def.Pos, def.Pos, null, "#7ab8ff");
                    ApplyDamage(def, def.hp + 999, "blunt", att, 1f);
                    break;
                }
                // odrzut w lawę: istota (także ty) ląduje w niej i płonie – latające unoszą się nad nią
                if (level.Blocked(nx, ny) && HazardEnterable(nx, ny) && !Hovers(def))
                {
                    def.x = nx; def.y = ny;
                    HazardEnter(def);
                    break;
                }
                if (level.Blocked(nx, ny) || level.ActorAt(nx, ny) != null)
                {
                    ApplyDamage(def, 3, "blunt", att);
                    TryApply(def, new EffectRef { status = "stun", duration = 1, chance = 0.5f }, att);
                    break;
                }
                def.x = nx; def.y = ny;
                // odrzut na uzbrojoną pułapkę – wróg (albo ty) ją uruchamia
                if (TriggerTrap(level.ObjectAt(nx, ny), def)) break;
            }
        }

        void Pull(Actor source, Actor target, int distance)
        {
            foreach (var next in U.Line(target.Pos, source.Pos))
            {
                if (distance-- <= 0 || P2.Cheb(target.Pos, source.Pos) <= 1) break;
                if (level.Blocked(next.x, next.y) || level.ActorAt(next.x, next.y) != null) break;
                if (next.x != target.x && next.y != target.y && level.Blocked(target.x, next.y) && level.Blocked(next.x, target.y)) break;
                target.x = next.x;
                target.y = next.y;
                if (TriggerTrap(level.ObjectAt(next.x, next.y), target)) break;
            }
        }

        public void Wake(Actor def, Actor att)
        {
            if (def is MonsterActor m)
            {
                m.aware = true;
                if (att == player && IsJondurCampMember(m)) BreakJondurCampTruce("Morgrasi zrywają rozejm po twoim ataku!");
                if (att == player) { m.provoked = true; m.lostTurns = 0; m.lastSeen = player.Pos; }
            }
            if (def is NpcActor n && att == player && !n.hostile)
            {
                // atak na mieszkańca to przestępstwo
                Crime(n, "napaść");
            }
        }

        // -------------------------------------------------- przestępstwa i herezja
        // Crime(...) – punkty listu gończego, stopnie i reakcja straży: Core/GameCrime.cs, Core/GameWanted.cs

        /// <summary>Rzucanie zaklęć bez Znamienia przy świadkach budzi podejrzenie herezji.</summary>
        /// <summary>O ile wzrośnie herezja, jeśli rzucisz teraz to zaklęcie (0 – bez skutków), i ilu świadków to widzi.
        /// Te same zasady co <see cref="CheckHeresy"/> – do ostrzeżeń w dymku zaklęcia i przy wskazywaniu celu.</summary>
        public float HeresyIfCast(AbilityDef ab, out int witnesses)
        {
            witnesses = 0;
            if (ab == null || ab.kind != "spell" || !ab.hostileMagic || string.IsNullOrEmpty(ab.element)) return 0;
            var c = state.pc;
            if (c.licences.Contains(ab.element) && ab.element != "death") return 0;
            // Amfiteatr: na oczach trybun czar bez Znamienia widzą wszyscy – herezja raz na walkę
            if (ArenaCrowdWatching)
            {
                if (ArenaBoutNow.heresyNoted && ab.element != "death") return 0;
                witnesses = 99;
                return ab.element == "death" ? 40 : ArenaBoutNow.kind == "magic" ? ArenaMagicHeresy : ArenaHeresy;
            }
            if (level == null || !level.settlement) return ab.element == "death" ? 5 : 0;
            int wr = Math.Max(2, 9 + (int)stats.Mod("witness_range"));   // Ukryty czarownik: czar widać tylko z bliska
            foreach (var a in level.actors)
                if (a is NpcActor n && !n.dead && !n.hostile && P2.Cheb(n.Pos, player.Pos) <= wr && Fov.LineOfSight(level, n.Pos, player.Pos)) witnesses++;
            if (witnesses == 0) return 0;
            float add = (ab.element == "death" ? 40 : 12) + witnesses * 2;
            if (Var("fake_mark") > 0 && ab.element != "death") add *= 0.5f;
            return add;
        }
        /// <summary>Próg herezji, od którego czarowanie przy świadkach kończy się oskarżeniem (straż i kapłani atakują, list gończy).</summary>
        public const float HeresyAccuseAt = 50;

        void CheckHeresy(AbilityDef ab)
        {
            var c = state.pc;
            float add = HeresyIfCast(ab, out int witnesses);
            if (add <= 0) return;
            if (witnesses == 0) { c.heresy = Math.Min(100, c.heresy + add); return; }   // magia śmierci poza osadą
            if (Var("fake_mark") > 0 && ab.element != "death" && rng.Chance(0.05)) { AddStatus(player, "cursed", 200); Msg("Fałszywe Znamię piecze jak żywy ogień. Może kapłani mieli rację co do klątwy…", MsgType.Bad); }
            c.heresy = Math.Min(100, c.heresy + add);
            if (ArenaCrowdWatching) { ArenaBoutNow.heresyNoted = true; Msg("Trybuny widzą, jak czarujesz bez Znamienia kapłańskiego! W loży ktoś wstaje.", MsgType.Bad); }
            else Msg(witnesses == 1 ? "Ktoś widział, jak czarujesz bez Znamienia kapłańskiego!" : "Świadkowie widzieli, jak czarujesz bez Znamienia kapłańskiego!", MsgType.Bad);
            if (c.heresy >= HeresyAccuseAt)
            {
                Msg("Wołają straż świątynną – jesteś {g:oskarżony|oskarżona} o herezję!", MsgType.Bad);
                foreach (var a in level.actors) if (a is NpcActor n && (n.role == "guard" || n.role == "priest")) n.hostile = true;
                var loc = db.Location(level.locationId);
                if (loc != null && !string.IsNullOrEmpty(loc.kingdom)) AddWanted(loc.kingdom, 40);
            }
        }

        internal float MonsterLootChance(MonsterDef monster, LootEntry loot, bool killedByPlayer)
        {
            if (loot.chance >= 1f) return 1f;
            float chance = killedByPlayer && monster.tags.Contains("beast") && stats.Mod("skinning") > 0 ? loot.chance * 1.5f : loot.chance;
            return Math.Min(MaxRollChance, chance);
        }

        // -------------------------------------------------- statusy
        public static int QualityThrowDuration(EffectRef e, int q) => (int)Math.Round(e.duration * QualityMultiplier(q));
        public static float QualityThrowChance(EffectRef e, int q) => e.chance >= 1f ? 1f : Math.Min(MaxRollChance, e.chance + 0.05f * Math.Max(0, q));
        public static float CoatingChance(float strength) => Math.Min(MaxRollChance, 0.7f + (strength - 1f) / 3f);
        public static int StatusTickAmount(int amount, int power, float strength)
            => (int)Math.Round(amount * Math.Max(1, power) * strength);

        public void TryApply(Actor target, EffectRef e, Actor src, int quality = 0, float strength = 1f)
        {
            if (e == null || string.IsNullOrEmpty(e.status) || target.dead) return;
            if (!rng.Chance(QualityThrowChance(e, quality))) return;
            var sd = db.Status(e.status);
            if (sd == null) return;
            // odporności na statusy
            if (!sd.good)
            {
                if (e.status == "poison" && rng.Chance(ActorResist(target, "poison"))) return;
                if (e.status == "burning" && rng.Chance(ActorResist(target, "fire"))) return;
                if (e.status == "frozen" && rng.Chance(ActorResist(target, "ice"))) return;
                if (target is MonsterActor mt && mt.def.tags.Contains("boss") && (sd.stun || sd.root) && rng.Chance(0.6)) return;
                if (target == player && (sd.stun) && rng.Chance(stats.Mod("stun_resist"))) return;
                // Siła Woli chroni umysł: strach, dezorientacja, halucynacje, uśpienie
                if (target == player && (sd.fear || e.status == "confused" || e.status == "hallucination" || e.status == "sleep") && rng.Chance(MindResist())) { Msg("Siła woli pozwala ci się otrząsnąć (" + sd.name + ").", MsgType.Good); return; }
            }
            AddStatus(target, e.status, QualityThrowDuration(e, quality), e.power, src == player ? PlayerSource : src?.name,
                strength: sd.stack ? 1f : strength * QualityMultiplier(quality));
        }

        /// <summary>Szansa gracza na oparcie się efektom umysłowym: 5% za każdy punkt Siły Woli powyżej 5 (maks. 40%).</summary>
        public float MindResist() => Math.Max(0f, Math.Min(0.4f, (stats.Attr("wola") - 5) * 0.05f + stats.Mod("mind_resist")));

        /// <summary>Znacznik źródła stanu nałożonego przez gracza (StatusInstance.source).</summary>
        public const string PlayerSource = "@gracz";

        public void AddStatus(Actor target, string id, int turns, int power = 1, string source = null, bool elapseOnTravel = false, float strength = 1f)
        {
            if (id == "venom") { id = "poison"; power *= 2; }   // dawny „Jad” = Zatrucie o podwójnej mocy (stare zapisy)
            if (id == "drown" && target.Has("deep_lungs")) return;
            if (id == "fear" && target == player && RelentlessActive) { Msg("Nie ma w tobie miejsca na strach – Nieustępliwy.", MsgType.Info); return; }
            if (id == "fear" && target == player && player.Has("grave_chill")) { Msg("Strach nie ma do ciebie dostępu – Chłód grobu.", MsgType.Info); return; }
            var sd = db.Status(id);
            if (sd == null) return;
            // Znachor: zatrucie i krwawienie trwają u ciebie krócej
            if (target == player && (id == "poison" || id == "bleed") && turns < 9999) { float ds = U.Clamp(stats.Mod("dot_short"), 0f, 0.8f); if (ds > 0) turns = Math.Max(1, (int)Math.Round(turns * (1 - ds))); }
            var ex = target.GetStatus(id);
            // Słabsza wersja nie przedłuża silniejszej, a silniejsza ma własny czas działania.
            if (ex != null && !sd.stack && (sd.scaleModsWithPower || strength != ex.strength))
            {
                float oldStrength = ex.strength * ex.power;
                float newStrength = strength * power;
                if (newStrength < oldStrength) return;
                if (newStrength > oldStrength) { ex.turns = 0; ex.power = power; }
            }
            if (ex != null)
            {
                if (turns > ex.turns) ex.elapseOnTravel = elapseOnTravel;
                ex.turns = Math.Max(ex.turns, turns);
                if (source != null) ex.source = source;   // ostatnia dawka decyduje, czyje jest zabójstwo trucizną
                if (sd.stack) ex.power = Math.Min(10, ex.power + power); else ex.power = Math.Max(ex.power, power);
                ex.strength = strength;
            }
            else target.statuses.Add(new StatusInstance { id = id, turns = turns, power = power, source = source, elapseOnTravel = elapseOnTravel, strength = strength });
            if (target == player) { NoteStatusMet(id); Msg((sd.good ? "Zyskujesz: " : "Cierpisz: ") + sd.name + ".", sd.good ? MsgType.Good : MsgType.Bad); stats.Recalc(); }
            else if (CanSee(target)) Fx("text", target.Pos, target.Pos, sd.name, sd.color);
        }

        public void RemoveStatus(Actor target, string id)
        {
            target.statuses.RemoveAll(s => s.id == id);
            if (target == player) stats.Recalc();
        }

        bool ConsumeStunTurn(Actor actor)
        {
            var stun = actor.GetStatus("stun");
            if (stun == null) return false;
            if (stun.turns < 9999 && --stun.turns <= 0)
            {
                RemoveStatus(actor, stun.id);
                if (actor == player) Msg("Mija: " + db.Status(stun.id).name + ".", MsgType.Info);
            }
            return true;
        }

        void TickStatuses(Actor a)
        {
            if (a.statuses.Count == 0) return;
            foreach (var s in a.statuses.ToArray())
            {
                // Ogłuszenie odlicza pominięte akcje celu.
                if (s.id == "stun") continue;
                var sd = db.Status(s.id);
                if (sd == null) { a.statuses.Remove(s); continue; }
                if (sd.dot > 0)
                {
                    int d = StatusTickAmount(sd.dot, s.power, s.strength);
                    // trucizna, krwawienie, ogień zadane przez gracza: zabójstwo liczy się graczowi (PD, bestiariusz, zadania)
                    ApplyDamage(a, d, sd.dotType, s.source == PlayerSource && a != player ? player : null);
                    if (a == player && !player.dead) Msg(sd.name + ": -" + d + " PZ", MsgType.Damage);
                    if (a.dead) return;
                }
                if (sd.hot > 0)
                {
                    int h = StatusTickAmount(sd.hot, s.power, s.strength);
                    Heal(a, h, false);
                }
                if (s.turns < 9999) s.turns--;
                if (s.turns <= 0)
                {
                    a.statuses.Remove(s);
                    if (a == player) { Msg("Mija: " + sd.name + ".", MsgType.Info); stats.Recalc(); }
                }
            }
        }

        public void Heal(Actor a, int amount, bool show = true)
        {
            if (a == player)
            {
                int before = state.pc.hp;
                state.pc.hp = Math.Min(stats.MaxHp, state.pc.hp + amount);
                if (show && state.pc.hp > before) Fx("heal", a.Pos, a.Pos, "+" + (state.pc.hp - before), "#7dff7d");
            }
            else
            {
                int before = a.hp;
                a.hp = Math.Min(a.maxHp, a.hp + amount);
                if (show && a.hp > before && CanSee(a)) Fx("heal", a.Pos, a.Pos, "+" + (a.hp - before), "#7dff7d");
            }
        }

        // -------------------------------------------------- śmierć istot
        void MarkDead(Actor a, string color = "#ffffff")
        {
            a.dead = true;
            a.hp = 0;
            if (color != null) Fx("death", a.Pos, a.Pos, null, color, 0, a.Sprite);
            if (level == null) return;
            foreach (var actor in level.actors)
                if (actor is MonsterActor m && !m.dead && m.summoner == a)
                    MarkDead(m);
        }

        internal static string OnceLootKey(string item) => "loot_once_" + item;

        /// <summary>Łup jednorazowy (pole <c>once</c>) wypada najwyżej raz w grze; <c>cond</c> to warunek DSL (np. „!killed:great_vulture”).</summary>
        internal bool LootAllowed(LootEntry l)
            => (!l.once || Var(OnceLootKey(l.item)) == 0) && (string.IsNullOrEmpty(l.cond) || CheckCond(l.cond));

        void Kill(Actor a, Actor killer)
        {
            if (a.dead) return;
            if (a is MonsterActor pet && pet.companion) { CompanionDowned(pet); return; }
            if (a is MonsterActor arenaFoe && arenaFoe.arena) { ArenaFighterDown(arenaFoe, killer); return; }   // arena: bez PD, łupów i bestiariusza
            MarkDead(a);
            OnRaidActorKilled(a, killer);
            if (a is MonsterActor m)
            {
                if (CanSee(a) || killer == player) Msg(m.def.name + " ginie.", MsgType.Combat);
                if (m.summoner == null && m.def.tags.Contains("wild_dragon")) SetVar(DragonDefeatedKey(m.def.id), 1);
                if (killer == player || (killer is MonsterActor km && km.summoned))
                {
                    GainXp(m.summoner != null ? m.def.xp / 2 : m.def.xp);
                    state.pc.kills++;
                    U.Add(state.pc.killsByType, m.def.id, 1);
                    if (Kills(m.def.id) == 1) CheckAchievement(BestiaryAchievement);
                    OnKillHook(m.def);
                    if (m.def.tags.Contains("sacred"))
                    {
                        Msg("{g:Zabiłeś|Zabiłaś} święte stworzenie! Wyznawcy Pansusa nie wybaczają takich czynów.", MsgType.Bad);
                        if (state.pc.god == "pansus") ChangeFaith(-20);
                        AddRep("ligort", -5);
                    }
                }
                if (m.summoner != null) return;
                // łup
                var lootPosition = m.Pos;
                if (m.def.id == "sea_dragon" && state.encounter?.sea == true)
                {
                    lootPosition = SeaDragonLootPosition(m.Pos);
                    Msg("Załoga wyciąga smoczy łup na pokład.", MsgType.Good);
                }
                foreach (var l in m.def.loot)
                {
                    if (!LootAllowed(l)) continue;
                    if (rng.Chance(MonsterLootChance(m.def, l, killer == player)))
                    {
                        if (l.once) SetVar(OnceLootKey(l.item), 1);
                        var drop = new ItemStack(l.item, rng.Range(l.min, Math.Max(l.min, l.max)), l.quality);
                        if ((db.Item(l.item)?.durability ?? 0) > 0) Gear.SetCond(db, drop, 0.2f + rng.Next(50) / 100f);   // broń i pancerz po walce są poobijane
                        DropItem(lootPosition.x, lootPosition.y, drop);
                    }
                }
                if (m.def.gold > 0) { int g = rng.Range(m.def.gold / 2, m.def.gold); if (g > 0) DropItem(lootPosition.x, lootPosition.y, new ItemStack("gold", g)); }
                bool roamingThief = m.def.id == ThoughtThiefId && ThoughtThiefHuntsUnlocked;
                if (m.def.id == ThoughtThiefId && Calendar.IsNight(state.time)) SetVar(ThoughtThiefKillNight, NightStartDay);
                if (roamingThief) state.roamingThoughtThiefLocation = null;
                if (m.spawnId >= 0 && !roamingThief)
                {
                    var ls = CurrentLevelState();
                    if (!ls.deadSpawns.Contains(m.spawnId)) ls.deadSpawns.Add(m.spawnId);
                    ls.respawnDay[m.spawnId] = IsJondurCampMember(m) || TrailGuardDefeated(m) || m.def.tags.Contains("boss") || m.def.tags.Contains("unique")
                        ? int.MaxValue : state.time.day + 5 + rng.Next(5);
                }
                if (!string.IsNullOrEmpty(m.def.dialogue)) FailQuestsLinkedTo(m.def.id, m.name);
                if (m.duelChampion) RunScript("flag:duel_killed", null);
                if (!roamingThief && !string.IsNullOrEmpty(m.def.deathScript)) RunScript(m.def.deathScript, null);
                if (m.def.tags.Contains("dragon")) CheckAchievement(DragonsAchievement);
                if (!string.IsNullOrEmpty(m.def.onDeathSpawn)) SpawnMonster(m.def.onDeathSpawn, a.x, a.y, true);
            }
            else if (a is NpcActor n)
            {
                Msg(n.name + " ginie.", MsgType.Combat);
                OnRecipientKilled(n);
                if (killer == player) GainXp(10 + n.Level * 5);
                if (!n.generic && n.npcId != null && (killer == player || !string.IsNullOrEmpty(n.def?.deathScript)))
                {
                    SetVar("dead_" + n.npcId, 1);
                    OnNamedNpcKilled(n);
                }
                if (killer == player)
                {
                    if (n.faction == Faction.Town && !string.IsNullOrEmpty(state.pc.god)) ChangeFaith(-5);   // zabicie mieszkańca to grzech
                    // zabójstwo: niewrogi, wrogi przez czyn gracza (napaść – crimeCharged) albo strażnik/kapłan (opór, list gończy, herezja); inni wrogowie (Mykari, obóz, pojedynek, napad) bez kary
                    if (n.faction == Faction.Town && (!n.hostile || n.crimeCharged > 0 || n.role == "guard" || n.role == "priest")) MurderCrime(n);
                }
                if (n.role == "guard") DropItem(a.x, a.y, new ItemStack("gold", rng.Range(3, 12)));
                if (n.faction == Faction.Bandit) { DropItem(a.x, a.y, new ItemStack("gold", rng.Range(5, 25))); if (rng.Chance(0.4)) DropItem(a.x, a.y, new ItemStack(rng.Pick(new[] { "ration", "bandage", "iron_dagger", "arrows" }), 1)); }
            }
        }

        void KillPlayer(Actor killer)
        {
            if (player.dead) return;
            if (ArenaSavesPlayer()) return;   // na arenie nikt nie ginie
            player.dead = true;
            state.pendingWristInjury = false;
            ClearTravelRoute();
            string cause = killer != null ? killer.name : (deathCause ?? "rany");
            Msg("Padasz martwy. Przyczyna: " + cause + ".", MsgType.Bad);
            state.deaths++;
            OnPlayerDied?.Invoke();
        }

        // -------------------------------------------------- zdolności i zaklęcia
        public string CanUseAbility(string abilityId, P2 target, out AbilityDef ab)
        {
            ab = db.Ability(abilityId);
            var c = state.pc;
            if (ab == null) return "Nieznana zdolność.";
            if (ab.kind == "passive") return "To zdolność pasywna.";
            if (!c.abilities.Contains(abilityId)) return "Nie znasz tej zdolności.";
            if (c.cooldowns.ContainsKey(abilityId)) return "Zdolność odnawia się (" + c.cooldowns[abilityId] + " tur).";
            if (c.energy < SpellEnergy(ab)) return "Za mało energii.";
            if (ArenaForbids(ab.kind, ab) is string arenaRule) return arenaRule;   // zasady zawodów w Amfiteatrze
            if (RequiresRangedWeapon(ab) && !stats.RangedWeapon) return "Wymaga broni dystansowej.";
            if (abilityId == "power_strike" && stats.RangedWeapon) return "Potężny cios wymaga broni do walki wręcz lub wolnych rąk.";
            if (!string.IsNullOrEmpty(ab.reqWeapon))
            {
                var ws = stats.WeaponStats;
                if (!ab.reqWeapon.Split('|').Contains(ws.cls)) return "Wymaga broni: " + WeaponClassName(ab.reqWeapon) + ".";
            }
            if (ab.reqShield && !(c.equip.TryGetValue("offhand", out var sh) && sh != null && db.Item(sh.id)?.type == "shield")) return "Wymaga tarczy w drugiej ręce.";
            if (ab.ammo > 0)
            {
                var ws = stats.WeaponStats;
                if (!string.IsNullOrEmpty(ws.ammo) && CountAmmo(ws.ammo) < ab.ammo) return "Za mało amunicji (" + db.ItemName(ws.ammo) + ": " + CountAmmo(ws.ammo) + "/" + ab.ammo + ").";
            }
            if (ab.noCombat && InCombatVisibleEnemy()) return "Nie teraz – wróg cię widzi. " + ab.name + " przygotowujesz przed walką.";
            if (ab.kind == "ranged")
            {
                var ws = stats.WeaponStats;
                if (!string.IsNullOrEmpty(ws.ammo) && CountAmmo(ws.ammo) <= 0) return "Brak amunicji (" + db.ItemName(ws.ammo) + ").";
            }
            if (ab.target == "self") return null;
            int range = ab.kind == "ranged" ? Math.Max(ab.range, stats.WeaponStats.range) : ab.range;
            int dist = P2.Cheb(player.Pos, target);
            if (ab.moveTo > 0) range = ab.moveTo + 1;
            if (ab.moveTo > 0 && player.Has("root") && dist > 1) return Substitute("Jesteś {g:unieruchomiony|unieruchomiona} – nie doskoczysz.");
            if (ab.sneakStep > 0 && dist > 1 && dist <= range + ab.sneakStep)
            {
                var sm = level.ActorAt(target.x, target.y) as MonsterActor;
                if (sm == null || sm.aware) return "Cel cię zauważył – doskakujesz tylko do nieświadomego wroga. Podejdź na sąsiednie pole.";
                if (player.Has("root")) return Substitute("Jesteś {g:unieruchomiony|unieruchomiona} – nie doskoczysz.");
                if (SneakStepSpot(player.Pos, target) == null) return "Obok celu nie ma wolnego pola, na które zdążysz doskoczyć.";
                range += ab.sneakStep;
            }
            if (dist > range) return "Cel poza zasięgiem (" + range + ").";
            if (!level.map.In(target) || !level.map.visible[level.map.I(target.x, target.y)]) return "Nie widzisz celu.";
            if (dist > 1 && !Fov.LineOfSight(level, player.Pos, target)) return "Brak linii strzału.";
            if (ab.target == "enemy")
            {
                var a = level.ActorAt(target.x, target.y);
                if (a == null || a == player) return "Wskaż istotę.";
                if (ArenaAttackBlocked(player, a)) return "Sędzia: celuj w rekwizyty.";
            }
            return null;
        }

        /// <summary>Wolne pole obok celu, na które można wejść jednym krokiem (doskok Ciosu w plecy). Znane pułapki omija.</summary>
        P2? SneakStepSpot(P2 from, P2 target)
        {
            if (P2.Cheb(from, target) != 2) return null;
            P2? best = null; int bestD = int.MaxValue;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var p = new P2(from.x + dx, from.y + dy);
                if ((dx == 0 && dy == 0) || P2.Cheb(p, target) != 1 || !level.map.In(p)) continue;
                if (level.Blocked(p.x, p.y) || level.ActorAt(p.x, p.y) != null || TrapKnown(level.ObjectAt(p.x, p.y))) continue;
                int d = Math.Abs(p.x - target.x) + Math.Abs(p.y - target.y);   // wolimy pole na wprost celu
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        public static bool RequiresRangedWeapon(AbilityDef ab) =>
            ab.kind == "ranged" || ab.reqWeapon == "bow|crossbow";

        public static string WeaponClassName(string cls)
        {
            var parts = cls.Split('|');
            var names = new List<string>();
            foreach (var p in parts)
            {
                switch (p)
                {
                    case "sword": names.Add("miecz"); break; case "axe": names.Add("topór"); break; case "mace": names.Add("obuch"); break;
                    case "dagger": names.Add("sztylet"); break; case "spear": names.Add("włócznia"); break; case "staff": names.Add("kostur"); break;
                    case "bow": names.Add("łuk"); break; case "crossbow": names.Add("kusza"); break; case "fist": names.Add("pięści"); break;
                    default: names.Add(p); break;
                }
            }
            return string.Join(" / ", names);
        }

        /// <summary>Trudność czaru do nauki Magii: cel-wróg, a bez niego najgroźniejszy wróg w pobliżu; czary w spokoju prawie nie uczą.</summary>
        float SpellDifficulty(P2 target)
        {
            if (level == null) return 10;
            var t = level.ActorAt(target.x, target.y);
            if (t != null && t != player && !t.dead && IsHostileToPlayer(t)) return FoeDifficulty(t);
            float best = -1;
            foreach (var a in level.actors) if (!a.dead && a != player && IsHostileToPlayer(a) && P2.Cheb(a.Pos, player.Pos) <= 10) best = Math.Max(best, FoeDifficulty(a));
            return best >= 0 ? best : 10;
        }

        public bool UseAbility(string abilityId, P2 target)
        {
            if (!PlayerCanAct) return false;
            string err = CanUseAbility(abilityId, target, out var ab);
            if (err != null) { Msg(err, MsgType.Bad); return false; }
            var c = state.pc;
            c.energy -= SpellEnergy(ab);
            if (ab.cooldown > 0) c.cooldowns[abilityId] = ab.cooldown;
            if (target.x != player.x) player.flipX = target.x < player.x;
            ExecuteAbility(player, ab, target);
            if (player.dead) return true;
            bool hides = ab.selfEffects.Exists(e => e.status == "stealth");   // Kamuflaż, Zniknięcie – nie zdejmują same skradania
            if (ab.kind == "spell")
            {
                TrainSkill("magic", 0.4f, SpellDifficulty(target));
                AddStrain(ab.element, ab.strain);
                CheckHeresy(ab);
            }
            if (!hides) BreakStealth();
            EndPlayerAction(100);
            return true;
        }

        public void BreakStealth()
        {
            if (player.Has("stealth")) RemoveStatus(player, "stealth");
            if (player.Has("camouflaged")) RemoveStatus(player, "camouflaged");
        }

        /// <summary>Dar magii żywiołów: Znamię kapłańskie albo guślarz. Tylko z nim rzuca się zaklęcia, od których rośnie Piętno.</summary>
        public bool HasMagicGift => state.pc.licences.Count > 0 || (db.professions.TryGetValue(state.pc.profession ?? "", out var pf) && pf.wildMage);

        /// <summary>Czy pokazywać Piętno żywiołów: przy darze magii albo gdy postać ma już jakieś Piętno.</summary>
        public bool ShowStrain
        {
            get
            {
                if (HasMagicGift) return true;
                foreach (var kv in state.pc.strain) if (kv.Value >= 0.5f) return true;
                return false;
            }
        }

        /// <summary>Koszt energii po uwzględnieniu więzi z żywiołem i Rozchwiania guślarza.</summary>
        public int SpellEnergy(AbilityDef ab)
        {
            if (ab == null) return 0;
            if (ab.kind != "spell" || ab.energy <= 0) return ab.energy;
            decimal cost = ab.energy;
            if (state.pc.bonds?.Contains(ab.element) == true) cost *= 0.8m;
            if (stats.StrainChaos) cost *= (decimal)Stats.StrainChaosMult;
            float castCost = stats.Mod("cast_cost");   // Szata adepta: −15% energii na zaklęcia
            if (castCost != 0) cost *= (decimal)Math.Max(0.4f, 1 + castCost);
            return (int)Math.Ceiling(cost);
        }

        public const int StrainOverflowThreshold = 100, StrainOverflowDamage = 10;

        public void AddStrain(string element, float amount)
        {
            if (string.IsNullOrEmpty(element) || element == "death" || amount <= 0) return;
            var c = state.pc;
            bool chaosBefore = stats.StrainChaos;
            float before = U.GetOr(c.strain, element);
            float v = before + amount * stats.StrainMult(element);
            if (before < 40 && v >= 40) Msg(StrainText(element, 1), MsgType.Magic);
            if (before < 70 && v >= 70) Msg(StrainText(element, 2), MsgType.Bad);
            if (v >= StrainOverflowThreshold)
            {
                string scar = "scar_" + element;
                if (!c.scars.Contains(scar))
                {
                    c.scars.Add(scar);
                    var t = db.traits.TryGetValue(scar, out var td) ? td : null;
                    Msg($"Otrzymujesz trwałą bliznę „{t?.name ?? scar}”. {t?.desc}".TrimEnd(), MsgType.Bad);
                    Journal("Nadużycie magii żywiołu (" + GameDB.ElementName(element) + ") naznaczyło moje ciało na zawsze.", announce: false);
                }
                else
                {
                    DamagePlayerRaw(StrainOverflowDamage, "przeciążenie magią");
                    Msg($"Przeciążenie magią odbiera ci {StrainOverflowDamage} PZ.", MsgType.Bad);
                }
                v = StrainOverflowThreshold;
            }
            c.strain[element] = v;
            stats.Recalc();
            if (!chaosBefore && stats.StrainChaos) Msg(db.traits.TryGetValue("strain_chaos", out var ct) ? ct.name + ": " + ct.desc : "Rozchwianie żywiołów.", MsgType.Bad);
        }

        string StrainText(string el, int lvl)
        {
            string k = "strain_" + el + "_" + lvl;
            if (db.traits.TryGetValue(k, out var t)) return t.name + ": " + t.desc;
            return "Piętno żywiołu narasta.";
        }

        float ElementSwitchDamageMultiplier(AbilityDef ab)
        {
            if (ab.kind != "spell" || ab.holy || string.IsNullOrEmpty(ab.element)
                || !(ab.damage?.max > 0 || ab.target == "enemy")) return 1f;
            string previous = state.pc.lastOffensiveSpellElement;
            state.pc.lastOffensiveSpellElement = ab.element;
            return previous != null && previous != ab.element ? 1f + stats.Mod("dmg_element_switch") : 1f;
        }

        public void ExecuteAbility(Actor caster, AbilityDef ab, P2 target, int throwQuality = 0)
        {
            bool isPlayer = caster == player;
            float power = 1f;
            if (isPlayer && !string.IsNullOrEmpty(ab.element)) power = stats.SpellPower(ab.element);
            else if (isPlayer && ab.holy) power = stats.PrayerPower;
            else if (!isPlayer) power = (1 + caster.Level * 0.05f) * (caster is MonsterActor am ? am.abilityMult : 1f);
            power *= QualityMultiplier(throwQuality);
            if (isPlayer)
            {
                float alch = U.GetOr(ab.passive, "alchemy_scale");      // Fiolka kwasu, Bomba kasetowa: +0,5% obrażeń za punkt Alchemii
                if (alch > 0) power *= 1 + stats.Skill("alchemy") * alch;
                float str = U.GetOr(ab.passive, "strength_scale");      // broń rzucana: napędza ją ręka (Rzut nożem) – Siła powyżej 5
                if (str > 0) power *= 1 + (stats.Attr("sila") - 5) * str;
            }
            float damagePower = isPlayer ? power * ElementSwitchDamageMultiplier(ab) : power;
            // magia śmierci to grzech wobec każdego boga (poza Kainerem)
            if (isPlayer && ab.element == "death" && !string.IsNullOrEmpty(state.pc.god) && state.pc.god != "kainer") ChangeFaith(-10);
            string damageType = ab.damageTypes.Count > 0 ? ab.damageTypes[rng.Next(ab.damageTypes.Count)] : ab.damage?.type;
            string col = ElementColor(ab.damageTypes.Count > 0 ? damageType : ab.element);
            string detail = ab.damageTypes.Count > 0 ? " (" + GameDB.ElementName(damageType) + ")" : "";
            if (isPlayer || CanSee(caster)) Msg((isPlayer ? "Używasz: " : caster.name + " używa: ") + ab.name + detail + ".", isPlayer ? MsgType.Magic : MsgType.Combat);
            if (caster is MonsterActor dragon && dragon.def.tags.Contains("dragon") && (ab.kind == "spell" || ab.kind == "ranged"))
                Fx("attack", caster.Pos, target);
            // wsparcie sojusznika: wywar leczy, napar z feromonów wprawia bestię w szał
            if (ab.target == "ally")
            {
                var al = level.ActorAt(target.x, target.y) ?? caster;
                if (al != caster) Fx("projectile", caster.Pos, al.Pos, null, col, 0, ab.projectile ?? "orb");
                if (ab.heal > 0) Heal(al, (int)(ab.heal * power), CanSee(al));
                foreach (var e in ab.effects) TryApply(al, e, caster);
                Fx("spell", al.Pos, al.Pos, null, col, 0);
                if (al != caster && CanSee(al) && ab.effects.Exists(e => e.status == "battle_fury")) Msg(al.name + " wpada w szał!", MsgType.Bad);
                return;
            }
            // samoleczenie / buffy
            if (ab.target == "self")
            {
                if (ab.heal > 0) Heal(caster, (int)(ab.heal * power));
                foreach (var e in ab.selfEffects) TryApply(caster, e, caster);
                // „effects” zdolności obszarowej (strach, oślepienie, zamrożenie) trafiają wrogów wokół – nie rzucającego
                if (ab.radius == 0) foreach (var e in ab.effects) TryApply(caster, e, caster);
                if (ab.radius > 0) AreaEffect(caster, ab, caster.Pos, damagePower, col, true, damageType);
                if (ab.breakPursuit) BreakPursuit();
                CreateWard(caster, ab);
                Fx("spell", caster.Pos, caster.Pos, null, col, Math.Max(1, ab.radius));
                return;
            }
            // Cios w plecy: nieświadomy cel 2 pola dalej – krok i cios w tej samej akcji, zanim cel zdąży się odwrócić
            if (ab.sneakStep > 0 && P2.Cheb(caster.Pos, target) > 1)
            {
                var spot = SneakStepSpot(caster.Pos, target);
                if (spot.HasValue)
                {
                    var from = caster.Pos;
                    caster.x = spot.Value.x; caster.y = spot.Value.y;
                    Fx("dash", from, caster.Pos, null, "#ffffff");
                    if (TriggerTrap(level.ObjectAt(caster.x, caster.y), caster)) return;
                }
            }
            // szarża
            if (ab.moveTo > 0)
            {
                var from = caster.Pos;
                var line = U.Line(from, target);
                bool interrupted = false;
                foreach (var p in line)
                {
                    if (p == target) break;
                    if (level.Blocked(p.x, p.y) || level.ActorAt(p.x, p.y) != null) break;
                    var trap = level.ObjectAt(p.x, p.y);
                    if (!isPlayer && ArmedTrap(trap)) break;
                    caster.x = p.x; caster.y = p.y;
                    if (TriggerTrap(trap, caster)) { interrupted = true; break; }
                }
                if (!caster.dead && caster.Pos != from) Fx("dash", from, caster.Pos, actorUid: caster.uid);
                if (interrupted) return;
            }
            switch (ab.kind)
            {
                case "melee":
                    {
                        var t = level.ActorAt(target.x, target.y);
                        if (t != null && P2.Cheb(caster.Pos, t.Pos) <= 1)
                        {
                            if (ab.radius > 0) { foreach (var a in level.actors.ToArray()) if (!a.dead && a != caster && P2.Cheb(a.Pos, caster.Pos) <= ab.radius && (a == t || AreHostileOrPlayerTarget(caster, a))) Attack(caster, a, ab); }
                            else Attack(caster, t, ab);
                        }
                        else if (ab.radius > 0)
                        {
                            foreach (var a in level.actors.ToArray()) if (!a.dead && a != caster && P2.Cheb(a.Pos, caster.Pos) <= ab.radius && AreHostileOrPlayerTarget(caster, a)) Attack(caster, a, ab);
                        }
                        else if (isPlayer) Msg("Cios trafia w powietrze.", MsgType.Info);
                        foreach (var e in ab.selfEffects) TryApply(caster, e, caster);
                        break;
                    }
                case "ranged":
                    {
                        int shots = Math.Max(1, (int)U.GetOr(ab.passive, "shots", 1));
                        for (int i = 0; i < shots; i++)
                        {
                            var t = level.ActorAt(target.x, target.y);
                            if (t == null || t.dead) break;
                            if (isPlayer && !ConsumeAmmo()) break;
                            Fx("projectile", caster.Pos, target, null, "#e8d8a0", 0, ab.projectile ?? "arrow");
                            Attack(caster, t, ab, true);
                            if (U.GetOr(ab.passive, "pierce") > 0)   // Strzał przebijający: pocisk leci dalej i trafia drugi cel w linii
                            {
                                var behind = PierceTarget(caster, target);
                                if (behind != null) { Fx("projectile", target, behind.Pos, null, "#e8d8a0", 0, ab.projectile ?? "arrow"); Attack(caster, behind, ab, true); }
                            }
                        }
                        foreach (var e in ab.selfEffects) TryApply(caster, e, caster);
                        break;
                    }
                case "spell":
                case "throw":
                    {
                        if (isPlayer && ab.ammo > 0) { var ws0 = stats.WeaponStats; if (!string.IsNullOrEmpty(ws0.ammo)) RemoveAmmo(ws0.ammo, ab.ammo); }
                        if (ab.target == "line")
                        {
                            var line = U.Line(caster.Pos, target);
                            int n = 0;
                            foreach (var p in line)
                            {
                                if (++n > ab.range) break;
                                if (level.Opaque(p.x, p.y)) break;
                                var a = level.ActorAt(p.x, p.y);
                                if (a != null && a != caster) SpellHit(caster, a, ab, damagePower, damageType, throwQuality);
                                Fx("spell", p, p, null, col, 0);
                            }
                        }
                        else if (ab.radius > 0 || ab.target == "tile")
                        {
                            Fx("projectile", caster.Pos, target, null, col, 0, ab.projectile ?? "orb");
                            bool excludeCaster = caster is MonsterActor && ab.windup > 0;
                            AreaEffect(caster, ab, target, damagePower, col, excludeCaster, damageType, throwQuality);
                            int bomblets = (int)U.GetOr(ab.passive, "bomblets");
                            if (bomblets > 0) ClusterBomblets(caster, ab, target, power, col, damageType, bomblets, throwQuality);
                        }
                        else
                        {
                            var a = level.ActorAt(target.x, target.y);
                            Fx("projectile", caster.Pos, target, null, col, 0, ab.projectile ?? "orb");
                            if (a != null) SpellHit(caster, a, ab, damagePower, damageType, throwQuality);
                        }
                        if (ab.heal > 0 && ab.target != "self")
                        {
                            var a = level.ActorAt(target.x, target.y);
                            if (a != null) Heal(a, (int)(ab.heal * power));
                        }
                        foreach (var e in ab.selfEffects) TryApply(caster, e, caster);
                        if (!string.IsNullOrEmpty(ab.summon)) SpawnSummon(caster, ab.summon, target);
                        break;
                    }
            }
        }

        /// <summary>Zniknięcie: każdy, kto cię ścigał, traci ślad (musi cię znów wypatrzyć – a przez chwilę widzi cię tylko tuż obok).</summary>
        void BreakPursuit()
        {
            int lost = 0;
            foreach (var a in level.actors)
                if (a is MonsterActor m && !m.dead && m.aware && !(m.summoned && m.faction == Faction.Player)) { m.aware = false; m.lostTurns = 99; m.lastSeen = m.Pos; lost++; }
            if (lost > 0) Msg("Znikasz w cieniu – wrogowie tracą twój ślad.", MsgType.Good);
        }

        bool AreHostileOrPlayerTarget(Actor caster, Actor a)
        {
            if (caster == player) return IsHostileToPlayer(a);   // wrogowie – bez własnych przywołańców i niesprowokowanych zwierząt
            return AreHostile(caster, a) || a == player;
        }

        /// <summary>Drugi cel w linii za trafionym: pierwszy wróg za celem na przedłużeniu toru strzału, w zasięgu broni (Strzał przebijający).</summary>
        Actor PierceTarget(Actor caster, P2 target)
        {
            int range = caster == player ? Math.Max(2, stats.WeaponStats.range) : 8;
            int dx = target.x - caster.x, dy = target.y - caster.y;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (steps == 0) return null;
            var far = new P2(caster.x + (int)Math.Round((double)dx * range / steps), caster.y + (int)Math.Round((double)dy * range / steps));
            int reach = P2.Cheb(caster.Pos, target);
            foreach (var p in U.Line(caster.Pos, far))
            {
                if (level.Opaque(p.x, p.y)) break;
                if (P2.Cheb(caster.Pos, p) <= reach) continue;
                var a = level.ActorAt(p.x, p.y);
                if (a != null && !a.dead && a != caster && AreHostileOrPlayerTarget(caster, a)) return a;
            }
            return null;
        }

        /// <summary>Bomba kasetowa: po głównym wybuchu rozpryskują się mniejsze ładunki – każdy w losowym polu do 2 od środka, z promieniem 1 i 40% mocy (bez statusów).</summary>
        void ClusterBomblets(Actor caster, AbilityDef ab, P2 center, float power, string col, string damageType, int count, int throwQuality)
        {
            var spots = new List<P2>();
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var p = new P2(center.x + dx, center.y + dy);
                    if (level.Blocked(p.x, p.y) || !Fov.LineOfSight(level, center, p)) continue;
                    spots.Add(p);
                }
            if (spots.Count == 0) return;
            for (int i = 0; i < count; i++)
            {
                var spot = spots[rng.Next(spots.Count)];
                Fx("projectile", center, spot, null, col, 0, ab.projectile ?? "orb");
                Fx("spell", spot, spot, null, col, 1);
                foreach (var a in level.actors.ToArray())
                {
                    if (a.dead || P2.Cheb(a.Pos, spot) > 1 || !Fov.LineOfSight(level, spot, a.Pos) && a.Pos != spot) continue;
                    if (!AreHostileOrPlayerTarget(caster, a)) continue;
                    SpellHit(caster, a, ab, power * ClusterBombletPower, damageType, throwQuality, noEffects: true);
                }
            }
        }
        public const float ClusterBombletPower = 0.4f;

        void AreaEffect(Actor caster, AbilityDef ab, P2 center, float power, string col, bool excludeCaster, string damageType, int throwQuality = 0)
        {
            Fx("spell", center, center, null, col, Math.Max(1, ab.radius));
            foreach (var a in level.actors.ToArray())
            {
                if (a.dead) continue;
                if (excludeCaster && a == caster) continue;
                if (P2.Cheb(a.Pos, center) > ab.radius) continue;
                if (!Fov.LineOfSight(level, center, a.Pos) && a.Pos != center) continue;
                if (ab.target == "self" && !AreHostileOrPlayerTarget(caster, a)) continue;
                SpellHit(caster, a, ab, power, damageType, throwQuality);
            }
        }

        /// <summary>Uniki zaklęć: tylko pociski jednoosobowe (kind „spell”, cel „enemy”, promień 0). Gracz trafia z szansą 85 + Magia×0,15 − unik celu (30–95%),
        /// istota 90 − unik celu×0,5 (30–95%). Zaklęcia obszarowe, linie i rzuty (fiolki, bomby) trafiają zawsze.</summary>
        public float SpellHitChance(Actor caster, Actor a, AbilityDef ab)
        {
            if (ab.kind != "spell" || ab.radius != 0 || ab.target != "enemy" || ab.noDodge || a == caster) return 100f;
            int eva = ActorEvasion(a);
            float chance = caster == player ? 85 + stats.Skill("magic") * 0.15f - eva : 90 - eva * 0.5f;
            return Math.Max(30f, Math.Min(MaxRollPercent, chance));
        }

        bool DodgesSpell(Actor caster, Actor a, AbilityDef ab)
        {
            float chance = SpellHitChance(caster, a, ab);
            if (chance >= 100f) return false;
            Wake(a, caster);
            if (rng.Next(100) < chance) return false;
            Fx("miss", caster.Pos, a.Pos, "unik", "#bbbbbb");
            if (caster == player) Msg(a.name + " unika zaklęcia: " + ab.name + ".", MsgType.Combat);
            else if (a == player) { Msg("Unikasz zaklęcia: " + ab.name + ".", MsgType.Good); PlayerDodged(); }
            return true;
        }

        public float VolleyDamage(AbilityDef ab, int weaponDamage)
            => weaponDamage * stats.RangedMult * ab.dmgMult;

        void SpellHit(Actor caster, Actor a, AbilityDef ab, float power, string damageType, int throwQuality, bool noEffects = false)
        {
            if (ArenaAttackBlocked(caster, a)) return;
            if (ab.damage != null && ab.damage.max > 0 && ab.unholyOnly && !IsUnholy(a))
            {
                // woda święcona: żywym nie szkodzi (i nie budzi ani nie prowokuje – to tylko woda)
                if (caster == player && a != player && CanSee(a)) Msg(ab.name.Replace("Rzut: ", "") + " nie szkodzi żywym (" + a.name + ").", MsgType.Info);
                return;
            }
            if (DodgesSpell(caster, a, ab)) return;   // uniki zaklęć – zręczni potrafią odskoczyć od pocisku jednoosobowego
            bool volley = caster == player && ab.id == "volley";
            if (volley || ab.damage != null && ab.damage.max > 0)
            {
                Wake(a, caster);
                float dmg;
                if (volley)
                {
                    var weapon = stats.WeaponStats;
                    dmg = VolleyDamage(ab, rng.Range(weapon.min, weapon.max)) * LongShotDamageMultiplier(a);
                }
                else dmg = rng.Range(ab.damage.min, ab.damage.max);
                dmg *= power;
                if (caster == player && rng.Next(100) < stats.Crit / 2) dmg *= 1.5f;
                int d = ApplyDamage(a, dmg, damageType, caster);
                if (caster == player) Msg(ab.name + (d > 0 ? " rani: " + a.name + " (" + d + ")." : " nie zadaje obrażeń (" + a.name + ")."), MsgType.Combat);
                float drain = U.GetOr(ab.passive, "drain");
                if (drain > 0 && d > 0 && !caster.dead) Heal(caster, Math.Max(1, (int)Math.Round(d * drain)), caster == player);
                else if (a == player && d > 0) Msg(ab.name + " rani cię za " + d + ".", MsgType.Damage);
                else if (a == player && caster != player) Msg(ab.name + " nie zadaje ci obrażeń.", MsgType.Combat);
            }
            if (a.dead || noEffects) return;
            foreach (var e in ab.effects) TryApply(a, e, caster, throwQuality);
            TryAbilityKnockback(caster, a, ab);
        }

        public static string ElementColor(string el)
        {
            switch (el)
            {
                case "fire": return "#ff7a2a"; case "ice": return "#aeeeff"; case "water": return "#3c8dff";
                case "earth": return "#b8894a"; case "air": return "#f4f4a0"; case "death": return "#9a5cff";
                default: return "#ffffff";
            }
        }

        bool ConsumeAmmo()
        {
            var ws = stats.WeaponStats;
            shotAmmo = null;
            if (string.IsNullOrEmpty(ws.ammo)) return true;
            var id = AmmoInUse(ws.ammo);
            if (id == null || !RemoveItem(id, 1)) { Msg("Skończyła się amunicja.", MsgType.Bad); return false; }
            shotAmmo = db.Item(id);
            return true;
        }

        /// <summary>Strzał zwykły bronią dystansową (klik na cel).</summary>
        public bool ShootAt(P2 target)
        {
            if (!PlayerCanAct) return false;
            var ws = stats.WeaponStats;
            if (ws.range <= 1) return false;
            var t = level.ActorAt(target.x, target.y);
            if (t == null || t == player) return false;
            if (ArenaAttackBlocked(player, t)) { Msg("Sędzia: celuj w rekwizyty.", MsgType.Info); return false; }
            if (ArenaForbids("ranged") is string arenaRule) { Msg(arenaRule, MsgType.Bad); return false; }
            if (P2.Cheb(player.Pos, target) > ws.range) { Msg("Cel poza zasięgiem.", MsgType.Bad); return false; }
            if (!Fov.LineOfSight(level, player.Pos, target)) { Msg("Brak linii strzału.", MsgType.Bad); return false; }
            if (!ConsumeAmmo()) return false;
            player.flipX = target.x < player.x;
            string projectile = ws.ammo == "powder_shot" ? "bullet" : ws.cls == "crossbow" ? "bolt" : "arrow";
            Fx("projectile", player.Pos, target, null, "#e8d8a0", 0, projectile);
            Attack(player, t, null, true);
            BreakStealth();
            EndPlayerAction(100);
            return true;
        }
    }

    static class ArrExt
    {
        public static bool Contains(this string[] arr, string s) { foreach (var x in arr) if (x == s) return true; return false; }
    }
}
