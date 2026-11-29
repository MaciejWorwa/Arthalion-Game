// Arthalion RPG - okno przyłapania na kradzieży (grzywna / areszt / wykręcenie się / walka) i stan aresztu.
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        void ArrestChoice(int i)
        {
            var ar = game.arrest;
            if (ar == null) { panel = Panel.None; return; }
            if (ar.tier >= 2)
            {
                // stopień 2 (zabójstwo): poddaj się / błagaj o łaskę / walcz – bez grzywny i odsiadki do wyboru
                switch (i)
                {
                    case 0: game.ArrestSurrender(); break;
                    case 1: if (!ar.talkTried) game.ArrestTalk(); break;
                    case 2: game.ArrestFight(); break;
                    default: return;
                }
                if (game.arrest == null && panel == Panel.Arrest) panel = Panel.None;
                AfterPlayerAction();
                return;
            }
            switch (i)
            {
                case 0: game.ArrestPay(); break;
                case 1: game.ArrestJail(); break;
                case 2: if (!ar.talkTried) game.ArrestTalk(); break;
                case 3: game.ArrestFight(); break;
            }
            if (game.arrest == null && panel == Panel.Arrest) panel = Panel.None;
            AfterPlayerAction();
        }

        /// <summary>Okno zatrzymania stopnia 2 (zabójstwo): poddanie się (grzywna albo wszystkie talory + odsiadka), prośba o łaskę (Ogłada), walka.</summary>
        void DrawArrestTier2(Game.ArrestInfo ar, CharacterData c, float x, float y, float w, Rect r)
        {
            string[] labels =
            {
                "1. Poddaj się (grzywna " + Game.Money(ar.fine) + " + " + ar.hours + " godz. odsiadki)",
                ar.talkTried ? game.Substitute("2. Błagaj o łaskę – już {g:próbowałeś|próbowałaś}") : "2. Błagaj o łaskę (Ogłada, " + ar.talkChance + "%)",
                "3. Walcz albo uciekaj",
            };
            string[] tips =
            {
                "Płacisz grzywnę " + Game.Money(ar.fine) + (c.gold < ar.fine ? UIStyle.Col(" – masz za mało, więc zabiorą wszystkie talory (" + Game.Money(c.gold) + ")", UIStyle.bad) : "") + " i siedzisz " + ar.hours + " godz. "
                    + (ar.jailHere ? "w areszcie (depozyt: sakiewka, broń, plecak)." : "w dybach na placu (w osadzie nie ma aresztu).") + " Grzywny z listu gończego za zabójstwo nie da się wykupić samą grzywną.",
                "Jedna próba. Udana: odsiadka skrócona o połowę. Nieudana: wyrok rośnie o 12 godz. (maks. 120).",
                "Straż w osadzie rzuci się na ciebie, opór to +40 pkt listu gończego i −5 reputacji. List gończy zostaje.",
            };
            bool[] enabled = { true, !ar.talkTried, true };
            for (int i = 0; i < 3; i++)
            {
                var br = new Rect(x, y, w, 36);
                GUI.enabled = enabled[i];
                if (GUI.Button(br, labels[i], i == 2 ? UIStyle.buttonSmall : UIStyle.button)) { GUI.enabled = true; ArrestChoice(i); return; }
                GUI.enabled = true;
                if (br.Contains(Event.current.mousePosition)) tooltipText = tips[i];
                y += 42;
            }
            GUI.Label(new Rect(x, r.yMax - 28, w, 20), UIStyle.Col("Wybierz klawiszem 1–3 albo kliknij. Masz " + Game.Money(c.gold) + ".", UIStyle.dim), UIStyle.labelSmall);
        }

        void DrawArrest()
        {
            var ar = game.arrest;
            if (ar == null) { panel = Panel.None; return; }
            var c = game.state.pc;
            var r = Center(620, 430);
            GUI.Box(r, "", UIStyle.panel);
            float x = r.x + 20, w = r.width - 40, y = r.y + 14;
            string who = ar.officer != null ? ar.officer.name + (ar.officer.role == "guard" ? " (straż)" : "") : "Poszkodowany";
            GUI.Label(new Rect(x, y, w, 28), ar.wanted ? "Zatrzymanie" : "Przyłapany!", UIStyle.header); y += 32;
            string speech = ar.wanted && ar.tier >= 2
                ? "„Stój! Krew na twoich rękach. Za zabójstwo nie ma grzywny do wyboru – poddasz się sądowi albo zginiesz na ulicy.”"
                : ar.wanted
                ? "„Stój! Twoja twarz wisi na liście gończym. Zapłacisz grzywnę albo pójdziesz " + (ar.jailHere ? "do aresztu" : "w dyby") + ".”"
                : ar.officer != null && ar.officer.role == "guard"
                ? "„Stój! " + Cap(ar.crime) + " w biały dzień? Oddasz, co {g:zabrałeś|zabrałaś}, i zapłacisz – albo posiedzisz w lochu.”"
                : "„{g:Złodziej|Złodziejka}! Oddawaj, co {g:ukradłeś|ukradłaś}, albo wołam straż!”";
            string line = UIStyle.Col(who + ": ", UIStyle.gold) + game.Substitute(speech);
            float h = UIStyle.wrap.CalcHeight(new GUIContent(line), w);
            GUI.Label(new Rect(x, y, w, h), line, UIStyle.wrap); y += h + 6;
            string facts = ar.wanted ? (ar.crime != null && ar.crime != "list gończy" ? "Przewinienie: " + ar.crime + " · " : "") + "List gończy w królestwie: " + game.KingdomName(ar.kingdom) + " (" + ar.points + " pkt, " + Game.CrimeTierName(ar.tier) + ")" + (ar.offences > 0 ? UIStyle.Col("  · wcześniejsze wykroczenia: " + ar.offences, UIStyle.bad) : "")
                : "Przewinienie: " + ar.crime + (ar.stolen > 0 ? " · łup: " + Game.Money(ar.stolen) : "") + (ar.stolenItems.Count > 0 ? " + " + db.ItemName(ar.stolenItems[0].id) : "")
                + (ar.offences > 0 ? UIStyle.Col("  · wcześniejsze wykroczenia: " + ar.offences, UIStyle.bad) : "");
            h = UIStyle.wrapSmall.CalcHeight(new GUIContent(facts), w);
            GUI.Label(new Rect(x, y, w, h), facts, UIStyle.wrapSmall); y += h + 10;

            if (ar.tier >= 2) { DrawArrestTier2(ar, c, x, y, w, r); return; }
            int fineNet = ar.fine - ar.stolen;
            bool canPay = c.gold - ar.stolen >= fineNet;
            string[] labels =
            {
                "1. Zapłać grzywnę (" + Game.Money(fineNet) + (ar.stolen > 0 ? " + zwrot łupu" : "") + ")",
                ar.jailHere ? "2. Idź do aresztu (" + ar.hours + " godz.)" : "2. Przyjmij karę dybów (" + Mathf.Max(4, ar.hours / 2) + " godz.)",
                ar.talkTried ? game.Substitute("3. Wykręć się – już {g:próbowałeś|próbowałaś}") : "3. Wykręć się (Ogłada, " + ar.talkChance + "%)",
                "4. Walcz albo uciekaj",
            };
            string[] tips =
            {
                ar.wanted ? "Płacisz grzywnę z listu gończego (" + Game.Money(ar.fine) + "). List przestaje obowiązywać, a straż w królestwie znów cię przepuszcza."
                          : "Oddajesz łup i płacisz karę. Reputacja w królestwie −2, wykroczenie zostaje zapamiętane (następnym razem kara wyższa).",
                ar.jailHere ? (ar.wanted ? "Odsiadka: " + ar.hours + " godz. List gończy zostaje wyczyszczony po wyroku. " : "") + "Odbiorą ci sakiewkę, broń i plecak do depozytu i zamkną w celi koszar. Odsiedź wyrok (odpoczynek/sen) – potem odbierzesz rzeczy. Możesz też spróbować ucieczki wytrychem; ucieczka = list gończy, a depozyt trzeba będzie wykraść."
                            : "W tej osadzie nie ma aresztu – spędzisz kilka godzin w dybach na placu. Bez konfiskaty, ale czas mija, a reputacja spada (−3).",
                ar.wanted ? "Ogłada, Handel i zimna krew. Udane: strażnik puszcza cię do końca tej wizyty, a list traci połowę mocy. Nieudane: kara i wyrok rosną o połowę."
                          : "Ogłada, Handel i zimna krew. Udane wykręcenie się: oddajesz łup i odchodzisz bez kary. Nieudane: kara i wyrok rosną o połowę.",
                ar.wanted ? "Straż w osadzie rzuci się na ciebie. List gończy zostaje."
                          : "Straż i poszkodowany rzucą się na ciebie. Reputacja −10, list gończy w królestwie – każdy strażnik będzie cię ścigał.",
            };
            bool[] enabled = { canPay, true, !ar.talkTried, true };
            for (int i = 0; i < 4; i++)
            {
                var br = new Rect(x, y, w, 36);
                GUI.enabled = enabled[i];
                if (GUI.Button(br, labels[i], i == 3 ? UIStyle.buttonSmall : UIStyle.button)) { GUI.enabled = true; ArrestChoice(i); return; }
                GUI.enabled = true;
                if (br.Contains(Event.current.mousePosition)) tooltipText = tips[i] + (i == 0 && !canPay ? UIStyle.Col("\nNie masz tylu pieniędzy.", UIStyle.bad) : "");
                y += 42;
            }
            GUI.Label(new Rect(x, r.yMax - 28, w, 20), UIStyle.Col("Wybierz klawiszem 1–4 albo kliknij. Masz " + Game.Money(c.gold) + ".", UIStyle.dim), UIStyle.labelSmall);
        }
    }
}
