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

        void DrawArrest()
        {
            var ar = game.arrest;
            if (ar == null) { panel = Panel.None; return; }
            var c = game.state.pc;
            var r = Center(620, 430);
            GUI.Box(r, "", UIStyle.panel);
            float x = r.x + 20, w = r.width - 40, y = r.y + 14;
            string who = ar.officer != null ? ar.officer.name + (ar.officer.role == "guard" ? " (straż)" : "") : "Poszkodowany";
            GUI.Label(new Rect(x, y, w, 28), "Przyłapany!", UIStyle.header); y += 32;
            string speech = ar.officer != null && ar.officer.role == "guard"
                ? "„Stój! " + Cap(ar.crime) + " w biały dzień? Oddasz, co zabrałeś, i zapłacisz – albo posiedzisz w lochu.”"
                : "„Złodziej! Oddawaj, co ukradłeś, albo wołam straż!”";
            float h = UIStyle.wrap.CalcHeight(new GUIContent(speech), w);
            GUI.Label(new Rect(x, y, w, h), UIStyle.Col(who + ": ", UIStyle.gold) + speech, UIStyle.wrap); y += h + 6;
            string facts = "Przewinienie: " + ar.crime + (ar.stolen > 0 ? " · łup: " + Game.Money(ar.stolen) : "") + (ar.stolenItems.Count > 0 ? " + " + db.ItemName(ar.stolenItems[0].id) : "")
                + (ar.offences > 0 ? UIStyle.Col("  · wcześniejsze wykroczenia: " + ar.offences, UIStyle.bad) : "");
            h = UIStyle.wrapSmall.CalcHeight(new GUIContent(facts), w);
            GUI.Label(new Rect(x, y, w, h), facts, UIStyle.wrapSmall); y += h + 10;

            int fineNet = ar.fine - ar.stolen;
            bool canPay = c.gold - ar.stolen >= fineNet;
            string[] labels =
            {
                "1. Zapłać grzywnę (" + Game.Money(fineNet) + (ar.stolen > 0 ? " + zwrot łupu" : "") + ")",
                ar.jailHere ? "2. Idź do aresztu (" + ar.hours + " godz.)" : "2. Przyjmij karę dybów (" + Mathf.Max(4, ar.hours / 2) + " godz.)",
                ar.talkTried ? "3. Wykręć się – już próbowałeś" : "3. Wykręć się (" + ar.talkChance + "%)",
                "4. Walcz albo uciekaj",
            };
            string[] tips =
            {
                "Oddajesz łup i płacisz karę. Reputacja w królestwie −2, wykroczenie zostaje zapamiętane (następnym razem kara wyższa).",
                ar.jailHere ? "Odbiorą ci sakiewkę, broń i plecak do depozytu i zamkną w celi koszar. Odsiedź wyrok (odpoczynek/sen) – potem odbierzesz rzeczy. Możesz też spróbować ucieczki wytrychem; ucieczka = list gończy, a depozyt trzeba będzie wykraść."
                            : "W tej osadzie nie ma aresztu – spędzisz kilka godzin w dybach na placu. Bez konfiskaty, ale czas mija, a reputacja spada (−3).",
                "Ogłada, Handel i zimna krew. Udane wykręcenie się: oddajesz łup i odchodzisz bez kary. Nieudane: kara i wyrok rosną o połowę.",
                "Straż i poszkodowany rzucą się na ciebie. Reputacja −10, list gończy w królestwie – każdy strażnik będzie cię ścigał.",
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
