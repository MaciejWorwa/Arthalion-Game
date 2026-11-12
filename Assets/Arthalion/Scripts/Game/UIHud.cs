// Arthalion RPG - HUD: paski życia/energii/Piętna, czas i pora roku, dziennik zdarzeń, pasek zdolności, podpowiedzi, mapa świata.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        void DrawGameUI()
        {
            if (game.state == null) return;
            bool world = game.state.mode == "world";
            DrawFloats();
            if (world) DrawWorldHud(); else DrawLocalHud();
            switch (panel)
            {
                case Panel.Inventory: DrawInventory(); break;
                case Panel.Character: DrawCharacter(); break;
                case Panel.Abilities: DrawAbilities(); break;
                case Panel.Journal: DrawJournal(); break;
                case Panel.Bestiary: DrawBestiary(); break;
                case Panel.Dialogue: DrawDialogue(); break;
                case Panel.Shop: DrawShop(); break;
                case Panel.Craft: DrawCraft(); break;
                case Panel.Rest: DrawRest(); break;
                case Panel.Altar: DrawAltar(false); break;
                case Panel.KainerAltar: DrawAltar(true); break;
                case Panel.Contracts: DrawContracts(); break;
                case Panel.Book: DrawBook(); break;
                case Panel.Train: DrawTrain(); break;
                case Panel.LearnFragment: DrawLearnFragment(); break;
                case Panel.TravelEvent: DrawTravelEvent(); break;
                case Panel.Death: DrawDeath(); break;
                case Panel.Victory: DrawVictory(); break;
                case Panel.Pause: DrawPause(); break;
                case Panel.SaveLoad: DrawSaveLoad(); break;
                case Panel.Options: DrawOptions(); break;
                case Panel.Help: DrawHelp(); break;
                case Panel.Prophecy: DrawProphecy(); break;
            }
            if (levelUpFlash > 0) GUI.Label(new Rect(0, VH * 0.22f, VW, 50), UIStyle.Col("AWANS! Poziom " + game.state.pc.level + " – (C) atrybuty, (K) talenty", UIStyle.gold), new GUIStyle(UIStyle.centerBig) { fontSize = 26 });
            DrawTooltip();
        }

        // ------------------------------------------------------------------ pływające liczby i dymki NPC
        GUIStyle floatStyle, floatShadow, bubbleStyle;
        void DrawFloats()
        {
            if (game.state.mode != "local" || view == null) return;
            if (floatStyle == null)
            {
                floatStyle = new GUIStyle(UIStyle.labelBold) { alignment = TextAnchor.MiddleCenter, fontSize = 16, wordWrap = false };
                floatShadow = new GUIStyle(floatStyle) { normal = { textColor = Color.black } };
                bubbleStyle = new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 13, normal = { textColor = new Color(0.12f, 0.1f, 0.08f) } };
            }
            foreach (var f in view.floats)
            {
                var sp = cam.WorldToScreenPoint(f.pos);
                float x = sp.x / guiScale, y = (UnityEngine.Screen.height - sp.y) / guiScale;
                // „wyskok”: liczba zaczyna duża i szybko wraca do zwykłego rozmiaru
                float pop = 1f + 0.7f * (1f - Mathf.Clamp01(f.t / 0.14f));
                int fs = Mathf.RoundToInt((f.big ? 18 : 14) * pop);
                floatStyle.fontSize = floatShadow.fontSize = fs;
                var r = new Rect(x - 80, y - 20, 160, 40);
                float a = 1f - Mathf.Clamp01((f.t - f.life * 0.6f) / (f.life * 0.4f));
                GUI.color = new Color(0, 0, 0, a * 0.85f);
                GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), f.text, floatShadow);
                GUI.Label(new Rect(r.x - 1, r.y + 1, r.width, r.height), f.text, floatShadow);
                GUI.color = new Color(f.color.r, f.color.g, f.color.b, a);
                GUI.Label(r, f.text, floatStyle);
                GUI.color = Color.white;
            }
            foreach (var b in view.bubbles)
            {
                if (panel == Panel.Dialogue) break;
                var sp = cam.WorldToScreenPoint(b.pos);
                float x = sp.x / guiScale, y = (UnityEngine.Screen.height - sp.y) / guiScale;
                float w = Mathf.Min(240f, 30f + b.text.Length * 6.5f);
                float h = bubbleStyle.CalcHeight(new GUIContent(b.text), w - 16) + 10;
                float a = Mathf.Clamp01(b.t / 0.15f) * (1f - Mathf.Clamp01((b.t - (b.life - 0.4f)) / 0.4f));
                float rise = (1f - Mathf.Clamp01(b.t / 0.15f)) * 6f;
                var r = new Rect(x - w / 2, y - h - 6 + rise, w, h);
                GUI.color = new Color(0, 0, 0, a * 0.35f);
                GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width, r.height), SpriteLib.White);
                GUI.color = new Color(0.96f, 0.93f, 0.84f, a * 0.95f);
                GUI.DrawTexture(r, SpriteLib.White);
                GUI.DrawTexture(new Rect(x - 4, r.yMax, 8, 3), SpriteLib.White);
                GUI.DrawTexture(new Rect(x - 2, r.yMax + 3, 4, 3), SpriteLib.White);
                GUI.color = new Color(0.35f, 0.28f, 0.2f, a);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1), SpriteLib.White);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1, r.width, 1), SpriteLib.White);
                GUI.DrawTexture(new Rect(r.x, r.y, 1, r.height), SpriteLib.White);
                GUI.DrawTexture(new Rect(r.xMax - 1, r.y, 1, r.height), SpriteLib.White);
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(r.x + 8, r.y + 5, r.width - 16, r.height - 10), b.text, bubbleStyle);
                GUI.color = Color.white;
            }
        }

        // ------------------------------------------------------------------ HUD lokalny
        void DrawLocalHud()
        {
            var c = game.state.pc;
            var stt = game.stats;
            // lewy górny: postać
            var r = new Rect(8, 8, 300, 128);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            UIStyle.Icon(new Rect(r.x + 8, r.y + 8, 48, 48), PlayerSprite());
            GUI.Label(new Rect(r.x + 62, r.y + 6, 230, 22), "<b>" + c.name + "</b>  poz. " + c.level, UIStyle.label);
            UIStyle.Bar(new Rect(r.x + 62, r.y + 30, 228, 16), c.hp / (float)stt.MaxHp, new Color(0.75f, 0.12f, 0.12f), "Życie " + c.hp + "/" + stt.MaxHp);
            UIStyle.Bar(new Rect(r.x + 62, r.y + 48, 228, 14), c.energy / (float)stt.MaxEnergy, new Color(0.25f, 0.4f, 0.85f), "Energia " + c.energy + "/" + stt.MaxEnergy);
            UIStyle.Bar(new Rect(r.x + 62, r.y + 64, 228, 6), c.xp / (float)game.XpForLevel(c.level), new Color(0.85f, 0.75f, 0.3f));
            // piętno
            float sx = r.x + 8;
            for (int i = 0; i < GameDB.Elements.Length; i++)
            {
                string el = GameDB.Elements[i];
                float v = U.GetOr(c.strain, el);
                var br = new Rect(sx + i * 58, r.y + 76, 54, 10);
                UIStyle.Bar(br, v / 100f, SpriteLib.Hex(Game.ElementColor(el)));
                if (br.Contains(Event.current.mousePosition)) tooltipText = "Piętno: " + GameDB.ElementNames[i] + " " + (int)v + "/100\nPrzy 40 i 70 pojawiają się skutki uboczne, przy 100 – trwała przemiana ciała.";
            }
            // stany
            string conds = "";
            if (c.food < 20) conds += UIStyle.Col(c.food <= 0 ? "Wygłodzenie " : "Głód ", UIStyle.bad);
            if (c.fatigue >= 75) conds += UIStyle.Col(c.fatigue >= 95 ? "Wyczerpanie " : "Zmęczenie ", UIStyle.bad);
            if (c.heresy > 0) conds += UIStyle.Col("Herezja " + (int)c.heresy + " ", c.heresy >= 30 ? UIStyle.bad : UIStyle.dim);
            if (c.kainerMarks > 0) conds += UIStyle.Col("Piętno Kainera " + c.kainerMarks + "/3 ", UIStyle.magic);
            if (game.player.Has("stealth")) conds += UIStyle.Col("Skradanie ", UIStyle.dim);
            GUI.Label(new Rect(r.x + 8, r.y + 90, r.width - 16, 20), conds, UIStyle.labelSmall);
            // statusy
            float stx = r.x + 8;
            foreach (var s in game.player.statuses)
            {
                var sd = db.Status(s.id);
                if (sd == null || s.id == "stealth") continue;
                var sr = new Rect(stx, r.y + 108, 18, 14);
                GUI.color = SpriteLib.Hex(sd.color);
                GUI.DrawTexture(sr, SpriteLib.White);
                GUI.color = Color.white;
                if (sr.Contains(Event.current.mousePosition)) tooltipText = "<b>" + sd.name + "</b>" + (s.turns < 9999 ? " (" + s.turns + " tur)" : "") + "\n" + sd.desc;
                stx += 22;
                if (stx > r.xMax - 20) break;
            }
            // prawy górny: czas
            var tr = new Rect(VW - 318, 8, 310, 84);
            UIRect(tr);
            GUI.Box(tr, "", UIStyle.panelDark);
            var t = game.state.time;
            GUI.Label(new Rect(tr.x + 10, tr.y + 6, 290, 20), "<b>" + (game.level.name ?? "") + "</b>", UIStyle.label);
            GUI.Label(new Rect(tr.x + 10, tr.y + 26, 290, 20), Calendar.ClockString(t) + " · " + Calendar.TimeOfDayName(t) + " · " + Calendar.DateString(t), UIStyle.labelSmall);
            var god = db.God(Calendar.SeasonGodId(t));
            GUI.Label(new Rect(tr.x + 10, tr.y + 44, 290, 20), UIStyle.Col(Calendar.Season(t) + " (" + god?.name + ")", SpriteLib.Hex(god?.color ?? "#ffffff")) + " · Księżyc: " + Calendar.MoonName(t), UIStyle.labelSmall);
            GUI.Label(new Rect(tr.x + 10, tr.y + 62, 290, 20), UIStyle.Col(c.gold + " " + db.config.currencyShort, UIStyle.gold) + "   Udźwig " + stt.CarryWeight().ToString("0") + "/" + stt.CarryCapacity().ToString("0") + " kg", UIStyle.labelSmall);
            var fest = game.CurrentFestival();
            if (fest != null) GUI.Label(new Rect(tr.x, tr.yMax + 2, tr.width, 20), UIStyle.Col("Święto: " + fest.name, UIStyle.gold), UIStyle.labelSmall.Clone(TextAnchor.MiddleRight));
            DrawLog();
            DrawHotbar();
            DrawMenuButtons();
            // podpowiedź pod kursorem
            if (hoverTile != null && panel == Panel.None) HoverInfo(hoverTile.Value);
            if (targeting != null)
            {
                string tn = targeting == "shoot" ? "Strzał" : targeting.StartsWith("throw:") ? "Rzut: " + db.ItemName(targeting.Substring(6)) : db.Ability(targeting)?.name;
                GUI.Label(new Rect(0, 140, VW, 26), UIStyle.Col("Wybierz cel: " + tn + "  (LPM – cel, Tab/Enter – najbliższy wróg, PPM/Esc – anuluj)", UIStyle.gold), UIStyle.center);
            }
        }

        string tooltipText;
        void DrawTooltip()
        {
            if (string.IsNullOrEmpty(tooltipText)) return;
            var mp = Event.current.mousePosition;
            var content = new GUIContent(tooltipText);
            float w = 300;
            float h = UIStyle.tooltip.CalcHeight(content, w);
            var r = new Rect(mp.x + 18, mp.y + 12, w, h);
            if (r.xMax > VW) r.x = mp.x - w - 10;
            if (r.yMax > VH) r.y = VH - h - 4;
            GUI.Box(r, content, UIStyle.tooltip);
            if (Event.current.type == EventType.Repaint) tooltipText = null;
        }

        void HoverInfo(P2 t)
        {
            var lv = game.level;
            if (!lv.map.explored[lv.map.I(t.x, t.y)]) return;
            var sb = new System.Text.StringBuilder();
            var a = lv.ActorAt(t.x, t.y);
            if (a != null && (a == game.player || game.CanSee(a)))
            {
                if (a is MonsterActor m)
                {
                    sb.Append("<b>").Append(m.def.name).Append("</b> (poz. ").Append(m.def.level).Append(")  ").Append(m.hp).Append("/").Append(m.maxHp).Append(" PŻ\n");
                    if (!string.IsNullOrEmpty(m.def.desc)) sb.Append(UIStyle.Col(m.def.desc, UIStyle.dim)).Append("\n");
                    if (m.def.tags.Contains("sacred")) sb.Append(UIStyle.Col("Święte stworzenie Pansusa – nie zabijaj!\n", UIStyle.gold));
                    var res = new List<string>();
                    foreach (var kv in m.def.resist) if (Mathf.Abs(kv.Value) >= 0.2f) res.Add(GameDB.DamageTypeName(kv.Key) + (kv.Value > 0 ? " +" : " ") + (int)(kv.Value * 100) + "%");
                    if (res.Count > 0 && U.GetOr(game.state.pc.killsByType, m.def.id) > 0) sb.Append("Odporności: ").Append(string.Join(", ", res)).Append("\n");
                    if (game.IsHostileToPlayer(m) || m.def.ai == "aggressive") sb.Append(UIStyle.Col("Wrogi", UIStyle.bad)); else sb.Append(UIStyle.Col("Neutralny", UIStyle.dim));
                }
                else if (a is NpcActor n) sb.Append("<b>").Append(n.name).Append("</b>\n").Append(n.Title).Append(n.hostile ? UIStyle.Col("\nWrogi!", UIStyle.bad) : "");
                else sb.Append("<b>").Append(game.state.pc.name).Append("</b> (ty)");
            }
            else
            {
                var o = lv.ObjectAt(t.x, t.y);
                if (o != null && !(o.kind == "trap" && !o.used))
                {
                    if (o.kind == "plant" && db.plants.TryGetValue(o.data ?? "", out var pd)) sb.Append("<b>").Append(pd.name).Append("</b>").Append(o.used ? " (zebrana)" : "").Append("\n").Append(UIStyle.Col(pd.desc, UIStyle.dim));
                    else sb.Append("<b>").Append(ObjName(o)).Append("</b>");
                }
                foreach (var gi in lv.items) if (gi.x == t.x && gi.y == t.y) sb.Append("\n").Append(game.StackName(gi.stack));
                if (sb.Length == 0)
                {
                    var f = lv.map.F(t.x, t.y);
                    var g = lv.map.G(t.x, t.y);
                    sb.Append(lv.map.HasF(t.x, t.y) ? f.name : g.name);
                }
            }
            if (sb.Length > 0) tooltipText = sb.ToString();
        }

        string ObjName(MapObject o)
        {
            if (!string.IsNullOrEmpty(o.name)) return o.name;
            switch (o.kind)
            {
                case "door": return o.open ? "Otwarte drzwi" : (o.locked ? "Zamknięte drzwi" : "Drzwi");
                case "chest": return o.open ? "Pusta skrzynia" : "Skrzynia";
                case "stairs_down": return "Zejście w dół";
                case "stairs_up": return game.level.depth == 1 ? "Wyjście na powierzchnię" : "Schody w górę";
                case "altar": return "Ołtarz";
                case "notice": return "Tablica ogłoszeń";
                case "station": return o.data == "alchemy" ? "Stół alchemiczny" : o.data == "forge" ? "Kowadło" : "Stanowisko";
                case "bed": return "Łóżko";
                case "well": return "Studnia";
                case "campfire": return "Ognisko";
                case "mine": return o.used ? "Wyczerpana żyła" : "Żyła rudy";
                case "portal": return "Światło";
                case "trap": return "Pułapka";
            }
            return o.kind;
        }

        void DrawLog()
        {
            float w = Mathf.Min(560, VW * 0.42f), h = 150;
            var r = new Rect(8, VH - h - 8, w, h);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            float y = r.yMax - 8;
            for (int i = game.log.Count - 1; i >= 0 && y > r.y + 6; i--)
            {
                var m = game.log[i];
                var content = new GUIContent(UIStyle.Col(m.text, UIStyle.MsgColor(m.type)));
                float lh = UIStyle.log.CalcHeight(content, w - 16);
                y -= lh;
                if (y < r.y + 4) break;
                GUI.Label(new Rect(r.x + 8, y, w - 16, lh), content, UIStyle.log);
            }
        }

        void DrawHotbar()
        {
            var c = game.state.pc;
            float s = 48, gap = 4;
            float w = 10 * (s + gap) + 8;
            var r = new Rect((VW - w) / 2 + 60, VH - s - 22, w, s + 16);
            if (r.x < 580) r.x = Mathf.Min(VW - w - 8, 580);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            for (int i = 0; i < 10; i++)
            {
                var sr = new Rect(r.x + 6 + i * (s + gap), r.y + 8, s, s);
                GUI.Box(sr, "", UIStyle.slot);
                string h = i < c.hotbar.Count ? c.hotbar[i] : "";
                if (!string.IsNullOrEmpty(h))
                {
                    if (h.StartsWith("a:"))
                    {
                        var ab = db.Ability(h.Substring(2));
                        if (ab != null)
                        {
                            UIStyle.Icon(new Rect(sr.x + 4, sr.y + 4, s - 8, s - 8), SpriteLib.Get("icons", ab.icon));
                            int cd = U.GetOr(c.cooldowns, ab.id);
                            bool noEn = c.energy < ab.energy;
                            if (cd > 0 || noEn)
                            {
                                GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(sr, SpriteLib.White); GUI.color = Color.white;
                                if (cd > 0) GUI.Label(sr, cd.ToString(), UIStyle.centerBig);
                            }
                            if (sr.Contains(Event.current.mousePosition)) tooltipText = AbilityTip(ab);
                        }
                    }
                    else if (h.StartsWith("i:"))
                    {
                        var d = db.Item(h.Substring(2));
                        if (d != null)
                        {
                            UIStyle.Icon(new Rect(sr.x + 4, sr.y + 4, s - 8, s - 8), SpriteLib.Get("items", d.icon));
                            int n = game.CountItem(d.id);
                            GUI.Label(new Rect(sr.x, sr.yMax - 18, s - 3, 16), n.ToString(), UIStyle.labelSmall.Clone(TextAnchor.LowerRight));
                            if (n == 0) { GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(sr, SpriteLib.White); GUI.color = Color.white; }
                            if (sr.Contains(Event.current.mousePosition)) tooltipText = ItemTip(d, 0);
                        }
                    }
                }
                GUI.Label(new Rect(sr.x + 2, sr.y, 20, 16), ((i + 1) % 10).ToString(), new GUIStyle(UIStyle.labelSmall) { fontSize = 11, normal = { textColor = UIStyle.gold } });
                if (Event.current.type == EventType.MouseDown && sr.Contains(Event.current.mousePosition))
                {
                    if (Event.current.button == 1 && i < c.hotbar.Count) c.hotbar[i] = "";
                    else UseHotbar(i);
                    Event.current.Use();
                }
            }
        }

        void DrawMenuButtons()
        {
            string[] labels = { "Ekwipunek (I)", "Postać (C)", "Zdolności (K)", "Dziennik (J)", "Odpoczynek (R)", "Menu (Esc)" };
            Panel[] panels = { Panel.Inventory, Panel.Character, Panel.Abilities, Panel.Journal, Panel.Rest, Panel.Pause };
            float w = 132, h = 30;
            var r = new Rect(VW - w - 8, VH - (h + 4) * labels.Length - 8, w, (h + 4) * labels.Length);
            UIRect(r);
            for (int i = 0; i < labels.Length; i++)
            {
                var c = game.state.pc;
                string l = labels[i];
                if (panels[i] == Panel.Character && c.attrPoints > 0) l = "Postać (C) +" + c.attrPoints;
                if (panels[i] == Panel.Abilities && c.talentPoints > 0) l = "Zdolności (K) +" + c.talentPoints;
                if (GUI.Button(new Rect(r.x, r.y + i * (h + 4), w, h), l, panel == panels[i] ? UIStyle.buttonSel : UIStyle.buttonSmall)) Toggle(panels[i]);
            }
        }

        public string AbilityTip(AbilityDef ab)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(ab.name).Append("</b>");
            if (!string.IsNullOrEmpty(ab.element)) sb.Append(" ").Append(UIStyle.Col("[" + GameDB.ElementName(ab.element) + "]", SpriteLib.Hex(Game.ElementColor(ab.element))));
            sb.Append("\n").Append(ab.desc);
            if (ab.kind != "passive")
            {
                sb.Append("\n");
                if (ab.energy > 0) sb.Append("Energia: ").Append(ab.energy).Append("  ");
                if (ab.cooldown > 0) sb.Append("Odnowienie: ").Append(ab.cooldown).Append(" tur  ");
                if (ab.range > 1) sb.Append("Zasięg: ").Append(ab.range).Append("  ");
                if (ab.strain > 0) sb.Append(UIStyle.Col("Piętno: +" + ab.strain, UIStyle.bad));
                if (ab.damage != null && ab.damage.max > 0) sb.Append("\nObrażenia: ").Append(ab.damage.min).Append("–").Append(ab.damage.max).Append(" (").Append(GameDB.DamageTypeName(ab.damage.type)).Append(")");
                if (ab.dmgMult != 1f && ab.kind != "spell") sb.Append("\nMnożnik obrażeń broni: ×").Append(ab.dmgMult.ToString("0.0#"));
                if (ab.kind == "spell" && ab.hostileMagic && !string.IsNullOrEmpty(ab.element) && !game.state.pc.licences.Contains(ab.element)) sb.Append("\n").Append(UIStyle.Col("Bez Znamienia – czarowanie przy świadkach to herezja.", UIStyle.bad));
            }
            if (ab.reqLevel > 1) sb.Append("\nWymagany poziom: ").Append(ab.reqLevel);
            return sb.ToString();
        }

        public string ItemTip(ItemDef d, int q)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(UIStyle.Col(d.name, UIStyle.RarityColor(d.rarity))).Append("</b>");
            if (q > 0) sb.Append(UIStyle.Col(" (jakość " + new string('★', q) + ")", UIStyle.gold));
            if (!string.IsNullOrEmpty(d.desc)) sb.Append("\n").Append(d.desc);
            if (d.weapon != null)
            {
                sb.Append("\nObrażenia: ").Append(d.weapon.min).Append("–").Append(d.weapon.max).Append(" ").Append(GameDB.DamageTypeName(d.weapon.type));
                if (d.weapon.range > 1) sb.Append(", zasięg ").Append(d.weapon.range);
                if (d.weapon.twoHanded) sb.Append(", dwuręczna");
                if (d.weapon.acc != 0) sb.Append(", celność +").Append(d.weapon.acc);
                if (d.weapon.crit != 0) sb.Append(", kryt. +").Append(d.weapon.crit).Append("%");
                if (d.weapon.armorPen > 0) sb.Append(", przebicie ").Append((int)(d.weapon.armorPen * 100)).Append("%");
                if (!string.IsNullOrEmpty(d.weapon.ammo)) sb.Append("\nAmunicja: ").Append(db.ItemName(d.weapon.ammo));
            }
            if (d.armor != null)
            {
                if (d.armor.armor > 0) sb.Append("\nPancerz: ").Append(d.armor.armor);
                if (d.armor.block > 0) sb.Append("  Blok: ").Append(d.armor.block).Append("%");
                if (d.armor.evasionPenalty > 0) sb.Append("  Unik −").Append(d.armor.evasionPenalty);
                foreach (var kv in d.armor.resist) sb.Append("\nOdporność (").Append(GameDB.DamageTypeName(kv.Key)).Append("): +").Append((int)(kv.Value * 100)).Append("%");
            }
            foreach (var kv in d.mods) sb.Append("\n").Append(ModName(kv.Key)).Append(": ").Append(kv.Value > 0 ? "+" : "").Append(Math.Abs(kv.Value) < 1 ? ((int)(kv.Value * 100)) + "%" : kv.Value.ToString("0"));
            if (d.use != null)
            {
                if (d.use.heal > 0) sb.Append("\nLeczy: ").Append(d.use.heal);
                if (d.use.energy > 0) sb.Append("\nEnergia: +").Append(d.use.energy);
                if (d.use.food > 0) sb.Append("\nSytość: +").Append(d.use.food);
                foreach (var s in d.use.statuses) { var sd = db.Status(s.status); if (sd != null) sb.Append("\n").Append(UIStyle.Col(sd.name, UIStyle.good)).Append(" (").Append(s.duration).Append(" tur)"); }
                if (d.use.cure.Count > 0) { sb.Append("\nLeczy: "); foreach (var cu in d.use.cure) sb.Append(db.Status(cu)?.name ?? cu).Append(" "); }
                if (!string.IsNullOrEmpty(d.use.throwAbility)) sb.Append("\n").Append(UIStyle.Col("Rzucana – wskaż cel.", UIStyle.gold));
            }
            if (d.categories.Count > 0) sb.Append("\n").Append(UIStyle.Col("Alchemia: " + string.Join(" · ", d.categories), UIStyle.magic));
            if (d.tags.Contains("giant")) sb.Append("\n").Append(UIStyle.Col("Tylko dla Drimharów.", UIStyle.dim));
            if (d.tags.Contains("forbidden")) sb.Append("\n").Append(UIStyle.Col("Zakazane!", UIStyle.bad));
            sb.Append("\n").Append(UIStyle.Col("Wartość: " + d.value + " " + db.config.currencyShort + "   Waga: " + d.weight.ToString("0.##") + " kg", UIStyle.dim));
            if (!string.IsNullOrEmpty(d.wiki)) sb.Append("\n").Append(UIStyle.Col("Wiki: " + d.wiki, UIStyle.dim));
            return sb.ToString();
        }

        public static string ModName(string k)
        {
            switch (k)
            {
                case "hp": return "Życie"; case "energy": return "Energia"; case "armor": return "Pancerz"; case "acc": return "Celność"; case "evasion": return "Unik";
                case "crit": return "Trafienia krytyczne"; case "dmg": return "Obrażenia"; case "spell": return "Moc zaklęć"; case "sight": return "Pole widzenia";
                case "darkvision": return "Widzenie w ciemności"; case "speed": return "Szybkość"; case "carry": return "Udźwig"; case "trade": return "Handel";
                case "regen": return "Regeneracja"; case "strain_resist": return "Odporność na Piętno"; case "xp": return "Doświadczenie"; case "light": return "Światło";
                case "stun_resist": return "Odporność na ogłuszenie"; case "throw_range": return "Zasięg rzutu";
            }
            if (k.StartsWith("resist_")) return "Odporność: " + GameDB.DamageTypeName(k.Substring(7));
            if (k.StartsWith("spell_")) return "Moc magii: " + GameDB.ElementName(k.Substring(6));
            if (k.StartsWith("skill_")) return GameDB.SkillName(k.Substring(6));
            if (Array.IndexOf(GameDB.Attributes, k) >= 0) return GameDB.AttrName(k);
            return k;
        }

        // ------------------------------------------------------------------ HUD mapy świata
        void DrawWorldHud()
        {
            var c = game.state.pc;
            var t = game.state.time;
            var r = new Rect(8, 8, 380, 112);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            GUI.Label(new Rect(r.x + 10, r.y + 6, 360, 22), "<b>" + c.name + "</b>  poz. " + c.level + "   " + UIStyle.Col(c.gold + " " + db.config.currencyShort, UIStyle.gold), UIStyle.label);
            UIStyle.Bar(new Rect(r.x + 10, r.y + 30, 170, 14), c.hp / (float)game.stats.MaxHp, new Color(0.75f, 0.12f, 0.12f), c.hp + "/" + game.stats.MaxHp);
            GUI.Label(new Rect(r.x + 190, r.y + 28, 180, 20), "Prowiant: " + game.CountItem("ration") + (c.horse ? "   Obrok: " + game.CountItem("horse_feed") : ""), UIStyle.labelSmall);
            var god = db.God(Calendar.SeasonGodId(t));
            GUI.Label(new Rect(r.x + 10, r.y + 50, 360, 20), Calendar.DateString(t) + ", " + Calendar.ClockString(t), UIStyle.labelSmall);
            GUI.Label(new Rect(r.x + 10, r.y + 68, 360, 20), UIStyle.Col(Calendar.Season(t) + " (" + god?.name + ")", SpriteLib.Hex(god?.color ?? "#fff")) + " · Księżyc: " + Calendar.MoonName(t) + (c.horse ? " · Koń: " + c.horseName : ""), UIStyle.labelSmall);
            GUI.Label(new Rect(r.x + 10, r.y + 86, 360, 20), game.Traveling ? UIStyle.Col("W drodze do: " + game.LocName(game.state.travelDest), UIStyle.gold) : "Jesteś w: " + game.LocName(game.state.worldNode), UIStyle.labelSmall);
            // podpisy lokacji
            DrawMapLabels();
            DrawLog();
            // panel bieżącego miejsca / celu
            var pr = new Rect(VW - 408, 8, 400, 0);
            if (game.Traveling)
            {
                pr.height = 96; UIRect(pr);
                GUI.Box(pr, "", UIStyle.panel);
                GUI.Label(new Rect(pr.x + 12, pr.y + 8, 380, 24), "Podróż: " + game.LocName(game.state.worldNode) + " → " + game.LocName(game.state.travelDest), UIStyle.labelBold);
                GUI.Label(new Rect(pr.x + 12, pr.y + 32, 380, 22), "Przystanki: " + string.Join(", ", game.state.travelPath.ConvertAll(x => game.LocName(x))), UIStyle.labelSmall);
                if (GUI.Button(new Rect(pr.x + 12, pr.y + 58, 180, 30), "Zatrzymaj się", UIStyle.buttonSmall)) { game.CancelTravel(); }
                if (GUI.Button(new Rect(pr.x + 200, pr.y + 58, 188, 30), "Pokaż mnie", UIStyle.buttonSmall)) CenterOnPlayer();
                return;
            }
            string node = selectedNode ?? game.state.worldNode;
            var l = db.Location(node);
            if (l == null) return;
            bool here = node == game.state.worldNode;
            var ls = game.Loc(node);
            string desc = l.desc ?? "";
            float dh = UIStyle.wrapSmall.CalcHeight(new GUIContent(desc), 376);
            List<string> nbrs = here ? Neighbours(node) : null;
            float extra = here ? 150 + (nbrs.Count > 0 ? 26 + ((nbrs.Count + 1) / 2) * 30 : 0) : 210;
            pr.height = 60 + dh + extra;
            UIRect(pr);
            GUI.Box(pr, "", UIStyle.panel);
            float y = pr.y + 8;
            GUI.Label(new Rect(pr.x + 12, y, 376, 26), "<b>" + l.name + "</b>  " + UIStyle.Col(KindName(l) + (l.kingdom != null ? " · " + game.KingdomName(l.kingdom) : ""), UIStyle.dim), UIStyle.label); y += 26;
            string danger = l.danger <= 0 ? UIStyle.Col("bezpiecznie", UIStyle.good) : l.danger <= 2 ? UIStyle.Col("umiarkowanie groźnie", UIStyle.gold) : l.danger <= 4 ? UIStyle.Col("niebezpiecznie", UIStyle.bad) : UIStyle.Col("śmiertelnie groźnie", new Color(1, 0.2f, 0.2f));
            GUI.Label(new Rect(pr.x + 12, y, 376, 20), "Zagrożenie: " + danger + (ls.visited ? "" : UIStyle.Col("  (nieodwiedzone)", UIStyle.dim)), UIStyle.labelSmall); y += 22;
            GUI.Label(new Rect(pr.x + 12, y, 376, dh), desc, UIStyle.wrapSmall); y += dh + 6;
            if (here)
            {
                if (GUI.Button(new Rect(pr.x + 12, y, 376, 34), "Wejdź (E)", UIStyle.button)) game.EnterLocation(node, "edge");
                y += 40;
                if (GUI.Button(new Rect(pr.x + 12, y, 184, 30), "Rozbij obóz (8 h)", UIStyle.buttonSmall)) game.CampInWild();
                if (GUI.Button(new Rect(pr.x + 204, y, 184, 30), "Ekwipunek", UIStyle.buttonSmall)) panel = Panel.Inventory;
                y += 36;
                if (nbrs.Count > 0)
                {
                    GUI.Label(new Rect(pr.x + 12, y, 376, 22), "Dokąd stąd prowadzą drogi:", UIStyle.labelBold); y += 24;
                    for (int i = 0; i < nbrs.Count; i++)
                    {
                        var br = new Rect(pr.x + 12 + (i % 2) * 192, y + (i / 2) * 30, 184, 27);
                        if (GUI.Button(br, game.LocName(nbrs[i]), UIStyle.buttonSmall)) { selectedNode = nbrs[i]; RecalcPlan(); FocusMapOn(nbrs[i]); }
                    }
                    y += ((nbrs.Count + 1) / 2) * 30 + 4;
                }
                GUI.Label(new Rect(pr.x + 12, y, 376, 40), UIStyle.Col("Albo kliknij dowolne miejsce na mapie, aby zaplanować podróż. Przeciągaj mapę myszą, kółko – przybliżenie.", UIStyle.dim), UIStyle.wrapSmall);
                return;
            }
            // sposób podróży
            GUI.Label(new Rect(pr.x + 12, y, 120, 26), "Podróżuj:", UIStyle.labelBold);
            string[] modes = { "foot", "horse", "wagon" };
            string[] mnames = { "Pieszo", "Konno", "Wozem" };
            for (int i = 0; i < 3; i++)
            {
                GUI.enabled = modes[i] != "horse" || (c.horse && c.race != "drimhar");
                if (GUI.Button(new Rect(pr.x + 100 + i * 96, y, 92, 26), mnames[i], travelPref == modes[i] ? UIStyle.buttonSel : UIStyle.buttonSmall)) { travelPref = modes[i]; RecalcPlan(); }
                GUI.enabled = true;
            }
            y += 32;
            if (plan == null) RecalcPlan();
            if (plan != null && plan.error == null)
            {
                var used = new HashSet<string>(); foreach (var leg in plan.legs) used.Add(Game.ModeName(leg.mode));
                GUI.Label(new Rect(pr.x + 12, y, 376, 20), "Odległość: " + plan.km.ToString("0") + " km · " + plan.days.ToString("0.0") + " dni · " + string.Join(", ", used), UIStyle.labelSmall); y += 20;
                GUI.Label(new Rect(pr.x + 12, y, 376, 20), "Koszt przejazdów: " + plan.cost + " " + db.config.currencyShort + " · prowiant: ~" + plan.rations + (plan.feed > 0 ? " · obrok: ~" + plan.feed : ""), UIStyle.labelSmall); y += 22;
                string warn = string.Join(" ", plan.warnings);
                GUI.Label(new Rect(pr.x + 12, y, 376, 44), UIStyle.Col(warn, UIStyle.bad), UIStyle.wrapSmall); y += 44;
                if (GUI.Button(new Rect(pr.x + 12, y, 376, 36), "Wyrusz w drogę", UIStyle.button)) { game.travelPreference = travelPref; if (game.StartTravel(plan)) { travelTimer = 0.2f; } }
            }
            else if (plan != null) GUI.Label(new Rect(pr.x + 12, y, 376, 60), UIStyle.Col(plan.error, UIStyle.bad), UIStyle.wrapSmall);
        }

        /// <summary>Sąsiednie miejsca połączone bezpośrednio drogą/szlakiem z danym węzłem mapy.</summary>
        List<string> Neighbours(string node)
        {
            var res = new List<string>();
            foreach (var r in db.routes)
            {
                string other = r.a == node ? r.b : r.b == node ? r.a : null;
                if (other == null || res.Contains(other)) continue;
                var l = db.Location(other);
                if (l == null || (l.hidden && !game.Loc(other).discovered)) continue;
                res.Add(other);
                if (res.Count >= 8) break;
            }
            return res;
        }

        public static string KindName(LocationDef l)
        {
            switch (l.type)
            {
                case "capital": return "stolica"; case "city": return "miasto"; case "town": return "miasteczko"; case "village": return "wieś"; case "port": return "port";
                case "fort": return "twierdza"; case "ruin": return "ruiny"; case "camp": return "obóz"; case "pass": return "przełęcz"; case "special": return "miejsce mocy";
            }
            return l.dungeon != null ? "dzicz (podziemia)" : "dzicz";
        }

        void DrawMapLabels()
        {
            var st = new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
            var sh = new GUIStyle(st) { normal = { textColor = new Color(0, 0, 0, 0.9f) } };
            bool zoomed = cam.orthographicSize < 520;
            foreach (var l in db.locations.Values)
            {
                var ls = game.Loc(l.id);
                if (l.hidden && !ls.discovered) continue;
                bool important = l.type == "capital" || l.type == "city";
                if (!zoomed && !important && l.id != game.state.worldNode && l.id != selectedNode) continue;
                var sp = cam.WorldToScreenPoint(mapView.W(l.x, l.y));
                float x = sp.x / guiScale, y = (UnityEngine.Screen.height - sp.y) / guiScale;
                if (x < -100 || x > VW + 100 || y < -50 || y > VH + 50) continue;
                var r = new Rect(x - 80, y + 10, 160, 20);
                Color col = l.id == selectedNode ? UIStyle.gold : ls.visited ? Color.white : new Color(0.9f, 0.85f, 0.75f);
                GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), l.name, sh);
                st.normal.textColor = col;
                GUI.Label(r, l.name, st);
                // podpowiedź z zadaniem
                foreach (var qs in game.state.quests.Values)
                {
                    if (qs.done || qs.failed) continue;
                    var stg = game.CurrentStage(qs);
                    if (stg != null && stg.marker == l.id) { GUI.Label(new Rect(x - 8, y - 34, 16, 20), UIStyle.Col("!", db.Quest(qs.id).main ? UIStyle.gold : new Color(0.5f, 0.85f, 1f)), new GUIStyle(UIStyle.header) { alignment = TextAnchor.MiddleCenter }); break; }
                }
            }
        }
    }
}
