namespace DSPCalculator
{
    /// <summary>
    /// Translations for the "Saved" side-panel page (saved calculations).
    /// 已保存的计算（右侧面板第三页）的翻译。
    /// </summary>
    public static class SavedCalcLocalizations
    {
        public static void AddTranslations()
        {
            // enUS / zhCN / frFR
            Localizations.RegisterTranslation("右侧面板2", "Saved", "已保存", "Saved");
            Localizations.RegisterTranslation("calc存档名称", "Name:", "名称：", "Name:");
            Localizations.RegisterTranslation("calc存档保存", "Save", "保存", "Save");
            Localizations.RegisterTranslation("calc存档保存说明", "Save the current calculation under this name.\nFolder: {0}", "以此名称保存当前计算。\n文件夹：{0}", "Save the current calculation under this name.\nFolder: {0}");
            Localizations.RegisterTranslation("calc存档默认名称", "Calculation", "计算", "Calculation");
            Localizations.RegisterTranslation("calc存档空", "No saved calculations yet.\nFolder: {0}", "还没有保存的计算。\n文件夹：{0}", "No saved calculations yet.\nFolder: {0}");
            Localizations.RegisterTranslation("calc存档加载说明", "Click to load this calculation into this window.\n\n{0}", "点击将此计算加载到当前窗口。\n\n{0}", "Click to load this calculation into this window.\n\n{0}");
            Localizations.RegisterTranslation("calc存档已保存", "Saved: {0}", "已保存：{0}", "Saved: {0}");
            Localizations.RegisterTranslation("calc存档保存失败", "Saving failed!", "保存失败！", "Saving failed!");
            Localizations.RegisterTranslation("calc存档已加载", "Loaded: {0}", "已加载：{0}", "Loaded: {0}");
            Localizations.RegisterTranslation("calc存档加载失败", "Loading failed: the file does not contain a valid calculator code. All configurations have been reset.", "加载失败：文件不包含有效的计算器代码。所有配置已被重置。", "Loading failed: the file does not contain a valid calculator code. All configurations have been reset.");
            Localizations.RegisterTranslation("calc存档覆盖标题", "Overwrite?", "覆盖？", "Overwrite?");
            Localizations.RegisterTranslation("calc存档覆盖说明", "A saved calculation named \"{0}\" already exists. Overwrite it?", "已存在名为“{0}”的计算。是否覆盖？", "A saved calculation named \"{0}\" already exists. Overwrite it?");
            Localizations.RegisterTranslation("calc存档覆盖", "Overwrite", "覆盖", "Overwrite");
            Localizations.RegisterTranslation("calc存档删除标题", "Delete?", "删除？", "Delete?");
            Localizations.RegisterTranslation("calc存档删除说明", "Permanently delete the saved calculation \"{0}\"? This cannot be undone.", "永久删除已保存的计算“{0}”？此操作无法撤销。", "Permanently delete the saved calculation \"{0}\"? This cannot be undone.");
            Localizations.RegisterTranslation("calc存档删除", "Delete", "删除", "Delete");
            Localizations.RegisterTranslation("calc存档删除按钮说明", "Delete this saved calculation (with confirmation).", "删除此已保存的计算（需确认）。", "Delete this saved calculation (with confirmation).");
            Localizations.RegisterTranslation("calc存档读取失败", "The file could not be read (moved or deleted?). The list has been refreshed.", "无法读取文件（已移动或删除？）。列表已刷新。", "The file could not be read (moved or deleted?). The list has been refreshed.");

            // deDE
            const string de = "1031";
            Localizations.RegisterTranslationByLang(de, "右侧面板2", "Gespeichert");
            Localizations.RegisterTranslationByLang(de, "calc存档名称", "Name:");
            Localizations.RegisterTranslationByLang(de, "calc存档保存", "Speichern");
            Localizations.RegisterTranslationByLang(de, "calc存档保存说明", "Speichert die aktuelle Rechnung unter diesem Namen.\nOrdner: {0}");
            Localizations.RegisterTranslationByLang(de, "calc存档默认名称", "Rechnung");
            Localizations.RegisterTranslationByLang(de, "calc存档空", "Noch keine gespeicherten Rechnungen.\nOrdner: {0}");
            Localizations.RegisterTranslationByLang(de, "calc存档加载说明", "Klicken, um diese Rechnung in dieses Fenster zu laden.\n\n{0}");
            Localizations.RegisterTranslationByLang(de, "calc存档已保存", "Gespeichert: {0}");
            Localizations.RegisterTranslationByLang(de, "calc存档保存失败", "Speichern fehlgeschlagen!");
            Localizations.RegisterTranslationByLang(de, "calc存档已加载", "Geladen: {0}");
            Localizations.RegisterTranslationByLang(de, "calc存档加载失败", "Laden fehlgeschlagen: Die Datei enthält keinen gültigen Rechner-Code. Alle Einstellungen wurden zurückgesetzt.");
            Localizations.RegisterTranslationByLang(de, "calc存档覆盖标题", "Überschreiben?");
            Localizations.RegisterTranslationByLang(de, "calc存档覆盖说明", "Es gibt bereits eine gespeicherte Rechnung „{0}“. Überschreiben?");
            Localizations.RegisterTranslationByLang(de, "calc存档覆盖", "Überschreiben");
            Localizations.RegisterTranslationByLang(de, "calc存档删除标题", "Löschen?");
            Localizations.RegisterTranslationByLang(de, "calc存档删除说明", "Die gespeicherte Rechnung „{0}“ endgültig löschen? Das kann nicht rückgängig gemacht werden.");
            Localizations.RegisterTranslationByLang(de, "calc存档删除", "Löschen");
            Localizations.RegisterTranslationByLang(de, "calc存档删除按钮说明", "Diese gespeicherte Rechnung löschen (mit Rückfrage).");
            Localizations.RegisterTranslationByLang(de, "calc存档读取失败", "Die Datei konnte nicht gelesen werden (verschoben oder gelöscht?). Die Liste wurde aktualisiert.");
        }
    }
}
