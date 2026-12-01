// Arthalion RPG - HUD: paski zdrowia/energii/Piętna, czas i pora roku, dziennik zdarzeń, pasek zdolności, podpowiedzi, mapa świata.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        void DrawGameUI()
        {
            if (game.state == null) return;
            if (lastPanelSeen == Panel.Character && panel != Panel.Character)
            {
                attrSpent.Clear();
                showAchievements = false;
            }
            if (panel != lastPanelSeen && GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0;
            if (panel == Panel.Dialogue && panel != lastPanelSeen) GUIUtility.hotControl = 0;
            if (panel != Panel.SaveLoad && renameSaveId != null) CloseRenameSave();
            lastPanelSeen = panel;
            HandleItemSortMenu();
            hotbarShown = false;
            bool world = game.state.mode == "world";
            if (Event.current.type == EventType.Repaint) altLabelHits.Clear();
            DrawFloats();
            DrawArenaRivalScores();
            if (!world && panel == Panel.None && renameKind == null && view != null && view.go.activeSelf
                && Event.current.type == EventType.Repaint && Application.isFocused
                && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)))
                DrawLocalObjectLabels();
            var currentEvent = Event.current;
            var eventType = currentEvent.type;
            bool modalPointer = (panel == Panel.Dialogue || panel == Panel.LearnFragment) && (eventType == EventType.MouseDown || eventType == EventType.MouseUp
                || eventType == EventType.MouseDrag || eventType == EventType.ScrollWheel || eventType == EventType.ContextClick);
            // okno imienia (towarzysz, koń) zasłania wszystko pod spodem – kliknięcia trafiają tylko do niego
            bool renameModal = renameKind != null && (eventType == EventType.MouseDown || eventType == EventType.MouseUp || eventType == EventType.MouseDrag || eventType == EventType.ScrollWheel || eventType == EventType.ContextClick);
            // HUD obsługuje też własne kliknięcia, z pominięciem GUI.enabled.
            if (modalPointer || renameModal) currentEvent.type = EventType.Ignore;
            try
            {
                if (world) DrawWorldHud(); else DrawLocalHud();
            }
            finally
            {
                if (modalPointer) currentEvent.type = eventType;
            }
            if (renameModal) currentEvent.type = EventType.Ignore;
            switch (panel)
            {
                case Panel.Inventory: DrawInventory(); break;
                case Panel.Character: DrawCharacter(); break;
                case Panel.Abilities: DrawAbilities(); break;
                case Panel.Journal: DrawJournal(); break;
                case Panel.Bestiary: DrawBestiary(); break;
                case Panel.Calendar: DrawCalendar(); break;
                case Panel.Map: DrawMap(); break;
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
                case Panel.Arrest: DrawArrest(); break;
                case Panel.Storage: DrawStorage(); break;
                case Panel.Arena: DrawArena(); break;
            }
            if (renameModal) currentEvent.type = eventType;
            DrawRenamePopup();
            if (modalPointer && currentEvent.type != EventType.Used) currentEvent.Use();
            DrawInvDragGhost();
            if (levelUpFlash > 0) GUI.Label(new Rect(0, VH * 0.22f, VW, 50), UIStyle.Col("AWANS! Poziom " + game.state.pc.level + " – (C) atrybuty, (K) talenty", UIStyle.gold), new GUIStyle(UIStyle.centerBig) { fontSize = 26 });
            DrawContextMenu();
            DrawTooltip();
            DrawItemSortMenu();
        }

        // ------------------------------------------------------------------ pływające liczby i dymki NPC
        GUIStyle floatStyle, floatShadow, bubbleStyle;
        readonly List<Rect> arenaFloatBounds = new List<Rect>();
        void DrawFloats()
        {
            if (game.state.mode != "local" || view == null) return;
            if (floatStyle == null)
            {
                floatStyle = new GUIStyle(UIStyle.labelBold) { alignment = TextAnchor.MiddleCenter, fontSize = 16, wordWrap = false };
                floatShadow = new GUIStyle(floatStyle) { normal = { textColor = Color.black } };
                bubbleStyle = new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 13, normal = { textColor = new Color(0.12f, 0.1f, 0.08f) } };
            }
            bool arrangeArenaFloats = game.ArenaStationsVisible || view.floats.Exists(f => f.scoreTargetUid != 0);
            arenaFloatBounds.Clear();
            foreach (var f in view.floats)
            {
                var sp = cam.WorldToScreenPoint(f.pos);
                float x = sp.x / guiScale, y = (UnityEngine.Screen.height - sp.y) / guiScale;
                // „wyskok”: liczba zaczyna duża i szybko wraca do zwykłego rozmiaru
                float pop = 1f + 0.7f * (1f - Mathf.Clamp01(f.t / 0.14f));
                int fs = f.scoreTargetUid != 0 ? 14 : Mathf.RoundToInt((f.big ? 18 : 14) * pop);
                floatStyle.fontSize = floatShadow.fontSize = fs;
                var r = new Rect(x - 80, y - 20, 160, 40);
                if (arrangeArenaFloats)
                {
                    var size = floatStyle.CalcSize(new GUIContent(f.text));
                    r = new Rect(x - size.x / 2 - 3, y - size.y / 2 - 2, size.x + 6, size.y + 4);
                    int collision;
                    while ((collision = arenaFloatBounds.FindIndex(placed => placed.Overlaps(r))) >= 0)
                        r.y = arenaFloatBounds[collision].yMin - r.height - 2;
                    arenaFloatBounds.Add(r);
                }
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

        GUIStyle localObjectLabelStyle;

        void DrawLocalObjectLabels()
        {
            var lv = game.level;
            if (lv == null) return;
            var map = lv.map;
            var namesByTile = new Dictionary<P2, List<string>>();
            var bounds = new Rect(4, 4, VW - 8, VH - 8);

            bool IsVisible(int x, int y) =>
                map.In(x, y) && map.visible[map.I(x, y)] && !view.RoofCovers(x, y);

            void AddName(P2 tile, string name)
            {
                if (!namesByTile.TryGetValue(tile, out var names))
                    namesByTile.Add(tile, names = new List<string>());
                names.Add(name);
            }

            foreach (var item in lv.items)
                if (item.stack != null && item.stack.count > 0 && IsVisible(item.x, item.y))
                    AddName(new P2(item.x, item.y), game.StackName(item.stack));

            foreach (var obj in lv.objects)
                if (IsVisible(obj.x, obj.y) && game.HasHighlightAction(obj))
                    AddName(obj.Pos(), ObjName(obj));

            // Podpisujemy elementy otoczenia z działaniem w menu PPM, np. palenisko,
            // pomijając samo podłoże i elementy służące tylko do oglądania.
            for (int y = 0; y < map.h; y++)
                for (int x = 0; x < map.w; x++)
                {
                    if (!map.visible[map.I(x, y)] || !map.HasF(x, y) || view.RoofCovers(x, y)
                        || lv.ObjectAt(x, y) != null) continue;
                    var tile = new P2(x, y);
                    if (game.FeatureActions(tile).Exists(action => action.id != "look" && !action.exhausted))
                        AddName(tile, U.Cap(map.F(x, y).name));
                }

            if (localObjectLabelStyle == null)
            {
                localObjectLabelStyle = new GUIStyle(UIStyle.labelSmall)
                {
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(7, 7, 4, 4),
                    richText = false,
                    wordWrap = true,
                    normal = { textColor = UIStyle.gold }
                };
            }

            var labels = new List<(Rect rect, GUIContent content, Vector2 anchor, P2 tile)>();
            foreach (var entry in namesByTile)
            {
                var screenPoint = cam.WorldToScreenPoint(WorldView.W(entry.Key));
                var anchor = new Vector2(screenPoint.x / guiScale, VH - screenPoint.y / guiScale);
                if (!bounds.Contains(anchor)) continue;

                var content = new GUIContent(string.Join("\n", entry.Value));
                localObjectLabelStyle.CalcMinMaxWidth(content, out _, out float maxWidth);
                float width = Mathf.Min(Mathf.Ceil(maxWidth) + 1, 260, bounds.width);
                float height = Mathf.Ceil(localObjectLabelStyle.CalcHeight(content, width));
                if (height > bounds.height) continue;
                float left = Mathf.Clamp(anchor.x - width / 2, bounds.xMin, bounds.xMax - width);
                var rect = new Rect(left, anchor.y - height - 7, width, height);

                // Najpierw szukamy miejsca nad polem, a przy górnej krawędzi także pod nim.
                bool TryPlace(Rect candidate, bool upwards)
                {
                    while (candidate.yMin >= bounds.yMin && candidate.yMax <= bounds.yMax)
                    {
                        int collision = labels.FindIndex(label => label.rect.Overlaps(candidate));
                        if (collision < 0)
                        {
                            labels.Add((candidate, content, anchor, entry.Key));
                            return true;
                        }
                        var other = labels[collision].rect;
                        candidate.y = upwards ? other.yMin - candidate.height - 2 : other.yMax + 2;
                    }
                    return false;
                }

                if (!TryPlace(rect, true))
                {
                    rect.y = anchor.y + 7;
                    if (!TryPlace(rect, false))
                    {
                        rect.y = bounds.yMin;
                        TryPlace(rect, false);
                    }
                }
            }

            GUI.color = new Color(0.94f, 0.76f, 0.4f, 0.8f);
            foreach (var label in labels)
            {
                float endY = Mathf.Clamp(label.anchor.y, label.rect.yMin, label.rect.yMax);
                if (endY != label.anchor.y)
                    GUI.DrawTexture(new Rect(label.anchor.x - 0.5f, Mathf.Min(endY, label.anchor.y), 1,
                        Mathf.Abs(endY - label.anchor.y)), SpriteLib.White);
            }
            GUI.color = Color.white;
            foreach (var label in labels)
            {
                altLabelHits.Add((label.rect, label.tile));
                UIStyle.panelDark.Draw(label.rect, GUIContent.none, false, false, false, false);
                localObjectLabelStyle.Draw(label.rect, label.content, false, false, false, false);
            }
        }

        // ------------------------------------------------------------------ HUD lokalny
        GUIStyle condSmall, localEventStyle, arenaRivalStyle;

        void DrawArenaRivalScores()
        {
            if (game.state.mode != "local" || !game.ArenaStationsVisible || panel != Panel.None) return;
            arenaRivalStyle ??= new GUIStyle(UIStyle.labelBold) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            float tileWidth = VH / (2 * cam.orthographicSize);
            foreach (var (actor, name, score) in game.ArenaRivalStandings())
            {
                if (!game.CanSee(actor)) continue;
                var sp = cam.WorldToScreenPoint(WorldView.W(actor.Pos) + Vector3.up * 0.8f);
                string points = score + " pkt";
                string text = name + " · " + points;
                float width = arenaRivalStyle.CalcSize(new GUIContent(text)).x + 14;
                float height = 22;
                if (width > 3 * tileWidth - 4)
                {
                    float nameWidth = arenaRivalStyle.CalcSize(new GUIContent(name)).x;
                    float pointsWidth = arenaRivalStyle.CalcSize(new GUIContent(points)).x;
                    width = Mathf.Max(nameWidth, pointsWidth) + 14;
                    if (width <= 3 * tileWidth - 4) { text = name + "\n" + points; height = 36; }
                    else { text = points; width = pointsWidth + 14; }
                }
                var r = new Rect(sp.x / guiScale - width / 2, VH - sp.y / guiScale - height, width, height);
                if (r.xMax < 0 || r.xMin > VW || r.yMax < 0 || r.yMin > VH) continue;
                GUI.Box(r, "", UIStyle.panelDark);
                GUI.Label(r, text, arenaRivalStyle);
            }
        }

        void DrawLocalEventBanner(string text, Rect left, Rect right, float leftBottom)
        {
            localEventStyle ??= new GUIStyle(UIStyle.wrapBold) { alignment = TextAnchor.MiddleCenter };
            float start = left.xMax + 8, end = right.xMin - 8;
            bool fits = end - start >= 210;
            float width = Mathf.Min(600, fits ? end - start : VW - 16);
            float x = fits ? (start + end - width) / 2 : (VW - width) / 2;
            float y = fits ? 8 : Mathf.Max(leftBottom, right.yMax) + 8;
            var content = new GUIContent(UIStyle.Col(text, UIStyle.gold));
            float height = Mathf.Max(30, Mathf.Ceil(localEventStyle.CalcHeight(content, width - 16)) + 8);
            var r = new Rect(x, y, width, height);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            GUI.Label(new Rect(x + 8, y + 4, width - 16, height - 8), content, localEventStyle);
        }

        void DrawLocalHud()
        {
            var c = game.state.pc;
            var stt = game.stats;
            // lewy górny: postać – zdrowie, energia, doświadczenie, sytość, zmęczenie, Piętno, stany
            var r = new Rect(8, 8, 300, 150);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            UIStyle.Icon(new Rect(r.x + 8, r.y + 8, 48, 48), PlayerSprite());
            GUI.Label(new Rect(r.x + 62, r.y + 4, 230, 22), "<b>" + c.name + "</b>  poz. " + c.level, UIStyle.label);
            var hb = new Rect(r.x + 62, r.y + 26, 228, 16);
            UIStyle.Bar(hb, c.hp / (float)stt.MaxHp, new Color(0.75f, 0.12f, 0.12f), "Zdrowie " + c.hp + "/" + stt.MaxHp);
            if (hb.Contains(Event.current.mousePosition)) tooltipText = "<b>Zdrowie</b>\nGdy spadnie do zera – Ostatnia Podróż. Regeneruje się z czasem (wolniej w walce i o głodzie), szybciej podczas snu.";
            var eb = new Rect(r.x + 62, r.y + 44, 228, 14);
            UIStyle.Bar(eb, c.energy / (float)stt.MaxEnergy, new Color(0.25f, 0.4f, 0.85f), "Energia " + c.energy + "/" + stt.MaxEnergy);
            if (eb.Contains(Event.current.mousePosition)) tooltipText = "<b>Energia</b>\nZużywają ją zdolności i zaklęcia. Odnawia się z czasem.";
            var xb = new Rect(r.x + 62, r.y + 60, 228, 13);
            UIStyle.Bar(xb, c.xp / (float)game.XpForLevel(c.level), new Color(0.62f, 0.48f, 0.12f), "PD " + c.xp + "/" + game.XpForLevel(c.level));
            if (xb.Contains(Event.current.mousePosition)) tooltipText = "<b>Doświadczenie</b> " + c.xp + "/" + game.XpForLevel(c.level) + "\nPo zapełnieniu paska – awans: punkt atrybutu i punkt talentu (gdy są jeszcze talenty do wybrania).";
            // sytość i wypoczęcie – oba paski: pełny = dobrze, pusty = źle (wewnętrznie zmęczenie = 100 − wypoczęcie)
            string hunger = Stats.HungerCondition(c.food), tiredness = Stats.FatigueCondition(c.fatigue);
            var fb = new Rect(r.x + 8, r.y + 76, 140, 13);
            Color foodCol = hunger != null ? new Color(0.85f, 0.3f, 0.2f) : new Color(0.55f, 0.65f, 0.25f);
            UIStyle.Bar(fb, c.food / 100f, foodCol, "Sytość " + NeedValue(c.food));
            if (fb.Contains(Event.current.mousePosition)) tooltipText = FoodTip();
            var tb = new Rect(r.x + 152, r.y + 76, 138, 13);
            float rested = 100f - c.fatigue;
            Color fatCol = tiredness != null ? new Color(0.85f, 0.3f, 0.2f) : new Color(0.45f, 0.55f, 0.8f);
            UIStyle.Bar(tb, rested / 100f, fatCol, "Wypoczęcie " + NeedValue(rested));
            if (tb.Contains(Event.current.mousePosition)) tooltipText = FatigueTip();
            // piętno – tylko u postaci z darem magii (Znamię, guślarz) albo z Piętnem, które już ma
            float sx = r.x + 8;
            if (game.ShowStrain) for (int i = 0; i < GameDB.Elements.Length; i++)
            {
                string el = GameDB.Elements[i];
                float v = U.GetOr(c.strain, el);
                var br = new Rect(sx + i * 57, r.y + 94, 53, 9);
                UIStyle.Bar(br, v / 100f, SpriteLib.Hex(Game.ElementColor(el)));
                if (br.Contains(Event.current.mousePosition)) tooltipText = StrainTip(i);
            }
            // stany
            string conds = "";
            if (hunger != null) conds += UIStyle.Col(TraitName(hunger) + " ", UIStyle.bad);
            if (tiredness != null) conds += UIStyle.Col(TraitName(tiredness) + " ", UIStyle.bad);
            if (c.heresy > 0) conds += UIStyle.Col("Herezja " + (int)c.heresy + " ", c.heresy >= 30 ? UIStyle.bad : UIStyle.dim);
            if (c.kainerMarks > 0) conds += UIStyle.Col("Piętno Kainera " + c.kainerMarks + "/3 ", UIStyle.magic);
            if (game.player.Has("stealth")) conds += UIStyle.Col("Skradanie ", UIStyle.dim);
            int broken = 0; foreach (var kv in c.equip) if (kv.Value != null && Gear.MaxDur(db, kv.Value) > 0 && Gear.Cond(db, kv.Value) <= 0.25f) broken++;
            if (broken > 0) conds += UIStyle.Col("Zużyty sprzęt ", UIStyle.bad);
            if (c.equip.TryGetValue("offhand", out var lightSt) && lightSt != null && Gear.MaxFuel(db, lightSt) > 0 && game.NeedsLight)
            {
                int f = Gear.Fuel(db, lightSt);
                conds += UIStyle.Col((f > 0 ? "Światło " + BurnTime(f) : "Bez światła") + " ", f <= 0 || f < Gear.MaxFuel(db, lightSt) / 10 ? UIStyle.bad : UIStyle.gold);
            }
            // stany w jednym wierszu, a gdy się nie mieszczą – drobniej w dwóch
            bool twoLines = UIStyle.labelSmall.CalcSize(new GUIContent(conds)).x > r.width - 16;
            if (twoLines && condSmall == null) condSmall = new GUIStyle(UIStyle.labelSmall) { fontSize = 11, wordWrap = true, padding = new RectOffset(2, 2, 1, 1) };
            GUI.Label(new Rect(r.x + 8, r.y + 104, r.width - 16, twoLines ? 28 : 20), twoLines ? UIStyle.Fit(condSmall, conds, r.width - 16, 28) : conds, twoLines ? condSmall : UIStyle.labelSmall);
            // statusy
            float stx = r.x + 8;
            foreach (var s in game.player.statuses)
            {
                var sd = db.Status(s.id);
                if (sd == null || s.id == "stealth") continue;
                var sr = new Rect(stx, r.y + (twoLines ? 133 : 128), 18, 14);
                GUI.color = SpriteLib.Hex(sd.color);
                GUI.DrawTexture(sr, SpriteLib.White);
                GUI.color = Color.white;
                if (sr.Contains(Event.current.mousePosition)) tooltipText = "<b>" + sd.name + "</b>" + (s.turns < 9999 ? " (" + Tury(s.turns) + ")" : "") + "\n" + sd.desc + "\n" + UIStyle.Col(StatusEffectText(sd, s.power, s.strength), sd.good ? UIStyle.good : UIStyle.bad) + (game.CodexIdFor(s.id) != null ? "\n" + UIStyle.Col(CodexClickHint, UIStyle.dim) : "");
                CodexClick(new Rect(sr.x - 2, sr.y - 3, sr.width + 4, sr.height + 6), s.id);
                stx += 22;
                if (stx > r.xMax - 20) break;
            }
            float leftBottom = DrawCompanionHud(r.yMax + 4);   // towarzysz pod panelem postaci
            // Nazwa lochu z numerem poziomu może wymagać szerszego panelu lub dodatkowego wiersza.
            var t = game.state.time;
            var god = db.God(Calendar.SeasonGodId(t));
            var title = new GUIContent(game.level.name ?? "");
            var date = new GUIContent(Calendar.ClockString(t) + " · " + Calendar.TimeOfDayName(t) + " · " + Calendar.DateString(t));
            var season = new GUIContent(UIStyle.Col(Calendar.Season(t) + " (" + god?.name + ")", SpriteLib.Hex(god?.color ?? "#ffffff")) + " · Księżyc: " + Calendar.MoonName(t));
            var carry = new GUIContent(UIStyle.Col(c.gold + " " + db.config.currencyShort, UIStyle.gold) + "   Udźwig " + stt.CarryWeight().ToString("0") + "/" + stt.CarryCapacity().ToString("0") + " kg");
            const float padding = 10;
            const float preferredWidth = 310;
            float sideWidth = VW - r.xMax - 16;
            bool fitsBeside = sideWidth >= preferredWidth;
            float available = fitsBeside ? sideWidth : VW - 16;
            float width = Mathf.Min(available, Mathf.Max(preferredWidth, Mathf.Ceil(UIStyle.labelBold.CalcSize(title).x) + 2 * padding));
            float textWidth = width - 2 * padding;
            float th = Mathf.Max(20, Mathf.Ceil(UIStyle.wrapBold.CalcHeight(title, textWidth)));
            float InfoHeight(GUIContent content, float minimum) => Mathf.Max(minimum, Mathf.Ceil(UIStyle.wrapSmall.CalcHeight(content, textWidth)));
            float dh = InfoHeight(date, 18), sh = InfoHeight(season, 18), ch = InfoHeight(carry, 20);
            var tr = new Rect(VW - width - 8, fitsBeside ? 8 : leftBottom + 4, width, 8 + th + dh + sh + ch);
            UIRect(tr);
            GUI.Box(tr, "", UIStyle.panelDark);
            float tx = tr.x + padding, tyInfo = tr.y + 6;
            GUI.Label(new Rect(tx, tyInfo, textWidth, th), title, UIStyle.wrapBold);
            GUI.Label(new Rect(tx, tyInfo + th, textWidth, dh), date, UIStyle.wrapSmall);
            GUI.Label(new Rect(tx, tyInfo + th + dh, textWidth, sh), season, UIStyle.wrapSmall);
            GUI.Label(new Rect(tx, tyInfo + th + dh + sh, textWidth, ch), carry, UIStyle.wrapSmall);
            CalendarHotspot(new Rect(tx - 4, tyInfo + th, textWidth + 8, dh + sh), null);
            var fest = game.CurrentFestival();
            if (fest != null)
            {
                var fr = new Rect(tr.x, tr.yMax + 2, tr.width, 20);
                GUI.Label(fr, UIStyle.Col("Święto: " + fest.name, UIStyle.gold), UIStyle.labelSmall.Clone(TextAnchor.MiddleRight));
                UIRect(fr);
                CalendarHotspot(fr, fest.id);
            }
            string jailTxt = game.JailStatusText();
            if (jailTxt != null)
            {
                var jr = new Rect(tr.x, tr.yMax + (fest != null ? 24 : 4), tr.width, 40);
                UIRect(jr);
                GUI.Box(jr, "", UIStyle.panelDark);
                GUI.Label(new Rect(jr.x + 8, jr.y + 2, jr.width - 16, 36), UIStyle.Col(jailTxt, game.state.jail.served ? UIStyle.gold : UIStyle.bad), UIStyle.wrapSmall);
                if (jr.Contains(Event.current.mousePosition)) tooltipText = "<b>Areszt</b>\nCzas wyroku mija także podczas odpoczynku i snu (R). Po odsiadce klucznik otwiera kratę, a rzeczy odbierasz ze skrzyni z depozytem. Wyjście z celi przed czasem to ucieczka – gdy zobaczy cię strażnik albo opuścisz osadę, wystawią list gończy.";
            }
            string eventText = game.ScenarioStatus() ?? game.ArenaStatus();
            if (eventText != null)
            {
                if (fest != null) tr.height += 22;
                if (jailTxt != null) tr.height += 44;
                DrawLocalEventBanner(eventText, r, tr, leftBottom);
            }
            DrawLog();
            DrawHotbar();
            DrawMenuButtons();
            // podpowiedź pod kursorem
            if (hoverTile != null && panel == Panel.None) HoverInfo(hoverTile.Value);
            if (targeting != null)
            {
                string tn = targeting == CompanionGotoTarget ? "dokąd ma iść " + game.Companion?.name : targeting == "shoot" ? "Strzał" : targeting.StartsWith("throw:") ? "Rzut: " + db.ItemName(targeting.Substring(6)) : db.Ability(targeting)?.name;
                float ty = Mathf.Max(166, leftBottom + 4);
                GUI.Label(new Rect(0, ty, VW, 26), UIStyle.Col("Wybierz cel: " + tn + "  (LPM – cel, Tab/Enter – najbliższy wróg, PPM/Esc – anuluj)", UIStyle.gold), UIStyle.center);
                // ostrzeżenie w chwili decyzji: świadkowie widzą czarowanie bez Znamienia
                string hw = HeresyWarning(db.Ability(targeting));
                if (hw != null) GUI.Label(new Rect(0, ty + 26, VW, 26), UIStyle.Col(hw, UIStyle.bad), UIStyle.center);
            }
        }

        string tooltipText;
        string tooltipCompare;   // drugi dymek: przedmiot założony w tym samym miejscu (porównanie)

        /// <summary>Dymek przedmiotu + (dla broni i pancerza) dymek z tym, co masz teraz założone.</summary>
        void ItemHover(ItemDef d, int q, ItemStack stack = null)
        {
            tooltipText = ItemTipShort(d, q, stack);
            if (d == null || string.IsNullOrEmpty(d.slot)) return;
            if (!game.state.pc.equip.TryGetValue(d.slot, out var eq) || eq == null || eq == stack) return;
            var ed = db.Item(eq.id);
            if (ed == null) return;
            tooltipCompare = UIStyle.Col("Założone teraz:", UIStyle.dim) + "\n" + ItemTipShort(ed, eq.q, eq);
        }

        void DrawTooltip()
        {
            if (string.IsNullOrEmpty(tooltipText)) { if (Event.current.type == EventType.Repaint) tooltipCompare = null; return; }
            var mp = Event.current.mousePosition;
            var content = new GUIContent(tooltipText);
            float w = 300;
            float h = UIStyle.tooltip.CalcHeight(content, w);
            var r = new Rect(mp.x + 18, mp.y + 12, w, h);
            if (r.xMax > VW) r.x = mp.x - w - 10;
            if (r.yMax > VH) r.y = VH - h - 4;
            GUI.Box(r, content, UIStyle.tooltip);
            if (!string.IsNullOrEmpty(tooltipCompare))
            {
                var c2 = new GUIContent(tooltipCompare);
                float h2 = UIStyle.tooltip.CalcHeight(c2, w);
                var r2 = new Rect(r.xMax + 6, r.y, w, h2);
                if (r2.xMax > VW) r2.x = r.x - w - 6;
                if (r2.yMax > VH) r2.y = VH - h2 - 4;
                GUI.color = new Color(0.85f, 0.85f, 0.85f, 1f);
                GUI.Box(r2, c2, UIStyle.tooltip);
                GUI.color = Color.white;
            }
            if (Event.current.type == EventType.Repaint) { tooltipText = null; tooltipCompare = null; }
        }

        void HoverInfo(P2 t)
        {
            var lv = game.level;
            if (lv == null || !lv.map.In(t)) return;   // pole z poprzedniej lokacji (inny rozmiar mapy)
            // pod dachem: tylko nazwa budynku (wnętrza nie widać)
            if (view != null && view.RoofCovers(t.x, t.y))
            {
                var rn = view.RoofName(t.x, t.y);
                if (!string.IsNullOrEmpty(rn)) tooltipText = "<b>" + rn + "</b>";
                return;
            }
            if (!lv.map.explored[lv.map.I(t.x, t.y)]) return;
            var sb = new System.Text.StringBuilder();
            var a = lv.ActorAt(t.x, t.y);
            if (a != null && (a == game.player || game.CanSee(a)))
            {
                if (a is MonsterActor m)
                {
                    sb.Append("<b>").Append(m.def.name).Append("</b> (poz. ").Append(m.Level).Append(")  ").Append(m.hp).Append("/").Append(m.maxHp).Append(" PZ\n");
                    if (!string.IsNullOrEmpty(m.def.desc)) sb.Append(UIStyle.Col(m.def.desc, UIStyle.dim)).Append("\n");
                    if (m.def.tags.Contains("sacred")) sb.Append(UIStyle.Col("Święte stworzenie Pansusa – nie zabijaj!\n", UIStyle.gold));
                    var res = new List<string>();
                    foreach (var kv in m.def.resist) if (Mathf.Abs(kv.Value) >= 0.2f) res.Add(GameDB.DamageTypeName(kv.Key) + (kv.Value > 0 ? " +" : " −") + Mathf.RoundToInt(Mathf.Abs(kv.Value) * 100) + "%");
                    if (res.Count > 0 && U.GetOr(game.state.pc.killsByType, m.def.id) > 0) sb.Append("Odporności: ").Append(string.Join(", ", res)).Append("\n");
                    if (game.IsPotentiallyHostileToPlayer(m, includeAmbush: false)) sb.Append(UIStyle.Col("Wrogi", UIStyle.bad)); else sb.Append(UIStyle.Col("Neutralny", UIStyle.dim));
                }
                else if (a is NpcActor n) sb.Append("<b>").Append(n.name).Append("</b>\n").Append(n.Title).Append(game.DeliveryFor(n) != null ? UIStyle.Col("\nAdresat twojej przesyłki", UIStyle.gold) : "").Append(n.hostile ? UIStyle.Col("\nWrogi!", UIStyle.bad) : UIStyle.Col("\nLPM – rozmowa · PPM – handel, atak, obejrzyj", UIStyle.dim));
                else sb.Append("<b>").Append(game.state.pc.name).Append("</b> (ty)");
            }
            else
            {
                var o = lv.ObjectAt(t.x, t.y);
                if (o != null && o.kind == "trap")
                {
                    if (Game.TrapVisible(o)) sb.Append(TrapTip(o));
                }
                else if (o != null)
                {
                    if (o.kind == "plant" && db.plants.TryGetValue(o.data ?? "", out var pd))
                    {
                        sb.Append("<b>").Append(pd.name).Append("</b>").Append(o.used ? " (zebrana)" : !game.PlantInSeason(pd) ? " (nie kwitnie)" : "").Append("\n").Append(UIStyle.Col(pd.desc, UIStyle.dim));
                        if (pd.seasonMonths.Count > 0) sb.Append("\n").Append(UIStyle.Col("Kwitnie " + Game.PlantSeasonText(pd) + ".", game.PlantInSeason(pd) ? UIStyle.dim : UIStyle.bad));
                    }
                    else sb.Append("<b>").Append(ObjName(o)).Append("</b>");
                    if (game.IsOwnedContainer(o) && !(o.open && o.items.Count == 0))
                        sb.Append("\n").Append(UIStyle.Col((o.locked ? "Zamknięta na zamek · " : "") + "cudza własność (PPM – kradzież)", UIStyle.dim));
                    else if (o.kind == "well") sb.Append("\n").Append(UIStyle.Col("PPM – napij się, nabierz wody", UIStyle.dim));
                    else if (IsShipHatch(o)) sb.Append("\n").Append(UIStyle.Col(ShipHatchHint, UIStyle.dim));
                    else if (o.kind == "trail_end") sb.Append("\n").Append(UIStyle.Col("Cel obejścia · E albo LPM przy przedmiocie", UIStyle.dim));
                }
                foreach (var gi in lv.items) if (gi.x == t.x && gi.y == t.y) sb.Append(sb.Length > 0 ? "\n" : "").Append(game.StackName(gi.stack));
                // samo podłoże (trawa, bruk…) nie ma dymka – można je obejrzeć pod PPM
            }
            if (sb.Length > 0) tooltipText = sb.ToString();
        }

        const string ShipHatchHint = "Wracasz do rejsu. W trakcie walki użycie luku oznacza ucieczkę ze starcia.";

        bool IsShipHatch(MapObject o) => o.kind == "exit" && o.data == "world" && game.state.encounter?.sea == true;

        string ObjName(MapObject o)
        {
            if (o.kind == "chest" && !string.IsNullOrEmpty(o.name) && o.open && o.items.Count == 0 && o.data2 != "deposit") return o.name + " (pusta)";
            if (o.kind == "corpse" && o.data == "vulture_nest" && o.items.Count == 0) return o.name + " (puste)";
            if (!string.IsNullOrEmpty(o.name)) return o.name;
            switch (o.kind)
            {
                case "door": return o.open ? "Otwarte drzwi" : (o.locked ? "Zamknięte drzwi" : "Drzwi");
                case "chest": return o.open ? "Pusta skrzynia" : "Skrzynia";
                case "corpse": return "Zwłoki";
                case "exit": return "Wyjście";
                case "stairs_down": case "stairs_up": return game.level.StairLabel(o);
                case "plant": return db.plants.TryGetValue(o.data ?? "", out var plant) ? plant.name : "Roślina";
                case "altar": return "Ołtarz";
                case "notice": return "Tablica ogłoszeń";
                case "station": return o.data == "alchemy" ? "Stół alchemiczny" : o.data == "forge" ? "Kowadło" : "Stanowisko";
                case "bed": return "Łóżko";
                case "well": return "Studnia";
                case "campfire": return "Ognisko";
                case "mine": return o.used ? "Wyczerpana żyła" : "Żyła rudy";
                case "decoration": return o.sprite == "tower_books" ? "Regał z księgami" : "Wystrój";   // starsze zapisy: obiekt bez nazwy
                case "lever": return "Dźwignia";
                case "portal": return "Światło";
                case "trap": { var td = Game.TrapOf(o); return (td?.name ?? "Pułapka") + (o.used ? (o.data2 == "disarmed" ? " (rozbrojona)" : " (uruchomiona)") : ""); }
            }
            return o.kind;
        }

        /// <summary>Dymek pułapki: zagrożenie i szansa rozbrojenia.</summary>
        string TrapTip(MapObject o)
        {
            var td = Game.TrapOf(o);
            if (td == null) return "Pułapka";
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(ObjName(o)).Append("</b>\n").Append(UIStyle.Col(td.desc, UIStyle.dim));
            if (o.used) return sb.ToString();
            string dmg = td.dmgType != null ? GameDB.DamageTypeName(td.dmgType) : null;
            string st = !string.IsNullOrEmpty(td.status) ? db.Status(td.status)?.name : null;
            sb.Append("\n").Append(UIStyle.Col("Zagrożenie: " + (dmg ?? "") + (dmg != null && st != null ? " + " : "") + (st != null ? st.ToLower() : "") + (td.radius > 0 ? " (także wokół)" : ""), UIStyle.bad));
            sb.Append("\n").Append(UIStyle.Col("Wejście na pole uruchomi pułapkę.", UIStyle.bad));
            sb.Append("\n").Append(UIStyle.Col("PPM – rozbrój (" + game.DisarmChance(o) + "%, Zręczność). Po nieudanej próbie: " + Game.DisarmFailureTriggerPercent + "% szans uruchomienia.", UIStyle.dim));
            return sb.ToString();
        }

        // ------------------------------------------------------------------ dziennik wiadomości: zwinięty (ostatnie wpisy) albo rozwinięty z przewijaniem
        bool logExpanded, logStick = true;
        Vector2 logScroll;
        int logFilter, logSeenCount;
        static readonly string[] LogFilters = { "Wszystko", "Walka", "Łupy", "Fabuła", "Inne" };

        static bool LogPass(MsgType t, int f)
        {
            switch (f)
            {
                case 1: return t == MsgType.Combat || t == MsgType.Damage;
                case 2: return t == MsgType.Loot;
                case 3: return t == MsgType.Quest || t == MsgType.Lore;
                case 4: return !(t == MsgType.Combat || t == MsgType.Damage || t == MsgType.Loot || t == MsgType.Quest || t == MsgType.Lore);
            }
            return true;
        }

        void DrawLogExpanded()
        {
            float w = Mathf.Min(570, VW - 16), h = Mathf.Min(VH * 0.62f, 580);
            var r = new Rect(8, VH - h - 8, w, h);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 12, r.y + 8, 260, 24), "Wiadomości", UIStyle.labelBold);
            for (int i = 0; i < LogFilters.Length; i++)
                if (GUI.Button(new Rect(r.x + 112 + i * 80, r.y + 7, 76, 24), LogFilters[i], logFilter == i ? UIStyle.buttonSel : UIStyle.buttonSmall)) { logFilter = i; logStick = true; }
            var cb = new Rect(r.xMax - 36, r.y + 7, 28, 24);
            if (GUI.Button(cb, "▼", UIStyle.buttonSmall)) { logExpanded = false; return; }
            if (cb.Contains(Event.current.mousePosition)) tooltipText = "Zwiń dziennik (L)";
            var lr = new Rect(r.x + 8, r.y + 38, w - 16, h - 46);
            GUI.Box(lr, "", UIStyle.panelDark);
            float iw = lr.width - 30;
            var rows = new List<GUIContent>(); var hs = new List<float>(); float total = 4;
            foreach (var m in game.log)
            {
                if (!LogPass(m.type, logFilter)) continue;
                var content = new GUIContent(UIStyle.Col(m.text, UIStyle.MsgColor(m.type)));
                float lh = UIStyle.log.CalcHeight(content, iw);
                rows.Add(content); hs.Add(lh); total += lh + 2;
            }
            var view = new Rect(0, 0, iw, Mathf.Max(total, lr.height - 8));
            if (logStick && (Event.current.type == EventType.Layout || game.log.Count != logSeenCount)) logScroll.y = view.height;
            logSeenCount = game.log.Count;
            var before = logScroll.y;
            logScroll = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 4, lr.width - 8, lr.height - 8), logScroll, view);
            float y = 2;
            for (int i = 0; i < rows.Count; i++)
            {
                if (y + hs[i] >= logScroll.y - 40 && y <= logScroll.y + lr.height + 40) GUI.Label(new Rect(2, y, iw, hs[i]), rows[i], UIStyle.log);
                y += hs[i] + 2;
            }
            GUI.EndScrollView();
            if (Mathf.Abs(logScroll.y - before) > 0.5f && Event.current.type != EventType.Layout) logStick = logScroll.y >= view.height - (lr.height - 8) - 4;
            if (rows.Count == 0) GUI.Label(new Rect(lr.x + 10, lr.y + 8, 400, 24), UIStyle.Col("Brak wiadomości tego rodzaju.", UIStyle.dim), UIStyle.labelSmall);
        }

        void DrawLog()
        {
            if (logExpanded) { DrawLogExpanded(); return; }
            float w = Mathf.Min(560, VW * 0.42f), h = 150;
            var r = new Rect(8, VH - h - 8, w, h);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            var eb = new Rect(r.xMax - 28, r.y - 24, 26, 22);   // nad ramką – nie zasłania wiadomości
            UIRect(eb);
            if (GUI.Button(eb, "▲", UIStyle.buttonSmall)) { logExpanded = true; logStick = true; }
            if (eb.Contains(Event.current.mousePosition)) tooltipText = "Rozwiń dziennik wiadomości i przewiń wcześniejsze (L)";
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

        GUIStyle hotbarKeyStyle;

        void DrawHotbar()
        {
            var c = game.state.pc;
            var slots = c.ActiveHotbar;
            // pasek mieści się między dziennikiem wiadomości (lewy dół) a kolumną przycisków menu (prawy dół)
            float left = Mathf.Min(560, VW * 0.42f) + 20, right = VW - 132 - 20;
            float gap = 4;
            float s = Mathf.Clamp(Mathf.Floor((right - left - 8) / CharacterData.HotbarSlots - gap), 34, 48);
            float w = CharacterData.HotbarSlots * (s + gap) + 8;
            var r = new Rect(Mathf.Max(left, left + (right - left - w) / 2), VH - s - 22, w, s + 16);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            hotbarShown = true;
            hotbarKeyStyle ??= new GUIStyle(UIStyle.labelBold)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                padding = new RectOffset(0, 0, 0, 0),
                normal = { textColor = UIStyle.parchment },
            };
            for (int i = 0; i < hotbarSlotRects.Length; i++)
            {
                var sr = new Rect(r.x + 6 + i * (s + gap), r.y + 8, s, s);
                hotbarSlotRects[i] = sr;
                GUI.Box(sr, "", UIStyle.slot);
                if (dragActive && dragStack != null && sr.Contains(Event.current.mousePosition)) { GUI.color = new Color(1f, 0.85f, 0.35f, 0.35f); GUI.DrawTexture(sr, SpriteLib.White); GUI.color = Color.white; }
                string h = slots[i];
                if (!string.IsNullOrEmpty(h))
                {
                    if (h.StartsWith("a:"))
                    {
                        var ab = db.Ability(h.Substring(2));
                        if (ab != null)
                        {
                            UIStyle.Icon(new Rect(sr.x + 4, sr.y + 4, s - 8, s - 8), SpriteLib.Get("icons", ab.icon));
                            int cd = U.GetOr(c.cooldowns, ab.id);
                            bool noEn = c.energy < game.SpellEnergy(ab);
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
                            GUI.Label(new Rect(sr.x, sr.yMax - 20, s - 3, 18), n.ToString(), UIStyle.labelSmall.Clone(TextAnchor.LowerRight));
                            if (n == 0) { GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(sr, SpriteLib.White); GUI.color = Color.white; }
                            if (sr.Contains(Event.current.mousePosition)) tooltipText = ItemTip(d, 0);
                        }
                    }
                }
                var keyBadge = new Rect(sr.x + 2, sr.y - 4, 14, 17);
                var oldColor = GUI.color;
                GUI.color = new Color(0.10f, 0.08f, 0.06f);
                GUI.DrawTexture(keyBadge, SpriteLib.White);
                GUI.color = oldColor;
                GUI.Label(keyBadge, ((i + 1) % 10).ToString(), hotbarKeyStyle);
                if (Event.current.type == EventType.MouseDown && sr.Contains(Event.current.mousePosition))
                {
                    if (Event.current.button == 1) OpenHotbarMenu(i);
                    else UseHotbar(i);
                    Event.current.Use();
                }
            }
            DrawWeaponSetWidget(new Rect(r.x, r.y - 40, 168, 36));
            DrawHotbarPageWidget(new Rect(r.xMax - 150, r.y - 40, 150, 36));
        }

        string HotbarPageLabel => game.state.pc.hotbarPage == 0 ? "I" : "II";

        void DrawHotbarPageWidget(Rect r)
        {
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            GUI.Label(new Rect(r.x + 8, r.y + 5, 48, 26), "Pasek", UIStyle.labelSmall);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && panel == Panel.None;
            for (int page = 0; page < 2; page++)
            {
                var button = new Rect(r.x + 54 + page * 35, r.y + 5, 32, 26);
                bool active = page == game.state.pc.hotbarPage;
                if (GUI.Button(button, page == 0 ? "I" : "II", active ? UIStyle.buttonSel : UIStyle.buttonSmall))
                    SelectHotbarPage(page);
            }
            GUI.enabled = wasEnabled;
            GUI.Label(new Rect(r.xMax - 22, r.y + 5, 18, 26), UIStyle.Col("Y", UIStyle.dim), UIStyle.labelSmall);
            if (r.Contains(Event.current.mousePosition))
                tooltipText = "<b>Pasek szybkiego dostępu " + HotbarPageLabel + "</b>\nKliknij I lub II albo naciśnij Y. Klawisze 1–0 używają slotów aktywnego paska.";
        }

        void SelectHotbarPage(int page)
        {
            if (game.state.pc.hotbarPage == page) return;
            game.state.pc.hotbarPage = page;
            ctx = null;
            targeting = null;
            game.CancelItemThrow();
        }

        /// <summary>Nad paskiem: broń w rękach i drugi zestaw (przygaszony) – klik albo T zamienia.</summary>
        void DrawWeaponSetWidget(Rect r)
        {
            var c = game.state.pc;
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            void Icons(Dictionary<string, ItemStack> set, float x, float sz, float alpha)
            {
                foreach (var sl in Game.WeaponSetSlots)
                {
                    var ir = new Rect(x, r.y + (r.height - sz) / 2, sz, sz);
                    GUI.color = new Color(1, 1, 1, alpha);
                    GUI.Box(ir, "", UIStyle.slot);
                    if (set != null && set.TryGetValue(sl, out var st) && st != null) UIStyle.Icon(new Rect(ir.x + 2, ir.y + 2, sz - 4, sz - 4), SpriteLib.Get("items", db.Item(st.id)?.icon));
                    GUI.color = Color.white;
                    x += sz + 2;
                }
            }
            Icons(c.equip, r.x + 4, 28, 1f);
            GUI.Label(new Rect(r.x + 64, r.y + 2, 40, 32), UIStyle.Col("⇄", UIStyle.gold) + UIStyle.Col("T", UIStyle.dim), new GUIStyle(UIStyle.label) { alignment = TextAnchor.MiddleCenter });
            Icons(c.altEquip, r.x + 106, 26, 0.55f);
            if (r.Contains(Event.current.mousePosition))
            {
                tooltipText = "<b>Zestaw " + (c.weaponSet == 0 ? "I" : "II") + " w rękach:</b> " + game.ActiveSetDesc() + "\n<b>Na plecach (zestaw " + (c.weaponSet == 0 ? "II" : "I") + "):</b> " + game.OtherSetDesc()
                    + UIStyle.Col("\nKlik albo T – zamiana broni (w walce pół tury). Drugi zestaw ustawisz w ekwipunku (I): przełącz się na niego i załóż broń.", UIStyle.dim);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0) { SwapWeaponSetsUI(); Event.current.Use(); }
            }
        }

        void SwapWeaponSetsUI()
        {
            if (game.state.mode == "local" && !game.PlayerCanAct) return;
            game.SwapWeaponSets();
            audioManager?.Play("pickup", 0.6f);
            AfterPlayerAction();
        }

        void DrawMenuButtons()
        {
            string[] labels = { "Ekwipunek (I)", "Postać (C)", "Zdolności (K)", "Dziennik (J)", "Rzemiosło (O)", "Mapa (M)", "Odpoczynek (R)", "Menu (Esc)" };
            Panel[] panels = { Panel.Inventory, Panel.Character, Panel.Abilities, Panel.Journal, Panel.Craft, Panel.Map, Panel.Rest, Panel.Pause };
            float w = 132, h = 30;
            var r = new Rect(VW - w - 8, VH - (h + 4) * labels.Length - 8, w, (h + 4) * labels.Length);
            UIRect(r);
            for (int i = 0; i < labels.Length; i++)
            {
                var c = game.state.pc;
                string l = labels[i];
                if (panels[i] == Panel.Character && c.attrPoints > 0) l = "Postać (C) +" + c.attrPoints;
                if (panels[i] == Panel.Abilities && c.talentPoints > 0) l = "Zdolności (K) +" + c.talentPoints;
                if (GUI.Button(new Rect(r.x, r.y + i * (h + 4), w, h), l, panel == panels[i] ? UIStyle.buttonSel : UIStyle.buttonSmall))
                {
                    if (panels[i] == Panel.Map) ToggleMap();
                    else if (panels[i] == Panel.Craft) ToggleCraft();
                    else Toggle(panels[i]);
                }
            }
        }

        /// <summary>Konkretny opis działania statusu, np. „3 obrażenia (ogień) na turę, −20 Szybkość”.</summary>
        public string StatusEffectText(StatusDef sd, int power = 1, float strength = 1f)
        {
            var parts = new List<string>();
            if (sd.dot > 0) { int n = Game.StatusTickAmount(sd.dot, power, strength); parts.Add(n + (n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 10 || n % 100 >= 20) ? " obrażenia (" : n == 1 ? " obrażenie (" : " obrażeń (") + GameDB.DamageTypeName(sd.dotType) + ") na turę" + (sd.stack && power <= 1 ? " za każdy stopień mocy" : "")); }
            if (sd.hot > 0) parts.Add("leczy " + Game.StatusTickAmount(sd.hot, power, strength) + " zdrowia na turę");
            if (sd.stun) parts.Add("traci kolejne tury");
            if (sd.root) parts.Add("nie może się przemieszczać");
            if (sd.fear) parts.Add("ucieka w strachu");
            if (sd.stealth) parts.Add("trudniej cię dostrzec");
            if (sd.id == "deep_lungs") parts.Add("odporność na Topiel");
            foreach (var kv in sd.mods) parts.Add(ModValue(kv.Key, sd.ScaledMod(kv.Key, kv.Value, power, strength)));
            if (sd.id.StartsWith("coat_")) { var inner = db.Status(sd.id.Substring(5)); if (inner != null) parts.Add("przy trafieniu w zwarciu " + Mathf.RoundToInt(Game.CoatingChance(strength) * 100) + "% bazowej szansy na " + inner.name + (power > 0 ? " (moc " + power + ")" : "")); }
            return parts.Count > 0 ? string.Join(", ", parts) : sd.desc;
        }

        /// <summary>Ostrzeżenie, gdy rzucenie zaklęcia teraz podniesie herezję (świadkowie bez Znamienia, magia śmierci); null – nic nie grozi.</summary>
        string HeresyWarning(AbilityDef ab)
        {
            if (ab == null || game?.state == null || game.state.mode != "local" || game.player == null) return null;
            float add = game.HeresyIfCast(ab, out int wit);
            if (add <= 0) return null;
            float after = Mathf.Min(100, game.state.pc.heresy + add);
            return (wit > 0 ? "Świadkowie (" + wit + "): herezja +" : "Magia śmierci: herezja +") + Num(add, 0)
                + (wit > 0 && after >= Game.HeresyAccuseAt ? " – oskarżenie! Straż i kapłani zaatakują." : " (do " + (int)after + "/100).");
        }

        public string AbilityTip(AbilityDef ab)
        {
            var sb = new System.Text.StringBuilder();
            var stt = game.stats;
            sb.Append("<b>").Append(ab.name).Append("</b>");
            if (!string.IsNullOrEmpty(ab.element)) sb.Append(" ").Append(UIStyle.Col("[" + GameDB.ElementName(ab.element) + "]", SpriteLib.Hex(Game.ElementColor(ab.element))));
            string kind = ab.kind == "passive" ? "talent pasywny" : ab.kind == "melee" ? "atak w zwarciu" : Game.RequiresRangedWeapon(ab) ? "strzał" : ab.kind == "throw" ? "rzut"
                        : ab.kind == "self" && ab.target == "self" && ab.radius == 0 ? null : !string.IsNullOrEmpty(ab.element) ? "zaklęcie" : "zdolność";
            if (kind != null) sb.Append("\n").Append(UIStyle.Col(kind, UIStyle.dim));
            // Cios w plecy zachowuje opis przy wyborze profesji. Dymek podaje te same zasady w wierszach mechaniki.
            if (!string.IsNullOrEmpty(ab.desc) && ab.id != "backstab") sb.Append("\n").Append(ab.desc);
            if (ab.kind == "passive")
            {
                var ps = new List<string>();
                foreach (var kv in ab.passive) ps.Add(ModValue(kv.Key, kv.Value));
                if (ps.Count > 0) sb.Append("\n").Append(UIStyle.Col("Działanie: " + string.Join(", ", ps), UIStyle.good));
            }
            else
            {
                // cel i zasięg
                string target;
                if (ab.target == "self") target = ab.radius > 0 ? "wrogowie w promieniu " + ab.radius + " pól wokół ciebie" : "ty";
                else if (ab.target == "line") target = "wszystko na linii do " + ab.range + " pól";
                else if (ab.target == "tile" || ab.radius > 0 && ab.kind != "melee") target = "obszar o promieniu " + ab.radius + " pól, do " + ab.range + " pól od ciebie";
                else if (ab.kind == "melee") target = ab.radius > 0 ? "wszyscy wrogowie wokół ciebie" : ab.moveTo > 0 ? "wróg do " + ab.moveTo + " pól – doskakujesz do niego" : ab.sneakStep > 0 ? "sąsiedni wróg. Do nieświadomego wroga doskakujesz z " + (1 + ab.sneakStep) + " pól i uderzasz w jednej akcji." : "sąsiedni wróg";
                else if (ab.kind == "ranged") target = "wróg w zasięgu broni";
                else target = "wróg w zasięgu " + ab.range + " pól";
                float wardT = U.GetOr(ab.passive, "ward_turns");
                if (wardT <= 0) sb.Append("\nCel: ").Append(target);
                // obrażenia
                float power = !string.IsNullOrEmpty(ab.element) ? stt.SpellPower(ab.element) : ab.holy ? stt.PrayerPower : 1f;
                float alchemyScale = U.GetOr(ab.passive, "alchemy_scale"), strengthScale = U.GetOr(ab.passive, "strength_scale");
                if (alchemyScale > 0) power *= 1 + stt.Skill("alchemy") * alchemyScale;
                if (strengthScale > 0) power *= 1 + (stt.Attr("sila") - 5) * strengthScale;
                if (ab.id == "volley")
                {
                    sb.Append("\nObrażenia na cel: ")
                        .Append(Mathf.RoundToInt(ab.dmgMult * 100)).Append("% obrażeń broni.");
                    var ws = stt.WeaponStats;
                    if (ab.reqWeapon.Split('|').Contains(ws.cls))
                        sb.Append(UIStyle.Col("  (u ciebie " + Mathf.RoundToInt(game.VolleyDamage(ab, ws.min)) + "–"
                            + Mathf.RoundToInt(game.VolleyDamage(ab, ws.max)) + " " + AbilityDamageTypeText(ab) + ")", UIStyle.dim));
                }
                else if (ab.damage != null && ab.damage.max > 0)
                {
                    sb.Append("\nObrażenia: <b>").Append(ab.damage.min).Append("–").Append(ab.damage.max).Append(" ").Append(AbilityDamageTypeText(ab)).Append("</b>");
                    if (Mathf.RoundToInt(ab.damage.min * power) != ab.damage.min || Mathf.RoundToInt(ab.damage.max * power) != ab.damage.max) sb.Append(UIStyle.Col("  (u ciebie " + Mathf.RoundToInt(ab.damage.min * power) + "–" + Mathf.RoundToInt(ab.damage.max * power) + ", " + (ab.holy ? "moc modlitw" : "moc") + " ×" + Num(power, 2) + ")", UIStyle.dim));
                    if (ab.unholyOnly) sb.Append("\n").Append(UIStyle.Col("Rani tylko nieumarłych, demony i sługi Kainera – żywym nie szkodzi.", UIStyle.dim));
                    else if (ab.damage.type == "holy") sb.Append("\n").Append(UIStyle.Col("Pełne obrażenia nieumarłym, demonom i sługom Kainera; żywym – połowa.", UIStyle.dim));
                }
                if (ab.kind == "melee" || ab.kind == "ranged")
                {
                    var ws = stt.WeaponStats;
                    float m = (ab.kind == "ranged" ? stt.RangedMult : stt.MeleeMult) * ab.dmgMult;
                    sb.Append("\nObrażenia: ").Append(Mathf.RoundToInt(ab.dmgMult * 100)).Append("% obrażeń broni").Append(UIStyle.Col("  (u ciebie " + Mathf.RoundToInt(ws.min * m) + "–" + Mathf.RoundToInt(ws.max * m) + " " + GameDB.DamageTypeName(ws.type) + ")", UIStyle.dim));
                    int shots = (int)U.GetOr(ab.passive, "shots", 1);
                    if (shots > 1) sb.Append(", ").Append(shots).Append(" strzały");
                }
                if (ab.sneakBonus) sb.Append("\n×2,5 obrażeń, gdy cel cię nie zauważył albo jest bezradny (ogłuszony, oślepiony, unieruchomiony, uśpiony, sparaliżowany).");
                if (U.GetOr(ab.passive, "pierce") > 0) sb.Append("\nJeśli za celem stoi kolejny wróg w linii strzału, pocisk może trafić także jego.");
                int bombletsN = (int)U.GetOr(ab.passive, "bomblets");
                if (bombletsN > 0) sb.Append("\nPo wybuchu ").Append(bombletsN).Append(" mniejsze ładunki spadają w losowych polach do 2 od środka (promień 1, ").Append(Mathf.RoundToInt(Game.ClusterBombletPower * 100)).Append("% obrażeń, bez statusów).");
                if (ab.kind == "spell" && ab.radius == 0 && ab.target == "enemy" && !ab.noDodge) sb.Append("\n").Append(UIStyle.Col("Pocisk jednoosobowy – cel może go uniknąć: szansa trafienia 85% + 0,15×Magia − unik celu (30–95%).", UIStyle.dim));
                foreach (var e in ab.sneakEffects)
                {
                    var sd = db.Status(e.status); if (sd == null) continue;
                    sb.Append("\nZ ukrycia także: ").Append(UIStyle.Col(sd.name, UIStyle.bad)).Append(" (").Append(Tury(e.duration)).Append(") – ").Append(StatusEffectText(sd, e.power));
                }
                if (U.GetOr(ab.passive, "crit_unaware") > 0) sb.Append("\nW cel, który cię nie zauważył: zawsze trafienie krytyczne.");
                if (wardT > 0) sb.Append("\nKrąg ").Append(ab.radius * 2 + 1).Append("×").Append(ab.radius * 2 + 1).Append(" wokół ciebie na ").Append(Tury((int)wardT)).Append(": nieumarli i demony nie wejdą do środka")
                                .Append(U.GetOr(ab.passive, "ward_death") > 0 ? ", obrażenia od śmierci w kręgu −" + Mathf.RoundToInt(U.GetOr(ab.passive, "ward_death") * 100) + "%" : "").Append(".");
                float drainK = U.GetOr(ab.passive, "drain");
                if (drainK > 0) sb.Append("\nWysysa życie: ").Append(Mathf.RoundToInt(drainK * 100)).Append("% zadanych obrażeń wraca do ciebie jako zdrowie.");
                if (ab.heal > 0) sb.Append("\nLeczy: <b>").Append(ab.heal).Append("</b>").Append(Mathf.RoundToInt(ab.heal * power) != ab.heal ? UIStyle.Col("  (u ciebie " + Mathf.RoundToInt(ab.heal * power) + (ab.holy ? ", moc modlitw ×" + Num(power, 2) : "") + ")", UIStyle.dim) : "").Append(" zdrowia");
                if (ab.holy) sb.Append("\n").Append(UIStyle.Col("Modlitwa – siła zależy od wiary (" + (int)game.state.pc.faith + "/100), nie zostawia Piętna.", UIStyle.dim));
                AppendKnockback(sb, ab);
                foreach (var e in ab.effects)
                {
                    var sd = db.Status(e.status); if (sd == null) continue;
                    sb.Append("\n").Append(ab.target == "self" && ab.radius == 0 ? "Na ciebie: " : "Nakłada: ").Append(UIStyle.Col(sd.name, sd.good ? UIStyle.good : UIStyle.bad))
                      .Append(" (").Append(e.duration >= 9999 ? "do przerwania" : Tury(e.duration)).Append(e.chance < 0.999f ? ", szansa " + Mathf.RoundToInt(e.chance * 100) + "%" : "").Append(") – ").Append(StatusEffectText(sd, e.power));
                }
                foreach (var e in ab.selfEffects)
                {
                    var sd = db.Status(e.status); if (sd == null) continue;
                    sb.Append("\nNa ciebie: ").Append(UIStyle.Col(sd.name, UIStyle.good)).Append(" (").Append(e.duration >= 9999 ? "do przerwania" : Tury(e.duration)).Append(") – ").Append(StatusEffectText(sd, e.power));
                }
                if (!string.IsNullOrEmpty(ab.summon)) { var md = db.Monster(ab.summon); sb.Append("\nPrzywołuje: ").Append(md != null ? md.name : ab.summon).Append(" (25 tur)"); }
                if (Game.RequiresRangedWeapon(ab)) sb.Append("\nWymaga broni dystansowej.");
                else if (!string.IsNullOrEmpty(ab.reqWeapon)) sb.Append("\nWymaga broni: ").Append(Game.WeaponClassName(ab.reqWeapon));
                if (ab.reqShield) sb.Append("\nWymaga tarczy w drugiej ręce.");
                if (ab.ammo > 0) sb.Append("\nZużywa amunicję: ").Append(ab.ammo).Append(" ").Append(U.Plural(ab.ammo, "sztuka", "sztuki", "sztuk")).Append(".");
                if (ab.execBelow > 0) sb.Append("\nDobicie: ×").Append(Num(ab.execMult, 1)).Append(" obrażeń broni, gdy cel ma mniej niż ").Append(Mathf.RoundToInt(ab.execBelow * 100)).Append("% zdrowia.");
                if (ab.noCombat) sb.Append("\n").Append(UIStyle.Col("Tylko zanim wróg cię zobaczy.", UIStyle.dim));
                // koszty
                sb.Append("\n");
                if (ab.energy > 0) sb.Append("Energia: ").Append(game.SpellEnergy(ab)).Append("   ");
                if (ab.cooldown > 0) sb.Append("Odnowienie: ").Append(Tury(ab.cooldown)).Append("   ");
                if (ab.strain > 0 && !string.IsNullOrEmpty(ab.element)) sb.Append(UIStyle.Col("Piętno: +" + Num(ab.strain * stt.StrainMult(ab.element)) + " (" + GameDB.ElementName(ab.element).ToLower() + ")", UIStyle.bad));
                if (ab.kind == "spell" && ab.hostileMagic && !string.IsNullOrEmpty(ab.element) && !game.state.pc.licences.Contains(ab.element))
                    sb.Append("\n").Append(UIStyle.Col(HeresyWarning(ab) ?? "Bez Znamienia – czarowanie przy świadkach to herezja.", UIStyle.bad));
            }
            if (ab.reqLevel > 1) sb.Append("\n").Append(UIStyle.Col("Wymagany poziom: " + ab.reqLevel, game.state.pc.level >= ab.reqLevel ? UIStyle.dim : UIStyle.bad));
            return sb.ToString();
        }

        /// <summary>Broń, pancerz, tarcza, biżuteria – to, co się zakłada i porównuje dymkami obok siebie.</summary>
        static bool IsGear(ItemDef d) => d != null && !string.IsNullOrEmpty(d.slot) && (d.type == "weapon" || d.type == "armor" || d.type == "shield");

        /// <summary>Dymek pod kursorem: przy sprzęcie skrócony do tego, co się porównuje (obrażenia/ochrona, premie, stan);
        /// opis, rozbicie jakości i ulepszeń oraz objaśnienia materiałów są w panelu szczegółów (klik).</summary>
        public string ItemTipShort(ItemDef d, int q, ItemStack inst = null) => ItemTipBody(d, q, inst, !IsGear(d));

        /// <summary>Pełny opis przedmiotu – panel szczegółów w ekwipunku i dymki rzeczy, które się nie zakłada.</summary>
        public string ItemTip(ItemDef d, int q, ItemStack inst = null) => ItemTipBody(d, q, inst, true);

        string ItemTipBody(ItemDef d, int q, ItemStack inst, bool full)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(UIStyle.Col(inst != null ? Gear.DisplayName(db, inst) : d.name, UIStyle.RarityColor(d.rarity))).Append("</b>");
            if (q > 0)
            {
                sb.Append(UIStyle.Col(" (jakość " + new string('★', q) + ")", UIStyle.gold));
                if (full && d.weapon != null && d.slot == "weapon") sb.Append("\n").Append(UIStyle.Col((q == 2 ? "Mistrzowska" : "Dobra") + " robota: +" + 6 * q + "% obrażeń, +" + 2 * q + "% celności", UIStyle.gold));
                else if (full && d.armor != null && d.armor.armor > 0) sb.Append("\n").Append(UIStyle.Col((q == 2 ? "Mistrzowska" : "Dobra") + " robota: +" + q + " pancerza", UIStyle.gold));
            }
            if (full && inst != null && inst.up > 0)
            {
                if (d.weapon != null) sb.Append("\n").Append(UIStyle.Col("Ulepszenie +" + inst.up + ": +" + 7 * inst.up + "% obrażeń, +" + inst.up + " celności", UIStyle.gold));
                else if (d.armor != null) sb.Append("\n").Append(UIStyle.Col("Ulepszenie +" + inst.up + ": " + (d.armor.armor > 0 ? "+" + inst.up + " pancerza" : "") + (d.armor.block > 0 ? (d.armor.armor > 0 ? ", " : "") + "+" + 3 * inst.up + "% bloku" : ""), UIStyle.gold));
            }
            if (full && !string.IsNullOrEmpty(d.desc)) sb.Append("\n").Append(d.desc);
            if (d.type == "book" && d.use != null && game?.state?.pc != null) AppendRecipeBookTip(sb, d.use);
            if (full) GearTip(sb, d, inst, true, q);
            if (d.weapon != null)
            {
                var w = d.weapon;
                // jakość (★ +6%) i ulepszenie (+7%/poziom) działają jak premia do obrażeń broni w ręce (Stats.Recalc) – liczby już z nimi
                int up = inst?.up ?? 0;
                float own = d.slot == "weapon" ? 0.06f * q + 0.07f * up : 0f;
                int bmn = Mathf.RoundToInt(w.min * (1 + own)), bmx = Mathf.RoundToInt(w.max * (1 + own));
                sb.Append("\nObrażenia: <b>").Append(bmn).Append("–").Append(bmx).Append(" ").Append(GameDB.DamageTypeName(w.type)).Append("</b>");
                string yours = null;
                if (d.slot == "weapon" && game?.stats != null)
                {
                    float m = WeaponMultFor(d, q, inst);
                    int mn = Mathf.RoundToInt(w.min * m), mx = Mathf.RoundToInt(w.max * m);
                    if (mn != bmn || mx != bmx) yours = "  (u ciebie " + mn + "–" + mx + ")";   // tylko gdy różni się od podanych
                }
                if (yours != null) sb.Append(UIStyle.Col(yours, UIStyle.dim));
                else if (bmn != w.min || bmx != w.max) sb.Append(UIStyle.Col("  (bazowo " + w.min + "–" + w.max + ")", UIStyle.dim));
                sb.Append("\n").Append(Game.WeaponClassName(w.cls)).Append(w.twoHanded ? ", dwuręczna" : ", jednoręczna");
                if (w.range > 1) sb.Append(", zasięg ").Append(w.range).Append(" pól");
                int acc = w.acc + (d.slot == "weapon" ? 2 * q + up : 0);
                if (acc != 0) sb.Append("\nCelność: ").Append(Signed(acc, 0)).Append("%");
                if (w.crit != 0) sb.Append("\nTrafienia krytyczne: ").Append(Signed(w.crit, 0)).Append("%");
                if (w.armorPen > 0) sb.Append("\nPrzebicie pancerza: ignoruje ").Append((int)Math.Round(w.armorPen * 100)).Append("% pancerza celu");
                if (!string.IsNullOrEmpty(w.ammo))
                {
                    sb.Append("\nAmunicja: ").Append(db.ItemName(w.ammo));
                    string inUse = game?.state != null ? game.AmmoInUse(w.ammo) : null;
                    if (inUse != null && inUse != w.ammo) sb.Append(UIStyle.Col("  (strzelasz: " + db.ItemName(inUse) + ")", UIStyle.dim));
                }
                if (d.use != null) foreach (var s in d.use.statuses) { var sd = db.Status(s.status); if (sd != null) sb.Append("\nPrzy trafieniu: ").Append(UIStyle.Col(sd.name, UIStyle.bad)).Append(" (").Append(Mathf.RoundToInt(s.chance * 100)).Append("% szansy, ").Append(Tury(s.duration)).Append(")"); }
                var hint = DamageTypeHint(w.type);
                if (full && hint != null) sb.Append("\n").Append(UIStyle.Col(hint, UIStyle.dim));
            }
            if (d.ammoDef != null)
            {
                // odmiana amunicji (część 76): premie do strzału i wybór w ekwipunku
                sb.Append("\nAmunicja do broni, która strzela: ").Append(db.ItemName(d.ammoDef.family));
                string bonus = Game.AmmoBonusText(d.ammoDef);
                if (bonus.Length > 0) sb.Append("\nKażdy strzał: ").Append(UIStyle.Col(bonus, UIStyle.good));
                foreach (var e in d.ammoDef.onHit) { var sd = db.Status(e.status); if (sd != null) sb.Append("\nPrzy trafieniu: ").Append(UIStyle.Col(sd.name, UIStyle.bad)).Append(" (").Append(Mathf.RoundToInt(e.chance * 100)).Append("% szansy, ").Append(Tury(e.duration)).Append(")"); }
                if (game?.state != null && game.AmmoInUse(d.ammoDef.family) == d.id) sb.Append("\n").Append(UIStyle.Col("W użyciu – tą amunicją strzelasz teraz.", UIStyle.gold));
                else if (full) sb.Append("\n").Append(UIStyle.Col("Wybierz „Strzelaj tą amunicją”, żeby jej używać. Gdy się skończy, strzelasz zwykłą.", UIStyle.dim));
            }
            if (d.armor != null)
            {
                var a = d.armor;
                if (a.armor > 0 && !full)
                {
                    // porównanie dymkami: jeden wiersz – ile ten egzemplarz zatrzymuje każdego typu obrażeń (z jakością, ulepszeniem i stanem)
                    float arm = (a.armor + q + (inst?.up ?? 0)) * (inst != null ? Gear.ArmorEff(Gear.Cond(db, inst)) : 1f);
                    var per = new List<string>();
                    foreach (var t in Stats.PhysicalTypes) per.Add(GameDB.DamageTypeName(t) + " −" + Num(arm * Stats.ArmorFactor(a, t) * Stats.ArmorPerPoint));
                    sb.Append("\nPancerz <b>").Append(Num(arm)).Append("</b>: ").Append(string.Join(" · ", per));
                }
                else if (a.armor > 0)
                {
                    // z jakością i ulepszeniem (jak w Stats.Recalc); stan egzemplarza opisuje wiersz wytrzymałości
                    int tot = a.armor + q + (inst?.up ?? 0);
                    sb.Append("\nPancerz: <b>").Append(tot).Append(" pkt</b>").Append(tot != a.armor ? UIStyle.Col(" (bazowo " + a.armor + ")", UIStyle.dim) : "").Append(" – na trafienie zatrzymuje:");
                    foreach (var t in Stats.PhysicalTypes)
                    {
                        float f = Stats.ArmorFactor(a, t);
                        sb.Append("\n   ").Append(GameDB.DamageTypeName(t)).Append(": −").Append(Num(tot * f * Stats.ArmorPerPoint)).Append(UIStyle.Col(" (skuteczność " + Mathf.RoundToInt(f * 100) + "%)", f >= 1.05f ? UIStyle.good : f <= 0.75f ? UIStyle.bad : UIStyle.dim));
                    }
                }
                if (a.block > 0) sb.Append("\nBlok: ").Append(full ? a.block + 3 * (inst?.up ?? 0) : Mathf.RoundToInt((a.block + 3 * (inst?.up ?? 0)) * (inst != null ? Gear.ArmorEff(Gear.Cond(db, inst)) : 1f))).Append(full ? "% szansy (zablokowany cios: 30% obrażeń)" : "%");
                if (a.evasionPenalty > 0) sb.Append("\nUnik: −").Append(a.evasionPenalty).Append("%");
                foreach (var kv in a.resist) sb.Append("\nOdporność (").Append(GameDB.DamageTypeName(kv.Key)).Append("): ").Append(Pct(kv.Value));
            }
            foreach (var kv in d.mods) sb.Append("\n").Append(ModValue(kv.Key, kv.Value));
            if (!full) GearTip(sb, d, inst, false, q);   // w porównaniu: stan i runy pod obrażeniami/ochroną i premiami
            if (d.use != null)
            {
                if (d.use.heal > 0) sb.Append("\nLeczy: ").Append(game.UseHealing(d, q));
                if (d.use.energy > 0) sb.Append("\nEnergia: +").Append(Game.QualityAmount(d.use.energy, q));
                if (d.use.xp > 0) sb.Append("\nDoświadczenie: +").Append(Game.QualityAmount(d.use.xp, q)).Append(" PD");
                if (d.use.faith != 0) sb.Append("\nWiara: ").Append(Signed(d.use.faith, 0));
                if (d.use.food > 0)
                {
                    sb.Append("\nSytość: +").Append(Game.QualityAmount(d.use.food, q));
                    if (game.IsTravelFood(d))
                        sb.Append(UIStyle.Col("  (prowiant: " + Num(d.use.food / (float)Game.DailyRation, 2) + " dnia drogi)", UIStyle.dim));
                }
                if (d.use.fatigue != 0) sb.Append("\nWypoczęcie: ").Append(d.use.fatigue < 0 ? "+" + Game.QualityAmount(-d.use.fatigue, q) : "−" + d.use.fatigue);
                if (d.weapon == null) foreach (var s in d.use.statuses) { var sd = db.Status(s.status); if (sd != null) sb.Append("\n").Append(UIStyle.Col(sd.name, sd.good ? UIStyle.good : UIStyle.bad)).Append(" (").Append(Tury(game.UseStatusDuration(d, s, q))).Append("): ").Append(StatusEffectText(sd, s.power, game.UseStatusStrength(d, s, q))); }
                if (d.use.strain.Count > 0)
                {
                    var sl = new List<string>();
                    foreach (var kv in d.use.strain) sl.Add(GameDB.ElementName(kv.Key).ToLower() + (kv.Value < 0 ? " −" + Num(-kv.Value * Game.QualityMultiplier(q)) : " +" + Num(kv.Value)));
                    sb.Append("\nPiętno: ").Append(string.Join(", ", sl));
                }
                if (d.use.repair > 0) sb.Append("\n").Append(UIStyle.Col("Naprawa sprzętu: +" + Num(d.use.repair * Game.QualityMultiplier(q) * 100, 1) + "% wytrzymałości – bez kowadła i bez Kowalstwa (" + Game.GlueRepairMinutes + " min).", UIStyle.gold));
                if (d.use.script != null && d.use.script.Contains("bond:"))
                {
                    string bel = d.use.script.Substring(d.use.script.IndexOf("bond:") + 5).Split(';')[0];
                    bool has = game.state.pc.bonds != null && game.state.pc.bonds.Contains(bel);
                    sb.Append("\n").Append(UIStyle.Col("Więź z żywiołem (" + GameDB.ElementName(bel) + ")" + (has ? " – tę więź już masz" : " – na zawsze")
                        + "\n+1 Siły Woli, −20% kosztu energii zaklęć tego żywiołu, −50% narastania jego Piętna.", has ? UIStyle.dim : UIStyle.magic));
                }
                if (d.use.script == "glow_trail") sb.Append("\n").Append(UIStyle.Col("W podziemiach: odkrywa na mapie drogę do wyjścia na wyższy poziom.", UIStyle.gold));
                if (d.use.cure.Count > 0) { sb.Append("\nUsuwa: "); var cl = new List<string>(); foreach (var cu in d.use.cure) cl.Add(db.Status(cu)?.name ?? cu); sb.Append(string.Join(", ", cl)); }
                if (d.use.weaken.Count > 0) { sb.Append("\nOsłabia: "); var wl = new List<string>(); foreach (var kv in d.use.weaken) wl.Add((db.Status(kv.Key)?.name ?? kv.Key) + " (−" + Game.QualityAmount(kv.Value, q) + " mocy)"); sb.Append(string.Join(", ", wl)); }
                if (!string.IsNullOrEmpty(d.use.throwAbility)) ThrowTip(sb, d, q);
                else if (game.IsVialItem(d) && d.use.consumed) sb.Append("\n").Append(UIStyle.Col("W fiolce – po użyciu zostaje pusta fiolka.", UIStyle.dim));
                if (d.tags.Contains("alcohol")) sb.Append("\n").Append(UIStyle.Col("Alkohol: pity po pijanemu może zamroczyć (Kondycja chroni).", UIStyle.dim));
            }
            else if (game.IsVialItem(d)) sb.Append("\n").Append(UIStyle.Col("W fiolce – po przelaniu przy warzeniu zostaje pusta fiolka.", UIStyle.dim));
            if (d.use != null && !string.IsNullOrEmpty(d.use.teachAbility) && db.Ability(d.use.teachAbility) is AbilityDef tab && game?.state != null)
            {
                // księga/inkantacja: czego uczy i czy możesz to teraz pojąć
                string tw = game.state.pc.abilities.Contains(tab.id) ? "Znasz już to zaklęcie." : game.SpellLearnBlocker(tab);
                sb.Append("\nUczy: ").Append(tab.name).Append(tab.reqLevel > 1 ? UIStyle.Col("  (poziom " + tab.reqLevel + ")", UIStyle.dim) : "");
                if (tw != null) sb.Append("\n").Append(UIStyle.Col(tw, UIStyle.bad));
            }
            if (d.use?.learnMagicMin > 0)
                sb.Append("\n").Append(UIStyle.Col("Wymagana Magia: " + d.use.learnMagicMin, game.stats.Skill("magic") >= d.use.learnMagicMin ? UIStyle.dim : UIStyle.bad));
            if (d.categories.Count > 0) sb.Append("\n").Append(UIStyle.Col("Alchemia: " + string.Join(" · ", d.categories), UIStyle.magic));
            if (d.tags.Contains("giant")) sb.Append("\n").Append(UIStyle.Col("Tylko dla Drimharów.", UIStyle.dim));
            if (d.tags.Contains("forbidden")) sb.Append("\n").Append(UIStyle.Col("Zakazane!", UIStyle.bad));
            sb.Append("\n").Append(UIStyle.Col("Wartość: " + (inst != null ? Gear.Value(db, inst) : d.value) + " " + db.config.currencyShort + "   Waga: " + d.weight.ToString("0.##") + " kg", UIStyle.dim));
            return sb.ToString();
        }

        void AppendRecipeBookTip(System.Text.StringBuilder sb, UseEffect use)
        {
            void AppendRecipe(string id)
            {
                if (string.IsNullOrEmpty(id) || !db.recipes.TryGetValue(id, out var recipe)) return;
                sb.Append("\nUczy: ").Append(recipe.name);
                if (game.KnowsRecipe(recipe)) sb.Append(UIStyle.Col(" · już znasz", UIStyle.gold));
            }

            if (use.TeachesRecipes)
            {
                foreach (var id in use.TaughtRecipes()) AppendRecipe(id);
                return;
            }
            if (string.IsNullOrEmpty(use.script)) return;
            const string recipeAction = "recipe:";
            foreach (var action in use.script.Split(';'))
            {
                var part = action.Trim();
                if (part.StartsWith(recipeAction, StringComparison.Ordinal)) AppendRecipe(part.Substring(recipeAction.Length));
            }
        }

        static string AbilityDamageTypeText(AbilityDef ab)
        {
            if (ab.damageTypes.Count == 0) return GameDB.DamageTypeName(ab.damage.type);
            if (ab.damageTypes.Count == 1) return GameDB.DamageTypeName(ab.damageTypes[0]);
            return ab.damageTypes.TrueForAll(t => Array.IndexOf(GameDB.Elements, t) >= 0) ? "(losowy żywioł)" : "(losowy typ)";
        }

        /// <summary>Preparat rzucany: zasięg, obszar, obrażenia (święte – osobno dla żywych i nieumarłych) i nakładane stany.</summary>
        void ThrowTip(System.Text.StringBuilder sb, ItemDef d, int q)
        {
            var ab = db.Ability(d.use.throwAbility);
            if (ab == null) { sb.Append("\n").Append(UIStyle.Col("Rzucana – wskaż cel.", UIStyle.gold)); return; }
            int range = ab.range + (int)game.stats.Mod("throw_range");
            string area = ab.radius > 0 ? "obszar " + (2 * ab.radius + 1) + "×" + (2 * ab.radius + 1) + " pól wokół wskazanego miejsca" : "jeden cel";
            sb.Append("\n").Append(UIStyle.Col("Rzucana – zasięg " + range + " " + U.Plural(range, "pole", "pola", "pól") + ", " + area + "." + (game.IsVialItem(d) ? " Fiolka pęka." : ""), UIStyle.gold));
            if (ab.damage != null && ab.damage.max > 0)
            {
                float strength = Game.QualityMultiplier(q);
                sb.Append("\nObrażenia: <b>").Append(Mathf.RoundToInt(ab.damage.min * strength)).Append("–").Append(Mathf.RoundToInt(ab.damage.max * strength)).Append(" ").Append(AbilityDamageTypeText(ab)).Append("</b>");
                if (ab.unholyOnly)
                    sb.Append("\n").Append(UIStyle.Col("Rani tylko nieumarłych, demony i sługi Kainera – żywym nie szkodzi.", UIStyle.dim));
                else if (ab.damage.type == "holy")
                    sb.Append("\n").Append(UIStyle.Col("Pełne nieumarłym, demonom i sługom Kainera; żywym – połowa (" + Mathf.RoundToInt(ab.damage.min * Game.HolyVsLiving) + "–" + Mathf.RoundToInt(ab.damage.max * Game.HolyVsLiving) + ").", UIStyle.dim));
            }
            foreach (var e in ab.effects)
            {
                var sd = db.Status(e.status); if (sd == null) continue;
                float chance = Game.QualityThrowChance(e, q);
                sb.Append("\nNakłada: ").Append(UIStyle.Col(sd.name, sd.good ? UIStyle.good : UIStyle.bad))
                  .Append(" (").Append(Tury(Game.QualityThrowDuration(e, q))).Append(chance < 0.999f ? ", szansa " + Mathf.RoundToInt(chance * 100) + "%" : "").Append(") – ").Append(StatusEffectText(sd, e.power, sd.stack ? 1f : Game.QualityMultiplier(q)));
            }
            if (ab.radius > 0 && !ab.unholyOnly) sb.Append("\n").Append(UIStyle.Col("Działa na każdego w obszarze – także na ciebie, jeśli stoisz za blisko.", UIStyle.dim));
            if (d.id == "holy_water") sb.Append("\n").Append(UIStyle.Col("Zmywa Woń grobu po ołtarzu Kainera – gdy ją masz, użycie to obmycie, nie rzut.", game.player != null && game.player.Has("grave_scent") ? UIStyle.gold : UIStyle.dim));
        }

        /// <summary>Wytrzymałość, runy i paliwo w dymku przedmiotu.</summary>
        /// <summary>Mnożnik obrażeń postaci z tą bronią w ręce: bieżący mnożnik bez wkładu broni trzymanej teraz
        /// (jakość, ulepszenie, stan, premie przedmiotu i run – Stats.Recalc) plus wkład tego egzemplarza.</summary>
        float WeaponMultFor(ItemDef d, int q, ItemStack inst)
        {
            bool ranged = d.weapon.range > 1;
            float m = ranged ? game.stats.RangedMultFor(d.weapon.cls) : game.stats.MeleeMultFor(armed: true);
            if (game.state.pc.equip.TryGetValue("weapon", out var cur) && cur != null && db.Item(cur.id) is ItemDef cd && cd.weapon != null)
                m -= WeaponOwnDmg(cd, cur.q, cur, ranged);
            return Mathf.Max(0.3f, m + WeaponOwnDmg(d, q, inst, ranged));
        }

        float WeaponOwnDmg(ItemDef d, int q, ItemStack inst, bool ranged)
        {
            float v = 0.06f * q + U.GetOr(d.mods, "dmg") + (ranged ? U.GetOr(d.mods, "dmg_ranged") : 0f);
            if (inst == null) return v;
            v += 0.07f * inst.up + Gear.WeaponPenalty(Gear.Cond(db, inst));
            foreach (var rn in Gear.Runes(db, inst)) v += U.GetOr(rn.mods, "dmg") + (ranged ? U.GetOr(rn.mods, "dmg_ranged") : 0f);
            return v;
        }

        void GearTip(System.Text.StringBuilder sb, ItemDef d, ItemStack inst, bool full = true, int q = 0)
        {
            if (d.durability > 0)
            {
                if (inst != null)
                {
                    float c = Gear.Cond(db, inst);
                    Color col = c <= 0 ? UIStyle.bad : c <= 0.25f ? new Color(1f, 0.55f, 0.3f) : c <= 0.5f ? UIStyle.gold : UIStyle.good;
                    sb.Append("\nWytrzymałość: ").Append(UIStyle.Col("<b>" + Gear.Dur(db, inst) + "/" + Gear.MaxDur(db, inst) + "</b> (" + Gear.CondName(c) + ")", col));
                    if (c <= 0) sb.Append("\n").Append(UIStyle.Col(d.weapon != null ? "Zniszczona: −50% obrażeń, −10 celności." : "Zniszczony: nie daje ochrony.", UIStyle.bad));
                    else if (c <= 0.25f) sb.Append("\n").Append(UIStyle.Col(d.weapon != null ? "Uszkodzona: −15% obrażeń." : "Uszkodzony: −25% ochrony.", new Color(1f, 0.55f, 0.3f)));
                }
                else sb.Append("\nWytrzymałość: ").Append(q > 0 ? Mathf.RoundToInt(d.durability * (1 + 0.2f * q)) : d.durability);   // jakość ★: +20% (Gear.MaxDur)
                int slots = inst != null ? Gear.RuneSlots(db, inst) : 1;
                int used = inst?.runes?.Count ?? 0;
                if (inst != null && inst.runes != null)
                    foreach (var r in inst.runes) { var rd = db.Item(r); if (rd?.rune != null) sb.Append("\n").Append(UIStyle.Col("◆ " + rd.name + ": " + RuneEffect(rd.rune), UIStyle.magic)); }
                if (full) sb.Append("\n").Append(UIStyle.Col("Gniazda run: " + used + "/" + slots + (slots < 2 && (inst == null || inst.up < Gear.MaxUpgrade) ? " (drugie po ulepszeniu do +3)" : ""), UIStyle.dim));
            }
            else if (d.weapon != null || (d.armor != null && (d.armor.armor > 0 || d.armor.block > 0)))
            {
                if (full) sb.Append("\n").Append(UIStyle.Col("Nie zużywa się – takiego dzieła żaden kowal nie przekuje: bez ulepszeń i run.", UIStyle.dim));
            }
            else if (d.rune != null)
            {
                sb.Append("\n").Append(UIStyle.Col("Runa – " + (d.rune.target == "weapon" ? "na broń" : d.rune.target == "armor" ? "na pancerz lub tarczę" : "na broń albo pancerz") + ": " + RuneEffect(d.rune), UIStyle.magic));
                sb.Append("\n").Append(UIStyle.Col("Wyryjesz ją przy kowadle (Kowalstwo 20+, szansa zależy od umiejętności) albo u kowala za opłatą (zawsze się udaje).", UIStyle.dim));
            }
            if (d.light > 0)
            {
                sb.Append("\nŚwiatło: promień ").Append(d.light).Append(" pól").Append(UIStyle.Col(d.burn > 0 ? " – świeci i zużywa się tylko nocą i w podziemiach" : " – nocą i w podziemiach", UIStyle.dim));
                if (d.burn > 0)
                {
                    int fuel = inst != null ? Gear.Fuel(db, inst) : d.burn;
                    sb.Append("\n").Append(fuel <= 0 ? UIStyle.Col(string.IsNullOrEmpty(d.fuelItem) ? "Wypalona." : "Pusta – napełnij: " + db.ItemName(d.fuelItem) + ".", UIStyle.bad)
                        : fuel >= d.burn ? "Pali się: " + BurnTime(d.burn) : "Pali się jeszcze: " + BurnTime(fuel) + " z " + BurnTime(d.burn));
                }
            }
        }

        /// <summary>„1 tura”, „3 tury”, „5 tur”, „22 tury”.</summary>
        public static string Tury(int n)
        {
            int a = Math.Abs(n);
            return n + (a == 1 ? " tura" : a % 10 >= 2 && a % 10 <= 4 && (a % 100 < 10 || a % 100 >= 20) ? " tury" : " tur");
        }

        string BurnTime(int turns)
        {
            int min = turns * db.config.secondsPerTurn / 60;
            return min >= 60 ? (min / 60) + " h" + (min % 60 >= 5 ? " " + (min % 60) + " min" : "") : Mathf.Max(1, min) + " min";
        }

        /// <summary>Opis efektu runy. Gdy gracz ma talent Nasycenie magią, podaje wartości już wzmocnione (to one działają na sprzęcie).</summary>
        public string RuneEffect(RuneDef r)
        {
            float b = game?.stats != null ? game.stats.RuneBoostFor(r) : 0f, k = 1 + b;
            string F(int v) => Stats.RuneDamageBoosted(v, b).ToString();
            var parts = new List<string>();
            if (r.dmg != null) parts.Add("+" + F(r.dmg.min) + "–" + F(r.dmg.max) + " obrażeń (" + GameDB.DamageTypeName(r.dmg.type) + ")");
            if (r.heresyOnHit > 0) parts.Add("+" + r.heresyOnHit + " herezji, gdy runa zrani cel");
            foreach (var e in r.onHit) { var sd = db.Status(e.status); if (sd != null) parts.Add(Mathf.RoundToInt(Mathf.Min(Game.MaxRollPercent / 100f, e.chance * k) * 100) + "% szansy: " + sd.name); }
            foreach (var kv in r.mods) parts.Add(ModValue(kv.Key, Stats.RuneModBoosted(kv.Key, kv.Value, b)));
            if (r.pen > 0) parts.Add("przebicie pancerza " + Num(r.pen * k * 100, b > 0 ? 1 : 0) + "%");
            if (r.lifesteal > 0) parts.Add("leczy " + Num(r.lifesteal * k * 100, b > 0 ? 1 : 0) + "% zadanych obrażeń");
            if (r.wear < 1) parts.Add("zużycie −" + Mathf.RoundToInt((1 - Stats.RuneWearBoosted(r.wear, b)) * 100) + "%");
            if (r.durMult > 1) parts.Add("wytrzymałość +" + Mathf.RoundToInt((r.durMult - 1) * 100) + "%");
            return string.Join(", ", parts) + (b > 0 ? UIStyle.Col(" (z Nasyceniem magią +" + Mathf.RoundToInt(b * 100) + "%)", UIStyle.dim) : "");
        }

        public static string ModName(string k)
        {
            switch (k)
            {
                case "hp": return "Zdrowie"; case "energy": return "Energia"; case "armor": return "Pancerz"; case "acc": return "Celność"; case "evasion": return "Unik";
                case "crit": return "Trafienia krytyczne"; case "dmg": return "Obrażenia"; case "dmg_ranged": return "Obrażenia dystansowe"; case "spell": return "Moc zaklęć"; case "prayer": return "Moc modlitw"; case "sight": return "Pole widzenia";
                case "dmg_melee": return "Obrażenia bronią białą";
                case "acc_ranged": return "Celność dystansowa";
                case "dmg_ranged_distant": return "Obrażenia dystansowe od " + Game.LongShotMinDistance + " pól";
                case "dmg_element_switch": return "Obrażenia czaru po zmianie żywiołu w walce";
                case "extra_harvest": return "Szansa na dodatkową porcję przy zbiorze"; case "witness_range": return "Zasięg, z którego świadkowie widzą czar";
                case "darkvision": return "Widzenie w ciemności"; case "speed": case "speed_pct": return "Szybkość"; case "carry": return "Udźwig"; case "trade": return "Warunki handlu";
                case "regen": case "regen_pct": return "Regeneracja zdrowia"; case "energy_regen": case "energy_regen_pct": return "Regeneracja energii"; case "energy_pct": return "Energia maks."; case "strain_resist": return "Odporność na Piętno"; case "cast_cost": return "Koszt energii zaklęć";
                case "hp_pct": return "Maksymalne zdrowie"; case "xp": return "Doświadczenie"; case "light": return "Światło";
                case "stun_resist": return "Odporność na ogłuszenie"; case "mind_resist": return "Odporność umysłu"; case "throw_range": return "Zasięg rzutu"; case "block": return "Blok";
                case "travel_speed": return "Szybkość podróży"; case "ambush_avoid": return "Unikanie zasadzek"; case "learn": return "Nauka umiejętności"; case "alchemy_luck": return "Szczęście w alchemii";
                case "skinning": return "Łup ze zwierząt"; case "shots": return "Liczba strzałów";
                case "persuade": return "Szansa na wykręcenie się przy zatrzymaniu"; case "pickpocket": return "Szansa na kradzież kieszonkową"; case "lockpick_break": return "Ryzyko złamania wytrycha";
                case "brew_power": return "Moc mikstur i eliksirów (leczenie, czas działania)"; case "relentless": return "Obrażenia poniżej 30% zdrowia"; case "dmg_unholy": return "Obrażenia przeciw nieumarłym, demonom i sługom Kainera"; case "fine_discount": return "Grzywny i łapówki"; case "rep_gain": return "Reputacja za zadania";
                case "tame": return "Szansa na oswojenie zwierzęcia"; case "bond_gain": return "Przyrost więzi z towarzyszem";
                case "dressing_heal": return "Leczenie bandaży i maści"; case "dot_short": return "Czas zatrucia i krwawienia";
                case "wear": return "Zużycie sprzętu"; case "craft_speed": return "Czas pracy w kuźni"; case "rune_luck": return "Szansa na runę"; case "field_repair": return "Naprawa w polu";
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
            var r = new Rect(8, 8, 400, c.horse || game.OwnsMammoth ? 130 : 112);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            var clip = new GUIStyle(UIStyle.labelSmall) { clipping = TextClipping.Clip };
            GUI.Label(new Rect(r.x + 10, r.y + 6, 380, 22), "<b>" + c.name + "</b>  poz. " + c.level + "   " + UIStyle.Col(c.gold + " " + db.config.currencyShort, UIStyle.gold), UIStyle.label);
            UIStyle.Bar(new Rect(r.x + 10, r.y + 30, 170, 14), c.hp / (float)game.stats.MaxHp, new Color(0.75f, 0.12f, 0.12f), c.hp + "/" + game.stats.MaxHp);
            var provR = new Rect(r.x + 190, r.y + 28, 200, 20);
            GUI.Label(provR, "Prowiant: ~" + U.F(game.ProvisionDays(), 1) + " dnia", clip);
            if (provR.Contains(Event.current.mousePosition)) tooltipText = "<b>Prowiant</b>\nNa ile dni marszu wystarczy jedzenia w plecaku (dzień = " + Game.DailyRation + " pkt sytości).";
            var god = db.God(Calendar.SeasonGodId(t));
            GUI.Label(new Rect(r.x + 10, r.y + 50, 380, 20), Calendar.DateString(t) + ", " + Calendar.ClockString(t), clip);
            GUI.Label(new Rect(r.x + 10, r.y + 68, 380, 20), UIStyle.Col(Calendar.Season(t) + " (" + god?.name + ")", SpriteLib.Hex(god?.color ?? "#fff")) + " · Księżyc: " + Calendar.MoonName(t), clip);
            CalendarHotspot(new Rect(r.x + 6, r.y + 50, 388, 36), null);
            float ly2 = r.y + 86;
            if (c.horse || game.OwnsMammoth)
            {
                string mount = game.OwnsMammoth ? "Mamut: " + c.mammothName : "Koń: " + game.HorseDesc();
                GUI.Label(new Rect(r.x + 10, ly2, 380, 20), mount + " · obrok: " + game.CountItem("horse_feed"), clip); ly2 += 18;
            }
            GUI.Label(new Rect(r.x + 10, ly2, 380, 20), game.Traveling ? UIStyle.Col("W drodze do: " + game.LocName(game.state.travelDest), UIStyle.gold) : "Jesteś w: " + game.LocName(game.state.worldNode), clip);
            // podpisy lokacji
            DrawMapLabels();
            // przybliżanie mapy świata przyciskami (oprócz kółka myszy i +/−)
            {
                // przy prawej krawędzi ekranu; tylko gdy panel miejsca/planera sięga aż do nich – na lewo od niego
                var zr = new Rect(VW - 54, VH - 150, 44, 140);
                if (worldPanelBottom > zr.y - 8) zr.x = VW - 408 - 54;
                UIRect(zr);
                string[] zl = { "+", "−", "◎" };
                string[] zt = { "Przybliż mapę (kółko myszy, +)", "Oddal mapę (kółko myszy, −)", "Pokaż, gdzie jesteś (Spacja)" };
                for (int i = 0; i < 3; i++)
                {
                    var b = new Rect(zr.x, zr.y + i * 48, 44, 42);
                    if (GUI.Button(b, zl[i], UIStyle.button))
                    {
                        if (i == 0) mapZoom = Mathf.Min(4f, mapZoom * 1.25f);
                        else if (i == 1) mapZoom = Mathf.Max(0.35f, mapZoom / 1.25f);
                        else CenterOnPlayer();
                    }
                    if (b.Contains(Event.current.mousePosition)) tooltipText = zt[i];
                }
            }
            DrawLog();
            // panel bieżącego miejsca / celu
            var pr = new Rect(VW - 408, 8, 400, 0);
            if (game.Traveling)
            {
                pr.height = 96; UIRect(pr); worldPanelBottom = pr.yMax;
                GUI.Box(pr, "", UIStyle.panel);
                GUI.Label(new Rect(pr.x + 12, pr.y + 8, 380, 24), "Podróż: " + game.LocName(game.state.worldNode) + " → " + game.LocName(game.state.travelDest), UIStyle.labelBold);
                GUI.Label(new Rect(pr.x + 12, pr.y + 32, 380, 22), "Przystanki: " + string.Join(", ", game.state.travelPath.ConvertAll(x => game.LocName(x))), UIStyle.labelSmall);
                if (game.CanStopAtNextStop)
                {
                    var stopR = new Rect(pr.x + 12, pr.y + 58, 250, 30);
                    if (GUI.Button(stopR, "Zatrzymaj się w: " + game.LocName(game.state.travelPath[0]), UIStyle.buttonSmall)) StopTravelAtNextStop();
                    if (stopR.Contains(Event.current.mousePosition)) tooltipText = "<b>Zatrzymaj się na przystanku</b>\nPodróż dojedzie do najbliższego miejsca na trasie i tam się skończy. Nagłe zdarzenia na szlaku mogą ją przerwać wcześniej.";
                    if (GUI.Button(new Rect(pr.x + 270, pr.y + 58, 118, 30), "Pokaż mnie", UIStyle.buttonSmall)) CenterOnPlayer();
                }
                else if (GUI.Button(new Rect(pr.x + 12, pr.y + 58, 188, 30), "Pokaż mnie", UIStyle.buttonSmall)) CenterOnPlayer();
                return;
            }
            string node = selectedNode ?? game.state.worldNode;
            var l = db.Location(node);
            if (l == null) { worldPanelBottom = 0; return; }
            bool here = node == game.state.worldNode;
            var ls = game.Loc(node);
            string desc = l.desc ?? "";
            string fairInfo = game.FairInfo(l.id);
            if (fairInfo != null) desc += "\n" + UIStyle.Col(fairInfo, game.FairActive(l.id) ? UIStyle.gold : UIStyle.dim);
            float dh = UIStyle.wrapSmall.CalcHeight(new GUIContent(desc), 376);
            List<string> nbrs = here ? Neighbours(node) : null;
            float[] neighbourHeights = here ? NeighbourRowHeights(nbrs, 376) : null;
            float extra = here ? 150 + (nbrs.Count > 0 ? 26 + neighbourHeights.Sum() : 0) : 0;
            pr.height = here ? 60 + dh + extra : Mathf.Min(VH - 20, Mathf.Max(200, worldPanelH));
            UIRect(pr); worldPanelBottom = pr.yMax;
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
                var camp = new Rect(pr.x + 12, y, 184, 30);
                if (camp.Contains(Event.current.mousePosition))
                {
                    float foodAfter = game.ForecastCampSatiety();
                    var pc = game.state.pc;
                    tooltipText = "<b>Obóz (8 godz.)</b>\n" + NeedChange("Sytość", pc.food, foodAfter) + " · " + NeedChange("Wypoczęcie", 100 - pc.fatigue, 90);
                    if (foodAfter <= 0) tooltipText += "\n" + UIStyle.Col("Wygłodzenie. Ryzyko utraty PZ po przebudzeniu.", UIStyle.bad);
                    else if (foodAfter < Stats.LowNeed) tooltipText += "\n" + UIStyle.Col("Głód.", UIStyle.bad);
                    if (l.danger > 0) tooltipText += "\nMożliwy nocny napad.";
                }
                if (GUI.Button(camp, "Rozbij obóz (8 h)", UIStyle.buttonSmall)) game.CampInWild();
                if (GUI.Button(new Rect(pr.x + 204, y, 184, 30), "Ekwipunek", UIStyle.buttonSmall)) panel = Panel.Inventory;
                y += 36;
                if (nbrs.Count > 0)
                {
                    GUI.Label(new Rect(pr.x + 12, y, 376, 22), "Dokąd stąd prowadzą drogi:", UIStyle.labelBold); y += 24;
                    y = DrawNeighbourButtons(nbrs, neighbourHeights, pr.x + 12, y, 376, focusMap: true);
                }
                GUI.Label(new Rect(pr.x + 12, y, 376, 40), UIStyle.Col("Albo kliknij dowolne miejsce na mapie, aby zaplanować podróż. Przeciągaj mapę myszą, kółko – przybliżenie.", UIStyle.dim), UIStyle.wrapSmall);
                return;
            }
            y = DrawTravelPlanner(pr.x + 12, y, 376);
            worldPanelH = y - pr.y + 8;
        }
        float worldPanelH = 420;
        float worldPanelBottom = 9999;   // dół panelu miejsca/podróży z poprzedniej klatki (gdzie postawić przyciski przybliżenia)

        /// <summary>Planer podróży (sposób po lądzie, warianty trasy, odcinki, prowiant, „Wyrusz w drogę”) –
        /// wspólny dla panelu mapy świata i zakładki „Mapa świata” pod M. Zwraca y pod ostatnim elementem.</summary>
        float DrawTravelPlanner(float x, float y, float w)
        {
            var c = game.state.pc;
            var mouse = Event.current.mousePosition;
            GUI.Label(new Rect(x, y + 3, 90, 22), "Po lądzie:", UIStyle.labelBold);
            bool drimhar = c.race == "drimhar";
            if (travelPref == "wagon") travelPref = "foot";   // wóz to przewóz wstawiany przez planer, nie sposób podróży
            string[] modes = { "foot", drimhar ? "mammoth" : "horse" };
            string[] mnames = { "Pieszo", drimhar ? "Na mamucie" : "Konno" };
            string[] mtips = { "Za darmo, ok. 30 km dziennie traktem. Potrzebny prowiant.\nNa traktach między osadami planer może wstawić płatny wóz, a na wodzie łódź lub statek.",
                (drimhar ? Game.MammothTravelDescription : "Ok. 2× szybciej niż pieszo. Koń zimą i na pustyni je obrok.") + "\nPłatne przewozy (wóz, łódź, statek) planer wstawia sam." };
            if (c.horse) mtips[1] += "\n" + Game.DescribeHorseTraits(c.horseTraits);
            if (game.HasTravelSaddlebags) mtips[1] += "\nJuki · +" + Game.SaddlebagsCapacity + " kg udźwigu podczas jazdy";
            float mw = (w - 88 - 4) / 2f;
            for (int i = 0; i < 2; i++)
            {
                bool can = i != 1 || (drimhar ? game.OwnsMammoth : c.horse);
                GUI.enabled = can;
                var br = new Rect(x + 88 + i * (mw + 4), y, mw, 26);
                if (GUI.Button(br, mnames[i], travelPref == modes[i] ? UIStyle.buttonSel : UIStyle.buttonSmall)) { travelPref = modes[i]; RecalcPlan(); }
                GUI.enabled = true;
                if (br.Contains(mouse)) tooltipText = "<b>" + mnames[i] + "</b>\n" + mtips[i] + (can ? "" : UIStyle.Col(drimhar
                    ? "\nMamuta kupisz w Grodach Drimharów po zadaniu Skadry albo w Durvanie."
                    : "\nKonia kupisz u stajennego.", UIStyle.bad));
            }
            y += 32;
            if (plan == null) RecalcPlan();
            if (plan == null) return y;
            // warianty trasy
            GUI.Label(new Rect(x, y, w, 20), "Trasa:", UIStyle.labelBold); y += 22;
            // warianty o tej samej trasie łączą się w jeden przycisk („Najszybsza · Bezpieczna”)
            var groups = new List<List<string>>(); var sigs = new List<string>();
            foreach (var v in Game.RouteVariants)
            {
                if (!planVariants.TryGetValue(v, out var pv) || pv.error != null) continue;
                string signature = pv.Signature();
                int gi = sigs.IndexOf(signature);
                if (gi < 0) { sigs.Add(signature); groups.Add(new List<string>()); gi = groups.Count - 1; }
                groups[gi].Add(v);
            }
            if (variantStyle == null) { variantStyle = new GUIStyle(UIStyle.buttonWrap) { richText = true, fontSize = 12 }; variantSel = UIStyle.Sel(variantStyle); }
            int columns = Mathf.Clamp(groups.Count, 1, 2);
            float vw = (w - (columns - 1) * 6) / columns;
            var buttons = groups.ConvertAll(grp =>
            {
                var pv = planVariants[grp[0]];
                string summary = U.F(pv.days, 1) + " d · " + pv.cost + " " + db.config.currencyShort;
                string names = string.Join(" · ", grp.ConvertAll(Game.VariantShort));
                return (label: names + "\n" + UIStyle.Col(summary, grp.Contains(routeVariant) ? Color.white : UIStyle.dim), summary);
            });
            var rowHeights = new float[(groups.Count + columns - 1) / columns];
            for (int i = 0; i < buttons.Count; i++)
            {
                int row = i / columns;
                float height = variantStyle.CalcHeight(new GUIContent(buttons[i].label), vw);
                rowHeights[row] = Mathf.Max(rowHeights[row], Mathf.Max(42, Mathf.Ceil(height)));
            }
            for (int i = 0; i < groups.Count; i++)
            {
                var grp = groups[i]; var pv = planVariants[grp[0]];
                bool sel = grp.Contains(routeVariant);
                float rowHeight = rowHeights[i / columns];
                var br = new Rect(x + (i % columns) * (vw + 6), y, vw, rowHeight);
                if (GUI.Button(br, buttons[i].label, sel ? variantSel : variantStyle)) { routeVariant = grp[0]; plan = pv; mapView.ShowPlan(plan); }
                if (br.Contains(mouse))
                {
                    string desc = string.Join("\n", grp.ConvertAll(v => "<b>" + Game.VariantName(v) + "</b> – " + Game.VariantDesc(v)));
                    tooltipText = desc + "\n" + buttons[i].summary + " opłat · " + pv.km.ToString("0") + " km";
                }
                if (i % columns == columns - 1 || i == groups.Count - 1) y += rowHeight + 6;
            }
            if (plan.error == null)
            {
                // odcinki trasy
                foreach (var leg in plan.legs)
                {
                    string rt = leg.route.type == "river" && leg.mode != "boat" ? "brzegiem rzeki" : Game.RouteTypeName(leg.route.type);
                    string detail = rt + ", " + leg.km.ToString("0") + " km, " + Game.ModeName(leg.mode) + ", " + U.F(leg.days, 1) + " d." + (leg.cost > 0 ? ", " + leg.cost + " " + db.config.currencyShort : "");
                    string line = "• " + game.LocName(leg.to) + UIStyle.Col("  " + detail, UIStyle.dim);
                    float lh = UIStyle.wrapSmall.CalcHeight(new GUIContent(line), w);
                    GUI.Label(new Rect(x, y, w, lh), line, UIStyle.wrapSmall); y += lh;
                }
                y += 4;
                string risk = (plan.risk < 0.8f ? UIStyle.Col("niskie", UIStyle.good) : plan.risk < 2f ? UIStyle.Col("średnie", UIStyle.gold) : UIStyle.Col("wysokie", UIStyle.bad)) + UIStyle.Col(" (~" + Mathf.Max(0, Mathf.RoundToInt(plan.risk)) + ")", UIStyle.dim);
                string tot = "Razem: " + plan.km.ToString("0") + " km · " + U.F(plan.days, 1) + " dnia · ryzyko spotkań: " + risk;
                float th = UIStyle.wrapSmall.CalcHeight(new GUIContent(tot), w);
                var riskR = new Rect(x, y, w, th);
                GUI.Label(riskR, tot, UIStyle.wrapSmall); y += th + 2;
                if (plan.pursuitPct > 0)
                {
                    string pur = UIStyle.Col("Pościg: " + plan.pursuitPct + "% na dzień.", UIStyle.bad);   // osobno od zwykłych spotkań (część 70)
                    float purH = UIStyle.wrapSmall.CalcHeight(new GUIContent(pur), w);
                    var purR = new Rect(x, y, w, purH);
                    GUI.Label(purR, pur, UIStyle.wrapSmall); y += purH + 2;
                    if (purR.Contains(mouse)) tooltipText = "<b>Pościg</b>\nŁowcy nagród (list gończy), paladyni korony (królobójstwo) albo inkwizytorzy (herezja) – szansa na dzień drogi, osobno od zwykłych spotkań.";
                }
                if (riskR.Contains(mouse)) tooltipText = "<b>Ryzyko spotkań</b>\nSzacunkowa liczba zdarzeń na tej trasie." + (plan.pursuitPct > 0 ? "\n" + UIStyle.Col("Pościg: " + plan.pursuitPct + "% na dzień.", UIStyle.bad) + " Łowcy nagród, paladyni korony albo inkwizytorzy – osobno od zwykłych spotkań." : "");
                float prov = game.ProvisionDays();
                // gdy prowiantu brakuje, ostrzeżenie poniżej mówi to samo – zostaje tylko obrok dla wierzchowca
                bool provShort = !string.IsNullOrEmpty(plan.provisionWarning);
                string provTxt = provShort
                    ? (plan.feed > 0 ? "Obrok: " + game.CountItem("horse_feed") + "/" + plan.feed : null)
                    : "Prowiant w racjach: masz ~" + U.F(prov, 1) + " · zużyjesz ~" + plan.rations + (plan.feed > 0 ? " · obrok: " + game.CountItem("horse_feed") + "/" + plan.feed : "");
                if (provTxt != null)
                {
                    float ph = UIStyle.wrapSmall.CalcHeight(new GUIContent(provTxt), w);
                    var provR = new Rect(x, y, w, ph);
                    GUI.Label(provR, UIStyle.Col(provTxt, prov + 0.01f >= plan.rations && !provShort ? UIStyle.parchment : UIStyle.bad), UIStyle.wrapSmall); y += ph + 4;
                    if (provR.Contains(mouse)) tooltipText = "<b>Prowiant</b>\nWyżywienie jest w cenie rejsu statkiem. Podczas takiego rejsu własny prowiant zostaje w ekwipunku.\n"
                        + "Podczas marszu, jazdy wierzchem, przejazdu wozem i rejsu łodzią zużywasz " + Game.DailyRation + " pkt sytości z prowiantu na dobę.";
                }
                if (!string.IsNullOrEmpty(plan.provisionWarning))
                {
                    float height = UIStyle.wrapSmall.CalcHeight(new GUIContent(plan.provisionWarning), w);
                    GUI.Label(new Rect(x, y, w, height), UIStyle.Col(plan.provisionWarning, UIStyle.bad), UIStyle.wrapSmall);
                    y += height + 4;
                }
                if (plan.warnings.Count > 0)
                {
                    string warn = string.Join("\n", plan.warnings);
                    float wh = UIStyle.wrapSmall.CalcHeight(new GUIContent(warn), w);
                    GUI.Label(new Rect(x, y, w, wh), UIStyle.Col(warn, UIStyle.bad), UIStyle.wrapSmall); y += wh + 4;
                }
                string block = TravelBlocker();
                GUI.enabled = block == null;
                var gb = new Rect(x, y, w, 36);
                if (GUI.Button(gb, "Wyrusz w drogę", UIStyle.button)) BeginPlannedTravel();
                GUI.enabled = true;
                if (gb.Contains(mouse))
                {
                    if (block != null) tooltipText = UIStyle.Col(block, UIStyle.bad);
                    else
                    {
                        var needs = game.ForecastTravelNeeds(plan);
                        tooltipText = "<b>Prognoza na dotarcie</b>\n" + NeedChange("Sytość", c.food, needs.foodAfter)
                            + " · " + NeedChange("Wypoczęcie", 100 - c.fatigue, needs.restedAfter);
                        if (needs.starvationDamage) tooltipText += "\n" + UIStyle.Col("Ryzyko utraty PZ z głodu w drodze.", UIStyle.bad);
                        else if (needs.foodAfter < Stats.LowNeed) tooltipText += "\n" + UIStyle.Col(needs.foodAfter <= 0 ? "Wygłodzenie." : "Głód.", UIStyle.bad);
                    }
                }
                y += 40;
            }
            else
            {
                float eh = UIStyle.wrapSmall.CalcHeight(new GUIContent(plan.error), w);
                GUI.Label(new Rect(x, y, w, eh), UIStyle.Col(plan.error, UIStyle.bad), UIStyle.wrapSmall); y += eh + 4;
            }
            return y;
        }
        GUIStyle variantStyle, variantSel;

        /// <summary>Powód, dla którego nie można teraz wyruszyć (null = można).</summary>
        string TravelBlocker()
        {
            if (game.Traveling) return "Już jesteś w drodze.";
            if (game.state.mode != "local") return null;
            var lv = game.level;
            if (lv == null) return null;
            if (lv.isDeathRealm) return "Dusza w Ostatniej Podróży nie wybiera dróg.";
            if (lv.IsRoadEncounter) return "Wróć na szlak drogą przy prawej krawędzi mapy.";
            if (lv.scenario == "crypt" && game.scen?.resolved == true) return "Wróć na powierzchnię schodami w południowym przedsionku.";
            if (lv.isEncounter) return game.state.encounter?.sea == true ? "Wróć do rejsu przez luk na rufie." : "Najpierw zakończ trwające starcie.";
            if (lv.floor > 0) return "Najpierw zejdź z wieży.";
            if (lv.depth > 0 || db.Location(game.state.location)?.worldParent != null) return "Najpierw wyjdź na powierzchnię.";
            if (game.InCombat) return "Nie wyruszysz w trakcie walki – wrogowie są zbyt blisko.";
            return null;
        }

        /// <summary>Wyrusza wg bieżącego planu – także prosto z lokacji (najpierw wychodzi na trakt).</summary>
        void BeginPlannedTravel()
        {
            if (plan == null || plan.error != null || TravelBlocker() != null) return;
            var p = plan;
            if (game.state.mode == "local")
            {
                game.TryLeaveByEdge();
                if (game.state.mode != "world") return;
                plan = p;
            }
            game.travelPreference = travelPref;
            if (game.StartTravel(p)) { travelTimer = 0.2f; mapView.ShowPlan(p); panel = Panel.None; }
        }


        /// <summary>Sąsiednie miejsca połączone bezpośrednio drogą/szlakiem z danym węzłem mapy.</summary>
        List<string> Neighbours(string node)
        {
            var res = new List<string>();
            foreach (var r in game.RoutesFrom(node))
            {
                string other = Game.Other(r, node);
                if (res.Contains(other)) continue;
                var l = db.Location(other);
                if (l == null || l.worldParent != null || (l.hidden && !game.Loc(other).discovered)) continue;
                res.Add(other);
                if (res.Count >= 8) break;
            }
            return res;
        }

        const float NeighbourGap = 6;

        float[] NeighbourRowHeights(List<string> neighbours, float width)
        {
            float buttonWidth = (width - NeighbourGap) / 2;
            var heights = new float[(neighbours.Count + 1) / 2];
            for (int i = 0; i < neighbours.Count; i++)
            {
                float height = UIStyle.buttonWrap.CalcHeight(new GUIContent(game.LocName(neighbours[i])), buttonWidth);
                heights[i / 2] = Mathf.Max(heights[i / 2], Mathf.Max(27, Mathf.Ceil(height)) + NeighbourGap);
            }
            return heights;
        }

        float DrawNeighbourButtons(List<string> neighbours, float[] rowHeights, float x, float y, float width, bool focusMap)
        {
            float buttonWidth = (width - NeighbourGap) / 2;
            for (int i = 0; i < neighbours.Count; i++)
            {
                float rowHeight = rowHeights[i / 2];
                var rect = new Rect(x + (i % 2) * (buttonWidth + NeighbourGap), y, buttonWidth, rowHeight - NeighbourGap);
                if (GUI.Button(rect, game.LocName(neighbours[i]), UIStyle.buttonWrap))
                {
                    selectedNode = neighbours[i];
                    RecalcPlan();
                    if (focusMap) FocusMapOn(selectedNode);
                }
                if (i % 2 == 1 || i == neighbours.Count - 1) y += rowHeight;
            }
            return y;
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

        /// <summary>Podpisy miejsc na mapie podróży (prostokąt w pikselach GUI, id) – klik w nazwę wyznacza trasę jak klik w znacznik.</summary>
        readonly List<KeyValuePair<Rect, string>> mapLabelHits = new List<KeyValuePair<Rect, string>>();
        public string MapLabelAt(Vector2 guiPos)
        {
            for (int i = mapLabelHits.Count - 1; i >= 0; i--) if (mapLabelHits[i].Key.Contains(guiPos)) return mapLabelHits[i].Value;
            return null;
        }

        void DrawMapLabels()
        {
            mapLabelHits.Clear();
            var st = new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
            var sh = new GUIStyle(st) { normal = { textColor = new Color(0, 0, 0, 0.9f) } };
            bool zoomed = cam.orthographicSize < 520;
            foreach (var l in db.locations.Values)
            {
                if (l.worldParent != null) continue;
                var ls = game.Loc(l.id);
                if (l.hidden && !ls.discovered) continue;
                bool important = l.type == "capital" || l.type == "city";
                if (!zoomed && !important && l.id != game.state.worldNode && l.id != selectedNode) continue;
                var sp = cam.WorldToScreenPoint(mapView.W(l.x, l.y));
                float x = sp.x / guiScale, y = (UnityEngine.Screen.height - sp.y) / guiScale;
                if (x < -100 || x > VW + 100 || y < -50 || y > VH + 50) continue;
                var r = new Rect(x - 80, y + 12, 160, 20);
                Color col = l.id == selectedNode ? UIStyle.gold : ls.visited ? Color.white : new Color(0.9f, 0.85f, 0.75f);
                GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), l.name, sh);
                st.normal.textColor = col;
                GUI.Label(r, l.name, st);
                float tw = Mathf.Min(r.width, st.CalcSize(new GUIContent(l.name)).x);
                var hit = new Rect(x - tw / 2 - 3, r.y, tw + 6, 20);
                mapLabelHits.Add(new KeyValuePair<Rect, string>(hit, l.id));
                if (hit.Contains(Event.current.mousePosition) && panel == Panel.None) tooltipText = "<b>" + l.name + "</b>\n" + UIStyle.Col(l.id == game.state.worldNode ? "Jesteś tutaj." : "Kliknij, aby zaplanować podróż.", UIStyle.dim);
                // podpowiedź z zadaniem
                foreach (var qs in game.state.quests.Values)
                {
                    if (qs.done || qs.failed) continue;
                    if (game.QuestMapLocation(qs)?.id == l.id) { GUI.Label(new Rect(x - 8, y - 34, 16, 20), UIStyle.Col("!", db.Quest(qs.id).main ? UIStyle.gold : new Color(0.5f, 0.85f, 1f)), new GUIStyle(UIStyle.header) { alignment = TextAnchor.MiddleCenter }); break; }
                }
            }
        }
    }
}
