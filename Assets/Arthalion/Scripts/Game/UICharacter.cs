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
            if (c.abilities.Exists(a => db.Ability(a)?.holy == true))
            {
                float pp = stt.PrayerPower;
                StatLine(x, ref y, colW, "Moc modlitw", Pct(pp - 1), "<b>Moc modlitw</b>\nMnoży leczenie i obrażenia modlitw kapłana – Modlitwy o zdrowie, Egzorcyzmu (×" + Num(pp, 2) + "). Czas trwania i szanse stanów się nie zmieniają.\nSiła Woli " + Pct((stt.Attr("wola") - 5) * 0.07f) + " · Magia " + Pct(stt.Skill("magic") * 0.004f) + " · inne " + Pct(stt.Mod("spell")) + " · wiara " + Pct(stt.FaithPowerBonus) + " (" + (int)c.faith + "/100).\nWiara 50 nie zmienia nic, 100 daje +25%, 0 – −25%. Pora roku nie ma wpływu.", ValCol(pp - 1));
            }
            StatLine(x, ref y, colW, "Szybkość", stt.Speed.ToString(), "<b>Szybkość</b>\n100 = zwykłe tempo. Przy 125 działasz o 25% częściej niż przeciwnik o szybkości 100; poniżej 100 wrogowie zdążą więcej.\nObniża ją przeciążenie, mróz, ciężkie Piętno; podnosi Wicher i pobudzenie.", stt.Speed == 100 ? (Color?)null : ValCol(stt.Speed - 100));
            // cechy i stany pod spodem
            y += 6;
            // same nazwy (chipy); opis i skutki mechaniczne w podpowiedzi
            var chips = new List<(string name, Color col, string tip)>();
            foreach (var t in race.traits) if (db.traits.TryGetValue(t, out var td)) chips.Add((td.name, UIStyle.good, TraitTip(td, "cecha rasowa – działa zawsze")));
            var seenCond = new HashSet<string>();
            foreach (var t in stt.activeConditions)
                if (db.traits.TryGetValue(t, out var td) && seenCond.Add(t))
                {
                    int n = stt.activeConditions.FindAll(x0 => x0 == t).Count;
                    chips.Add((td.name + (n > 1 ? " ×" + n : ""), UIStyle.bad, TraitTip(td, "stan – mija, gdy ustąpi przyczyna", n)));
                }
            foreach (var s in c.scars) if (db.traits.TryGetValue(s, out var td)) chips.Add((td.name, UIStyle.magic, TraitTip(td, "blizna – trwała przemiana ciała")));
            foreach (var s in game.player.statuses)
            {
                var sd = db.Status(s.id);
                if (sd == null) continue;
                string left = s.turns < 9999 ? "pozostało ok. " + DurationText(s.turns) : "do odwołania";
                chips.Add((sd.name, sd.good ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.62f, 0.4f), "<b>" + sd.name + "</b>  " + UIStyle.Col("(efekt – " + left + ")", UIStyle.dim) + "\n" + sd.desc + "\n" + UIStyle.Col(StatusEffectText(sd, s.power), sd.good ? UIStyle.good : UIStyle.bad)));
            }
            if (chips.Count > 0)
            {
                Section(x, ref y, colW, "Cechy, stany i efekty");
                float cx = x;
                foreach (var ch in chips)
                {
                    float cw = Mathf.Min(colW, UIStyle.labelSmall.CalcSize(new GUIContent(ch.name)).x + 16);
                    if (cx + cw > x + colW) { cx = x; y += 24; }
                    if (y + 22 > r.yMax - 6) break;
                    var cr = new Rect(cx, y, cw, 21);
                    bool hov = cr.Contains(Event.current.mousePosition);
                    GUI.color = new Color(ch.col.r, ch.col.g, ch.col.b, hov ? 0.32f : 0.16f); GUI.DrawTexture(cr, SpriteLib.White);
                    GUI.color = new Color(ch.col.r, ch.col.g, ch.col.b, 0.6f); GUI.DrawTexture(new Rect(cr.x, cr.y, 2, cr.height), SpriteLib.White); GUI.color = Color.white;
                    GUI.Label(new Rect(cr.x + 7, cr.y, cr.width - 8, cr.height), UIStyle.Col(ch.name, ch.col), statLeft ?? UIStyle.labelSmall);
                    if (hov) tooltipText = ch.tip;
                    cx += cw + 6;
                }
                y += 24;
            }

            // ================= kolumna 2: umiejętności, ochrona, odporności
            float x2 = x + colW + 16, y2 = r.y + 48;
            Section(x2, ref y2, colW, "Umiejętności (rosną z praktyką)");
            for (int i = 0; i < GameDB.Skills.Length; i++)
            {
                float v = stt.Skill(GameDB.Skills[i]);
                float baseV = U.GetOr(c.skills, GameDB.Skills[i]);
                var rr = new Rect(x2, y2, colW, 21);
                if (rr.Contains(Event.current.mousePosition)) { GUI.color = new Color(1f, 0.85f, 0.45f, 0.12f); GUI.DrawTexture(rr, SpriteLib.White); GUI.color = Color.white; tooltipText = GameDB.SkillTips[i] + "\n" + UIStyle.Col("Im wyższa umiejętność, tym wolniej rośnie; najwięcej uczą wyzwania na miarę twoich umiejętności lub trudniejsze.", UIStyle.dim) + (Mathf.Abs(v - baseV) > 0.5f ? "\n" + UIStyle.Col("Wyuczone: " + (int)baseV + ", premie z cech i ekwipunku: " + Signed(v - baseV, 0) + ".", UIStyle.dim) : ""); }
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
            float hpH = PerHour(stt.HpRegenPer100Turns), enH = PerHour(stt.EnergyRegenPer100Turns);
            StatLine(x3, ref y3, colW, "Zdrowie", c.hp + " / " + stt.MaxHp, "<b>Zdrowie</b>\nGdy spadnie do zera – Ostatnia Podróż.\nMaksimum: 20 + 5 za punkt Kondycji + 5 za poziom + premie.\nRegeneracja: ok. " + Num(hpH, 0) + " na godzinę.");
            StatLine(x3, ref y3, colW, "Regeneracja zdrowia", "+" + Num(hpH, 0) + " / godz.", "<b>Regeneracja zdrowia</b>\nOk. " + Num(hpH, 1) + " PZ na godzinę gry (" + stt.HpRegenPer100Turns + " na 100 tur, tura = " + db.config.secondsPerTurn + " s).\nPodstawa: 2 + 0,6 za punkt Kondycji" + (Mathf.Abs(stt.Mod("regen")) > 0.001f ? ", modyfikatory " + Pct(stt.Mod("regen")) : "") + ".\nW walce (wróg w zasięgu wzroku) tylko 25% tego tempa. Głód je spowalnia, wygłodzenie zatrzymuje.\nSen leczy dodatkowo: +1 PZ co 4 tury (w łóżku +2).", stt.HpRegenPer100Turns <= 1 ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Energia", c.energy + " / " + stt.MaxEnergy, "<b>Energia</b>\nZużywają ją zdolności i zaklęcia.\nMaksimum: 15 + 3 za punkt Siły Woli + Kondycja + 2 za poziom.\nOdnowa: ok. " + Num(enH, 0) + " na godzinę.");
            StatLine(x3, ref y3, colW, "Regeneracja energii", "+" + Num(enH, 0) + " / godz.", "<b>Regeneracja energii</b>\nOk. " + Num(enH, 1) + " energii na godzinę gry (" + stt.EnergyRegenPer100Turns + " na 100 tur), także w walce.\nPodstawa: 8 + 1,5 za punkt Siły Woli" + (Mathf.Abs(stt.Mod("energy_regen")) > 0.001f ? ", modyfikatory " + Pct(stt.Mod("energy_regen")) : "") + ".\nZmęczenie i wyczerpanie ją spowalniają.");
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
            if (god != null)
            {
                var fr = new Rect(x3, y3 + 2, colW, 14);
                UIStyle.Bar(fr, c.faith / 100f, SpriteLib.Hex(god.color), "Wiara " + (int)c.faith + " / 100");
                if (new Rect(x3, y3, colW, 20).Contains(Event.current.mousePosition)) tooltipText = FaithTip(god);
                y3 += 20;
            }
            else if (new Rect(x3, y3 - 22, colW, 22).Contains(Event.current.mousePosition)) tooltipText = "<b>Brak patrona</b>\nBez boga nie zyskujesz błogosławieństw przy ołtarzach, a w Ostatniej Podróży nie prowadzi cię żadne światło – szukasz słabego blasku w mroku, a cieni Kainera jest więcej (+3).\nPatrona wybierasz przy tworzeniu postaci albo przez wyświęcenie u kapłana.";
            string lic = c.licences.Count > 0 ? "Znamię kapłańskie: " + string.Join(", ", c.licences.ConvertAll(GameDB.ElementName)) : "Brak Znamienia (magia publicznie = herezja)";
            GUI.Label(new Rect(x3, y3, colW, 20), lic, UIStyle.labelSmall); y3 += 20;
            {
                float third = colW / 3f;
                string[] lbl = { "Herezja: " + UIStyle.Col((int)c.heresy + "/100", c.heresy >= 30 ? UIStyle.bad : Color.white), "P. Kainera: " + UIStyle.Col(c.kainerMarks + "/3", c.kainerMarks > 0 ? UIStyle.magic : Color.white), "Zgony: " + game.state.deaths };
                string[] tips = { HeresyTip(), KainerTip(), DeathsTip() };
                for (int q = 0; q < 3; q++)
                {
                    var lr = new Rect(x3 + q * third, y3, third - 4, 20);
                    if (lr.Contains(Event.current.mousePosition)) { GUI.color = new Color(1f, 0.85f, 0.45f, 0.12f); GUI.DrawTexture(lr, SpriteLib.White); GUI.color = Color.white; tooltipText = tips[q]; }
                    GUI.Label(lr, lbl[q], UIStyle.labelSmall);
                }
                y3 += 24;
            }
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
            if (ranged) sb.Append("; −3% za każde pole powyżej 4; wróg tuż obok: " + (stt.RangedWeapon ? "−" + Game.CloseShotPenaltyFor(stt.Weapon) + "%" : "kara") + " (łuk −25, kusza −15, pistolet −5)");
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
            return "<b>Wypoczęcie " + (int)(100 - c.fatigue) + "/100</b>\nSpada z czasem (ok. 3 na godzinę), w marszu i w walce. Sen (R) w łóżku, karczmie albo w obozie je odnawia.\n" +
                "Poniżej 25: Zmęczenie (−5% celności, wolniejsza regeneracja energii).\nPoniżej 5: Wyczerpanie (−12% celności, −10 szybkości).";
        }

        float PerHour(int per100) => per100 / 100f * 3600f / Mathf.Max(1, db.config.secondsPerTurn);

        string DurationText(int turns)
        {
            int min = turns * db.config.secondsPerTurn / 60;
            if (min < 60) return Mathf.Max(1, min) + " min";
            if (min < 60 * 48) return Num(min / 60f, min < 600 ? 1 : 0) + " godz.";
            return (min / 1440) + " dni";
        }

        string TraitTip(TraitDef td, string kind, int stacks = 1)
        {
            var sb = new StringBuilder("<b>" + td.name + "</b>  " + UIStyle.Col("(" + kind + ")", UIStyle.dim));
            if (!string.IsNullOrEmpty(td.desc)) sb.Append("\n").Append(td.desc);
            if (td.mods.Count > 0)
            {
                var m = new Dictionary<string, float>();
                foreach (var kv in td.mods) m[kv.Key] = kv.Value * stacks;
                sb.Append("\n").Append(UIStyle.Col("Skutki: " + ModsText(m), UIStyle.gold));
            }
            return sb.ToString();
        }

        string FaithTip(GodDef god)
        {
            var c = game.state.pc;
            int f = (int)c.faith;
            var bl = db.Status(god.blessing);
            int dist = Mathf.Clamp((int)(72 - c.faith * 0.45f), 26, 74);
            var sb = new StringBuilder("<b>Wiara w " + db.GodGen(god.id) + ": " + f + "/100</b>\n");
            sb.Append("Siła więzi z patronem. Daje:\n");
            sb.Append("• Błogosławieństwo z modlitwy trwa dłużej: ").Append(DurationText(600 + f * 10)).Append(bl != null ? " (" + bl.name + ": " + StatusEffectText(bl) + ")" : "").Append("\n");
            sb.Append("• W Ostatniej Podróży światło boga jest bliżej: ok. ").Append(dist).Append(" pól (przy 0 wiary – 72, przy 100 – 27)\n");
            sb.Append("• Poniżej 20: dwa dodatkowe cienie Kainera na drodze duszy").Append(c.faith < 20 ? UIStyle.Col(" – dotyczy cię teraz!", UIStyle.bad) : "").Append("\n");
            sb.Append("• Moc modlitw kapłana: ").Append(Pct(game.stats.FaithPowerBonus)).Append(" (wiara 50 – bez zmian, 100 – +25%, 0 – −25%)\n");
            sb.Append("• Niektóre zadania i rozmowy z kapłanami wymagają silnej wiary\n");
            sb.Append(UIStyle.Col("Rośnie: modlitwa przy ołtarzu twojego boga raz dziennie (+" + Game.FaithPrayerGain + ", ofiara do +" + Game.FaithOfferingMax + ": +1 za każde 10 " + db.config.currencyShort + "), niszczenie ołtarzy Kainera (+5), zadania kultu.", UIStyle.dim)).Append("\n");
            int since = game.DaysSincePrayer;
            sb.Append(UIStyle.Col("Słabnie: powyżej 50 – gdy nie modlisz się dłużej niż " + Game.FaithDecayAfterDays + " dni (−1 dziennie, do 50)" + (since >= 0 ? "; ostatnia modlitwa: " + (since == 0 ? "dziś" : since == 1 ? "wczoraj" : since + " dni temu") : "") + ". Grzechy: zabicie mieszkańca −5, magia śmierci −10, zabicie świętego stworzenia Pansusa −20, modlitwa przy ołtarzu Kainera −10, ofiara krwi −20, Piętno −30.", UIStyle.dim));
            if (db.professions.TryGetValue(c.profession, out var pf) && pf.needsGod) sb.Append("\n").Append(UIStyle.Col(game.Var("mark_lost") > 0 ? game.Substitute("Wiara spadła do zera – {g:straciłeś|straciłaś} Znamię kapłańskie. Odzyskasz je pokutą w świątyni.") : "Przy wierze 0 kapłan traci Znamię kapłańskie (odzyska je pokutą w świątyni).", game.Var("mark_lost") > 0 ? UIStyle.bad : UIStyle.dim));
            if (game.KainerDebt > 0) sb.Append("\n").Append(UIStyle.Col("Kainer o tobie pamięta. W Ostatniej Podróży jego cienie są szybsze; pokuta w świątyni i rozbijanie jego ołtarzy pomagają zapomnieć.", UIStyle.bad));
            return sb.ToString();
        }

        string HeresyTip()
        {
            var c = game.state.pc;
            var sb = new StringBuilder("<b>Herezja (podejrzenie): " + (int)c.heresy + "/100</b>\n");
            sb.Append("Rośnie, gdy świadkowie widzą, jak czarujesz bez Znamienia kapłańskiego (+12 i +2 za każdego świadka; magia śmierci +40), gdy kapłan, strażnik lub inkwizytor wyczuje od ciebie Woń grobu (+" + Game.ScentHeresy + "), oraz za zakazane praktyki.\n");
            sb.Append("Maleje o 2 dziennie; wyświęcenie na kapłana zdejmuje 30.\n");
            sb.Append(Thr(c.heresy, 30, "od 30: ceny +20%, kapłani i strażnicy patrzą podejrzliwie")).Append("\n");
            sb.Append(Thr(c.heresy, 40, "od 40: na traktach szukają cię inkwizytorzy (+10% szans na zdarzenia)")).Append("\n");
            sb.Append(Thr(c.heresy, 50, "od 50: czarując przy świadkach – straż i kapłani atakują, list gończy w królestwie"));
            return sb.ToString();
        }

        static string Thr(float v, float t, string txt) => v >= t ? UIStyle.Col("● " + txt, UIStyle.bad) : UIStyle.Col("○ " + txt, UIStyle.dim);

        string KainerTip()
        {
            var c = game.state.pc;
            var td = db.traits.TryGetValue("kainer_mark", out var t0) ? t0 : null;
            return "<b>Piętno Kainera: " + c.kainerMarks + "/3</b>\nZnak, który zostawia Bóg Śmierci, gdy jego cień dopadnie twoją duszę w Ostatniej Podróży.\n" +
                   (td != null ? "Każde Piętno: " + ModsText(td.mods) + ".\n" : "") +
                   "Każde Piętno to też +2 cienie w kolejnej Ostatniej Podróży, a powrót kosztuje 20% złota zamiast 10%.\n" +
                   UIStyle.Col("Trzecie Piętno – koniec gry: dusza przepada na zawsze.", UIStyle.bad);
        }

        string DeathsTip()
        {
            return "<b>Zgony: " + game.state.deaths + "</b>\nIle razy twoje ciało padło. Po śmierci dusza wyrusza w Ostatnią Podróż: biegnij do światła swojego boga, unikając cieni Kainera.\n" +
                   "Udany powrót: budzisz się w świątyni, w której ostatnio się modliłeś, z połową zdrowia, osłabiony, a kapłani biorą 10% złota.\n" +
                   "Złapany przez cień: to samo, ale dostajesz Piętno Kainera i tracisz 20% złota." + (game.state.hardcore ? UIStyle.Col("\nTryb hardkorowy: pierwsza śmierć kończy grę.", UIStyle.bad) : "");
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
            // wartości, które same w sobie nie są „punktami” – opis zgodny z tym, jak działają w grze
            if (k == "skinning") return "+50% " + name;                                        // ×1,5 szansy na łup ze zwierzyny
            if (k == "craft_speed") return Pct(-v) + " " + name;                                 // 0,4 = praca o 40% krótsza
            if (k == "rune_luck") return Signed(v * 100, 0) + "% " + name;                      // punkty procentowe szansy
            if (k == "field_repair") return Pct(v) + " " + name + " (granica naprawy " + Signed(v * 75, 0) + "%)";
            bool frac = k.StartsWith("resist_") || k.StartsWith("spell") || k == "dmg" || k == "dmg_ranged" || k == "xp" || k == "trade" || k == "regen" || k == "energy_regen" || k == "energy_pct"
                        || k == "strain_resist" || k == "stun_resist" || k == "mind_resist" || k == "travel_speed" || k == "ambush_avoid" || k == "learn" || k == "alchemy_luck" || k == "wear";
            bool pctPts = k == "acc" || k == "evasion" || k == "crit" || k == "block";
            if (frac) return Pct(v) + " " + name;
            if (pctPts) return Signed(v, 0) + "% " + name;
            if (k == "carry") return Signed(v, 0) + " kg " + name;
            return Signed(v, 0) + " " + name;
        }
    }
}
