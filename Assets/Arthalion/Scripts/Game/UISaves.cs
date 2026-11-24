// Arthalion RPG - zapisy gry bez limitu miejsc: tworzenie, zmiana nazwy, nadpisywanie, wczytywanie i usuwanie;
// osobno autozapis (przy zmianie lokacji) i szybki zapis (F5/F9). Każdy zapis ma plik .meta z opisem i datą.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public partial class GameRoot
    {
        public class SaveInfo
        {
            public string id, title, meta, kind;
            public DateTime saved;
            public string When => saved.ToString("dd.MM.yyyy HH:mm");
            public string KindName => kind == "auto" ? "Autozapis" : kind == "quick" ? "Szybki zapis" : "Zapis";
        }

        public static string MetaPath(string slot) => Path.Combine(SaveDir, slot + ".meta");

        static string SaveMetaText(string title, string meta, DateTime saved, string kind)
            => "title=" + title.Replace('\r', ' ').Replace('\n', ' ') + "\nmeta=" + meta + "\nsaved=" + saved.Ticks + "\nkind=" + kind + "\n";

        static void RenameSave(string id, string title)
        {
            var save = ReadSaveMeta(id) ?? throw new FileNotFoundException("Zapis już nie istnieje.");
            string path = MetaPath(id);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, SaveMetaText(title, save.meta, save.saved, save.kind));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        public static SaveInfo ReadSaveMeta(string id)
        {
            string jp = SlotPath(id);
            if (!File.Exists(jp)) return null;
            var si = new SaveInfo { id = id, kind = id == "auto" ? "auto" : id == "quick" ? "quick" : "manual" };
            try
            {
                string mp = MetaPath(id);
                if (File.Exists(mp))
                {
                    foreach (var line in File.ReadAllLines(mp))
                    {
                        int k = line.IndexOf('=');
                        if (k <= 0) continue;
                        string key = line.Substring(0, k), val = line.Substring(k + 1);
                        if (key == "title") si.title = val;
                        else if (key == "meta") si.meta = val;
                        else if (key == "kind") si.kind = val;
                        else if (key == "saved" && long.TryParse(val, out var t)) si.saved = new DateTime(t);
                    }
                }
            }
            catch { }
            if (si.saved == default(DateTime)) si.saved = File.GetLastWriteTime(jp);
            if (string.IsNullOrEmpty(si.meta)) si.meta = PlayerPrefs.GetString("arth_slot_" + id, "");
            if (string.IsNullOrEmpty(si.title)) si.title = si.kind == "auto" ? "Autozapis" : si.kind == "quick" ? "Szybki zapis" : (id.StartsWith("slot") ? "Miejsce " + id.Substring(4) : id);
            return si;
        }

        public static List<SaveInfo> ListSaves()
        {
            var res = new List<SaveInfo>();
            try
            {
                if (!Directory.Exists(SaveDir)) return res;
                foreach (var f in Directory.GetFiles(SaveDir, "*.json"))
                {
                    var si = ReadSaveMeta(Path.GetFileNameWithoutExtension(f));
                    if (si != null) res.Add(si);
                }
            }
            catch (Exception e) { Debug.LogWarning("Lista zapisów: " + e.Message); }
            res.Sort((a, b) => b.saved.CompareTo(a.saved));
            return res;
        }

        public static SaveInfo LatestSave() { var l = ListSaves(); return l.Count > 0 ? l[0] : null; }

        static string NewSaveId()
        {
            string id = "s_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            int n = 2; string baseId = id;
            while (File.Exists(SlotPath(id))) id = baseId + "_" + n++;
            return id;
        }

        static void DeleteSave(string id)
        {
            try { File.Delete(SlotPath(id)); if (File.Exists(MetaPath(id))) File.Delete(MetaPath(id)); PlayerPrefs.DeleteKey("arth_slot_" + id); }
            catch (Exception e) { Debug.LogWarning("Usuwanie zapisu: " + e.Message); }
        }

        // ------------------------------------------------------------------ okno
        string saveName = "";
        Vector2 saveScroll;
        string confirmAction, confirmId; float confirmTime;
        string saveSelected;
        string renameSaveId, renameTitle, renameError;
        bool focusRename;
        List<SaveInfo> saveCache; float saveCacheTime = -10;

        bool Confirmed(string action, string id)
        {
            if (confirmAction == action && confirmId == id && Time.unscaledTime - confirmTime < 4f) { confirmAction = null; return true; }
            confirmAction = action; confirmId = id; confirmTime = Time.unscaledTime;
            return false;
        }
        bool Confirming(string action, string id) => confirmAction == action && confirmId == id && Time.unscaledTime - confirmTime < 4f;

        void DrawSaveLoad()
        {
            if (renameSaveId != null)
            {
                DrawRenameSave();
                return;
            }
            var r = Center(Mathf.Min(820, VW - 20), Mathf.Min(620, VH - 30));
            GUI.Box(r, "", UIStyle.panel);
            bool inGame = screen == Screen2.Game && game?.state != null;
            if (!inGame) saveMode = false;
            GUI.Label(new Rect(r.x + 20, r.y + 14, 300, 30), saveMode ? "Zapisz grę" : "Wczytaj grę", UIStyle.header);
            if (inGame)
            {
                if (GUI.Button(new Rect(r.xMax - 300, r.y + 14, 130, 28), "Zapisywanie", saveMode ? UIStyle.buttonSel : UIStyle.buttonSmall)) saveMode = true;
                if (GUI.Button(new Rect(r.xMax - 164, r.y + 14, 130, 28), "Wczytywanie", !saveMode ? UIStyle.buttonSel : UIStyle.buttonSmall)) saveMode = false;
            }
            if (saveCache == null || Time.unscaledTime - saveCacheTime > 1f) { saveCache = ListSaves(); saveCacheTime = Time.unscaledTime; }
            var saves = saveCache;
            float y = r.y + 54;
            if (saveMode)
            {
                if (string.IsNullOrEmpty(saveName)) saveName = game.state.pc.name + " – " + game.LocName(game.state.mode == "world" ? game.state.worldNode : game.state.location);
                GUI.Label(new Rect(r.x + 20, y + 4, 120, 24), "Nazwa zapisu:", UIStyle.label);
                saveName = GUI.TextField(new Rect(r.x + 140, y, r.width - 330, 30), saveName, 60, UIStyle.textField);
                if (GUI.Button(new Rect(r.xMax - 180, y, 160, 30), "Nowy zapis", UIStyle.button))
                {
                    string id = NewSaveId();
                    SaveGame(id, saveName.Trim());
                    saveName = ""; saveCache = null; saveSelected = id;
                    GUIUtility.keyboardControl = 0;
                }
                y += 40;
            }
            var lr = new Rect(r.x + 16, y, r.width - 32, r.yMax - 60 - y);
            GUI.Box(lr, "", UIStyle.panelDark);
            const float rowPadding = 10, rowGap = 4, labelGap = 2, buttonHeight = 28, buttonGroupWidth = 308;
            float rowWidth = lr.width - 26;
            bool buttonsBelow = rowWidth < 560;
            float textWidth = rowWidth - 2 * rowPadding - (buttonsBelow ? 0 : buttonGroupWidth + rowPadding);
            var rows = new (GUIContent title, GUIContent details, float titleHeight, float detailsHeight, float height)[saves.Count];
            float listHeight = 0;
            for (int i = 0; i < saves.Count; i++)
            {
                var si = saves[i];
                Color tagCol = si.kind == "auto" ? new Color(0.55f, 0.75f, 1f) : si.kind == "quick" ? new Color(0.7f, 0.9f, 0.6f) : UIStyle.gold;
                var title = new GUIContent(UIStyle.Col("[" + si.KindName + "] ", tagCol) + "<b>" + si.title + "</b>");
                var details = new GUIContent(UIStyle.Col(string.IsNullOrEmpty(si.meta) ? si.When : si.meta + "\n" + si.When, UIStyle.dim));
                float titleHeight = Mathf.Max(22, Mathf.Ceil(UIStyle.wrap.CalcHeight(title, textWidth)));
                float detailsHeight = Mathf.Max(20, Mathf.Ceil(UIStyle.wrapSmall.CalcHeight(details, textWidth)));
                float height = 2 * rowPadding + titleHeight + labelGap + detailsHeight;
                if (buttonsBelow) height += rowPadding + buttonHeight;
                rows[i] = (title, details, titleHeight, detailsHeight, height);
                listHeight += height + rowGap;
            }
            var view = new Rect(0, 0, rowWidth, Mathf.Max(lr.height - 10, listHeight));
            saveScroll = GUI.BeginScrollView(new Rect(lr.x + 5, lr.y + 5, lr.width - 10, lr.height - 10), saveScroll, view);
            var ev = Event.current;
            float rowY = 0;
            for (int i = 0; i < saves.Count; i++)
            {
                var si = saves[i];
                var layout = rows[i];
                var row = new Rect(0, rowY, rowWidth, layout.height);
                rowY += row.height + rowGap;
                bool sel = saveSelected == si.id;
                GUI.Box(row, "", UIStyle.slot);
                if (sel) { GUI.color = new Color(1, 0.85f, 0.4f, 0.16f); GUI.DrawTexture(row, SpriteLib.White); GUI.color = Color.white; }
                float textY = row.y + rowPadding;
                GUI.Label(new Rect(row.x + rowPadding, textY, textWidth, layout.titleHeight), layout.title, UIStyle.wrap);
                GUI.Label(new Rect(row.x + rowPadding, textY + layout.titleHeight + labelGap, textWidth, layout.detailsHeight), layout.details, UIStyle.wrapSmall);
                float bx = row.xMax - rowPadding - buttonGroupWidth;
                float by = buttonsBelow ? row.yMax - rowPadding - buttonHeight : row.center.y - buttonHeight / 2;
                if (saveMode)
                {
                    GUI.enabled = si.kind != "auto";
                    string lbl = Confirming("over", si.id) ? "Na pewno?" : "Nadpisz";
                    if (GUI.Button(new Rect(bx, by, 92, buttonHeight), lbl, UIStyle.buttonSmall) && Confirmed("over", si.id)) { SaveGame(si.id, si.title); saveCache = null; saveSelected = si.id; }
                    GUI.enabled = true;
                }
                else
                {
                    if (GUI.Button(new Rect(bx, by, 92, buttonHeight), "Wczytaj", UIStyle.button)) { if (LoadGame(si.id)) { panel = Panel.None; GUI.EndScrollView(); return; } }
                }
                if (GUI.Button(new Rect(bx + 98, by, 110, buttonHeight), "Zmień nazwę", UIStyle.buttonSmall))
                {
                    renameSaveId = saveSelected = si.id;
                    renameTitle = si.title;
                    renameError = null;
                    focusRename = true;
                    confirmAction = null;
                    GUI.EndScrollView();
                    return;
                }
                string dl = Confirming("del", si.id) ? "Na pewno?" : "Usuń";
                if (GUI.Button(new Rect(bx + 214, by, 94, buttonHeight), dl, UIStyle.buttonSmall) && Confirmed("del", si.id)) { DeleteSave(si.id); saveCache = null; GUI.EndScrollView(); return; }
                if (row.Contains(ev.mousePosition) && ev.type == EventType.MouseDown && ev.button == 0)
                {
                    saveSelected = si.id;
                    if (ev.clickCount >= 2 && !saveMode) { if (LoadGame(si.id)) { panel = Panel.None; ev.Use(); GUI.EndScrollView(); return; } }
                    else if (saveMode && si.kind == "manual") saveName = si.title;
                }
            }
            if (saves.Count == 0) GUI.Label(new Rect(10, 10, 500, 30), UIStyle.Col("Brak zapisów.", UIStyle.dim), UIStyle.label);
            GUI.EndScrollView();
            GUI.Label(new Rect(r.x + 20, r.yMax - 46, r.width - 200, 36), UIStyle.Col((saveMode ? "„Nowy zapis” tworzy osobny plik; „Nadpisz” zastępuje wybrany. " : "Dwuklik wczytuje. ") + "Autozapis powstaje przy każdej zmianie lokacji, szybki zapis – F5 (wczytanie: F9).", UIStyle.dim), UIStyle.wrapSmall);
            if (GUI.Button(new Rect(r.xMax - 140, r.yMax - 52, 120, 36), "Zamknij", UIStyle.button)) { panel = screen == Screen2.Game ? Panel.Pause : Panel.None; GUIUtility.keyboardControl = 0; }
        }

        void DrawRenameSave()
        {
            var r = Center(Mathf.Min(480, VW - 20), 168);
            GUI.Box(r, "", UIStyle.panel);
            GUI.Label(new Rect(r.x + 20, r.y + 12, r.width - 40, 30), "Zmień nazwę zapisu", UIStyle.header);

            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            bool cancel = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
            if (enter || cancel) e.Use();
            GUI.SetNextControlName("renameSave");
            renameTitle = GUI.TextField(new Rect(r.x + 20, r.y + 52, r.width - 40, 30), renameTitle, 60, UIStyle.textField);
            if (focusRename && e.type == EventType.Repaint)
            {
                GUI.FocusControl("renameSave");
                focusRename = false;
            }
            if (renameError != null) GUI.Label(new Rect(r.x + 20, r.y + 86, r.width - 40, 24), renameError, UIStyle.labelSmall);
            string title = renameTitle.Trim();
            GUI.enabled = title.Length > 0;
            bool submit = GUI.Button(new Rect(r.xMax - 145, r.y + 118, 125, 30), "Zapisz nazwę", UIStyle.button);
            GUI.enabled = true;
            if (GUI.Button(new Rect(r.xMax - 278, r.y + 118, 125, 30), "Anuluj", UIStyle.buttonSmall) || cancel)
                CloseRenameSave();
            else if ((submit || enter) && title.Length > 0)
            {
                try
                {
                    RenameSave(renameSaveId, title);
                    saveCache = null;
                    CloseRenameSave();
                }
                catch (Exception ex)
                {
                    renameError = "Nie udało się zmienić nazwy zapisu.";
                    Debug.LogWarning(renameError + " " + ex.Message);
                }
            }
        }

        void CloseRenameSave()
        {
            renameSaveId = null;
            GUIUtility.keyboardControl = 0;
        }
    }
}
