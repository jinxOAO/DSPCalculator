using DSPCalculator.Logic;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DSPCalculator.UI
{
    /// <summary>
    /// Third side-panel page "Saved": save the current calculation under a name as a .txt file in
    /// &lt;game documents&gt;\DSPCalculator\ and load / delete saved calculations.
    /// File content is exactly the clipboard code produced by Copy().
    /// </summary>
    public partial class UICalcWindow
    {
        public const int savedCalcRowsPerPage = 7; // side panel is 245 px high
        const float savedCalcFirstRowY = -50;
        const float savedCalcRowSpacing = 25;
        const float savedCalcRowWidth = 330;
        const int savedCalcMaxDisplayChars = 30;

        public InputField savedCalcNameInput;
        public string lastSuggestedName;
        public int savedCalcPage;
        public List<SavedCalcEntry> savedCalcEntries;
        public List<GameObject> savedCalcRowObjs;
        public List<Text> savedCalcRowNameTexts;
        public List<Text> savedCalcRowDateTexts;
        public List<UIButton> savedCalcRowUIBtns;
        public List<GameObject> savedCalcDeleteObjs;
        public Text savedCalcEmptyText;
        public Text savedCalcPageText;
        public GameObject savedCalcPagerObj;
        public UIButton savedCalcSaveUIBtn;

        /// <summary>The store is created per call so it always follows the game's current document folder.</summary>
        public static SavedCalcStore GetSavedCalcStore()
        {
            return new SavedCalcStore(GameConfig.gameDocumentFolder);
        }

        static void SetLeftCenter(GameObject obj, Vector2 size, Vector3 localPos)
        {
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.pivot = new Vector2(0, 0.5f);
            rect.sizeDelta = size;
            obj.transform.localScale = Vector3.one;
            obj.transform.localPosition = localPos;
        }

        public void InitSavedCalcUI(Transform sidePanel, Transform tabGroup, GameObject tabPrototype)
        {
            savedCalcEntries = new List<SavedCalcEntry>();
            savedCalcRowObjs = new List<GameObject>();
            savedCalcRowNameTexts = new List<Text>();
            savedCalcRowDateTexts = new List<Text>();
            savedCalcRowUIBtns = new List<UIButton>();
            savedCalcDeleteObjs = new List<GameObject>();
            savedCalcPage = 0;

            // tab, styled like the two existing tabs
            GameObject tabObj = GameObject.Instantiate(tabPrototype, tabGroup);
            tabObj.name = "2";
            tabObj.transform.localPosition = new Vector3(230, 23.8f, 0);
            tabObj.GetComponent<RectTransform>().sizeDelta = new Vector2(110, 25);
            tabObj.transform.Find("Text").GetComponent<Localizer>().stringKey = "右侧面板2";
            tabObj.transform.Find("Text").GetComponent<Text>().text = "右侧面板2".Translate();
            tabObj.GetComponent<Button>().interactable = true; // the source button is disabled while the Dyson editor's layers are full
            tabObj.GetComponent<Button>().onClick.RemoveAllListeners();
            tabObj.GetComponent<Button>().onClick.AddListener(() => { OnSideInfoPageChange(2); });
            UIButton tabUIBtn = tabObj.GetComponent<UIButton>();
            tabObj.GetComponent<Image>().material = sidePanel.GetComponent<Image>().material;
            tabUIBtn.transitions[0].highlightColorOverride = sidePanel.GetComponent<Image>().color;
            tabUIBtn.transitions[0].mouseoverColor = new Color(0.187f, 0.693f, 0.811f, 0.580f);
            sideInfoPanelSwitchUIBtns.Add(tabUIBtn);

            GameObject panelObj = new GameObject("info-panel-2");
            panelObj.transform.SetParent(sidePanel);
            panelObj.transform.localScale = Vector3.one;
            panelObj.transform.localPosition = Vector3.zero;
            Transform panel = panelObj.transform;
            sideInfoPanelObjs.Add(panelObj);

            string folder = GetSavedCalcStore().Folder;

            // "Name:" label
            GameObject labelObj = GameObject.Instantiate(TextObj, panel);
            labelObj.name = "saved-name-label";
            SetLeftCenter(labelObj, new Vector2(45, 24), new Vector3(15, -20, 0));
            Text label = labelObj.GetComponent<Text>();
            label.text = "calc存档名称".Translate();
            label.fontSize = 14;

            // name input
            GameObject inputObj = GameObject.Instantiate(oriInputFieldObjNoSelIcon, panel);
            inputObj.name = "saved-name-input";
            SetLeftCenter(inputObj, new Vector2(240, 24), new Vector3(60, -20, 0));
            savedCalcNameInput = inputObj.GetComponent<InputField>();
            savedCalcNameInput.characterLimit = SavedCalcStore.MaxNameLength;
            savedCalcNameInput.text = "";
            savedCalcNameInput.onEndEdit.RemoveAllListeners();
            savedCalcNameInput.onSubmit.RemoveAllListeners();
            savedCalcNameInput.onSubmit.AddListener((x) => { OnSavedCalcSaveClick(); });
            inputObj.transform.Find(sonTextObjName).GetComponent<Text>().fontSize = 14;
            inputObj.GetComponent<UIButton>().tips.tipTitle = "";
            inputObj.GetComponent<UIButton>().tips.tipText = "";

            // save button
            GameObject saveObj = GameObject.Instantiate(textButtonObj, panel);
            saveObj.name = "saved-save";
            SetLeftCenter(saveObj, new Vector2(80, 24), new Vector3(310, -20, 0));
            saveObj.transform.Find("Text").GetComponent<Localizer>().stringKey = "calc存档保存";
            saveObj.transform.Find("Text").GetComponent<Text>().text = "calc存档保存".Translate();
            saveObj.GetComponent<Button>().interactable = true;
            saveObj.GetComponent<Button>().onClick.RemoveAllListeners();
            saveObj.GetComponent<Button>().onClick.AddListener(() => { OnSavedCalcSaveClick(); });
            savedCalcSaveUIBtn = saveObj.GetComponent<UIButton>();
            savedCalcSaveUIBtn.tips.tipTitle = "calc存档保存".Translate();
            savedCalcSaveUIBtn.tips.tipText = string.Format("calc存档保存说明".Translate(), folder);
            savedCalcSaveUIBtn.tips.corner = 3;
            savedCalcSaveUIBtn.tips.delay = 0.3f;
            savedCalcSaveUIBtn.tips.width = 300;

            // rows: name button with date on the right + delete icon
            for (int i = 0; i < savedCalcRowsPerPage; i++)
            {
                int idx = i; // captured by the click handlers
                float y = savedCalcFirstRowY - i * savedCalcRowSpacing;

                GameObject rowObj = GameObject.Instantiate(textButtonObj, panel);
                rowObj.name = "saved-row-" + i;
                SetLeftCenter(rowObj, new Vector2(savedCalcRowWidth, 22), new Vector3(15, y, 0));
                Transform nameTrans = rowObj.transform.Find("Text");
                Localizer loc = nameTrans.GetComponent<Localizer>();
                if (loc != null)
                    GameObject.DestroyImmediate(loc); // dynamic text, must not be reset by the localizer
                RectTransform nameRect = nameTrans.GetComponent<RectTransform>();
                nameRect.anchorMin = new Vector2(0, 0);
                nameRect.anchorMax = new Vector2(1, 1);
                nameRect.offsetMin = new Vector2(8, 0);
                nameRect.offsetMax = new Vector2(-95, 0);
                Text nameText = nameTrans.GetComponent<Text>();
                nameText.alignment = TextAnchor.MiddleLeft;
                nameText.fontSize = 14;
                nameText.text = "";

                GameObject dateObj = GameObject.Instantiate(TextObj, rowObj.transform);
                dateObj.name = "date";
                RectTransform dateRect = dateObj.GetComponent<RectTransform>();
                dateRect.pivot = new Vector2(1, 0.5f);
                dateRect.sizeDelta = new Vector2(90, 22);
                dateObj.transform.localScale = Vector3.one;
                dateObj.transform.localPosition = new Vector3(savedCalcRowWidth - 8, 0, 0);
                Text dateText = dateObj.GetComponent<Text>();
                dateText.alignment = TextAnchor.MiddleRight;
                dateText.fontSize = 12;
                dateText.text = "";

                rowObj.GetComponent<Button>().interactable = true;
                rowObj.GetComponent<Button>().onClick.RemoveAllListeners();
                rowObj.GetComponent<Button>().onClick.AddListener(() => { OnSavedCalcLoadClick(idx); });
                UIButton rowUIBtn = rowObj.GetComponent<UIButton>();
                rowUIBtn.tips.corner = 3;
                rowUIBtn.tips.delay = 0.3f;
                rowUIBtn.tips.width = 300;

                GameObject delObj = GameObject.Instantiate(iconObj_ButtonTip, panel);
                delObj.name = "saved-delete-" + i;
                SetLeftCenter(delObj, new Vector2(16, 16), new Vector3(15 + savedCalcRowWidth + 10, y, 0));
                delObj.GetComponent<Image>().sprite = crossSprite;
                delObj.GetComponent<Button>().onClick.RemoveAllListeners();
                delObj.GetComponent<Button>().onClick.AddListener(() => { OnSavedCalcDeleteClick(idx); });
                UIButton delUIBtn = delObj.GetComponent<UIButton>();
                delUIBtn.tips.tipTitle = "calc存档删除".Translate();
                delUIBtn.tips.tipText = "calc存档删除按钮说明".Translate();
                delUIBtn.tips.corner = 3;
                delUIBtn.tips.width = 200;
                if (delUIBtn.transitions != null && delUIBtn.transitions.Length > 0)
                {
                    delUIBtn.transitions[0].normalColor = new Color(0.6f, 0.3f, 0.3f, 1);
                    delUIBtn.transitions[0].pressedColor = new Color(0.6f, 0, 0, 1);
                    delUIBtn.transitions[0].mouseoverColor = new Color(0.9f, 0.2f, 0.2f, 1);
                }

                savedCalcRowObjs.Add(rowObj);
                savedCalcRowNameTexts.Add(nameText);
                savedCalcRowDateTexts.Add(dateText);
                savedCalcRowUIBtns.Add(rowUIBtn);
                savedCalcDeleteObjs.Add(delObj);
            }

            // empty state (message + folder path)
            GameObject emptyObj = GameObject.Instantiate(TextObj, panel);
            emptyObj.name = "saved-empty";
            RectTransform emptyRect = emptyObj.GetComponent<RectTransform>();
            emptyRect.pivot = new Vector2(0, 1);
            emptyRect.sizeDelta = new Vector2(370, 60);
            emptyObj.transform.localScale = Vector3.one;
            emptyObj.transform.localPosition = new Vector3(15, savedCalcFirstRowY + 10, 0);
            savedCalcEmptyText = emptyObj.GetComponent<Text>();
            savedCalcEmptyText.alignment = TextAnchor.UpperLeft;
            savedCalcEmptyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            savedCalcEmptyText.fontSize = 13;

            // pager ◀ 1/2 ▶
            float pagerY = savedCalcFirstRowY - savedCalcRowsPerPage * savedCalcRowSpacing - 3;
            savedCalcPagerObj = new GameObject("saved-pager");
            savedCalcPagerObj.transform.SetParent(panel);
            savedCalcPagerObj.transform.localScale = Vector3.one;
            savedCalcPagerObj.transform.localPosition = Vector3.zero;

            GameObject prevObj = GameObject.Instantiate(iconObj_ButtonTip, savedCalcPagerObj.transform);
            prevObj.name = "prev";
            SetLeftCenter(prevObj, new Vector2(16, 16), new Vector3(150, pagerY, 0));
            prevObj.GetComponent<Image>().sprite = leftTriangleSprite;
            prevObj.GetComponent<Button>().onClick.RemoveAllListeners();
            prevObj.GetComponent<Button>().onClick.AddListener(() => { OnSavedCalcPageChange(-1); });
            prevObj.GetComponent<UIButton>().tips.tipTitle = "";
            prevObj.GetComponent<UIButton>().tips.tipText = "";

            GameObject pageTextObj = GameObject.Instantiate(TextObj, savedCalcPagerObj.transform);
            pageTextObj.name = "page";
            SetLeftCenter(pageTextObj, new Vector2(60, 20), new Vector3(170, pagerY, 0));
            savedCalcPageText = pageTextObj.GetComponent<Text>();
            savedCalcPageText.alignment = TextAnchor.MiddleCenter;
            savedCalcPageText.fontSize = 13;

            GameObject nextObj = GameObject.Instantiate(iconObj_ButtonTip, savedCalcPagerObj.transform);
            nextObj.name = "next";
            SetLeftCenter(nextObj, new Vector2(16, 16), new Vector3(234, pagerY, 0));
            nextObj.GetComponent<Image>().sprite = rightTriangleSprite;
            nextObj.GetComponent<Button>().onClick.RemoveAllListeners();
            nextObj.GetComponent<Button>().onClick.AddListener(() => { OnSavedCalcPageChange(1); });
            nextObj.GetComponent<UIButton>().tips.tipTitle = "";
            nextObj.GetComponent<UIButton>().tips.tipText = "";

            RefreshSavedCalcPanel(false);
        }

        public void RefreshSavedCalcPanel(bool reloadFromDisk)
        {
            if (savedCalcRowObjs == null)
                return; // UI not built yet

            SavedCalcStore store = GetSavedCalcStore();
            if (reloadFromDisk)
            {
                try
                {
                    savedCalcEntries = store.List();
                }
                catch (Exception e)
                {
                    Debug.LogError("DSPCalculator: could not list saved calculations: " + e);
                    savedCalcEntries = new List<SavedCalcEntry>();
                }
            }
            if (savedCalcEntries == null)
                savedCalcEntries = new List<SavedCalcEntry>();

            int total = savedCalcEntries.Count;
            savedCalcPage = SavedCalcStore.ClampPage(savedCalcPage, total, savedCalcRowsPerPage);
            for (int i = 0; i < savedCalcRowsPerPage; i++)
            {
                int entryIndex = savedCalcPage * savedCalcRowsPerPage + i;
                bool visible = entryIndex < total;
                savedCalcRowObjs[i].SetActive(visible);
                savedCalcDeleteObjs[i].SetActive(visible);
                if (!visible)
                    continue;
                SavedCalcEntry entry = savedCalcEntries[entryIndex];
                string shown = entry.Name.Length > savedCalcMaxDisplayChars ? entry.Name.Substring(0, savedCalcMaxDisplayChars) + "..." : entry.Name;
                savedCalcRowNameTexts[i].text = shown;
                savedCalcRowDateTexts[i].text = entry.LastWriteTime.ToString("dd.MM. HH:mm");
                savedCalcRowUIBtns[i].tips.tipTitle = entry.Name;
                savedCalcRowUIBtns[i].tips.tipText = string.Format("calc存档加载说明".Translate(), entry.Summary);
            }

            savedCalcEmptyText.gameObject.SetActive(total == 0);
            savedCalcEmptyText.text = string.Format("calc存档空".Translate(), store.Folder);

            int pages = SavedCalcStore.PageCount(total, savedCalcRowsPerPage);
            savedCalcPagerObj.SetActive(pages > 1);
            savedCalcPageText.text = (savedCalcPage + 1) + "/" + pages;

            // keep the user's own name, but refresh our suggestion when the field is empty or still shows the old suggestion
            string suggestion = SuggestSavedCalcName();
            if (string.IsNullOrEmpty(savedCalcNameInput.text) || savedCalcNameInput.text == lastSuggestedName)
                savedCalcNameInput.text = suggestion;
            lastSuggestedName = suggestion;
        }

        public string SuggestSavedCalcName()
        {
            int validCount = 0;
            string firstName = null;
            double firstSpeed = 0;
            foreach (ItemTarget target in solution.targets)
            {
                if (target.itemId <= 0)
                    continue;
                if (validCount == 0)
                {
                    firstName = Utils.ItemName(target.itemId);
                    firstSpeed = target.speed;
                }
                validCount++;
            }
            string suggestion = SavedCalcStore.SuggestName(firstName, firstSpeed, validCount, "calc存档默认名称".Translate());
            return SavedCalcStore.SanitizeName(suggestion);
        }

        public void OnSavedCalcSaveClick()
        {
            // a field still showing the old suggestion gets the current one (targets may have changed since)
            string name = SavedCalcStore.ResolveSaveName(savedCalcNameInput.text, lastSuggestedName, SuggestSavedCalcName(), "calc存档默认名称".Translate());

            string data = Copy();
            if (data == null || data.Length <= 13)
            {
                UIRealtimeTip.Popup("calc存档保存失败".Translate(), false);
                return;
            }

            bool exists;
            try
            {
                exists = GetSavedCalcStore().Exists(name);
            }
            catch (Exception)
            {
                exists = false;
            }

            if (exists)
            {
                string confirmedName = name;
                UIMessageBox.Show("calc存档覆盖标题".Translate(), string.Format("calc存档覆盖说明".Translate(), confirmedName),
                    "calc取消".Translate(), "calc存档覆盖".Translate(), 1,
                    new UIMessageBox.Response(() => { }),
                    new UIMessageBox.Response(() => { DoSaveSavedCalc(confirmedName, data); }));
            }
            else
            {
                DoSaveSavedCalc(name, data);
            }
        }

        public void DoSaveSavedCalc(string name, string data)
        {
            try
            {
                GetSavedCalcStore().Save(name, data);
                savedCalcNameInput.text = name;
                savedCalcPage = 0; // newest first
                UIRealtimeTip.Popup(string.Format("calc存档已保存".Translate(), name), false);
            }
            catch (Exception e)
            {
                Debug.LogError("DSPCalculator: could not save calculation '" + name + "': " + e);
                UIRealtimeTip.Popup("calc存档保存失败".Translate(), false);
            }
            RefreshSavedCalcPanelsOfAllWindows();
        }

        /// <summary>Re-reads the folder in this window and every other open window that shows the "Saved" page.</summary>
        void RefreshSavedCalcPanelsOfAllWindows()
        {
            RefreshSavedCalcPanel(true);
            if (WindowsManager.windows == null)
                return;
            foreach (UICalcWindow window in WindowsManager.windows)
            {
                if (window != null && window != this && window.sideInfoPanelIndex == 2)
                    window.RefreshSavedCalcPanel(true);
            }
        }

        SavedCalcEntry GetSavedCalcEntryOnPage(int rowIndex)
        {
            int entryIndex = savedCalcPage * savedCalcRowsPerPage + rowIndex;
            if (savedCalcEntries == null || rowIndex < 0 || entryIndex >= savedCalcEntries.Count)
                return null;
            return savedCalcEntries[entryIndex];
        }

        public void OnSavedCalcLoadClick(int rowIndex)
        {
            SavedCalcEntry entry = GetSavedCalcEntryOnPage(rowIndex);
            if (entry == null)
                return;

            // 1) read exactly the listed file; if it is gone/locked nothing was imported -> keep the window as it is
            string data;
            try
            {
                data = GetSavedCalcStore().LoadPath(entry.FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("DSPCalculator: could not read saved calculation '" + entry.FilePath + "': " + e.Message);
                UIRealtimeTip.Popup("calc存档读取失败".Translate(), false);
                RefreshSavedCalcPanel(true);
                return;
            }

            // 2) import; an invalid code behaves like a failed paste (window reset)
            bool ok;
            try
            {
                ok = TryPaste(data);
            }
            catch (Exception e)
            {
                Debug.LogError("DSPCalculator: error while importing '" + entry.FilePath + "': " + e);
                ok = false;
            }
            if (ok)
            {
                savedCalcNameInput.text = entry.Name; // "load -> tweak -> save" keeps the name
                UIRealtimeTip.Popup(string.Format("calc存档已加载".Translate(), entry.Name), false);
            }
            else
            {
                Debug.LogWarning("DSPCalculator: '" + entry.FilePath + "' does not contain a valid calculator code.");
                ClearAllUserPreference();
                UIRealtimeTip.Popup("calc存档加载失败".Translate(), false);
            }
        }

        public void OnSavedCalcDeleteClick(int rowIndex)
        {
            SavedCalcEntry entry = GetSavedCalcEntryOnPage(rowIndex);
            if (entry == null)
                return;
            string name = entry.Name;
            string path = entry.FilePath; // delete exactly the listed file, never a look-alike
            UIMessageBox.Show("calc存档删除标题".Translate(), string.Format("calc存档删除说明".Translate(), name),
                "calc取消".Translate(), "calc存档删除".Translate(), 1,
                new UIMessageBox.Response(() => { }),
                new UIMessageBox.Response(() =>
                {
                    try
                    {
                        GetSavedCalcStore().DeletePath(path);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError("DSPCalculator: could not delete calculation '" + path + "': " + e);
                    }
                    RefreshSavedCalcPanelsOfAllWindows();
                }));
        }

        public void OnSavedCalcPageChange(int delta)
        {
            savedCalcPage += delta;
            RefreshSavedCalcPanel(false);
        }
    }
}
