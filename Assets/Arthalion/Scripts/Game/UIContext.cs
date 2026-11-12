// Arthalion RPG - menu kontekstowe pod prawym przyciskiem myszy (PPM):
//  * na postaci: rozmowa, handel, obejrzenie, atak (z ostrzeżeniem o przestępstwie), strzał, zdolności,
//  * na obiektach: otwórz, zbierz, módl się, przeczytaj, zejdź…, na przedmiotach na ziemi: podnieś,
//  * na terenie: idź tutaj, obejrzyj (tu trafiły nazwy podłoża – nie ma ich już w dymkach),
//  * na pasku szybkiego dostępu: przypisz zdolność lub przedmiot, wyczyść; w ekwipunku: użyj, załóż, na pasek, upuść.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        class CtxItem
        {
            public string label, tip;
            public Action act;
            public bool enabled = true, header, danger, sub;
        }
        class CtxMenu { public Vector2 pos; public string title; public List<CtxItem> items = new List<CtxItem>(); public Rect rect; }
        CtxMenu ctx;

        // akcja wykonywana po dojściu do celu (menu kontekstowe: „Rozmawiaj”, „Handluj”… z daleka)
        Action pendingAction;
        P2 pendingActionAt;
        bool pendingActionOnto;

        CtxMenu NewMenu(string title) => new CtxMenu { title = title, pos = Event.current != null ? Event.current.mousePosition : new Vector2(VW / 2, VH / 2) };
        static CtxItem Item(string label, Action act, bool enabled = true, string tip = null) => new CtxItem { label = label, act = act, enabled = enabled, tip = tip };

        void ShowMenu(CtxMenu m)
        {
            if (m == null || m.items.Count == 0) { ctx = null; return; }
            ctx = m;
        }

        // ------------------------------------------------------------------ obsługa (wywoływana na początku OnGUI gry)
        static GUIStyle ctxItemStyle, ctxTitleStyle;
        const float CtxRowH = 26f, CtxW = 250f;

        void LayoutMenu()
        {
            if (ctx == null) return;
            float h = (ctx.title != null ? 30 : 6) + ctx.items.Count * CtxRowH + 6;
            float x = Mathf.Min(ctx.pos.x + 2, VW - CtxW - 4), y = Mathf.Min(ctx.pos.y + 2, VH - h - 4);
            ctx.rect = new Rect(Mathf.Max(4, x), Mathf.Max(4, y), CtxW, h);
        }

        /// <summary>Kliknięcia trafiające w otwarte menu (albo poza nie) obsługujemy przed resztą interfejsu.</summary>
        bool HandleMenuInput(Event e)
        {
            if (ctx == null) return false;
            LayoutMenu();
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { ctx = null; e.Use(); return true; }
            if (e.type != EventType.MouseDown) return false;
            var r = ctx.rect;
            if (!r.Contains(e.mousePosition)) { ctx = null; e.Use(); return true; }
            float y0 = r.y + (ctx.title != null ? 30 : 6);
            int idx = Mathf.FloorToInt((e.mousePosition.y - y0) / CtxRowH);
            if (idx >= 0 && idx < ctx.items.Count)
            {
                var it = ctx.items[idx];
                if (it.enabled && !it.header && it.act != null)
                {
                    var keep = ctx;
                    ctx = null;
                    it.act();
                    if (ctx == keep) ctx = null;
                }
            }
            e.Use();
            return true;
        }

        void DrawContextMenu()
        {
            if (ctx == null) return;
            LayoutMenu();
            if (ctxItemStyle == null)
            {
                ctxItemStyle = new GUIStyle(UIStyle.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 6, 0, 0), richText = true };
                ctxTitleStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 14, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 6, 0, 0), normal = { textColor = UIStyle.gold }, clipping = TextClipping.Clip };
            }
            var r = ctx.rect;
            UIRect(r);
            GUI.color = new Color(0, 0, 0, 0.35f); GUI.DrawTexture(new Rect(r.x + 4, r.y + 5, r.width, r.height), SpriteLib.White); GUI.color = Color.white;
            GUI.Box(r, "", UIStyle.panelDark);
            float y = r.y + 4;
            if (ctx.title != null)
            {
                GUI.Label(new Rect(r.x, y, r.width, 24), ctx.title, ctxTitleStyle);
                GUI.color = new Color(UIStyle.gold.r, UIStyle.gold.g, UIStyle.gold.b, 0.35f); GUI.DrawTexture(new Rect(r.x + 8, y + 25, r.width - 16, 1), SpriteLib.White); GUI.color = Color.white;
                y += 26;
            }
            var mouse = Event.current.mousePosition;
            foreach (var it in ctx.items)
            {
                var row = new Rect(r.x + 3, y, r.width - 6, CtxRowH - 2);
                bool hover = row.Contains(mouse) && it.enabled && !it.header;
                if (hover) { GUI.color = new Color(0.95f, 0.75f, 0.35f, 0.25f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                Color col = it.header ? UIStyle.dim : !it.enabled ? new Color(0.5f, 0.48f, 0.45f) : it.danger ? UIStyle.bad : hover ? Color.white : UIStyle.parchment;
                string text = it.label + (it.sub ? "  ›" : "");
                GUI.Label(row, UIStyle.Col(text, col), ctxItemStyle);
                if (hover && !string.IsNullOrEmpty(it.tip)) tooltipText = it.tip;
                else if (row.Contains(mouse) && !it.enabled && !string.IsNullOrEmpty(it.tip)) tooltipText = it.tip;
                y += CtxRowH;
            }
        }

        // ------------------------------------------------------------------ dojście i wykonanie
        int pendingActionRange = 1;

        bool InActionRange(P2 t, bool onto, int range)
        {
            int d = P2.Cheb(t, game.player.Pos);
            if (onto) return d == 0;
            if (d <= 1) return true;
            return d <= range && Fov.LineOfSight(game.level, game.player.Pos, t);
        }

        void ApproachThen(P2 t, Action act, bool onto = false, int range = 1)
        {
            if (InActionRange(t, onto, range)) { act(); AfterPlayerAction(); return; }
            bool ok = range > 1 ? game.SetAutoPathNear(t, range) : game.SetAutoPath(t);
            if (!ok) { game.Msg("Nie ma tam drogi.", MsgType.Info); return; }
            if (!onto && game.autoPath.Count > 0 && game.level.Blocked(t.x, t.y)) game.autoPath.RemoveAt(game.autoPath.Count - 1);
            if (!onto && game.autoPath.Count > 0 && game.level.ActorAt(game.autoPath[game.autoPath.Count - 1].x, game.autoPath[game.autoPath.Count - 1].y) != null) game.autoPath.RemoveAt(game.autoPath.Count - 1);
            pendingInteract = null;
            pendingAction = act; pendingActionAt = t; pendingActionOnto = onto; pendingActionRange = range;
        }

        void TalkOrApproach(NpcActor n)
        {
            if (game.CanTalkTo(n)) { game.StartDialogue(n); AfterPlayerAction(); return; }
            ApproachThen(n.Pos, () => { if (game.CanTalkTo(n)) game.StartDialogue(n); }, false, Game.TalkRange);
        }

        /// <summary>Po każdym kroku marszu – gdy cel jest już w zasięgu, zatrzymaj się i wykonaj odłożoną akcję z menu/kliknięcia.</summary>
        void TryPendingAction()
        {
            if (pendingAction == null) return;
            if (InActionRange(pendingActionAt, pendingActionOnto, pendingActionRange))
            {
                var act = pendingAction; pendingAction = null;
                if (game.autoPath != null) game.autoPath.Clear();
                act(); AfterPlayerAction();
                return;
            }
            if (game.autoPath == null || game.autoPath.Count == 0) pendingAction = null;
        }

        void Examine(string text) { game.Msg(text, MsgType.Lore); }

        /// <summary>Atak z menu: obok – cios, dalej – krok w stronę celu (marsz automatyczny staje, gdy widać wroga).</summary>
        void AttackOrApproach(Actor a)
        {
            var p = game.player;
            if (P2.Cheb(a.Pos, p.Pos) <= 1) { game.AttackDirection(a.x - p.x, a.y - p.y); AfterPlayerAction(); return; }
            if (game.SetAutoPath(a.Pos) && game.autoPath.Count > 0)
            {
                var n = game.autoPath[0];
                game.autoPath = null;
                game.TryMove(n.x - p.x, n.y - p.y);
                AfterPlayerAction();
            }
        }

        // ------------------------------------------------------------------ menu pola na mapie lokalnej
        void OpenTileMenu(P2 t)
        {
            var lv = game.level; if (lv == null || !lv.map.In(t)) return;
            var m = lv.map;
            var pl = game.player;
            int d = P2.Cheb(t, pl.Pos);
            // dach: tylko budynek
            if (view != null && view.RoofCovers(t.x, t.y))
            {
                var rd = lv.RoofAt(t.x, t.y);
                var mm = NewMenu(string.IsNullOrEmpty(rd?.name) ? "Budynek" : rd.name);
                if (rd != null) mm.items.Add(Item("Idź do wejścia", () => GoTo(DoorFront(rd))));
                ShowMenu(mm); return;
            }
            if (!m.explored[m.I(t.x, t.y)]) return;
            var menu = NewMenu(null);
            var a = lv.ActorAt(t.x, t.y);
            if (a == pl)
            {
                menu.title = game.state.pc.name + " (ty)";
                menu.items.Add(Item("Czekaj turę", () => { game.Wait(); AfterPlayerAction(); }));
                bool items = false; foreach (var gi in lv.items) if (gi.x == t.x && gi.y == t.y) { items = true; break; }
                if (items) menu.items.Add(Item("Podnieś przedmioty", () => { game.PickUp(); AfterPlayerAction(); }));
                var here = lv.ObjectAt(t.x, t.y);
                if (here != null) AddObjectItems(menu, here, t, 0);
                menu.items.Add(Item(pl.Has("stealth") ? "Przestań się skradać" : "Skradaj się", () => { game.ToggleStealth(); AfterPlayerAction(); }));
                menu.items.Add(Item("Odpocznij…", () => panel = Panel.Rest));
                menu.items.Add(Item("Ekwipunek", () => panel = Panel.Inventory));
                menu.items.Add(Item("Postać", () => panel = Panel.Character));
                ShowMenu(menu); return;
            }
            if (a != null && game.CanSee(a))
            {
                if (a is NpcActor n)
                {
                    menu.title = n.name + " – " + n.Title;
                    if (!n.hostile)
                    {
                        menu.items.Add(Item("Rozmawiaj", () => TalkOrApproach(n)));
                        if (!string.IsNullOrEmpty(n.shop) && db.shops.ContainsKey(n.shop))
                            menu.items.Add(Item("Handluj", () => ApproachThen(n.Pos, () => { if (game.CanTalkTo(n)) { shopId = n.shop; shopNpc = n; panel = Panel.Shop; } }, false, Game.TalkRange)));
                        // kradzież kieszonkowa – tylko skradając się, z sąsiedniego pola
                        string pb = game.PickpocketBlocker(n);
                        bool sneaking = game.player.Has("stealth");
                        if (sneaking || d <= 1)
                        {
                            bool onlyFar = pb != null && pb.StartsWith("Podejdź");
                            menu.items.Add(new CtxItem
                            {
                                label = "Okradnij (" + game.PickpocketChance(n) + "%)", danger = true, enabled = pb == null || onlyFar,
                                tip = "<b>Kradzież kieszonkowa</b>\nSzansa: " + game.PickpocketChance(n) + "% (Zręczność, Skradanie, noc; czujność: " + NpcActor.RoleName(n.role).ToLower() + " −" + Game.RoleAlertness(n.role) + ").\nNieudana próba albo świadek = przyłapanie: grzywna, areszt, wykręcenie się albo walka." + (pb != null ? "\n" + UIStyle.Col(pb, UIStyle.bad) : ""),
                                act = () => { if (onlyFar) ApproachThen(n.Pos, () => game.Pickpocket(n), false, 1); else { game.Pickpocket(n); AfterPlayerAction(); } }
                            });
                        }
                    }
                    menu.items.Add(Item("Obejrzyj", () => Examine(DescribeNpc(n))));
                    if (game.stats.RangedWeapon && d > 1) menu.items.Add(new CtxItem { label = n.hostile ? "Strzel" : "Strzel (przestępstwo!)", danger = !n.hostile, act = () => { game.ShootAt(n.Pos); AfterPlayerAction(); } });
                    menu.items.Add(new CtxItem
                    {
                        label = n.hostile ? "Atakuj" : "Atakuj (przestępstwo!)", danger = !n.hostile,
                        tip = n.hostile ? null : "Napaść na mieszkańca to przestępstwo – straż i świadkowie to zapamiętają.",
                        act = () => AttackOrApproach(n)
                    });
                    AddAbilityItems(menu, a.Pos);
                }
                else if (a is MonsterActor mo)
                {
                    menu.title = mo.def.name + " (poz. " + mo.def.level + ")";
                    menu.items.Add(Item(d <= 1 ? "Atakuj" : "Atakuj (podejdź)", () => AttackOrApproach(mo)));
                    if (game.stats.RangedWeapon) menu.items.Add(Item("Strzel", () => { game.ShootAt(mo.Pos); AfterPlayerAction(); }));
                    AddAbilityItems(menu, a.Pos);
                    menu.items.Add(Item("Obejrzyj", () => Examine(DescribeMonster(mo))));
                }
                ShowMenu(menu); return;
            }
            var o = lv.ObjectAt(t.x, t.y);
            if (o != null && !(o.kind == "trap" && !o.used))
            {
                menu.title = ObjName(o);
                AddObjectItems(menu, o, t, d);
            }
            var here2 = new List<ItemStack>();
            foreach (var gi in lv.items) if (gi.x == t.x && gi.y == t.y) here2.Add(gi.stack);
            if (here2.Count > 0)
            {
                if (menu.title == null) menu.title = here2.Count == 1 ? game.StackName(here2[0]) : "Przedmioty na ziemi";
                menu.items.Add(Item(here2.Count == 1 ? "Podnieś" : "Podnieś wszystko (" + here2.Count + ")", () => ApproachThen(t, () => game.PickUp(), true)));
            }
            var g = m.G(t.x, t.y);
            var f = m.HasF(t.x, t.y) ? m.F(t.x, t.y) : null;
            if (menu.title == null) menu.title = U.Cap(f != null ? f.name : g.name);
            if (game.level.Blocked(t.x, t.y) == false && d > 0) menu.items.Add(Item("Idź tutaj", () => { if (game.SetAutoPath(t)) { pendingInteract = null; pendingAction = null; } }));
            menu.items.Add(Item("Obejrzyj teren", () => Examine(DescribeTile(t))));
            ShowMenu(menu);
        }

        void AddObjectItems(CtxMenu menu, MapObject o, P2 t, int d)
        {
            string main = null; bool onto = false;
            switch (o.kind)
            {
                case "door": main = o.open ? "Zamknij drzwi" : (o.locked ? "Otwórz (zamknięte na klucz)" : "Otwórz drzwi"); break;
                case "chest": main = o.locked ? "Otwórz (zamek)" : "Przeszukaj skrzynię"; break;
                case "corpse": main = "Przeszukaj"; break;
                case "plant": main = o.used ? null : "Zbierz"; break;
                case "altar": main = "Módl się"; break;
                case "notice": main = "Przejrzyj ogłoszenia"; break;
                case "station": main = o.data == "forge" ? "Kuj (kowalstwo)" : o.data == "alchemy" ? "Warz mikstury" : "Użyj"; break;
                case "bed": main = "Odpocznij w łóżku"; break;
                case "campfire": main = "Odpocznij przy ognisku"; break;
                case "well": main = "Napij się"; break;
                case "sign": main = "Przeczytaj szyld"; break;
                case "book": main = "Czytaj"; break;
                case "stairs_down": main = "Zejdź w dół"; onto = true; break;
                case "stairs_up": main = game.level.depth == 1 ? "Wyjdź na powierzchnię" : "Wejdź wyżej"; onto = true; break;
                case "exit": main = "Wyjdź"; onto = true; break;
                case "mine": main = o.used ? null : "Wydobywaj rudę"; break;
                case "lever": main = "Pociągnij dźwignię"; break;
                case "portal": main = "Wejdź w światło"; onto = true; break;
                case "special": main = "Zbadaj"; break;
            }
            if (main != null)
            {
                menu.items.Add(Item(main, () => ApproachThen(t, () => game.Interact(o), onto && !o.blocks)));
            }
            menu.items.Add(Item("Obejrzyj", () => Examine(DescribeObject(o))));
        }

        /// <summary>Zdolności z paska, których można użyć na tym celu.</summary>
        void AddAbilityItems(CtxMenu menu, P2 target)
        {
            var c = game.state.pc;
            var list = new List<AbilityDef>();
            foreach (var h in c.hotbar)
            {
                if (string.IsNullOrEmpty(h) || !h.StartsWith("a:")) continue;
                var ab = db.Ability(h.Substring(2));
                if (ab == null || ab.kind == "passive" || ab.target == "self") continue;
                list.Add(ab);
            }
            if (list.Count == 0) return;
            menu.items.Add(new CtxItem
            {
                label = "Użyj zdolności", sub = true,
                act = () =>
                {
                    var sm = NewMenu("Zdolność na cel");
                    sm.pos = menu.rect.position + new Vector2(30, 20);
                    foreach (var ab in list)
                    {
                        string err = game.CanUseAbility(ab.id, target, out _);
                        var a2 = ab;
                        sm.items.Add(new CtxItem { label = ab.name + UIStyle.Col("  " + ab.energy + " en.", UIStyle.dim), enabled = err == null, tip = err ?? AbilityTip(ab), act = () => { game.UseAbility(a2.id, target); AfterPlayerAction(); } });
                    }
                    ShowMenu(sm);
                }
            });
        }

        // ------------------------------------------------------------------ opisy do „Obejrzyj”
        string DescribeTile(P2 t)
        {
            var m = game.level.map;
            var g = m.G(t.x, t.y);
            string s = U.Cap(g.name);
            if (m.HasF(t.x, t.y)) s += " – " + m.F(t.x, t.y).name;
            if (g.water) s += g.deep ? ". Głęboka woda – nie przejdziesz." : ". Brodzenie spowalnia.";
            else if (g.moveCost > 1.2f) s += ". Teren spowalnia marsz.";
            else s += ".";
            return s;
        }

        string DescribeObject(MapObject o)
        {
            if (o.kind == "plant" && db.plants.TryGetValue(o.data ?? "", out var pd)) return pd.name + (o.used ? " (zebrana)" : "") + ". " + pd.desc;
            switch (o.kind)
            {
                case "door": return o.locked ? "Zamknięte drzwi. Potrzebny klucz albo wytrych." : "Drzwi.";
                case "chest": return o.locked ? "Zamknięta skrzynia – wytrych może pomóc. W osadzie to kradzież." : "Skrzynia.";
                case "altar": return (o.name ?? "Ołtarz") + ". Modlitwa wzmacnia wiarę, a ofiara – łaskę boga.";
                case "notice": return "Tablica ogłoszeń: kontrakty na potwory i zlecenia mieszkańców.";
                case "station": return o.data == "forge" ? "Kowadło i palenisko – tu kujesz broń i pancerze (umiejętność Kowalstwo)." : "Stół alchemiczny – tu warzysz mikstury.";
                case "well": return "Studnia z zimną wodą. Napełnisz tu pustą flaszkę.";
                case "sign": return o.name ?? "Szyld.";
                case "stairs_down": return (o.name ?? "Zejście") + " – prowadzi głębiej.";
            }
            return ObjName(o) + ".";
        }

        string DescribeNpc(NpcActor n)
        {
            var race = db.races.TryGetValue(n.race ?? "", out var rd) ? rd.name : n.race;
            string s = n.name + ", " + n.Title.ToLowerInvariant() + (race != null ? " (" + race + ")" : "") + ".";
            if (n.def != null && !string.IsNullOrEmpty(n.def.desc)) s += " " + n.def.desc;
            if (n.hostile) s += " Jest wrogo nastawiony.";
            return s;
        }

        string DescribeMonster(MonsterActor mo)
        {
            string s = mo.def.name + " (poz. " + mo.def.level + ") – " + mo.hp + "/" + mo.maxHp + " PZ. ";
            if (!string.IsNullOrEmpty(mo.def.desc)) s += mo.def.desc;
            if (U.GetOr(game.state.pc.killsByType, mo.def.id) > 0)
            {
                var res = new List<string>();
                foreach (var kv in mo.def.resist) if (Mathf.Abs(kv.Value) >= 0.2f) res.Add(GameDB.DamageTypeName(kv.Key) + (kv.Value > 0 ? " +" : " ") + (int)(kv.Value * 100) + "%");
                if (res.Count > 0) s += " Odporności: " + string.Join(", ", res) + ".";
            }
            return s;
        }

        // ------------------------------------------------------------------ pasek szybkiego dostępu
        void OpenHotbarMenu(int slot)
        {
            var c = game.state.pc;
            while (c.hotbar.Count <= slot) c.hotbar.Add("");
            string cur = c.hotbar[slot];
            var menu = NewMenu("Pasek – klawisz " + ((slot + 1) % 10));
            if (!string.IsNullOrEmpty(cur)) menu.items.Add(Item("Użyj", () => UseHotbar(slot)));
            menu.items.Add(new CtxItem
            {
                label = "Przypisz zdolność", sub = true,
                act = () =>
                {
                    var sm = NewMenu("Wybierz zdolność");
                    sm.pos = menu.rect.position + new Vector2(24, 0);
                    foreach (var id in c.abilities)
                    {
                        var ab = db.Ability(id);
                        if (ab == null || ab.kind == "passive") continue;
                        var id2 = id;
                        sm.items.Add(new CtxItem { label = ab.name + UIStyle.Col(ab.energy > 0 ? "  " + ab.energy + " en." : "", UIStyle.dim), tip = AbilityTip(ab), act = () => SetHotbar(slot, "a:" + id2) });
                    }
                    if (sm.items.Count == 0) sm.items.Add(new CtxItem { label = "Nie znasz aktywnych zdolności", enabled = false });
                    ShowMenu(sm);
                }
            });
            menu.items.Add(new CtxItem
            {
                label = "Przypisz przedmiot", sub = true,
                act = () =>
                {
                    var sm = NewMenu("Wybierz przedmiot");
                    sm.pos = menu.rect.position + new Vector2(24, 0);
                    var seen = new HashSet<string>();
                    foreach (var s in c.inventory)
                    {
                        var d = db.Item(s.id);
                        if (d == null || seen.Contains(d.id)) continue;
                        if (d.use == null && d.type != "consumable" && d.type != "food") continue;
                        seen.Add(d.id);
                        var id2 = d.id;
                        sm.items.Add(new CtxItem { label = d.name + UIStyle.Col("  ×" + game.CountItem(d.id), UIStyle.dim), tip = ItemTip(d, 0), act = () => SetHotbar(slot, "i:" + id2) });
                    }
                    if (sm.items.Count == 0) sm.items.Add(new CtxItem { label = "Nie masz przedmiotów do użycia", enabled = false });
                    ShowMenu(sm);
                }
            });
            if (!string.IsNullOrEmpty(cur)) menu.items.Add(Item("Wyczyść", () => SetHotbar(slot, "")));
            ShowMenu(menu);
        }

        void SetHotbar(int slot, string entry)
        {
            var c = game.state.pc;
            if (!string.IsNullOrEmpty(entry)) { int old = c.hotbar.IndexOf(entry); if (old >= 0 && old != slot) c.hotbar[old] = c.hotbar[slot]; }
            while (c.hotbar.Count <= slot) c.hotbar.Add("");
            c.hotbar[slot] = entry;
        }
    }
}
