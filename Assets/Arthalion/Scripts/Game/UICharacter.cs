// Arthalion RPG - panel postaci (C): atrybuty, statystyki walki w procentach, pancerz wg typu obrażeń,
// wszystkie odporności, umiejętności, stan postaci, wiara, Piętno i reputacja – każdy wiersz z dymkiem objaśniającym.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        GUIStyle statRight, statLeft;
        // punkty atrybutów rozdane w tym otwarciu panelu – można je cofnąć, dopóki panel jest otwarty
        readonly Dictionary<string, int> attrSpent = new Dictionary<string, int>();
        Panel lastPanelSeen;

        // ------------------------------------------------------------------ formatowanie liczb (po polsku: przecinek, znak minus)
        public static string Num(float v, int dec = 1)
        {
            string s = Math.Abs(v).ToString(dec == 0 ? "0" : dec == 1 ? "0.#" : "0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            return (v < -0.0001f ? "−" : "") + s;
        }
        public static string Signed(float v, int dec = 1) => (v > 0.0001f ? "+" : v < -0.0001f ? "−" : "") + Num(Math.Abs(v), dec);
        public static string Pct(float frac) => Signed(frac * 100f, 0) + "%";
        static string PhysName(string t) => t == "cut" ? "Cięte" : t == "pierce" ? "Kłute" : "Obuchowe";

        /// <summary>Krótka wskazówka, co zatrzymuje dany typ obrażeń fizycznych.</summary>
        public static string DamageTypeHint(string t)
        {
            switch (t)
            {
                case "cut": return "Cięcia najlepiej zatrzymuje kolczuga, dobrze – płyty; słabo chroni przeszywanica.";
                case "pierce": return "Grot przechodzi przez kolczugę i skórę; zatrzymują go płyty i łuski.";
                case "blunt": return "Obuch miażdży przez kolczugę i płyty; najlepiej tłumi go przeszywanica i futro.";
            }
            return null;
        }

        void StatLine(float x, ref float y, float w, string label, string value, string tip, Color? col = null, float h = 20)
        {
            if (statRight == null) { statRight = UIStyle.labelSmall.Clone(TextAnchor.MiddleRight); statLeft = UIStyle.labelSmall.Clone(TextAnchor.MiddleLeft); }
            var rr = new Rect(x, y, w, h);
            if (rr.Contains(Event.current.mousePosition))
            {
                GUI.color = new Color(1f, 0.85f, 0.45f, 0.12f); GUI.DrawTexture(rr, SpriteLib.White); GUI.color = Color.white;
                if (!string.IsNullOrEmpty(tip)) tooltipText = tip;
            }
            GUI.Label(new Rect(x + 2, y, w - 70, h), label, statLeft);
            GUI.Label(new Rect(x + w - 150, y, 148, h), col.HasValue ? UIStyle.Col("<b>" + value + "</b>", col.Value) : "<b>" + value + "</b>", statRight);
            y += h;
        }

        void Section(float x, ref float y, float w, string title)
        {
            GUI.Label(new Rect(x, y, w, 22), title, UIStyle.labelBold);
            GUI.color = new Color(0.95f, 0.82f, 0.45f, 0.35f); GUI.DrawTexture(new Rect(x, y + 21, w, 1), SpriteLib.White); GUI.color = Color.white;
            y += 25;
        }

        static Color ValCol(float v) => v > 0.0001f ? UIStyle.good : v < -0.0001f ? UIStyle.bad : UIStyle.dim;

        // ------------------------------------------------------------------ panel
        void DrawCharacter()
        {
            var c = game.state.pc;
            var stt = game.stats;
            var r = PanelRect(Mathf.Min(1000, VW - 20), Mathf.Min(680, VH - 30));
            var race = db.races[c.race]; var prof = db.professions[c.profession];
            GUI.Label(new Rect(r.x + 16, r.y + 10, 760, 28), c.name + " – " + race.name + ", " + prof.name + ", poziom " + c.level, UIStyle.header);
            if (CloseButton(r)) return;
            float colW = (r.width - 64) / 3f;
            float x = r.x + 16, y = r.y + 48;
            var ws = stt.WeaponStats;
            var wpn = stt.Weapon;

            // ================= kolumna 1: atrybuty i walka
            Section(x, ref y, colW, "Atrybuty" + (c.attrPoints > 0 ? UIStyle.Col("  (do rozdania: " + c.attrPoints + ")", UIStyle.gold) : ""));
            for (int i = 0; i < GameDB.Attributes.Length; i++)
            {
                string a = GameDB.Attributes[i];
                int baseV = U.GetOr(c.attrs, a), v = stt.Attr(a);
                var rr = new Rect(x, y, colW, 24);
                if (rr.Contains(Event.current.mousePosition)) { GUI.color = new Color(1f, 0.85f, 0.45f, 0.12f); GUI.DrawTexture(rr, SpriteLib.White); GUI.color = Color.white; tooltipText = GameDB.AttributeTips[i] + (v != baseV ? "\n" + UIStyle.Col("Wartość bazowa " + baseV + ", premie i kary z cech, ekwipunku i stanów: " + Signed(v - baseV, 0) + ".", UIStyle.dim) : ""); }
                GUI.Label(new Rect(x + 2, y, 140, 24), GameDB.AttributeNames[i], UIStyle.label);
                GUI.Label(new Rect(x + 140, y, 80, 24), "<b>" + v + "</b>" + (v != baseV ? UIStyle.Col(" (" + baseV + ")", UIStyle.dim) : ""), UIStyle.label);
                if (c.attrPoints > 0 && GUI.Button(new Rect(x + colW - 30, y, 26, 23), "+", UIStyle.buttonSmall)) { if (game.RaiseAttribute(a)) attrSpent[a] = U.GetOr(attrSpent, a) + 1; }
                if (U.GetOr(attrSpent, a) > 0)
                {
                    var mr = new Rect(x + colW - 60, y, 26, 23);
                    if (GUI.Button(mr, "−", UIStyle.buttonSmall)) { if (game.LowerAttribute(a)) attrSpent[a]--; }
                    if (mr.Contains(Event.current.mousePosition)) tooltipText = "Cofnij punkt (możliwe, dopóki nie zamkniesz panelu postaci).";
                }
                y += 25;
            }
            y += 6;
            Section(x, ref y, colW, "Walka");
            int accM = stt.Accuracy(false), accR = stt.Accuracy(true);
            int zr = stt.Attr("zrecznosc"), per = stt.Attr("percepcja");
            StatLine(x, ref y, colW, "Celność w zwarciu", accM + "%", AccTip(false));
            StatLine(x, ref y, colW, "Celność dystansowa", accR + "%", AccTip(true));
            StatLine(x, ref y, colW, "Unik", stt.Evasion + "%",
                "<b>Unik</b>\nOdejmowany od celności atakującego: wróg z celnością 75% trafi cię z szansą " + Mathf.Clamp(75 - stt.Evasion, 5, 97) + "%.\n" +
                "Podstawa 5% · Zręczność " + Signed((zr - 5) * 2, 0) + "% · Percepcja " + Signed(per - 5, 0) + "% · Skradanie " + Signed(stt.Skill("stealth") * 0.05f) + "% · ekwipunek, cechy i stany " + Signed(stt.Mod("evasion"), 0) + "% (ciężki pancerz obniża unik).");
            StatLine(x, ref y, colW, "Blok", stt.Block + "%",
                "<b>Blok</b>\nSzansa, że tarcza przyjmie cios w walce wręcz – zablokowany cios zadaje tylko 30% obrażeń. Strzały i zaklęcia nie są blokowane.\nDaje go tarcza i Postawa obronna (maks. 75%).", stt.Block > 0 ? (Color?)null : UIStyle.dim);
            StatLine(x, ref y, colW, "Trafienie krytyczne", stt.Crit + "%",
                "<b>Trafienie krytyczne</b>\nSzansa, że cios zada ×1,75 obrażeń (zaklęcia: połowa tej szansy, ×1,5).\nPodstawa 3% · Percepcja " + Signed((per - 5) * 1.5f) + "% · broń " + Signed(ws.crit, 0) + "% · inne " + Signed(stt.Mod("crit"), 0) + "%.");
            float mm = stt.MeleeMult, rm = stt.RangedMult;
            StatLine(x, ref y, colW, "Modyfikator obrażeń w zwarciu", Pct(mm - 1), "<b>Modyfikator obrażeń w zwarciu</b>\nMnoży obrażenia broni do walki wręcz (×" + Num(mm, 2) + ").\nSiła " + Pct((stt.Attr("sila") - 5) * 0.06f) + " · Walka wręcz " + Pct(stt.Skill("melee") * 0.003f) + " · błogosławieństwa, stany i talenty " + Pct(stt.Mod("dmg")) + ".", ValCol(mm - 1));
            StatLine(x, ref y, colW, "Modyfikator obrażeń dystansowych", Pct(rm - 1), "<b>Modyfikator obrażeń dystansowych</b>\nMnoży obrażenia łuków, kusz i broni prochowej (×" + Num(rm, 2) + ").\nZręczność " + Pct((zr - 5) * 0.05f) + " · Strzelectwo " + Pct(stt.Skill("ranged") * 0.003f) + " · inne " + Pct(stt.Mod("dmg") + stt.Mod("dmg_ranged")) + ".", ValCol(rm - 1));
            float wm = stt.RangedWeapon ? rm : mm;
            string wname = wpn != null ? wpn.name : "Pięści";
            StatLine(x, ref y, colW, "Obrażenia broni", Mathf.RoundToInt(ws.min * wm) + "–" + Mathf.RoundToInt(ws.max * wm) + " " + GameDB.DamageTypeName(ws.type),
                "<b>" + wname + "</b>: " + ws.min + "–" + ws.max + " " + GameDB.DamageTypeName(ws.type) + " × " + Num(wm, 2) + " = " + Mathf.RoundToInt(ws.min * wm) + "–" + Mathf.RoundToInt(ws.max * wm) + " przed pancerzem i odpornościami celu." +
                (ws.armorPen > 0 ? "\nIgnoruje " + Mathf.RoundToInt(ws.armorPen * 100) + "% pancerza celu." : "") + (DamageTypeHint(ws.type) != null ? "\n" + UIStyle.Col(DamageTypeHint(ws.type), UIStyle.dim) : ""));
            float sp = stt.SpellPowerBase;
            StatLine(x, ref y, colW, "Moc zaklęć", Pct(sp - 1), "<b>Moc zaklęć</b>\nMnoży obrażenia i leczenie zaklęć (×" + Num(sp, 2) + ").\nSiła Woli " + Pct((stt.Attr("wola") - 5) * 0.07f) + " · Magia " + Pct(stt.Skill("magic") * 0.004f) + " · inne " + Pct(stt.Mod("spell")) + ".\nDodatkowo +25% dla żywiołu boga, którego pora trwa, i +15% dla powietrza przy pełni. Niektóre przedmioty wzmacniają tylko jeden żywioł.", ValCol(sp - 1));
            StatLine(x, ref y, colW, "Szybkość", stt.Speed.ToString(), "<b>Szybkość</b>\n100 = zwykłe tempo. Przy 125 działasz o 25% częściej niż przeciwnik o szybkości 100; poniżej 100 wrogowie zdążą więcej.\nObniża ją przeciążenie, mróz, ciężkie Piętno; podnosi Wicher i pobudzenie.", stt.Speed == 100 ? (Color?)null : ValCol(stt.Speed - 100));
            // cechy i stany pod spodem
            y += 6;
            var condsSb = new StringBuilder();
            foreach (var t in race.traits) if (db.traits.TryGetValue(t, out var td)) condsSb.Append("• ").Append(UIStyle.Col(td.name, UIStyle.good)).Append(": ").Append(td.desc).Append("\n");
            foreach (var t in stt.activeConditions) if (db.traits.TryGetValue(t, out var td)) condsSb.Append("• ").Append(UIStyle.Col(td.name, UIStyle.bad)).Append(": ").Append(td.desc).Append(" ").Append(UIStyle.Col("(" + ModsText(td.mods) + ")", UIStyle.dim)).Append("\n");
            foreach (var s in c.scars) if (db.traits.TryGetValue(s, out var td)) condsSb.Append("• ").Append(UIStyle.Col(td.name, UIStyle.magic)).Append(" (trwałe): ").Append(td.desc).Append("\n");
            if (condsSb.Length > 0)
            {
                Section(x, ref y, colW, "Cechy i stany");
                GUI.Label(new Rect(x, y, colW, r.yMax - y - 8), condsSb.ToString(), UIStyle.wrapSmall);
            }

            // ================= kolumna 2: umiejętności, ochrona, odporności
            float x2 = x + colW + 16, y2 = r.y + 48;
            Section(x2, ref y2, colW, "Umiejętności (rosną z praktyką)");
            for (int i = 0; i < GameDB.Skills.Length; i++)
            {
                float v = stt.Skill(GameDB.Skills[i]);
                float baseV = U.GetOr(c.skills, GameDB.Skills[i]);
                var rr = new Rect(x2, y2, colW, 21);
                if (rr.Contains(Event.current.mousePosition)) { GUI.color = new Color(1f, 0.85f, 0.45f, 0.12f); GUI.DrawTexture(rr, SpriteLib.White); GUI.color = Color.white; tooltipText = GameDB.SkillTips[i] + (Mathf.Abs(v - baseV) > 0.5f ? "\n" + UIStyle.Col("Wyuczone: " + (int)baseV + ", premie z cech i ekwipunku: " + Signed(v - baseV, 0) + ".", UIStyle.dim) : ""); }
                GUI.Label(new Rect(x2 + 2, y2, 130, 21), GameDB.SkillNames[i], UIStyle.labelSmall);
                UIStyle.Bar(new Rect(x2 + 130, y2 + 4, colW - 132, 13), v / 100f, new Color(0.6f, 0.5f, 0.3f), ((int)v).ToString());
                y2 += 21;
            }
            y2 += 8;
            Section(x2, ref y2, colW, "Pancerz (ochrona przed trafieniem)");
            foreach (var t in Stats.PhysicalTypes)
            {
                float red = stt.ArmorReduction(t);
                StatLine(x2, ref y2, colW, PhysName(t), red > 0 ? "−" + Num(red) + " obrażeń" : "brak", ArmorTip(t), red > 0 ? (Color?)null : UIStyle.dim);
            }
            y2 += 8;
            Section(x2, ref y2, colW, "Odporności");
            float half = (colW - 8) / 2f;
            int k = 0;
            float ry0 = y2;
            var extra = new List<KeyValuePair<string, float>>();
            foreach (var t in Stats.ResistTypes) extra.Add(new KeyValuePair<string, float>(t, stt.Resist(t)));
            extra.Add(new KeyValuePair<string, float>("stun", Mathf.Clamp01(stt.Mod("stun_resist"))));
            extra.Add(new KeyValuePair<string, float>("mind", game.MindResist()));
            foreach (var kv in extra)
            {
                float yy = ry0 + (k / 2) * 20;
                float xx = x2 + (k % 2) * (half + 8);
                string nm = kv.Key == "stun" ? "Ogłuszenie" : kv.Key == "mind" ? "Umysł" : Cap(GameDB.DamageTypeName(kv.Key));
                StatLine(xx, ref yy, half, nm, Pct(kv.Value), ResistTip(kv.Key, kv.Value), ValCol(kv.Value));
                k++;
            }
            y2 = ry0 + ((k + 1) / 2) * 20;

            // ================= kolumna 3: stan, wiara, Piętno, reputacja
            float x3 = x2 + colW + 16, y3 = r.y + 48;
            Section(x3, ref y3, colW, "Stan postaci");
            StatLine(x3, ref y3, colW, "Zdrowie", c.hp + " / " + stt.MaxHp, "<b>Zdrowie</b>\nGdy spadnie do zera – Ostatnia Podróż.\nMaksimum: 20 + 5 za punkt Kondycji + 5 za poziom + premie.\nRegeneracja: ok. " + stt.HpRegenPer100Turns + " na 100 tur (sen i odpoczynek leczą szybciej). Głód zatrzymuje regenerację.");
            StatLine(x3, ref y3, colW, "Energia", c.energy + " / " + stt.MaxEnergy, "<b>Energia</b>\nZużywają ją zdolności i zaklęcia.\nMaksimum: 15 + 3 za punkt Siły Woli + Kondycja + 2 za poziom.\nOdnowa: ok. " + stt.EnergyRegenPer100Turns + " na 100 tur.");
            StatLine(x3, ref y3, colW, "Sytość", (int)c.food + " / 100", FoodTip(), c.food < 20 ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Wypoczęcie", (int)(100 - c.fatigue) + " / 100", FatigueTip(), c.fatigue >= 75 ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Doświadczenie", c.xp + " / " + game.XpForLevel(c.level), "<b>Doświadczenie</b>\nZa pokonanych wrogów, zadania i odkrycia. Awans daje punkt atrybutu (co drugi poziom) i punkt talentu.\nZabite istoty: " + c.kills + ".");
            StatLine(x3, ref y3, colW, "Udźwig", stt.CarryWeight().ToString("0") + " / " + stt.CarryCapacity().ToString("0") + " kg", "<b>Udźwig</b>\n30 kg + 4 kg za punkt Siły + premie. Założony ekwipunek waży połowę.\nPo przekroczeniu: Przeciążenie (−35 szybkości, −10% uniku).", stt.CarryWeight() > stt.CarryCapacity() ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Pole widzenia", stt.Sight(1, false) + " pól", "<b>Pole widzenia</b> za dnia: 8 + połowa Percepcji powyżej 5 + premie. Nocą i w podziemiach widzisz tylko tyle, ile oświetla pochodnia lub latarnia" + (stt.Mod("darkvision") > 0 ? ", a twoje widzenie w ciemności dodaje " + Num(stt.Mod("darkvision"), 0) + " pola" : "") + ".");
            StatLine(x3, ref y3, colW, "Ceny u kupców", "×" + Num(stt.PriceFactor(), 2), "<b>Ceny u kupców</b>\nMnożnik cen przy kupowaniu (sprzedajesz proporcjonalnie drożej). Obniża go Ogłada (−3% za punkt powyżej 5) i Handel (−0,3% za punkt). Kupcy dyktują też ceny wg reputacji i pory roku.");
            y3 += 6;
            var god = db.God(c.god);
            Section(x3, ref y3, colW, "Wiara");
            GUI.Label(new Rect(x3, y3, colW, 22), god != null ? "Patron: " + UIStyle.Col(god.name, SpriteLib.Hex(god.color)) : UIStyle.Col("Brak patrona", UIStyle.dim), UIStyle.label); y3 += 22;
            if (god != null) { UIStyle.Bar(new Rect(x3, y3 + 2, colW, 14), c.faith / 100f, SpriteLib.Hex(god.color), "Wiara " + (int)c.faith); y3 += 20; }
            string lic = c.licences.Count > 0 ? "Znamię kapłańskie: " + string.Join(", ", c.licences.ConvertAll(GameDB.ElementName)) : "Brak Znamienia (magia publicznie = herezja)";
            GUI.Label(new Rect(x3, y3, colW, 20), lic, UIStyle.labelSmall); y3 += 20;
            GUI.Label(new Rect(x3, y3, colW, 20), "Herezja: " + (int)c.heresy + "/100   Piętno Kainera: " + c.kainerMarks + "/3   Zgony: " + game.state.deaths, UIStyle.labelSmall); y3 += 24;
            Section(x3, ref y3, colW, "Piętno żywiołów");
            for (int i = 0; i < GameDB.Elements.Length; i++)
            {
                string el = GameDB.Elements[i];
                float v = U.GetOr(c.strain, el);
                var br = new Rect(x3, y3, colW, 20);
                GUI.Label(new Rect(x3 + 2, y3, 90, 20), GameDB.ElementNames[i], UIStyle.labelSmall);
                UIStyle.Bar(new Rect(x3 + 90, y3 + 4, colW - 92, 12), v / 100f, SpriteLib.Hex(Game.ElementColor(el)), ((int)v) + "/100");
                if (br.Contains(Event.current.mousePosition)) tooltipText = "<b>Piętno: " + GameDB.ElementNames[i] + "</b>\nRośnie z każdym zaklęciem tego żywiołu (×" + Num(stt.StrainMult(el), 2) + " u ciebie). Przy 40 i 70 pojawiają się skutki uboczne, przy 100 – trwała przemiana ciała (blizna).\nSłabnie z czasem, podczas snu i modlitwy.";
                y3 += 20;
            }
            y3 += 6;
            Section(x3, ref y3, colW, "Reputacja");
            string[] ks = { "ligort", "galithia", "antryian", "mardania" };
            for (int i = 0; i < ks.Length; i++)
            {
                int rep = U.GetOr(game.state.reputation, ks[i]);
                string wanted = game.Var("wanted_" + ks[i]) > 0 ? UIStyle.Col(" (list gończy!)", UIStyle.bad) : "";
                GUI.Label(new Rect(x3 + (i % 2) * (colW / 2), y3 + (i / 2) * 20, colW / 2, 20), game.KingdomName(ks[i]) + ": " + UIStyle.Col(rep.ToString(), rep >= 0 ? UIStyle.good : UIStyle.bad) + wanted, UIStyle.labelSmall);
            }
            y3 += 44;
            GUI.Label(new Rect(x3, y3, colW, 20), "Ojczyzna: " + db.homelands[c.homeland].name, UIStyle.labelSmall);
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        string AccTip(bool ranged)
        {
            var stt = game.stats; var ws = stt.WeaponStats;
            int zr = stt.Attr("zrecznosc");
            string skill = ranged ? "Strzelectwo" : "Walka wręcz";
            var sb = new StringBuilder();
            sb.Append("<b>Celność ").Append(ranged ? "dystansowa" : "w zwarciu").Append("</b>\n");
            sb.Append("Szansa trafienia przeciwnika bez uniku. Faktyczna szansa = celność − unik celu (od 5% do 97%); +30%, gdy cel cię nie widzi lub jest bezbronny");
            if (ranged) sb.Append("; −3% za każde pole powyżej 4");
            sb.Append(".\nPodstawa 68% · Zręczność ").Append(Signed((zr - 5) * 3, 0)).Append("% · ").Append(skill).Append(" ").Append(Signed(stt.Skill(ranged ? "ranged" : "melee") * 0.25f)).Append("% · broń ").Append(Signed(ws.acc, 0)).Append("% · inne ").Append(Signed(stt.Mod("acc"), 0)).Append("%");
            if (ranged && !stt.RangedWeapon) sb.Append("\n").Append(UIStyle.Col("Nie masz broni dystansowej.", UIStyle.dim));
            return sb.ToString();
        }

        string ArmorTip(string t)
        {
            var stt = game.stats; var c = game.state.pc;
            var sb = new StringBuilder();
            sb.Append("<b>Pancerz – obrażenia ").Append(PhysName(t).ToLower()).Append("</b>\nKażde trafienie tego typu jest zmniejszane o ").Append(Num(stt.ArmorReduction(t))).Append(" (punkty pancerza × skuteczność materiału wobec tego typu). Broń przebijająca ignoruje część pancerza.\n");
            bool any = false;
            foreach (var slot in Game.EquipSlots)
            {
                if (!c.equip.TryGetValue(slot, out var st) || st == null) continue;
                var d = db.Item(st.id);
                if (d?.armor == null || d.armor.armor <= 0) continue;
                float f = Stats.ArmorFactor(d.armor, t);
                sb.Append("• ").Append(d.name).Append(": ").Append(d.armor.armor).Append(" pkt × ").Append(Mathf.RoundToInt(f * 100)).Append("%\n");
                any = true;
            }
            if (!any) sb.Append(UIStyle.Col("Nie nosisz pancerza.\n", UIStyle.dim));
            sb.Append(UIStyle.Col(DamageTypeHint(t), UIStyle.dim));
            return sb.ToString();
        }

        string ResistTip(string t, float v)
        {
            if (t == "stun") return "<b>Odporność na ogłuszenie</b>\nSzansa " + Mathf.RoundToInt(v * 100) + "%, że ogłuszenie (utrata tury) cię nie obejmie. Dają ją cechy rasowe, talenty i niektóre mikstury.";
            if (t == "mind") return "<b>Odporność umysłu</b>\nSzansa " + Mathf.RoundToInt(v * 100) + "%, że oprzesz się strachowi, dezorientacji, halucynacjom i uśpieniu. 5% za każdy punkt Siły Woli powyżej 5 (maks. 40%).";
            string nm = GameDB.DamageTypeName(t);
            var sb = new StringBuilder();
            sb.Append("<b>Odporność: ").Append(nm).Append("</b>\n");
            if (v >= 0) sb.Append("Obrażenia typu „").Append(nm).Append("” są zmniejszane o ").Append(Mathf.RoundToInt(v * 100)).Append("% (maks. 80%).");
            else sb.Append("Podatność: obrażenia typu „").Append(nm).Append("” są zwiększane o ").Append(Mathf.RoundToInt(-v * 100)).Append("%.");
            if (t == "poison") sb.Append("\nTyle samo wynosi szansa, że zatrucie i jad cię nie obejmą.");
            if (t == "fire") sb.Append("\nTyle samo wynosi szansa, że nie zajmiesz się ogniem.");
            if (t == "ice") sb.Append("\nTyle samo wynosi szansa uniknięcia wychłodzenia.");
            if (t == "cut" || t == "pierce" || t == "blunt") sb.Append("\nDziała przed pancerzem – to coś innego niż sam pancerz.");
            sb.Append("\n").Append(UIStyle.Col("Źródła: cechy rasowe, błogosławieństwa, maści, zaklęcia ochronne i niektóre przedmioty.", UIStyle.dim));
            return sb.ToString();
        }

        string FoodTip()
        {
            var c = game.state.pc;
            return "<b>Sytość " + (int)c.food + "/100</b>\nSpada z czasem i w podróży. Jedz racje, chleb, mięso – w ekwipunku przycisk „Użyj”.\n" +
                "Poniżej 20: Głód (−3% celności, wolniejsza regeneracja).\nPrzy 0: Wygłodzenie (−10% celności, −1 Siły, brak regeneracji).";
        }

        string FatigueTip()
        {
            var c = game.state.pc;
            return "<b>Wypoczęcie " + (int)(100 - c.fatigue) + "/100</b>\nJak Sytość: im więcej, tym lepiej. Spada z czasem (ok. 3 na godzinę), w marszu i w walce. Sen (R) w łóżku, karczmie albo w obozie je odnawia.\n" +
                "Poniżej 25: Zmęczenie (−5% celności, wolniejsza odnowa energii).\nPoniżej 5: Wyczerpanie (−12% celności, −10 szybkości).";
        }

        /// <summary>Modyfikatory jako czytelny tekst, np. „+3% uniku, −8 kg udźwigu”.</summary>
        public static string ModsText(Dictionary<string, float> mods)
        {
            var parts = new List<string>();
            foreach (var kv in mods) parts.Add(ModValue(kv.Key, kv.Value));
            return string.Join(", ", parts);
        }

        public static string ModValue(string k, float v)
        {
            string name = ModName(k);
            bool frac = k.StartsWith("resist_") || k.StartsWith("spell") || k == "dmg" || k == "dmg_ranged" || k == "xp" || k == "trade" || k == "regen" || k == "energy_regen" || k == "energy_pct"
                        || k == "strain_resist" || k == "stun_resist" || k == "mind_resist" || k == "travel_speed" || k == "ambush_avoid" || k == "learn" || k == "alchemy_luck";
            bool pctPts = k == "acc" || k == "evasion" || k == "crit" || k == "block";
            if (frac) return Pct(v) + " " + name;
            if (pctPts) return Signed(v, 0) + "% " + name;
            if (k == "carry") return Signed(v, 0) + " kg " + name;
            return Signed(v, 0) + " " + name;
        }
    }
}
