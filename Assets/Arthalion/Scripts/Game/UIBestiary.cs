// Arthalion RPG - bestiariusz (B): lista pokonanych istot po lewej (sortowanie, wyszukiwarka), szczegóły wybranej po prawej
// (opis, walka, odporności i podatności, zdolności, łupy – po kilku pokonanych, miejsca występowania).
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        static void AppendKnockback(System.Text.StringBuilder sb, AbilityDef ab)
        {
            if (ab.knockback <= 0 || ab.knockbackChance <= 0f) return;
            sb.Append("\nOdrzuca o ").Append(ab.knockback).Append(ab.knockback == 1 ? " pole" : " pola");
            if (ab.knockbackChance < 1f)
                sb.Append(" (szansa ").Append(Mathf.RoundToInt(ab.knockbackChance * 100)).Append("%)");
            sb.Append('.');
        }

        int bestSort;
        bool bestDesc;
        string bestSel, bestSearch = "";
        Vector2 bestDetScroll;
        bool bestMouseInDetail;
        static GUIStyle bestChipStyle;
        static GUIStyle bestNameStyle, bestSubStyle, bestTitleStyle, bestSecStyle;

        void DrawBestiary()
        {
            var r = PanelRect(Mathf.Min(1040, VW - 20), Mathf.Min(680, VH - 30));
            GUI.Label(new Rect(r.x + 16, r.y + 10, 200, 28), "Bestiariusz", UIStyle.header);
            if (CloseButton(r)) return;
            if (bestNameStyle == null)
            {
                bestNameStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 14, clipping = TextClipping.Clip };
                bestSubStyle = new GUIStyle(UIStyle.labelSmall) { fontSize = 12, clipping = TextClipping.Clip };
                bestTitleStyle = new GUIStyle(UIStyle.header) { wordWrap = true };
                bestSecStyle = new GUIStyle(UIStyle.labelBold) { fontSize = 14, normal = { textColor = UIStyle.gold } };
            }
            var (known, target) = game.BestiaryAchievementProgress();
            GUI.Label(new Rect(r.x + 170, r.y + 16, 300, 22), UIStyle.Col("Postęp osiągnięcia " + known + " / " + target, UIStyle.dim), UIStyle.labelSmall);
            var jb = new Rect(r.xMax - 40 - 8 - 160, r.y + 12, 160, 28);
            if (GUI.Button(jb, "‹ Dziennik (J)", UIStyle.buttonSmall)) { panel = Panel.Journal; return; }

            // ---- sortowanie i wyszukiwarka
            float ty = r.y + 50;
            GUI.Label(new Rect(r.x + 16, ty + 3, 60, 22), "Sortuj:", UIStyle.labelSmall);
            for (int i = 0; i < Game.BestiarySorts.Length; i++)
            {
                var sb = new Rect(r.x + 70 + i * 112, ty, 108, 26);
                bool act = bestSort == i;
                string lbl = Game.BestiarySorts[i] + (act ? (bestDesc ? " ▼" : " ▲") : "");
                if (GUI.Button(sb, lbl, act ? UIStyle.buttonSel : UIStyle.buttonSmall))
                {
                    if (act) bestDesc = !bestDesc;
                    else { bestSort = i; bestDesc = i == 2; }   // liczba pokonanych – domyślnie od największej
                }
                if (sb.Contains(Event.current.mousePosition)) tooltipText = "Sortuj wg: " + Game.BestiarySorts[i].ToLowerInvariant() + (act ? ". Kliknij jeszcze raz, by odwrócić kolejność." : ".");
            }
            float sx = r.x + 70 + Game.BestiarySorts.Length * 112 + 12;
            GUI.Label(new Rect(sx, ty + 3, 60, 22), "Szukaj:", UIStyle.labelSmall);
            bestSearch = GUI.TextField(new Rect(sx + 56, ty, Mathf.Min(220, r.xMax - 16 - sx - 56), 26), bestSearch ?? "", 30, new GUIStyle(UIStyle.textField) { fontSize = 13 });

            var list = game.BestiaryEntries(bestSort, bestDesc, bestSearch);
            float top = ty + 36;
            float lw = Mathf.Min(360, r.width * 0.36f);
            var lr = new Rect(r.x + 16, top, lw, r.yMax - 16 - top);
            var dr = new Rect(lr.xMax + 10, top, r.xMax - 16 - lr.xMax - 10, lr.height);
            GUI.Box(lr, "", UIStyle.panelDark);
            GUI.Box(dr, "", UIStyle.panelDark);
            if (known == 0 && list.Count == 0 && string.IsNullOrEmpty(bestSearch))
            {
                GUI.Label(new Rect(lr.x + 10, lr.y + 10, lw - 20, 60), game.Substitute("Jeszcze nikogo nie {g:pokonałeś|pokonałaś}. Każda pokonana istota trafi tutaj."), UIStyle.wrap);
                return;
            }
            if (bestSel == null || !db.monsters.TryGetValue(bestSel, out var selDef) || !game.BestiaryKnown(selDef) || (list.Count > 0 && !list.Exists(m => m.id == bestSel))) bestSel = list.Count > 0 ? list[0].id : null;

            // ---- lista
            float rowH = 52;
            var mouse = Event.current.mousePosition;
            bestScroll = GUI.BeginScrollView(new Rect(lr.x + 4, lr.y + 4, lw - 8, lr.height - 8), bestScroll, new Rect(0, 0, lw - 30, Mathf.Max(lr.height - 10, list.Count * rowH)));
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                var row = new Rect(0, i * rowH, lw - 30, rowH - 2);
                bool sel = m.id == bestSel;
                if (sel) { GUI.color = new Color(1, 0.85f, 0.4f, 0.22f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                else if (row.Contains(Event.current.mousePosition)) { GUI.color = new Color(1, 0.85f, 0.4f, 0.08f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                UIStyle.Icon(new Rect(row.x + 2, row.y + 5, 40, 40), SpriteLib.Get("actors", m.sprite));
                float tx = row.x + 48, tw = row.width - 52;
                GUI.Label(new Rect(tx, row.y + 3, tw, 24), UIStyle.Fit(bestNameStyle, m.name, tw - 8, 24), bestNameStyle);
                GUI.Label(new Rect(tx, row.y + 27, tw, 22), UIStyle.Col(UIStyle.Fit(bestSubStyle, "poz. " + game.ScaledDef(m).level + " · pokonane: " + game.Kills(m.id) + " · " + Game.MonsterKind(m), tw - 8, 22), UIStyle.dim), bestSubStyle);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && row.Contains(Event.current.mousePosition)) { bestSel = m.id; bestDetScroll = Vector2.zero; Event.current.Use(); }
            }
            if (list.Count == 0) GUI.Label(new Rect(6, 6, lw - 40, 50), UIStyle.Col("Nic nie pasuje do wyszukiwania.", UIStyle.dim), UIStyle.wrapSmall);
            GUI.EndScrollView();

            // ---- szczegóły
            var md = bestSel != null && db.monsters.TryGetValue(bestSel, out var mm) ? mm : null;
            if (md == null) return;
            float cw = dr.width - 36;
            float contentH = BestiaryDetail(md, cw, false);
            var dview = new Rect(dr.x + 6, dr.y + 6, dr.width - 12, dr.height - 12);
            bestMouseInDetail = dview.Contains(Event.current.mousePosition);
            bestDetScroll = GUI.BeginScrollView(dview, bestDetScroll, new Rect(0, 0, cw, Mathf.Max(dr.height - 16, contentH)));
            BestiaryDetail(md, cw, true);
            GUI.EndScrollView();
        }

        /// <summary>Szczegóły istoty – ten sam układ liczy wysokość (draw = false) i rysuje.</summary>
        float BestiaryDetail(MonsterDef m, float w, bool draw)
        {
            m = game.ScaledDef(m);   // ścigający rosną z poziomem postaci – bestiariusz pokazuje, jak wyglądają teraz
            float y = 8, x = 8;
            float iw = 96;
            if (draw) UIStyle.Icon(new Rect(x, y, iw, iw), SpriteLib.Get("actors", m.sprite));
            float tx = x + iw + 14, tw = w - tx - 8;
            float th = bestTitleStyle.CalcHeight(new GUIContent(m.name), tw);
            if (draw) GUI.Label(new Rect(tx, y, tw, th), m.name, bestTitleStyle);
            float ly = y + th + 2;
            string levelNote = game.PursuerLevelNote(m);
            string sub = "Poziom " + m.level + (levelNote != null ? " (" + levelNote + ")" : "") + " · " + Game.MonsterKind(m) + " · " + Game.MonsterBehavior(m);
            var flags = new List<string>();
            if (m.nightOnly) flags.Add("tylko nocą"); if (m.fullMoonOnly) flags.Add("przy pełni"); if (m.camouflage) flags.Add("maskuje się");
            if (m.tags.Contains("flying")) flags.Add("lata"); if (m.tags.Contains("pack")) flags.Add("chodzi stadem"); if (m.tags.Contains("darkvision")) flags.Add("widzi w ciemności");
            if (m.tags.Contains("sacred")) flags.Add("święte stworzenie Pansusa");
            if (flags.Count > 0) sub += " · " + string.Join(", ", flags);
            ly += Para(sub, UIStyle.wrapSmall, UIStyle.dim, tx, ly, tw, draw);
            ly += Para("Pokonane: " + game.Kills(m.id) + " · PD za pokonanie: " + m.xp, UIStyle.wrapSmall, UIStyle.parchment, tx, ly, tw, draw);
            var tame = Companions.Of(m.id);
            if (tame != null) ly += Para("Da się oswoić – przysmaki: " + game.TreatList(tame), UIStyle.wrapSmall, UIStyle.good, tx, ly, tw, draw);
            y = Mathf.Max(y + iw, ly) + 8;
            if (!string.IsNullOrEmpty(m.desc)) y += Para(m.desc, UIStyle.wrap, UIStyle.parchment, x, y, w - 16, draw) + 6;

            // walka
            y += Section("Walka", x, y, w, draw);
            if (levelNote != null) y += Para("Siła zależy od twojego poziomu – tak wygląda teraz.", UIStyle.wrapSmall, UIStyle.dim, x, y, w - 16, draw);
            float colW = (w - 24) / 2;
            string atk = m.attack.min + "–" + m.attack.max + " " + GameDB.DamageTypeName(m.attack.type) + (m.ranged > 1 ? ", strzela do " + m.ranged + " pól" : "");
            var stats = new[]
            {
                ("Zdrowie", m.hp + " PZ"), ("Atak", atk),
                ("Celność", m.acc + "%"), ("Unik", m.evasion + "%"),
                ("Pancerz", m.armor.ToString()), ("Szybkość", Game.SpeedName(m.speed) + " (" + m.speed + ")"),
            };
            for (int i = 0; i < stats.Length; i += 2)
            {
                float h1 = Para("<b>" + stats[i].Item1 + ":</b> " + stats[i].Item2, UIStyle.wrapSmall, UIStyle.parchment, x, y, colW, draw);
                float h2 = Para("<b>" + stats[i + 1].Item1 + ":</b> " + stats[i + 1].Item2, UIStyle.wrapSmall, UIStyle.parchment, x + colW + 8, y, colW, draw);
                y += Mathf.Max(h1, h2);
            }
            int hit = Mathf.Clamp(game.stats.Accuracy(game.stats.RangedWeapon) - m.evasion, Game.MinRollPercent, Game.MaxRollPercent);
            y += Para("Twoja szansa trafienia bronią w rękach: ok. " + hit + "%.", UIStyle.wrapSmall, UIStyle.dim, x, y, w - 16, draw) + 6;

            // odporności i podatności
            y += Section("Odporności i podatności", x, y, w, draw);
            var res = new List<string>(); var weak = new List<string>();
            var keys = new List<string>(m.resist.Keys); keys.Sort((a, b) => m.resist[b].CompareTo(m.resist[a]));
            foreach (var k in keys)
            {
                float v = m.resist[k];
                if (Mathf.Abs(v) < 0.05f) continue;
                string s = GameDB.DamageTypeName(k) + " " + (v > 0 ? "+" : "−") + Mathf.RoundToInt(Mathf.Abs(v) * 100) + "%";
                if (v > 0) res.Add(s); else weak.Add(s);
            }
            if (res.Count == 0 && weak.Count == 0) y += Para("Brak szczególnych – wszystkie rodzaje obrażeń działają normalnie.", UIStyle.wrapSmall, UIStyle.dim, x, y, w - 16, draw);
            if (res.Count > 0) y += Para("<b>Odporny:</b> " + string.Join(", ", res), UIStyle.wrapSmall, UIStyle.bad, x, y, w - 16, draw);
            if (weak.Count > 0) y += Para("<b>Podatny:</b> " + string.Join(", ", weak), UIStyle.wrapSmall, UIStyle.good, x, y, w - 16, draw);
            y += 6;

            // zdolności i ciosy
            var abl = new List<(string, string, Color)>();
            foreach (var a in m.abilities) { var ad = db.Ability(a); if (ad != null) abl.Add((ad.name, MonsterAbilityTip(ad, m), UIStyle.parchment)); }
            var hits = new List<(string, string, Color)>();
            var hitIds = new List<string>();
            foreach (var e in m.onHit)
            {
                var sd = db.Status(e.status); if (sd == null) continue;
                hits.Add((sd.name + " " + Mathf.RoundToInt(e.chance * 100) + "%", "<b>" + sd.name + "</b>" + (string.IsNullOrEmpty(sd.desc) ? "" : "\n" + UIStyle.Col(sd.desc, UIStyle.dim))
                    + "\nSzansa przy trafieniu: " + Mathf.RoundToInt(e.chance * 100) + "%, " + Tury(e.duration) + ".\n" + StatusEffectText(sd, e.power)
                    + (game.CodexIdFor(e.status) != null ? "\n" + UIStyle.Col(CodexClickHint, UIStyle.dim) : ""), sd.good ? UIStyle.good : UIStyle.bad));
                hitIds.Add(e.status);
            }
            if (abl.Count > 0 || hits.Count > 0 || m.summons.Count > 0)
            {
                y += Section("Zdolności", x, y, w, draw);
                if (abl.Count > 0) y += Chips(abl, x, y, w - 16, draw) + 2;
                if (hits.Count > 0)
                {
                    float lw0 = UIStyle.wrapSmall.CalcSize(new GUIContent("Trafienie może wywołać:")).x + 8;
                    if (draw) GUI.Label(new Rect(x, y + 3, lw0, 20), UIStyle.Col("Trafienie może wywołać:", UIStyle.dim), UIStyle.labelSmall);
                    y += Chips(hits, x + lw0, y, w - 16 - lw0, draw, hitIds) + 2;
                }
                if (m.summons.Count > 0)
                {
                    var sn = new List<string>(); foreach (var s in m.summons) sn.Add(db.monsters.TryGetValue(s, out var sm) ? sm.name : s);
                    y += Para("Przyzywa: " + string.Join(", ", sn) + ".", UIStyle.wrapSmall, UIStyle.parchment, x, y, w - 16, draw);
                }
                y += 6;
            }

            // łupy – po kilku pokonanych
            y += Section("Łupy", x, y, w, draw);
            int kills = game.Kills(m.id);
            int needKills = Game.LootKillsNeeded(m);
            if (kills >= needKills)
            {
                var loot = new List<string>();
                foreach (var l in m.loot) if (!l.once) loot.Add(db.ItemName(l.item) + (l.max > 1 ? " ×" + Mathf.Max(1, l.min) + "–" + l.max : "") + " (" + Mathf.RoundToInt(game.MonsterLootChance(m, l, killedByPlayer: true) * 100) + "%)");
                if (m.gold > 0) loot.Add("talory (do " + m.gold + ")");
                y += Para(loot.Count > 0 ? string.Join(", ", loot) : "Nic cennego.", UIStyle.wrapSmall, UIStyle.parchment, x, y, w - 16, draw);
            }
            else
            {
                int left = needKills - kills;
                y += Para("Pokonaj jeszcze " + left + (left == 1 ? " osobnika" : " osobniki") + ", by wiedzieć, co zostawia.", UIStyle.wrapSmall, UIStyle.dim, x, y, w - 16, draw);
            }
            y += 6;

            // gdzie występuje
            game.MonsterHabitats(m.id, out var places, out var lands, out bool roads);
            y += Section("Gdzie występuje", x, y, w, draw);
            string pursuerHabitat = Game.PursuerHabitat(m);
            if (pursuerHabitat != null) { y += Para(pursuerHabitat, UIStyle.wrapSmall, UIStyle.parchment, x, y, w - 16, draw); return y + 10; }
            if (places.Count > 0) y += Para("<b>Miejsca:</b> " + string.Join(", ", places), UIStyle.wrapSmall, UIStyle.parchment, x, y, w - 16, draw);
            if (lands.Count > 0) y += Para("<b>Krainy:</b> " + string.Join(", ", lands), UIStyle.wrapSmall, UIStyle.parchment, x, y, w - 16, draw);
            if (roads) y += Para("Napada też podróżnych na traktach.", UIStyle.wrapSmall, UIStyle.parchment, x, y, w - 16, draw);
            if (places.Count == 0 && lands.Count == 0 && !roads) y += Para("Rzadko spotykany – tylko w szczególnych miejscach.", UIStyle.wrapSmall, UIStyle.dim, x, y, w - 16, draw);
            return y + 10;
        }

        /// <summary>Kafelki (zdolności, stany) zawijane do szerokości; po najechaniu – dymek. Zwraca wysokość.</summary>
        float Chips(List<(string label, string tip, Color col)> items, float x, float y, float w, bool draw, List<string> statusIds = null)
        {
            if (bestChipStyle == null) bestChipStyle = new GUIStyle(UIStyle.labelSmall) { alignment = TextAnchor.MiddleCenter };
            const float h = 24, gap = 6;
            float cx = x, cy = y;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                float cw = Mathf.Min(w, Mathf.Ceil(bestChipStyle.CalcSize(new GUIContent(it.label)).x) + 18);
                if (cx > x && cx + cw > x + w) { cx = x; cy += h + gap; }
                var r = new Rect(cx, cy, cw, h);
                if (draw)
                {
                    bool hover = bestMouseInDetail && r.Contains(Event.current.mousePosition);
                    GUI.Box(r, "", UIStyle.slot);
                    if (hover) { GUI.color = new Color(1f, 0.85f, 0.4f, 0.18f); GUI.DrawTexture(r, SpriteLib.White); GUI.color = Color.white; }
                    GUI.Label(r, UIStyle.Col(it.label, it.col), bestChipStyle);
                    if (hover && !string.IsNullOrEmpty(it.tip)) tooltipText = it.tip;
                    if (bestMouseInDetail && statusIds != null && i < statusIds.Count && statusIds[i] != null) CodexClick(r, statusIds[i]);
                }
                cx += cw + gap;
            }
            return cy - y + h + 4;
        }

        /// <summary>Dymek zdolności potwora – z jego perspektywy (cel, obrażenia wg jego ataku i poziomu, nakładane stany, odnowienie).</summary>
        string MonsterAbilityTip(AbilityDef ab, MonsterDef m)
        {
            var sb = new System.Text.StringBuilder("<b>" + ab.name + "</b>");
            if (!string.IsNullOrEmpty(ab.element)) sb.Append(" ").Append(UIStyle.Col("[" + GameDB.ElementName(ab.element) + "]", SpriteLib.Hex(Game.ElementColor(ab.element))));
            string kind = ab.kind == "melee" ? "atak w zwarciu" : ab.kind == "ranged" ? "strzał" : ab.kind == "throw" ? "rzut" : ab.target == "self" && ab.radius == 0 ? null : !string.IsNullOrEmpty(ab.element) ? "zaklęcie" : "zdolność";
            if (kind != null) sb.Append("\n").Append(UIStyle.Col(kind, UIStyle.dim));
            if (!string.IsNullOrEmpty(ab.desc)) sb.Append("\n").Append(ab.desc);
            string target;
            if (ab.target == "self") target = ab.radius > 0 ? "wszyscy wokół w promieniu " + ab.radius + " pól" : "on sam";
            else if (ab.target == "ally") target = "sojusznik do " + ab.range + " pól";
            else if (ab.target == "line") target = "wszystko na linii do " + ab.range + " pól";
            else if (ab.target == "tile" || ab.radius > 0 && ab.kind != "melee") target = "obszar o promieniu " + ab.radius + " pól, do " + ab.range + " pól od niego";
            else if (ab.kind == "melee") target = ab.radius > 0 ? "wszyscy wokół niego" : ab.moveTo > 0 ? "cel do " + Mathf.Min(ab.range, ab.moveTo + 1) + " pól – doskakuje do niego" : "sąsiedni cel";
            else target = "cel do " + Mathf.Max(ab.range, m.ranged) + " pól";
            sb.Append("\nCel: ").Append(target);
            float power = 1 + m.level * 0.05f;
            float damagePower = ab.kind == "melee" || ab.kind == "ranged" ? ab.dmgMult : power;
            if (ab.damage != null && ab.damage.max > 0)
                sb.Append("\nObrażenia: <b>").Append(Mathf.RoundToInt(ab.damage.min * damagePower)).Append("–").Append(Mathf.RoundToInt(ab.damage.max * damagePower)).Append(" ").Append(AbilityDamageTypeText(ab)).Append("</b>");
            else if (ab.kind == "melee" || ab.kind == "ranged")
                sb.Append("\nObrażenia: ").Append(Mathf.RoundToInt(ab.dmgMult * 100)).Append("% zwykłego ataku (")
                  .Append(Mathf.RoundToInt(m.attack.min * ab.dmgMult)).Append("–").Append(Mathf.RoundToInt(m.attack.max * ab.dmgMult)).Append(" ").Append(GameDB.DamageTypeName(m.attack.type)).Append(")");
            if (ab.heal > 0) sb.Append(ab.target == "self" ? "\nLeczy się o " : "\nPrzywraca celowi ").Append(Mathf.RoundToInt(ab.heal * power)).Append(" PZ");
            AppendKnockback(sb, ab);
            if (ab.windup > 0) sb.Append("\n").Append(UIStyle.Col("Zapowiada atak: przez " + Tury(ab.windup) + " zbiera moc, a pola trafienia świecą na czerwono – zdążysz zejść. Ogłuszenie przerywa.", UIStyle.gold));
            foreach (var e in ab.effects)
            {
                var sd = db.Status(e.status); if (sd == null) continue;
                sb.Append("\n").Append(ab.target == "self" && ab.radius == 0 ? "Na siebie: " : "Nakłada: ").Append(UIStyle.Col(sd.name, sd.good ? UIStyle.good : UIStyle.bad))
                  .Append(" (").Append(e.duration >= 9999 ? "do przerwania" : Tury(e.duration)).Append(e.chance < 0.999f ? ", szansa " + Mathf.RoundToInt(e.chance * 100) + "%" : "").Append(") – ").Append(StatusEffectText(sd, e.power));
            }
            foreach (var e in ab.selfEffects)
            {
                var sd = db.Status(e.status); if (sd == null) continue;
                sb.Append("\nNa siebie: ").Append(UIStyle.Col(sd.name, UIStyle.good)).Append(" (").Append(e.duration >= 9999 ? "do przerwania" : Tury(e.duration)).Append(") – ").Append(StatusEffectText(sd, e.power));
            }
            if (!string.IsNullOrEmpty(ab.summon)) { var md = db.Monster(ab.summon); sb.Append("\nPrzywołuje: ").Append(md != null ? md.name : ab.summon); }
            if (ab.cooldown > 0) sb.Append("\n").Append(UIStyle.Col("Odnowienie: " + Tury(ab.cooldown), UIStyle.dim));
            return sb.ToString();
        }

        float Section(string title, float x, float y, float w, bool draw)
        {
            if (draw)
            {
                GUI.Label(new Rect(x, y, w - 16, 22), title, bestSecStyle);
                GUI.color = new Color(UIStyle.gold.r, UIStyle.gold.g, UIStyle.gold.b, 0.3f);
                GUI.DrawTexture(new Rect(x, y + 22, w - 16, 1), SpriteLib.White);
                GUI.color = Color.white;
            }
            return 26;
        }

        static float Para(string text, GUIStyle st, Color col, float x, float y, float w, bool draw)
        {
            float h = Mathf.Ceil(st.CalcHeight(new GUIContent(text), w)) + 1;
            if (draw) GUI.Label(new Rect(x, y, w, h), UIStyle.Col(text, col), st);
            return h;
        }
    }
}
