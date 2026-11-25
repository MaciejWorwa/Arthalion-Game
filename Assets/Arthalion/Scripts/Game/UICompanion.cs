// Arthalion RPG - interfejs towarzysza: oswajanie z menu PPM, menu towarzysza (tryby, stój/podążaj, idź tam, przysmak, opatrunek,
// gwizd, legowisko, imię), portret w HUD, zwierzęta w ekwipunku (koń i towarzysz, zmiana imienia) i okno nadawania imienia.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        const string CompanionGotoTarget = "companion_goto";

        // ------------------------------------------------------------------ oswajanie (menu PPM na zwierzęciu)
        void AddTameItems(CtxMenu menu, MonsterActor mo)
        {
            var td = game.TameOf(mo);
            if (td == null) return;
            string why = game.TameBlocker(mo);
            if (why != null)
            {
                menu.items.Add(new CtxItem { label = "Oswój", enabled = false, tip = "<b>Oswajanie</b>\n" + UIStyle.Col(why, UIStyle.bad) + "\nPrzysmaki: " + game.TreatList(td) });
                return;
            }
            menu.items.Add(new CtxItem
            {
                label = "Oswój", sub = true,
                tip = "<b>Oswajanie</b>\nRzuć przysmak (z najwyżej " + Companions.TameRange + " pól). Jedna próba na zwierzę; przysmak przepada.\nPrzysmaki: " + game.TreatList(td),
                act = () =>
                {
                    var sm = NewMenu("Przysmak dla: " + mo.def.name);
                    sm.pos = menu.rect.position + new Vector2(30, 20);
                    foreach (var treat in game.OwnedTreats(td))
                    {
                        string id = treat;
                        int chance = game.TameChance(mo, id);
                        sm.items.Add(new CtxItem
                        {
                            label = db.ItemName(id) + (id == td.Favorite ? " ★" : "") + UIStyle.Col("  ×" + game.CountItem(id), UIStyle.dim) + " – " + chance + "%",
                            tip = game.TameChanceTip(mo, id),
                            act = () =>
                            {
                                if (game.InTameRange(mo)) { game.TryTame(mo, id); AfterPlayerAction(); }
                                else ApproachThen(mo.Pos, () => { if (!mo.dead && game.TameOf(mo) != null) game.TryTame(mo, id); }, false, Companions.TameRange);
                            }
                        });
                    }
                    ShowMenu(sm);
                }
            });
        }

        // ------------------------------------------------------------------ menu towarzysza
        string CompanionTitle()
        {
            var c = game.Companion;
            if (c == null) return "Towarzysz";
            int tier = Companions.Tier(c.bond);
            return game.CompanionLabel + " – " + Companions.TierName(tier) + " " + (int)c.bond;
        }

        CtxMenu CompanionMenu()
        {
            var c = game.Companion;
            if (c == null) return null;
            var pet = game.CompanionActor;
            var menu = NewMenu(CompanionTitle());
            bool here = pet != null && game.state.mode == "local";
            if (here && !c.wounded)
            {
                menu.items.Add(new CtxItem
                {
                    label = "Tryb walki: " + (c.combat == "offensive" ? "ofensywny" : "defensywny"), sub = true,
                    tip = "<b>Tryb walki</b>\nOfensywny – walczy z wrogami (nie odchodzi od ciebie dalej niż " + Companions.LeashRange + " pól).\nDefensywny – unika walki i odchodzi od wrogów, broni się tylko przyparty.",
                    act = () =>
                    {
                        var sm = NewMenu("Tryb walki");
                        sm.pos = menu.rect.position + new Vector2(30, 20);
                        bool fighter = game.CompanionCanFight;
                        sm.items.Add(new CtxItem { label = (c.combat == "offensive" ? "● " : "○ ") + "Ofensywny", enabled = fighter, tip = fighter ? "Pomaga w walce." : c.name + " nie walczy – zawsze trzyma się z dala od wrogów.", act = () => game.SetCompanionCombat("offensive") });
                        sm.items.Add(new CtxItem { label = (c.combat != "offensive" ? "● " : "○ ") + "Defensywny", tip = "Unika walki i wycofuje się w bezpieczne miejsce na jej czas.", act = () => game.SetCompanionCombat("defensive") });
                        ShowMenu(sm);
                    }
                });
                menu.items.Add(new CtxItem
                {
                    label = c.stay ? "Chodź za mną" : "Zostań tutaj", tip = (c.stay ? "Wraca do podążania za tobą." : "Stoi w miejscu, także gdy odejdziesz – potem możesz go przywołać gwizdem.") + UIStyle.Col("\nKlawisz V", UIStyle.dim),
                    act = () => game.ToggleCompanionStay()
                });
                menu.items.Add(new CtxItem
                {
                    label = "Idź tam…", tip = "Wskaż pole myszą. Gdy dojdzie i zaczniesz coś robić, wróci do zwykłego zachowania." + UIStyle.Col("\nSkrót: Ctrl + klik na polu", UIStyle.dim),
                    act = () => { targeting = CompanionGotoTarget; }
                });
            }
            if (here) AddFeedItems(menu, pet);
            if (here)
            {
                string bw = game.CompanionBandageBlocker();
                if (c.wounded || pet.hp < pet.maxHp)
                    menu.items.Add(new CtxItem
                    {
                        label = "Opatrz (bandaż)" + UIStyle.Col("  ×" + game.CountItem("bandage"), UIStyle.dim), enabled = bw == null,
                        tip = (c.wounded ? "Ranny towarzysz wstanie, gdy go opatrzysz i nakarmisz przysmakiem." : "Bandaż leczy 40% zdrowia.") + (bw != null ? "\n" + UIStyle.Col(bw, UIStyle.bad) : ""),
                        act = () => ApproachThen(pet.Pos, () => game.BandageCompanion(), false, 1)
                    });
            }
            if (!here)
            {
                string rw = game.RecallBlocker();
                menu.items.Add(new CtxItem { label = "Przywołaj (gwizd)", enabled = rw == null, tip = "<b>Gwizd</b>\n" + game.CompanionWhere() + (rw != null ? "\n" + UIStyle.Col(rw, UIStyle.bad) : "\nDotrze do ciebie po chwili."), act = () => game.RecallCompanion() });
            }
            menu.items.Add(Item("Zmień imię…", () => OpenRename("companion")));
            var houses = game.OwnedHouses();
            if (houses.Count > 1)
            {
                string den = game.CompanionDenLocation();
                menu.items.Add(new CtxItem
                {
                    label = "Legowisko: " + game.LocName(den), sub = true, tip = "Dom, do którego wróci ranny, gdy padnie w walce.",
                    act = () =>
                    {
                        var sm = NewMenu("Legowisko");
                        sm.pos = menu.rect.position + new Vector2(30, 20);
                        foreach (var h in houses) { string loc = h; sm.items.Add(Item((loc == den ? "● " : "○ ") + game.LocName(loc), () => game.SetCompanionDen(loc))); }
                        ShowMenu(sm);
                    }
                });
            }
            menu.items.Add(new CtxItem { label = "Obejrzyj", tip = CompanionTip(), act = () => Examine(DescribeCompanion()) });
            menu.items.Add(new CtxItem
            {
                label = "Wypuść na wolność", danger = true, sub = true, tip = "Więź przepada – zwierzę wraca do dziczy.",
                act = () =>
                {
                    var sm = NewMenu("Wypuścić: " + c.name + "?");
                    sm.pos = menu.rect.position + new Vector2(30, 20);
                    sm.items.Add(new CtxItem { label = "Tak, wypuść", danger = true, act = () => game.ReleaseCompanion() });
                    sm.items.Add(Item("Nie", () => { }));
                    ShowMenu(sm);
                }
            });
            return menu;
        }

        void AddFeedItems(CtxMenu menu, MonsterActor pet)
        {
            var c = game.Companion;
            var td = Companions.Of(c.species);
            if (td == null) return;
            string fw = game.CompanionFeedBlocker();
            if (fw != null)
            {
                menu.items.Add(new CtxItem { label = "Nakarm przysmakiem", enabled = false, tip = "<b>Przysmak</b> – raz dziennie: więź +" + Companions.TreatGain + " (ulubiony +" + Companions.FavoriteTreatGain + "), leczy 30% zdrowia.\nLubi: " + game.TreatList(td) + "\n" + UIStyle.Col(fw, UIStyle.bad) });
                return;
            }
            menu.items.Add(new CtxItem
            {
                label = "Nakarm przysmakiem", sub = true,
                tip = "<b>Przysmak</b> – raz dziennie: więź +" + Companions.TreatGain + " (ulubiony +" + Companions.FavoriteTreatGain + "), leczy 30% zdrowia.",
                act = () =>
                {
                    var sm = NewMenu("Przysmak dla: " + c.name);
                    sm.pos = menu.rect.position + new Vector2(30, 20);
                    bool daily = c.lastTreatDay != game.state.time.day;
                    foreach (var treat in game.OwnedTreats(td))
                    {
                        string id = treat;
                        float gain = (id == td.Favorite ? Companions.FavoriteTreatGain : Companions.TreatGain) * (1 + game.stats.Mod("bond_gain"));
                        sm.items.Add(new CtxItem
                        {
                            label = db.ItemName(id) + (id == td.Favorite ? " ★" : "") + UIStyle.Col("  ×" + game.CountItem(id), UIStyle.dim) + (daily ? " – więź +" + Game.BondText(gain) : ""),
                            act = () => ApproachThen(pet.Pos, () => game.FeedCompanion(id), false, 2)
                        });
                    }
                    ShowMenu(sm);
                }
            });
        }

        void OpenCompanionMenu()
        {
            var m = CompanionMenu();
            if (m != null) ShowMenu(m);
        }

        string CompanionTip()
        {
            var c = game.Companion;
            if (c == null) return "";
            int tier = Companions.Tier(c.bond);
            var pet = game.CompanionActor;
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(game.CompanionLabel).Append("</b>");
            sb.Append("\nWięź ").Append((int)c.bond).Append("/100 – ").Append(Companions.TierName(tier));
            sb.Append("\n").Append(UIStyle.Col(U.Cap(Companions.TierEffect(c.species, tier)), UIStyle.good));
            if (tier < 2) sb.Append("\n").Append(UIStyle.Col("Od " + Companions.TierFloor(tier + 1) + " (" + Companions.TierName(tier + 1).ToLowerInvariant() + "): " + Companions.TierEffect(c.species, tier + 1), UIStyle.dim));
            if (pet != null) sb.Append("\nZdrowie ").Append(pet.hp).Append("/").Append(pet.maxHp).Append(" · poziom ").Append(pet.Level);
            sb.Append("\n").Append(U.Cap(game.CompanionWhere()));
            if (pet != null && !c.wounded) sb.Append(" · ").Append(c.combat == "offensive" ? "ofensywny" : "defensywny");
            if (!c.wounded) sb.Append("\n").Append(c.lastTreatDay == game.state.time.day ? "Dziś dostał już przysmak." : "Dziś możesz dać mu przysmak: " + game.TreatList(Companions.Of(c.species)) + ".");
            else sb.Append("\n").Append(UIStyle.Col("Ranny: " + (c.bandaged ? "opatrzony" : "trzeba go opatrzyć bandażem") + ", " + (c.woundFed ? "nakarmiony" : "trzeba go nakarmić przysmakiem") + ".", UIStyle.bad));
            sb.Append(UIStyle.Col("\nŚmierć: więź −" + (int)Companions.DeathBondLoss + "; przy 0 odchodzi na zawsze.", UIStyle.dim));
            return sb.ToString();
        }

        string DescribeCompanion()
        {
            var c = game.Companion;
            if (c == null) return "";
            int tier = Companions.Tier(c.bond);
            return game.CompanionLabel + " – " + Companions.TierName(tier).ToLowerInvariant() + " (więź " + (int)c.bond + "/100). " + U.Cap(Companions.TierEffect(c.species, tier)) + ".";
        }

        // ------------------------------------------------------------------ HUD: portret towarzysza pod panelem postaci
        /// <summary>Rysuje kartę towarzysza na wysokości y; zwraca dół karty (albo y, gdy nie ma towarzysza).</summary>
        float DrawCompanionHud(float y)
        {
            var c = game.Companion;
            if (c == null) return y;
            var def = db.Monster(c.species);
            var pet = game.CompanionActor;
            var r = new Rect(8, y, 300, 44);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panelDark);
            UIStyle.Icon(new Rect(r.x + 6, r.y + 4, 36, 36), SpriteLib.Get("actors", def?.sprite ?? c.species), c.wounded ? new Color(1f, 0.6f, 0.6f) : (Color?)null);
            int tier = Companions.Tier(c.bond);
            string mode = c.wounded ? UIStyle.Col("ranny", UIStyle.bad) : pet == null ? "daleko"
                : (c.combat == "offensive" ? "ofens." : "defens.") + (game.CompanionGotoActive ? " · idzie" : c.stay ? " · stój" : " · podąża");
            GUI.Label(new Rect(r.x + 48, r.y + 2, 150, 20), "<b>" + c.name + "</b>", UIStyle.labelSmall);
            GUI.Label(new Rect(r.x + 196, r.y + 2, 98, 20), UIStyle.Col(mode, UIStyle.dim), UIStyle.labelSmall.Clone(TextAnchor.MiddleRight));
            float hpFrac = pet != null ? pet.hp / (float)Mathf.Max(1, pet.maxHp) : c.wounded ? 0.05f : 1f;
            UIStyle.Bar(new Rect(r.x + 48, r.y + 22, 120, 9), hpFrac, new Color(0.75f, 0.12f, 0.12f));
            UIStyle.Bar(new Rect(r.x + 172, r.y + 22, 122, 9), c.bond / 100f, tier == 2 ? UIStyle.gold : tier == 1 ? new Color(0.45f, 0.75f, 0.4f) : new Color(0.55f, 0.55f, 0.6f));
            GUI.Label(new Rect(r.x + 48, r.y + 30, 246, 14), UIStyle.Col("Zdrowie · Więź " + (int)c.bond + " (" + Companions.TierName(tier).ToLowerInvariant() + ")", UIStyle.dim), condSmallStyle);
            var ev = Event.current;
            if (r.Contains(ev.mousePosition))
            {
                tooltipText = CompanionTip() + UIStyle.Col("\nKlik – polecenia (także PPM na towarzyszu)", UIStyle.dim);
                if (ev.type == EventType.MouseDown && panel == Panel.None) { OpenCompanionMenu(); ev.Use(); }
            }
            return r.yMax;
        }

        static GUIStyle condSmallStyleCache;
        static GUIStyle condSmallStyle => condSmallStyleCache ??= new GUIStyle(UIStyle.labelSmall) { fontSize = 10, padding = new RectOffset(0, 0, 0, 0) };

        // ------------------------------------------------------------------ ekwipunek: koń i towarzysz
        /// <summary>Sekcja „Zwierzęta” w ekwipunku: wierzchowiec i towarzysz obok siebie, z ✎ do zmiany imienia.</summary>
        void DrawAnimals(float lx, float y, float lw, float bottom, Vector2 mouse)
        {
            var c = game.state.pc;
            bool mount = c.horse || game.OwnsMammoth;
            bool pet = game.Companion != null;
            if (!mount && !pet) return;
            int cols = mount && pet ? 2 : 1;
            float cw = (lw - (cols - 1) * 8) / cols;
            float x = lx;
            if (mount)
            {
                bool mammoth = game.OwnsMammoth;
                string name = mammoth ? c.mammothName : game.HorseDesc();
                string tip = "<b>" + name + "</b>\n" + (mammoth ? Game.MammothTravelDescription : Game.DescribeHorseTraits(c.horseTraits))
                    + (game.HasTravelSaddlebags ? "\nJuki · +" + Game.SaddlebagsCapacity + " kg udźwigu podczas jazdy" : "");
                DrawAnimalCard(new Rect(x, y, cw, bottom - y), (mammoth ? "Mamut: " : "Koń: ") + (mammoth ? c.mammothName : c.horseName), OwnedMountSprite(), tip, -1, "mount", null, mouse);
                x += cw + 8;
            }
            if (pet)
            {
                var pc = game.Companion;
                var def = db.Monster(pc.species);
                DrawAnimalCard(new Rect(x, y, cw, bottom - y), pc.name, SpriteLib.Get("actors", def?.sprite ?? pc.species), CompanionTip() + UIStyle.Col("\nKlik – polecenia", UIStyle.dim), pc.bond, "companion", () => OpenCompanionMenu(), mouse);
            }
        }

        void DrawAnimalCard(Rect r, string name, Sprite sprite, string tip, float bond, string renameKind, Action click, Vector2 mouse)
        {
            var nameRect = new Rect(r.x, r.y, r.width - 46, 20);
            GUI.Label(nameRect, UIStyle.Fit(UIStyle.labelSmall, name, nameRect.width - 4, 20), new GUIStyle(UIStyle.labelSmall) { clipping = TextClipping.Clip });
            var edit = new Rect(r.xMax - 44, r.y, 44, 21);
            if (GUI.Button(edit, "imię", UIStyle.buttonSmall)) OpenRename(renameKind);
            if (edit.Contains(mouse)) tooltipText = "Zmień imię";
            float barH = bond >= 0 ? 14 : 0;
            float size = Mathf.Clamp(Mathf.Min(r.width - 8, r.height - 24 - barH), 32, 112);
            var portrait = new Rect(r.x + (r.width - size) * 0.5f, r.y + 23, size, size);
            UIStyle.Icon(portrait, sprite);
            if (bond >= 0)
            {
                int tier = Companions.Tier(bond);
                UIStyle.Bar(new Rect(r.x, portrait.yMax + 2, r.width, 12), bond / 100f, tier == 2 ? UIStyle.gold : tier == 1 ? new Color(0.45f, 0.75f, 0.4f) : new Color(0.55f, 0.55f, 0.6f), "Więź " + (int)bond);
            }
            var hover = new Rect(r.x, r.y, r.width - 46, portrait.yMax + barH - r.y);
            if (hover.Contains(mouse))
            {
                tooltipText = tip;
                if (click != null && Event.current.type == EventType.MouseDown) { click(); Event.current.Use(); }
            }
        }

        // ------------------------------------------------------------------ okno: imię towarzysza / konia
        string renameKind, renameBuf;
        bool renameFocus;

        void OpenRename(string kind)
        {
            var c = game.state.pc;
            renameKind = kind; renameFocus = true;
            renameBuf = kind == "companion" ? game.Companion?.name : game.OwnsMammoth ? c.mammothName : c.horseName;
            if (kind == "companion" && game.Companion == null) renameKind = null;
        }

        void DrawRenamePopup()
        {
            if (renameKind == null) return;
            var comp = game.Companion;
            if (renameKind == "companion" && comp == null) { renameKind = null; return; }
            bool pet = renameKind == "companion";
            var td = pet ? Companions.Of(comp.species) : null;
            var r = new Rect((VW - 380) / 2, (VH - 150) / 2, 380, 150);
            UIRect(r);
            GUI.Box(r, "", UIStyle.panel);
            string what = pet ? (td?.kind ?? "towarzysz").ToLowerInvariant() : game.OwnsMammoth ? "mamut" : "koń";
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 32, 26), "Imię: " + what, UIStyle.header);
            GUI.SetNextControlName("rename_field");
            renameBuf = GUI.TextField(new Rect(r.x + 16, r.y + 46, r.width - 32, 28), renameBuf ?? "", 20, UIStyle.textField);
            if (renameFocus) { GUI.FocusControl("rename_field"); renameFocus = false; }
            if (GUI.Button(new Rect(r.x + 16, r.yMax - 44, 160, 30), "Zapisz", UIStyle.button))
            {
                string n = (renameBuf ?? "").Trim();
                if (n.Length > 0)
                {
                    if (pet) game.RenameCompanion(n);
                    else if (game.OwnsMammoth) game.RenameMammoth(n);
                    else game.RenameHorse(n);
                }
                renameKind = null; GUIUtility.keyboardControl = 0;
            }
            if (GUI.Button(new Rect(r.xMax - 176, r.yMax - 44, 160, 30), "Anuluj", UIStyle.button)) { renameKind = null; GUIUtility.keyboardControl = 0; }
        }
    }
}
