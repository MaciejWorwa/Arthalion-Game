// Arthalion RPG - panel postaci (C): atrybuty, statystyki walki w procentach, pancerz wg typu obrażeń,
// odporności, umiejętności, stan postaci, wiara, Piętno i reputacja – każdy wiersz z dymkiem objaśniającym.
using System;
using System.Collections.Generic;
using System.Linq;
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
        bool showAchievements;
        Vector2 achievementsScroll;
        GUIStyle characterHeader, achievementStatus;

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
            if (showAchievements) { DrawAchievements(); return; }
            var c = game.state.pc;
            var stt = game.stats;
            var r = PanelRect(Mathf.Min(1000, VW - 20), Mathf.Min(680, VH - 30));
            var race = db.races[c.race]; var prof = db.professions[c.profession];
            var achievementsButton = new Rect(r.xMax - 177, r.y + 10, 128, 28);
            if (characterHeader == null) characterHeader = new GUIStyle(UIStyle.header) { clipping = TextClipping.Clip };
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 201, 28), c.name + " – " + race.name + ", " + prof.name + ", poziom " + c.level, characterHeader);
            if (CloseButton(r)) return;
            if (GUI.Button(achievementsButton, "Osiągnięcia ›", UIStyle.buttonSmall))
            {
                showAchievements = true;
                achievementsScroll = Vector2.zero;
                return;
            }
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
                if (c.attrPoints > 0)
                {
                    var pr = new Rect(x + colW - 30, y, 26, 23);
                    bool atMax = baseV >= Game.AttrMaxBase;
                    GUI.enabled = !atMax;
                    if (GUI.Button(pr, "+", UIStyle.buttonSmall)) { if (game.RaiseAttribute(a)) attrSpent[a] = U.GetOr(attrSpent, a) + 1; }
                    GUI.enabled = true;
                    if (atMax && pr.Contains(Event.current.mousePosition)) tooltipText = "Maksimum z awansów (" + Game.AttrMaxBase + "). Wyżej podniosą go tylko przedmioty, runy i stany.";
                }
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
            StatLine(x, ref y, colW, "Unik", stt.Evasion + "%", EvasionTip());
            StatLine(x, ref y, colW, "Blok", stt.Block + "%",
                "<b>Blok</b>\nSzansa, że tarcza przyjmie cios w walce wręcz – zablokowany cios zadaje tylko 30% obrażeń. Strzały i zaklęcia nie są blokowane.\nDaje go tarcza i Postawa obronna (maks. 75%).", stt.Block > 0 ? (Color?)null : UIStyle.dim);
            StatLine(x, ref y, colW, "Trafienie krytyczne", stt.Crit + "%",
                "<b>Trafienie krytyczne</b>\nSzansa, że cios zada ×1,75 obrażeń (zaklęcia: połowa tej szansy, ×1,5).\nPodstawa 3% · Percepcja " + Signed((per - 5) * 1.5f) + "% · broń " + Signed(ws.crit, 0) + "% · inne " + Signed(stt.Mod("crit"), 0) + "%.");
            float wm = stt.RangedWeapon ? stt.RangedMult : stt.MeleeMult;
            StatLine(x, ref y, colW, "Obrażenia broni", Mathf.RoundToInt(ws.min * wm) + "–" + Mathf.RoundToInt(ws.max * wm) + " " + GameDB.DamageTypeName(ws.type), WeaponDamageTip(wm));
            float sp = stt.SpellPowerBase;
            StatLine(x, ref y, colW, "Moc zaklęć", Pct(sp - 1), "<b>Moc zaklęć</b>\nMnoży obrażenia i leczenie zaklęć (×" + Num(sp, 2) + ").\nSiła Woli " + Pct((stt.Attr("wola") - 5) * 0.07f) + " · Magia " + Pct(stt.Skill("magic") * Stats.MagicPowerPerPoint) + " · inne " + Pct(stt.Mod("spell")) + ".\nDodatkowo +25% dla żywiołu boga, którego pora trwa, i +15% dla powietrza przy pełni. Niektóre przedmioty wzmacniają tylko jeden żywioł.", ValCol(sp - 1));
            if (c.abilities.Exists(a => db.Ability(a)?.holy == true))
            {
                float pp = stt.PrayerPower;
                StatLine(x, ref y, colW, "Moc modlitw", Pct(pp - 1), "<b>Moc modlitw</b>\nMnoży leczenie i obrażenia modlitw kapłana (×" + Num(pp, 2) + "). Zależy głównie od wiary.\n" + UIStyle.Col("Wiara " + Pct(stt.FaithPowerBonus) + " (" + (int)c.faith + "/100)" + (Mathf.Abs(stt.Attr("wola") - 5) > 0 ? " · Siła Woli " + Pct((stt.Attr("wola") - 5) * Stats.PrayerWillPerPoint) : "") + (Mathf.Abs(stt.Mod("prayer")) > 0.001f ? " · Gorliwość " + Pct(stt.Mod("prayer")) : "") + ".", UIStyle.dim), ValCol(pp - 1));
            }
            StatLine(x, ref y, colW, "Szybkość", stt.Speed.ToString(), "<b>Szybkość</b>\n100 = zwykłe tempo. Przy 125 działasz o 25% częściej niż przeciwnik o szybkości 100; poniżej 100 wrogowie zdążą więcej.\nObniża ją przeciążenie, mróz, ciężkie Piętno; podnosi Wicher i pobudzenie.", stt.Speed == 100 ? (Color?)null : ValCol(stt.Speed - 100));
            // cechy i stany pod spodem
            y += 6;
            // same nazwy (chipy); opis i skutki mechaniczne w podpowiedzi
            var chips = new List<(string name, Color col, string tip, string status)>();
            foreach (var t in race.traits) if (db.traits.TryGetValue(t, out var td)) chips.Add((td.name, UIStyle.good, TraitTip(td, "cecha rasowa – działa zawsze"), null));
            var seenCond = new HashSet<string>();
            foreach (var t in stt.activeConditions)
                if (db.traits.TryGetValue(t, out var td) && seenCond.Add(t))
                {
                    int n = stt.activeConditions.FindAll(x0 => x0 == t).Count;
                    chips.Add((td.name + (n > 1 ? " ×" + n : ""), UIStyle.bad, TraitTip(td, "stan – mija, gdy ustąpi przyczyna", n), null));
                }
            foreach (var s in c.scars) if (db.traits.TryGetValue(s, out var td)) chips.Add((td.name, UIStyle.magic, TraitTip(td, "blizna – trwała przemiana ciała"), null));
            if (c.bonds != null) foreach (var b in c.bonds) if (db.traits.TryGetValue("bond_" + b, out var bd)) chips.Add((bd.name, UIStyle.good, TraitTip(bd, "więź z żywiołem – na zawsze, po wypiciu esencji"), null));
            foreach (var s in game.player.statuses)
            {
                var sd = db.Status(s.id);
                if (sd == null) continue;
                string left = s.turns < 9999 ? "pozostało ok. " + DurationText(s.turns) : "do odwołania";
                chips.Add((sd.name, sd.good ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.62f, 0.4f), "<b>" + sd.name + "</b>  " + UIStyle.Col("(efekt – " + left + ")", UIStyle.dim) + "\n" + sd.desc + "\n" + UIStyle.Col(StatusEffectText(sd, s.power, s.strength), sd.good ? UIStyle.good : UIStyle.bad)
                    + (game.CodexIdFor(s.id) != null ? "\n" + UIStyle.Col(CodexClickHint, UIStyle.dim) : ""), s.id));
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
                    if (ch.status != null) CodexClick(cr, ch.status);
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
            float hpH = PerHour(stt.HpRegenPer100Turns), enH = PerHour(stt.EnergyRegenPer100Turns);
            StatLine(x3, ref y3, colW, "Zdrowie", c.hp + " / " + stt.MaxHp, "<b>Zdrowie</b>\nGdy spadnie do zera – Ostatnia Podróż.\nMaksimum: 20 + 5 za punkt Kondycji + 5 za każdy awans + premie. Premie procentowe mnożą wynik.\nRegeneracja: ok. " + Num(hpH, 0) + " na godzinę.");
            StatLine(x3, ref y3, colW, "Regeneracja zdrowia", "+" + Num(hpH, 0) + " / godz.", "<b>Regeneracja zdrowia</b>\nOk. " + Num(hpH, 1) + " PZ na godzinę gry (" + Num(stt.HpRegenPer100Turns) + " na 100 tur).\nW walce tempo spada do 25%. Głód je zmniejsza o połowę. Sen przyspiesza leczenie. Przy wygłodzeniu zdrowie się nie odnawia.", stt.HpRegenPer100Turns <= 1 ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Energia", c.energy + " / " + stt.MaxEnergy, "<b>Energia</b>\nZużywają ją zdolności i zaklęcia.\nMaksimum: 15 + 3 za punkt Siły Woli + Kondycja + 2 za poziom.\nOdnowa: ok. " + Num(enH, 0) + " na godzinę.");
            StatLine(x3, ref y3, colW, "Regeneracja energii", "+" + Num(enH, 0) + " / godz.", "<b>Regeneracja energii</b>\nOk. " + Num(enH, 1) + " energii na godzinę gry (" + Num(stt.EnergyRegenPer100Turns, 2) + " na 100 tur), także w walce.\nGłód i zmęczenie zmniejszają tempo o połowę każde. Wyczerpanie je zatrzymuje.");
            StatLine(x3, ref y3, colW, "Sytość", NeedValue(c.food) + " / 100", FoodTip(), Stats.HungerCondition(c.food) != null ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Wypoczęcie", NeedValue(100 - c.fatigue) + " / 100", FatigueTip(), Stats.FatigueCondition(c.fatigue) != null ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Doświadczenie", c.xp + " / " + game.XpForLevel(c.level), "<b>Doświadczenie</b>\nZa pokonanych wrogów, zadania i odkrycia. Każdy awans daje punkt atrybutu (atrybut do " + Game.AttrMaxBase + ") i punkt talentu – dopóki są talenty do wybrania.\nZabite istoty: " + c.kills + ".");
            StatLine(x3, ref y3, colW, "Udźwig", stt.CarryWeight().ToString("0") + " / " + stt.CarryCapacity().ToString("0") + " kg", "<b>Udźwig</b>\n30 kg + 4 kg za punkt Siły + premie. Założony ekwipunek waży połowę.\nPo przekroczeniu: Przeciążenie (−35 szybkości, −10% uniku). Najwięcej uniesiesz " + game.CarryLimit.ToString("0") + " kg (125%) – ponad to nic nie podniesiesz i nie ruszysz się z miejsca.", stt.CarryWeight() > stt.CarryCapacity() ? UIStyle.bad : (Color?)null);
            StatLine(x3, ref y3, colW, "Pole widzenia", stt.Sight(1, false) + " pól", "<b>Pole widzenia</b> za dnia: 8 + połowa Percepcji powyżej 5 + premie. Nocą i w podziemiach widzisz tylko tyle, ile oświetla pochodnia lub latarnia" + (stt.Mod("darkvision") > 0 ? ", a twoje widzenie w ciemności dodaje " + Num(stt.Mod("darkvision"), 0) + " pola" : "") + ".");
            StatLine(x3, ref y3, colW, "Zakupy u kupców", Game.BuyPriceChangeText(stt.PriceFactor()),
                "<b>Zakupy u kupców</b>\nPorównanie z ceną bazową. Przed uwzględnieniem rasy każdy punkt Ogłady powyżej 5 obniża modyfikator ceny zakupu o 3 pkt proc., a każdy punkt Handlu o 0,3 pkt proc. Obie cechy poprawiają też stawki skupu. Ostateczna cena zakupu zależy również od kupca, reputacji i pory roku.");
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
            if (game.ShowStrain) Section(x3, ref y3, colW, "Piętno żywiołów");
            if (game.ShowStrain) for (int i = 0; i < GameDB.Elements.Length; i++)
            {
                string el = GameDB.Elements[i];
                float v = U.GetOr(c.strain, el);
                var br = new Rect(x3, y3, colW, 20);
                GUI.Label(new Rect(x3 + 2, y3, 90, 20), GameDB.ElementNames[i], UIStyle.labelSmall);
                UIStyle.Bar(new Rect(x3 + 90, y3 + 4, colW - 92, 12), v / 100f, SpriteLib.Hex(Game.ElementColor(el)), ((int)v) + "/100");
                if (br.Contains(Event.current.mousePosition)) tooltipText = StrainTip(i);
                y3 += 20;
            }
            y3 += 6;
            Section(x3, ref y3, colW, "Reputacja");
            string[] ks = { "ligort", "galithia", "antryian", "mardania" };
            for (int i = 0; i < ks.Length; i++)
            {
                int rep = U.GetOr(game.state.reputation, ks[i]);
                // list gończy jako krótki znacznik – szczegóły (punkty, nagroda, wygaśnięcie) w dymku; pełny napis nachodził na sąsiednią kolumnę
                string wanted = game.CrimeTier(ks[i]) > 0 ? UIStyle.Col(" (list)", UIStyle.bad) : "";
                var kr = new Rect(x3 + (i % 2) * (colW / 2), y3 + (i / 2) * 20, colW / 2 - 6, 20);
                if (kr.Contains(Event.current.mousePosition)) { GUI.color = new Color(1f, 0.85f, 0.45f, 0.12f); GUI.DrawTexture(kr, SpriteLib.White); GUI.color = Color.white; tooltipText = RepTip(ks[i]); }
                GUI.Label(kr, game.KingdomName(ks[i]) + ": " + UIStyle.Col(rep.ToString(), rep >= 0 ? UIStyle.good : UIStyle.bad) + wanted, UIStyle.labelSmall);
            }
            y3 += 44;
            GUI.Label(new Rect(x3, y3, colW, 20), "Ojczyzna: " + db.homelands[c.homeland].name, UIStyle.labelSmall);
        }

        void DrawAchievements()
        {
            var r = PanelRect(Mathf.Min(700, VW - 20), Mathf.Min(620, VH - 30));
            GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 201, 28), "Osiągnięcia", UIStyle.header);
            if (CloseButton(r)) return;
            if (GUI.Button(new Rect(r.xMax - 177, r.y + 10, 128, 28), "‹ Postać", UIStyle.buttonSmall))
            {
                showAchievements = false;
                return;
            }

            var achievements = game.Achievements().ToArray();
            int unlocked = achievements.Count(a => a.unlocked);
            GUI.Label(new Rect(r.x + 16, r.y + 43, r.width - 32, 20),
                "Odblokowane osiągnięcia " + unlocked + " / " + achievements.Length, UIStyle.labelSmall);

            const float rowHeight = 65;
            var area = new Rect(r.x + 16, r.y + 69, r.width - 32, r.height - 85);
            float rowWidth = area.width - 18;
            achievementsScroll = GUI.BeginScrollView(area, achievementsScroll,
                new Rect(0, 0, rowWidth, achievements.Length * rowHeight));
            if (achievementStatus == null) achievementStatus = UIStyle.labelSmall.Clone(TextAnchor.MiddleRight);
            for (int i = 0; i < achievements.Length; i++)
            {
                var a = achievements[i];
                float y = i * rowHeight;
                GUI.Box(new Rect(0, y, rowWidth, rowHeight - 5), "", UIStyle.slot);
                GUI.Label(new Rect(10, y + 3, rowWidth - 185, 22), a.name, UIStyle.labelBold);
                string status = (a.unlocked ? "✓ Odblokowane · " : "") + a.current + " / " + a.target;
                GUI.Label(new Rect(rowWidth - 177, y + 3, 167, 22), UIStyle.Col(status, a.unlocked ? UIStyle.good : UIStyle.dim), achievementStatus);
                GUI.Label(new Rect(10, y + 24, rowWidth - 20, 21), a.description, UIStyle.labelSmall);
                UIStyle.Bar(new Rect(10, y + 46, rowWidth - 20, 7), a.target > 0 ? (float)a.current / a.target : 0,
                    a.unlocked ? UIStyle.good : UIStyle.gold);
            }
            GUI.EndScrollView();
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        /// <summary>Składnik wartości w rozbiciu („Zręczność +6%”) – tylko gdy coś zmienia.</summary>
        static void Part(List<string> parts, string name, float v, int dec = 0)
        {
            if (Mathf.Abs(v) >= (dec == 0 ? 0.5f : 0.05f)) parts.Add(name + " " + Signed(v, dec) + "%");
        }

        string AccTip(bool ranged)
        {
            var stt = game.stats; var ws = stt.WeaponStats;
            var parts = new List<string> { "podstawa 68%" };
            Part(parts, "Zręczność", (stt.Attr("zrecznosc") - 5) * 3);
            Part(parts, ranged ? "Strzelectwo" : "Walka wręcz", stt.Skill(ranged ? "ranged" : "melee") * 0.25f, 1);
            Part(parts, "broń", ws.acc);
            Part(parts, "cechy, sprzęt i stany", stt.Mod("acc"));
            if (ranged) Part(parts, "premia dystansowa", stt.Mod("acc_ranged"));
            var sb = new StringBuilder();
            sb.Append("<b>Celność ").Append(ranged ? "dystansowa " : "w zwarciu ").Append(stt.Accuracy(ranged)).Append("%</b>\nSzansa trafienia = celność − unik celu.");
            if (ranged && stt.RangedWeapon) sb.Append("\nCel dalej niż 4 pola: −3% za każde pole. Wróg tuż obok: −").Append(Game.CloseShotPenaltyFor(stt.Weapon)).Append("%.");
            sb.Append("\n").Append(UIStyle.Col(Cap(string.Join(" · ", parts)) + ".", UIStyle.dim));
            if (ranged && !stt.RangedWeapon) sb.Append("\n").Append(UIStyle.Col("Nie masz broni dystansowej.", UIStyle.dim));
            return sb.ToString();
        }

        /// <summary>Tooltip wiersza „Obrażenia broni”: obrażenia bazowe, wszystkie modyfikatory działające na aktualnie trzymaną broń
        /// (Siła tylko tam, gdzie ma znaczenie), suma, a dalej dodatkowe obrażenia i efekty run oraz przebicie pancerza.</summary>
        string WeaponDamageTip(float wm)
        {
            var stt = game.stats; var ws = stt.WeaponStats; var wpn = stt.Weapon;
            bool ranged = stt.RangedWeapon, mech = Stats.MechanicalRanged(ws.cls);
            game.state.pc.equip.TryGetValue("weapon", out var stack);
            float strPts = stt.Attr("sila") - 5;
            // wkład samej broni: jakość, ulepszenie, stan i premie przedmiotu (reszta z Mod("dmg") to stany, talenty i błogosławieństwa)
            float own = 0f;
            if (wpn != null && stack != null) own = 0.06f * stack.q + 0.07f * stack.up + Gear.WeaponPenalty(Gear.Cond(db, stack)) + U.GetOr(wpn.mods, "dmg") + (ranged ? U.GetOr(wpn.mods, "dmg_ranged") : 0f);
            float other = stt.Mod("dmg") + (ranged ? stt.Mod("dmg_ranged") : wpn != null ? stt.Mod("dmg_melee") : 0f) - own;
            var lines = new List<string>();
            if (ranged)
            {
                if (!mech) lines.Add("Siła (naciąg cięciwy) " + Pct(strPts * Stats.RangedStrengthPerPoint));
                lines.Add("Strzelectwo " + Pct(stt.Skill("ranged") * 0.003f));
            }
            else
            {
                lines.Add("Siła " + Pct(strPts * 0.06f));
                lines.Add("Walka wręcz " + Pct(stt.Skill("melee") * 0.003f));
            }
            if (Mathf.Abs(own) > 0.0005f) lines.Add("ta broń (jakość, ulepszenie, stan) " + Pct(own));
            if (Mathf.Abs(other) > 0.0005f) lines.Add("błogosławieństwa, stany, talenty i sprzęt " + Pct(other));
            var sb = new StringBuilder();
            string wname = wpn != null ? wpn.name : "Pięści";
            sb.Append("<b>").Append(wname).Append("</b>\nObrażenia bazowe: ").Append(ws.min).Append("–").Append(ws.max).Append(" ").Append(GameDB.DamageTypeName(ws.type)).Append(".");
            sb.Append("\n<b>Modyfikatory tej broni</b> (łącznie ×").Append(Num(wm, 2)).Append("):");
            foreach (var l in lines) sb.Append("\n · ").Append(Cap(l));
            if (mech) sb.Append("\n").Append(UIStyle.Col("Kusze i broń palna strzelają mechanizmem – Siła ani Zręczność nie zmieniają ich obrażeń.", UIStyle.dim));
            else if (ranged) sb.Append("\n").Append(UIStyle.Col("Zręczność nie zwiększa obrażeń – daje celność i unik.", UIStyle.dim));
            else sb.Append("\n").Append(UIStyle.Col("Łuki i broń rzucana (np. noże) rosną z Siłą słabiej: +5% za punkt zamiast +6%.", UIStyle.dim));
            sb.Append("\nPo modyfikatorach: <b>").Append(Mathf.RoundToInt(ws.min * wm)).Append("–").Append(Mathf.RoundToInt(ws.max * wm)).Append(" ").Append(GameDB.DamageTypeName(ws.type)).Append("</b> przed pancerzem i odpornościami celu.");
            // dodatkowe typy obrażeń i efekty z run – liczone osobno, bez powyższych modyfikatorów
            if (stack?.runes != null)
            {
                var extra = new List<string>();
                foreach (var rid in stack.runes)
                {
                    var rd = db.Item(rid);
                    if (rd?.rune == null || (rd.rune.dmg == null && rd.rune.onHit.Count == 0 && rd.rune.lifesteal <= 0)) continue;
                    extra.Add("◆ " + rd.name + ": " + RuneEffect(rd.rune));
                }
                if (extra.Count > 0)
                {
                    sb.Append("\n<b>Dodatkowe obrażenia i efekty run</b> (zadawane przy każdym trafieniu, osobno od obrażeń broni i bez jej modyfikatorów):");
                    foreach (var l in extra) sb.Append("\n").Append(l);
                }
            }
            float pen = ws.armorPen + stt.runePen;
            if (pen > 0) sb.Append("\nIgnoruje ").Append(Mathf.RoundToInt(pen * 100)).Append("% pancerza celu").Append(stt.runePen > 0.0005f ? " (broń " + Mathf.RoundToInt(ws.armorPen * 100) + "%, runy " + Num(stt.runePen * 100, 0) + "%)" : "").Append(".");
            if (wpn != null && wpn.tags.Contains("silvered")) sb.Append("\nNieumarli otrzymują o 25% więcej obrażeń w walce wręcz.");
            if (DamageTypeHint(ws.type) != null) sb.Append("\n").Append(UIStyle.Col(DamageTypeHint(ws.type), UIStyle.dim));
            return sb.ToString();
        }

        string EvasionTip()
        {
            var stt = game.stats;
            var parts = new List<string> { "podstawa 5%" };
            Part(parts, "Zręczność", (stt.Attr("zrecznosc") - 5) * 2);
            Part(parts, "Skradanie", stt.Skill("stealth") * 0.05f, 1);
            Part(parts, "sprzęt, cechy i stany", stt.Mod("evasion"));
            return "<b>Unik " + stt.Evasion + "%</b>\nOdejmowany od celności atakującego – o tyle rzadziej cię trafia.\n" + UIStyle.Col(Cap(string.Join(" · ", parts)) + ".", UIStyle.dim);
        }

        string ArmorTip(string t)
        {
            var stt = game.stats; var c = game.state.pc;
            var sb = new StringBuilder();
            sb.Append("<b>Pancerz – obrażenia ").Append(PhysName(t).ToLower()).Append("</b>\nKażde trafienie tego typu jest zmniejszane o ").Append(Num(stt.ArmorReduction(t))).Append(" (punkty pancerza × skuteczność materiału wobec tego typu), ale nigdy o więcej niż " + Mathf.RoundToInt(Stats.ArmorMaxAbsorb * 100) + "% ciosu – ćwierć obrażeń zawsze przechodzi. Broń przebijająca ignoruje część pancerza.\n");
            bool any = false;
            foreach (var slot in Game.EquipSlots)
            {
                if (!c.equip.TryGetValue(slot, out var st) || st == null) continue;
                var d = db.Item(st.id);
                if (d?.armor == null || d.armor.armor <= 0) continue;
                float f = Stats.ArmorFactor(d.armor, t);
                // faktyczne punkty egzemplarza: baza + jakość (★) + ulepszenie, przy uszkodzeniu osłabione (jak w Stats.Recalc)
                float pts = (d.armor.armor + st.q + st.up) * Gear.ArmorEff(Gear.Cond(db, st));
                sb.Append("• ").Append(d.name).Append(": ").Append(Num(pts)).Append(" pkt × ").Append(Mathf.RoundToInt(f * 100)).Append("%\n");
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
            sb.Append("\n").Append(UIStyle.Col("Źródła: cechy rasowe, błogosławieństwa, maści, zaklęcia ochronne i niektóre przedmioty.", UIStyle.dim));
            return sb.ToString();
        }

        string CondLine(string traitId) => db.traits.TryGetValue(traitId, out var td) ? td.name + (td.mods.Count > 0 ? " · " + TraitModsText(td) : "") : traitId;
        string TraitName(string traitId) => db.traits.TryGetValue(traitId, out var td) ? td.name : traitId;

        static string NeedValue(float value) => value > 0 && value < 1 ? "poniżej 1" : ((int)value).ToString();

        // paski stanu: to, co działa teraz; przy pełnym pasku – krótkie objaśnienie i próg, od którego zaczyna szkodzić
        string FoodTip()
        {
            var c = game.state.pc;
            string cond = Stats.HungerCondition(c.food);
            return "<b>Sytość " + NeedValue(c.food) + "/100</b>\n" + (cond != null
                ? UIStyle.Col(CondLine(cond), UIStyle.bad) + (c.food <= 0 ? "\nNa jawie co turę masz " + Game.StarvationDamagePercent + "% szans stracić 1 PZ." : "\nPrzy 0 zacznie ubywać zdrowia.")
                : "Poniżej " + Stats.LowNeed + " – głód. Przy 0 – wygłodzenie.");
        }

        string FatigueTip()
        {
            var c = game.state.pc;
            string cond = Stats.FatigueCondition(c.fatigue);
            return "<b>Wypoczęcie " + NeedValue(100 - c.fatigue) + "/100</b>\n" + (cond != null
                ? UIStyle.Col(CondLine(cond), UIStyle.bad) + "\nPrześpij się (R)."
                : "Poniżej " + Stats.LowNeed + " – zmęczenie. Przy 0 – wyczerpanie.");
        }

        /// <summary>Piętno żywiołu: bieżący skutek i najbliższy próg (przy 70+ – ostrzeżenie przed trwałą blizną).</summary>
        string StrainTip(int i)
        {
            var c = game.state.pc;
            string el = GameDB.Elements[i];
            float v = U.GetOr(c.strain, el), mult = game.stats.StrainMult(el);
            var sb = new StringBuilder("<b>Piętno: " + GameDB.ElementNames[i] + " " + (int)v + "/100</b>\n");
            sb.Append("Rośnie z zaklęciami tego żywiołu").Append(Mathf.Abs(mult - 1) > 0.01f ? " (u ciebie ×" + Num(mult, 2) + ")" : "").Append(", słabnie z czasem, we śnie i po modlitwie.");
            if (game.stats.WildMage) sb.Append("\n").Append(UIStyle.Col("Suma Piętna " + (int)game.stats.StrainSum + "/" + (int)Stats.StrainChaosSum + " – od " + (int)Stats.StrainChaosSum + " Rozchwianie: zaklęcia +25% energii i Piętna.", game.stats.StrainChaos ? UIStyle.bad : UIStyle.dim));
            if (v >= 70) sb.Append("\n").Append(UIStyle.Col(CondLine("strain_" + el + "_2"), UIStyle.bad));
            else if (v >= 40) sb.Append("\n").Append(UIStyle.Col(CondLine("strain_" + el + "_1"), UIStyle.bad));
            if (v < 40) sb.Append("\n").Append(UIStyle.Col("Od 40: " + CondLine("strain_" + el + "_1"), UIStyle.dim));
            else if (v < 70) sb.Append("\n").Append(UIStyle.Col("Od 70: " + CondLine("strain_" + el + "_2"), UIStyle.dim));
            string scar = "scar_" + el;
            string consequence = c.scars.Contains(scar) ? $"tracisz {Game.StrainOverflowDamage} PZ" : "otrzymujesz trwałą bliznę („" + TraitName(scar) + "”)";
            sb.Append("\n").Append(UIStyle.Col($"Przy {Game.StrainOverflowThreshold} {consequence}.", v >= 70 ? UIStyle.bad : UIStyle.dim));
            return sb.ToString();
        }

        /// <summary>Wpływ reputacji w królestwie na ceny zakupu obecnie i po osiągnięciu kolejnego progu.</summary>
        string RepTip(string k)
        {
            int rep = U.GetOr(game.state.reputation, k);
            float f = Game.RepPriceFactor(rep);
            var sb = new StringBuilder("<b>Reputacja: " + game.KingdomName(k) + " " + Num(rep, 0) + "</b>\n");
            sb.Append("Wpływ reputacji na ceny zakupu w tym królestwie – ").Append(Game.BuyPriceChangeText(f)).Append(".");
            if (rep < 40)
            {
                int next = rep >= 20 ? 40 : rep > -5 ? 20 : rep > -20 ? -4 : -19;
                sb.Append("\n").Append(UIStyle.Col("Od " + Num(next, 0) + " pkt reputacji – " + Game.BuyPriceChangeText(Game.RepPriceFactor(next)) + ".", UIStyle.dim));
            }
            sb.Append("\n").Append(UIStyle.Col("Rośnie za kontrakty i zadania, spada za przestępstwa.", UIStyle.dim));
            string wantedInfo = game.WantedInfoText(k);
            if (wantedInfo != null) sb.Append("\n").Append(UIStyle.Col(wantedInfo + " Straż w osadach tego królestwa cię rozpozna" + (game.CrimeTier(k) >= 3 ? " i zaatakuje." : "."), UIStyle.bad));
            return sb.ToString();
        }

        float PerHour(float per100) => per100 / 100f * 3600f / Mathf.Max(1, db.config.secondsPerTurn);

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
                string effects = TraitModsText(td);
                if (stacks > 1)
                {
                    var m = new Dictionary<string, float>();
                    foreach (var kv in td.mods) m[kv.Key] = kv.Value * stacks;
                    effects = ModsText(m);
                }
                sb.Append("\n").Append(UIStyle.Col("Skutki: " + effects, UIStyle.gold));
            }
            return sb.ToString();
        }

        /// <summary>Wiara: kiedy ostatnia modlitwa, czy słabnie, co teraz daje (łaska, moc modlitw) i ostrzeżenia tylko wtedy, gdy dotyczą postaci.</summary>
        string FaithTip(GodDef god)
        {
            var c = game.state.pc;
            int f = (int)c.faith;
            var bl = db.Status(god.blessing);
            var sb = new StringBuilder("<b>Wiara w " + db.GodGen(god.id) + " " + f + "/100</b>");
            int since = game.DaysSincePrayer;
            sb.Append("\n").Append(since < 0 ? game.Substitute("Jeszcze nie {g:modliłeś|modliłaś} się przy ołtarzu " + db.GodGen(god.id) + ".")
                : "Ostatnia modlitwa przy ołtarzu: " + (since == 0 ? "dziś" : since == 1 ? "wczoraj" : since + " dni temu"));
            if (game.FaithDecaying) sb.Append("\n").Append(UIStyle.Col("Wiara słabnie o 1 pkt dziennie – pomódl się przy ołtarzu.", UIStyle.bad));
            if (bl != null) sb.Append("\n").Append(bl.name).Append(" po modlitwie: ok. ").Append(DurationText(600 + f * 10));
            if (c.abilities.Exists(a => db.Ability(a)?.holy == true)) sb.Append("\nPremia z wiary do mocy modlitw: ").Append(Pct(game.stats.FaithPowerBonus));
            if (c.faith < 20) sb.Append("\n").Append(UIStyle.Col("Wiara poniżej 20: w Ostatniej Podróży czekają dwa dodatkowe cienie Kainera.", UIStyle.bad));
            if (db.professions.TryGetValue(c.profession, out var pf) && pf.needsGod)
            {
                if (game.Var("mark_lost") > 0) sb.Append("\n").Append(UIStyle.Col(game.Substitute("{g:Straciłeś|Straciłaś} Znamię kapłańskie – odzyskasz je pokutą w świątyni."), UIStyle.bad));
                else if (c.faith <= 20) sb.Append("\n").Append(UIStyle.Col("Przy wierze 0 stracisz Znamię kapłańskie.", UIStyle.bad));
            }
            if (game.KainerDebt > 0) sb.Append("\n").Append(UIStyle.Col("Dług wobec Kainera " + game.KainerDebt + ": jego cienie są szybsze. Zmniejsza go pokuta i rozbijanie jego ołtarzy.", UIStyle.bad));
            if (!game.FaithDecaying) sb.Append("\n").Append(UIStyle.Col("Rośnie, gdy modlisz się przy ołtarzu " + db.GodGen(god.id) + " (raz dziennie).", UIStyle.dim));
            return sb.ToString();
        }

        /// <summary>Herezja: skutki, które działają teraz, i najwyżej jeden następny próg.</summary>
        string HeresyTip()
        {
            var c = game.state.pc;
            float h = c.heresy;
            var sb = new StringBuilder("<b>Herezja " + (int)h + "/100</b>\nPodejrzenie, które rośnie, gdy ktoś widzi, jak czarujesz bez Znamienia kapłańskiego. Maleje o 2 dziennie.");
            if (h >= 30) sb.Append("\n").Append(UIStyle.Col("Zakupy droższe o 20%, kapłani i strażnicy patrzą podejrzliwie.", UIStyle.bad));
            if (h >= 40) sb.Append("\n").Append(UIStyle.Col("Na traktach mogą cię spotkać inkwizytorzy.", UIStyle.bad));
            if (h >= Game.HeresyAccuseAt) sb.Append("\n").Append(UIStyle.Col("Czarowanie przy świadkach skończy się oskarżeniem: straż i kapłani zaatakują.", UIStyle.bad));
            string next = h < 30 ? "Od 30: zakupy droższe o 20%." : h < 40 ? "Od 40: inkwizytorzy mogą cię spotkać na traktach." : h < Game.HeresyAccuseAt ? "Od 50: czarowanie przy świadkach skończy się oskarżeniem." : null;
            if (next != null) sb.Append("\n").Append(UIStyle.Col(next, UIStyle.dim));
            if (game.player.Has("grave_scent")) sb.Append("\n").Append(UIStyle.Col("Woń grobu: kapłan, strażnik albo inkwizytor, który cię zobaczy, podniesie herezję o " + Game.ScentHeresy + ".", UIStyle.bad));
            return sb.ToString();
        }

        string KainerTip()
        {
            var c = game.state.pc;
            var td = db.traits.TryGetValue("kainer_mark", out var t0) ? t0 : null;
            return "<b>Piętno Kainera: " + c.kainerMarks + "/3</b>\nZnak, który zostawia Bóg Śmierci, gdy jego cień dopadnie twoją duszę w Ostatniej Podróży.\n" +
                   (td != null ? "Każde Piętno: " + ModsText(td.mods) + ".\n" : "") +
                   "Każde Piętno to też +2 cienie w kolejnej Ostatniej Podróży, a powrót kosztuje 20% złota zamiast 10%.\n" +
                   UIStyle.Col("Trzecie Piętno – koniec gry: dusza przepada na zawsze.", UIStyle.bad);
        }

        /// <summary>Zgony i Ostatnia Podróż – z tym, jak daleko jest teraz światło boga i ile cieni czeka.</summary>
        string DeathsTip()
        {
            var c = game.state.pc;
            var god = db.God(c.god);
            var sb = new StringBuilder("<b>Zgony: " + game.state.deaths + "</b>\nPo śmierci dusza biegnie przez Wymiar Umarłych do światła " + (god != null ? db.GodGen(god.id) : "nieznanego boga") + ", uciekając przed cieniami Kainera.");
            if (game.state.hardcore) sb.Append("\n").Append(UIStyle.Col("Tryb hardkorowy: pierwsza śmierć kończy grę.", UIStyle.bad));
            else
            {
                sb.Append("\nŚwiatło: ok. ").Append(MapGenerator.SoulLightDistance(c.faith, c.god)).Append(" pól od startu").Append(god == null ? " (bez patrona – tylko słaby blask)" : "");
                sb.Append("\nCienie Kainera: ").Append(MapGenerator.KainerShadeCount(c.faith, c.kainerMarks, c.god))
                  .Append(game.KainerDebt > 0 ? ", szybsze o " + Mathf.RoundToInt(game.KainerDebt * Game.KainerDebtShadeSpeed * 100) + "%" : "")
                  .Append(c.kainerGifts.Contains("shadow") ? ", stoją przez pierwsze " + Tury(Game.KainerShadowGiftTurns) : "");
                sb.Append("\n").Append(UIStyle.Col("Po powrocie budzisz się w świątyni z połową zdrowia, a kapłani biorą 10% złota. Złapany przez cień – 20% i Piętno Kainera.", UIStyle.dim));
            }
            return sb.ToString();
        }

        /// <summary>Modyfikatory jako czytelny tekst, np. „+3% uniku, −8 kg udźwigu”.</summary>
        public static string ModsText(Dictionary<string, float> mods)
        {
            var parts = new List<string>();
            foreach (var kv in mods) parts.Add(ModValue(kv.Key, kv.Value));
            return string.Join(", ", parts);
        }

        static string TraitModsText(TraitDef trait)
        {
            if (trait.id != "exhausted") return ModsText(trait.mods);
            return ModValue("energy_regen_pct", U.GetOr(trait.mods, "energy_regen_pct")) + ", " + ModValue("speed_pct", U.GetOr(trait.mods, "speed_pct")) + ", −1 do wszystkich atrybutów";
        }

        public static string ModValue(string k, float v)
        {
            if (k == "trade")
            {
                if (v == 0f) return "Warunki handlu bez zmian";
                string amount = Num(Math.Abs(v) * 100f);
                return v > 0f ? "Kupujesz taniej (premia handlowa " + amount + "%)"
                    : "Kupujesz drożej (kara handlowa " + amount + "%)";
            }
            string name = ModName(k);
            // wartości, które same w sobie nie są „punktami” – opis zgodny z tym, jak działają w grze
            if (k == "skinning") return "+50% " + name;                                        // ×1,5 szansy na łup ze zwierzyny
            if (k == "craft_speed") return Pct(-v) + " " + name;                                 // 0,4 = praca o 40% krótsza
            if (k == "rune_luck") return Signed(v * 100, 0) + "% " + name;                      // punkty procentowe szansy
            if (k.StartsWith("strain_bond_")) return "Piętno (" + GameDB.ElementName(k.Substring(12)) + ") narasta o " + Mathf.RoundToInt(v * 100) + "% wolniej";
            if (k == "witness_range") return "Świadkowie dostrzegą twój czar tylko z " + Math.Max(2, 9 + (int)v) + " pól (zamiast 9)";
            if (k == "field_repair") return Pct(v) + " " + name + " (granica naprawy " + Signed(v * 75, 0) + "%)";
            if (k == "persuade" || k == "pickpocket" || k == "tame") return Signed(v * 100, 0) + "% " + name;   // punkty procentowe szansy
            if (k == "bond_gain") return Pct(v) + " " + name;
            if (k == "lockpick_break") return Pct(v) + " " + name;
            if (k == "relentless") return Pct(v) + " " + name + " i odporność na strach";
            if (k == "counter") return "po bloku w zwarciu odpowiadasz sąsiedniemu napastnikowi ciosem bez zużywania akcji.";
            if (k == "rune_boost") return Signed(v * 100, 0) + "% mocy run na sprzęcie";
            if (k == "blade_dance") return "po uniku przed ciosem, strzałem lub pociskiem czaru masz "
                + Tury(Game.BladeDanceTurns) + " na atak sztyletem. Pierwszy taki atak trafia na pewno i ma +"
                + Game.BladeDanceCrit + " pkt proc. do szansy na trafienie krytyczne.";
            if (k == "fine_discount") return "Grzywny i łapówki niższe o " + Num(U.Clamp(v, 0f, 0.9f) * 100f) + "%";
            if (k == "dot_short") return Pct(-v) + " " + name;                                 // 0,3 = o 30% krócej
            if (k == "hunger_saving") return Pct(-v) + " tempo utraty sytości";
            bool frac = k.StartsWith("resist_") || k.StartsWith("spell") || k == "dmg" || k == "dmg_ranged" || k == "dmg_melee" || k == "dmg_ranged_distant" || k == "dmg_element_switch"
                        || k == "xp" || k == "regen" || k == "energy_regen" || k.EndsWith("_pct") || k == "prayer" || k == "extra_harvest" || k == "strain_resist" || k == "stun_resist" || k == "mind_resist" || k == "travel_speed" || k == "ambush_avoid" || k == "learn" || k == "alchemy_luck" || k == "wear" || k == "rep_gain" || k == "dressing_heal" || k == "brew_power" || k == "dmg_unholy" || k == "cast_cost";
            bool pctPts = k == "acc" || k == "acc_ranged" || k == "evasion" || k == "crit" || k == "block";
            if (frac) return Pct(v) + " " + name;
            if (pctPts) return Signed(v, 0) + "% " + name;
            if (k == "carry") return Signed(v, 0) + " kg " + name;
            return Signed(v, Mathf.Abs(v - Mathf.Round(v)) > 0.01f ? 1 : 0) + " " + name;   // pancerz z Runy Tarczy po Nasyceniu magią: +1,5
        }
    }
}
