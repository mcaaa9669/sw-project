using System;
using System.Collections;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleSaveMenu : MonoBehaviour
{
    [SerializeField] Button newGameButton;
    [SerializeField] Button continueButton;
    [SerializeField] Button quitButton;
    [SerializeField] GameObject titleLogo;
    [SerializeField] Sprite dialogPanel;

    const int VisibleRows = 3;
    const float RowHeight = 120f;
    const float FooterHeight = 62f;
    const float DeleteNoticeHeight = 42f;
    const float PanelWidth = 920f;
    const float PanelHeight = 502f;
    const float DeleteActionWidth = 280f;
    const float RowSpacing = 8f;
    static readonly CultureInfo KoreanCulture = CultureInfo.GetCultureInfo("ko-KR");
    static readonly Color32 CheckFrame = new Color32(185, 171, 135, 255);
    static readonly Color32 CheckRecess = new Color32(24, 43, 42, 255);
    static readonly Color32 CheckSelected = new Color32(153, 202, 245, 255);
    static readonly Color32 CheckHighlight = new Color32(219, 237, 255, 255);
    GameSave[] saves = Array.Empty<GameSave>();
    RectTransform panel;
    TMP_Text status;
    bool busy;
    bool deleting;
    readonly HashSet<string> selected = new HashSet<string>();
    ScrollRect saveScroll;
    Button reviewDeleteButton;
    GameObject deleteDialog;
    Button settingsButton;
    GameObject settingsDialog;

    void Awake()
    {
        ShellButtonTheme.Apply(newGameButton);
        ShellButtonTheme.Apply(continueButton);
        ShellButtonTheme.Apply(quitButton);
        newGameButton.onClick.AddListener(StartNewGame);
        continueButton.onClick.AddListener(OpenSaveList);
        quitButton.onClick.AddListener(Quit);

        var template = newGameButton.GetComponentInChildren<TMP_Text>();
        status = CreateLabel("", transform, template, 30);
        var rect = status.rectTransform;
        rect.anchorMin = new Vector2(0.1f, 0.04f);
        rect.anchorMax = new Vector2(0.9f, 0.12f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        CreateSettingsButton();
    }

    void CreateSettingsButton()
    {
        var frame = AddImage("Settings Button", transform, Color.white);
        frame.sprite = dialogPanel;
        var rect = frame.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        Place(rect, -28f, -24f, 76f, 76f);
        settingsButton = frame.gameObject.AddComponent<Button>();
        settingsButton.targetGraphic = frame;
        ShellButtonTheme.Apply(settingsButton);
        settingsButton.onClick.AddListener(OpenSettings);

        var icon = AddImage("Gear", rect, ShellButtonTheme.Ivory);
        icon.sprite = Resources.Load<Sprite>("ShellSettingsGear");
        icon.enabled = icon.sprite != null;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        Place(icon.rectTransform, 0f, 0f, 48f, 48f);
    }

    void OpenSettings()
    {
        if (busy || panel != null || settingsDialog != null)
            return;

        SetTitleControls(false);
        settingsDialog = CreateAudioSettingsDialog(transform, dialogPanel,
            (continueButton.targetGraphic as Image)?.sprite, status, CloseSettings);
    }

    internal static GameObject CreateAudioSettingsDialog(Transform parent, Sprite panelSprite,
        Sprite buttonSprite, TMP_Text template, Action closeAction)
    {
        var shade = AddImage("Settings Overlay", parent, new Color(0f, 0f, 0f, 0.72f));
        Stretch(shade.rectTransform);
        var card = AddImage("Settings Panel", shade.transform,
            panelSprite != null ? Color.white : CheckRecess);
        card.sprite = panelSprite;
        ShellButtonTheme.ApplyFrame(card);
        Place(card.rectTransform, 0f, 0f, 1040f, 560f);
        Place(CreateLabel("환경설정", card.transform, template, 62f).rectTransform, 0f, 187f, 740f, 80f);

        var music = AddVolumeSlider(card.transform, template, "배경음",
            70f, ShellAudioSettings.Music, ShellAudioSettings.SetMusic);
        var effects = AddVolumeSlider(card.transform, template, "효과음",
            -45f, ShellAudioSettings.EffectsVolume, ShellAudioSettings.SetEffects);
        var closeImage = AddImage("Close Settings", card.transform,
            buttonSprite != null ? Color.white : CheckRecess);
        closeImage.sprite = buttonSprite;
        Place(closeImage.rectTransform, 0f, -187f, 350f, 78f);
        var close = closeImage.gameObject.AddComponent<Button>();
        close.targetGraphic = closeImage;
        ShellButtonTheme.Apply(close);
        close.onClick.AddListener(() => closeAction());
        Stretch(CreateLabel("닫기", closeImage.transform, template, 38f).rectTransform);
        music.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = effects };
        effects.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = music, selectOnDown = close };
        close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = effects };

        EventSystem.current?.SetSelectedGameObject(music.gameObject);
        return shade.gameObject;
    }

    static Slider AddVolumeSlider(Transform parent, TMP_Text template, string label, float y,
        float volume, Action<float> apply)
    {
        Place(CreateLabel(label, parent, template, 40f).rectTransform, -370f, y, 170f, 56f);
        TMP_Text percentage = CreateLabel("", parent, template, 34f);
        Place(percentage.rectTransform, 370f, y, 116f, 56f);

        var track = AddImage(label + " Slider", parent, CheckFrame);
        Place(track.rectTransform, 0f, y, 490f, 44f);
        var slider = track.gameObject.AddComponent<Slider>();
        AddScrollbarInset("Track Recess", track.rectTransform, new Color32(13, 33, 34, 255), 3f, 3f);
        var fillArea = AddImage("Fill Area", track.transform, Color.clear);
        Stretch(fillArea.rectTransform);
        fillArea.rectTransform.offsetMin = new Vector2(4f, 4f);
        fillArea.rectTransform.offsetMax = new Vector2(-4f, -4f);
        fillArea.raycastTarget = false;
        var fill = AddImage("Fill", fillArea.transform, new Color32(88, 143, 131, 255));
        Stretch(fill.rectTransform);
        fill.raycastTarget = false;
        slider.fillRect = fill.rectTransform;
        var highlight = AddImage("Fill Highlight", fill.transform, new Color32(150, 186, 158, 255));
        highlight.rectTransform.anchorMin = new Vector2(0f, 1f);
        highlight.rectTransform.anchorMax = Vector2.one;
        highlight.rectTransform.pivot = new Vector2(0.5f, 1f);
        highlight.rectTransform.anchoredPosition = Vector2.zero;
        highlight.rectTransform.sizeDelta = new Vector2(0f, 5f);
        highlight.raycastTarget = false;
        var shadow = AddImage("Fill Shadow", fill.transform, new Color32(53, 97, 93, 255));
        shadow.rectTransform.anchorMin = Vector2.zero;
        shadow.rectTransform.anchorMax = Vector2.right;
        shadow.rectTransform.pivot = new Vector2(0.5f, 0f);
        shadow.rectTransform.anchoredPosition = Vector2.zero;
        shadow.rectTransform.sizeDelta = new Vector2(0f, 7f);
        shadow.raycastTarget = false;

        slider.targetGraphic = track;
        slider.maxValue = 100f;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(Mathf.RoundToInt(volume * 100f));
        percentage.text = $"{slider.value:0}%";
        slider.onValueChanged.AddListener(value =>
        {
            apply(value / 100f);
            percentage.text = $"{value:0}%";
        });
        return slider;
    }

    void SetTitleControls(bool value)
    {
        newGameButton.interactable = value;
        continueButton.interactable = value;
        quitButton.interactable = value;
        settingsButton.interactable = value;
    }

    void CloseSettings()
    {
        settingsDialog.SetActive(false);
        Destroy(settingsDialog);
        settingsDialog = null;
        PlayerPrefs.Save();
        SetTitleControls(true);
        EventSystem.current?.SetSelectedGameObject(settingsButton.gameObject);
    }

    void StartNewGame()
    {
        if (busy) return;
        if (!Application.CanStreamedLevelBeLoaded("Main") || !Application.CanStreamedLevelBeLoaded(SaveSession.FirstStage))
        {
            status.text = "인트로 또는 Stage01 씬을 불러올 수 없습니다.";
            return;
        }

        try
        {
            EnterGame(SaveSession.Create(), "Main");
        }
        catch (Exception error) when (SaveSession.IsFileError(error))
        {
            ShowError("새 저장을 만들 수 없습니다.", error);
        }
    }

    void OpenSaveList()
    {
        if (busy || panel != null) return;

        try
        {
            saves = SaveSession.List();
        }
        catch (Exception error) when (SaveSession.IsFileError(error))
        {
            ShowError("저장 목록을 불러올 수 없습니다.", error);
            return;
        }

        SetBusy(false, "");
        newGameButton.gameObject.SetActive(false);
        continueButton.gameObject.SetActive(false);
        quitButton.gameObject.SetActive(false);
        settingsButton.gameObject.SetActive(false);
        RenderList();
    }

    void RenderList(string deleteNotice = "")
    {
        var list = new GameObject("SaveList", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(CanvasGroup));
        panel = (RectTransform)list.transform;
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        panel.anchoredPosition = Vector2.zero;
        FitSavePanel();
        var layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = RowSpacing;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        var heading = CreateLabel(saves.Length == 0 ? "저장된 게임이 없습니다." : deleting ? "삭제할 저장 선택" : "이어서 플레이할 항목 선택하기",
            panel, status, 34);
        heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 48;

        if (saves.Length > 0)
        {
            float reservedHeight = string.IsNullOrEmpty(deleteNotice) ? 0f : DeleteNoticeHeight + RowSpacing;
            var content = CreateSaveScroll(reservedHeight);
            foreach (GameSave save in saves)
            {
                string stageName = save.stage switch
                {
                    SaveSession.FirstStage => "스테이지 1",
                    "Stage02" => "스테이지 2",
                    "Stage03" => "스테이지 3",
                    "Ending" => "엔딩",
                    _ => "저장된 게임"
                };
                if (!string.IsNullOrEmpty(save.section))
                    stageName = $"스테이지 {save.section}";

                string savedAt = DateTimeOffset.Parse(save.updatedAt).ToLocalTime()
                    .ToString("yyyy년 M월 d일 tt h:mm:ss", KoreanCulture);
                Toggle checkbox = null;
                var row = AddOption(content, stageName, RowHeight, () =>
                {
                    if (deleting)
                        checkbox.isOn = !checkbox.isOn;
                    else
                        ResumeSave(save.id);
                }, 0.48f);
                if (deleting)
                    checkbox = AddCheckbox(row, save.id);
                var subtitle = CreateLabel($"{savedAt} 저장", row, status, 23);
                subtitle.color = new Color32(218, 210, 185, 255);
                subtitle.rectTransform.anchorMin = Vector2.zero;
                subtitle.rectTransform.anchorMax = new Vector2(1f, 0.48f);
                subtitle.rectTransform.offsetMin = new Vector2(64f, 13f);
                subtitle.rectTransform.offsetMax = new Vector2(-64f, 0f);
            }
        }

        var footer = new GameObject("Save Actions", typeof(RectTransform),
            typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        footer.transform.SetParent(panel, false);
        footer.GetComponent<LayoutElement>().preferredHeight = FooterHeight;
        var actions = footer.GetComponent<HorizontalLayoutGroup>();
        actions.spacing = 16f;
        actions.childAlignment = TextAnchor.MiddleCenter;
        actions.childForceExpandWidth = false;
        actions.childForceExpandHeight = false;
        actions.childControlWidth = true;
        actions.childControlHeight = true;
        AddFooterOption(footer.transform, deleting ? "취소" : "뒤로", DeleteActionWidth,
            deleting ? () => SetDeleteMode(false) : CloseList);
        if (deleting)
        {
            reviewDeleteButton = AddFooterOption(footer.transform, "확인 및 삭제", DeleteActionWidth,
                ShowDeleteConfirmation);
            RefreshDeleteButton();
        }
        else if (saves.Length > 0)
        {
            AddFooterOption(footer.transform, "삭제", DeleteActionWidth, () => SetDeleteMode(true));
        }

        if (!string.IsNullOrEmpty(deleteNotice))
        {
            var notice = CreateLabel(deleteNotice, panel, status, 28f);
            notice.gameObject.AddComponent<LayoutElement>().preferredHeight = DeleteNoticeHeight;
        }
    }

    void OnRectTransformDimensionsChange() => FitSavePanel();

    void FitSavePanel()
    {
        if (panel == null || !(transform is RectTransform canvasRect))
            return;

        var size = canvasRect.rect.size;
        if (size.x <= 0f || size.y <= 0f)
            return;

        float top = size.y * 0.02f;
        if (titleLogo != null && titleLogo.transform is RectTransform logo)
        {
            var bottom = logo.TransformPoint(new Vector3(logo.rect.center.x, logo.rect.yMin, 0));
            top = canvasRect.InverseTransformPoint(bottom).y - canvasRect.rect.center.y - 12f;
        }
        panel.anchoredPosition = new Vector2(0f, top);
        float availableHeight = Mathf.Max(1f, top + size.y * 0.47f);
        float scale = Mathf.Min(1f, size.x * 0.94f / PanelWidth, availableHeight / PanelHeight);
        panel.localScale = Vector3.one * scale;
    }

    RectTransform CreateSaveScroll(float reservedHeight)
    {
        var viewport = new GameObject("SaveViewport", typeof(RectTransform), typeof(Image),
            typeof(RectMask2D), typeof(ScrollRect), typeof(LayoutElement));
        viewport.transform.SetParent(panel, false);
        viewport.GetComponent<Image>().color = Color.clear;
        var viewportRect = (RectTransform)viewport.transform;
        var content = new GameObject("SaveRows", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var contentRect = (RectTransform)content.transform;
        contentRect.SetParent(viewportRect, false);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = Vector2.one;
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, saves.Length * RowHeight + (saves.Length - 1) * RowSpacing);

        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = RowSpacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        int visibleRows = Mathf.Min(saves.Length, VisibleRows);
        var viewportLayout = viewport.GetComponent<LayoutElement>();
        float fullHeight = VisibleRows * RowHeight + (VisibleRows - 1) * RowSpacing;
        float contentHeight = visibleRows * RowHeight + (visibleRows - 1) * RowSpacing;
        viewportLayout.preferredHeight = Mathf.Min(contentHeight, fullHeight - reservedHeight);
        viewportLayout.minHeight = viewportLayout.preferredHeight;

        var scroll = saveScroll = viewport.GetComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = saves.Length > VisibleRows;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        // 휠 한 칸 = 한 줄. 입력 모듈이 휠 한 칸을 scrollDeltaPerTick(기본 6)으로 보내므로 그만큼 나눈다.
        float perTick = EventSystem.current != null &&
            EventSystem.current.currentInputModule is UnityEngine.InputSystem.UI.InputSystemUIInputModule module
            ? module.scrollDeltaPerTick : 1f;
        scroll.scrollSensitivity = (RowHeight + RowSpacing) / Mathf.Max(perTick, 0.0001f);
        if (scroll.vertical)
            AddScrollbar(scroll, contentRect);
        return contentRect;
    }

    void AddScrollbar(ScrollRect scroll, RectTransform content)
    {
        var track = AddImage("Scrollbar", scroll.transform, new Color32(185, 171, 135, 255));
        var rect = track.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(24f, 0f);
        AddScrollbarInset("Recess", rect, new Color32(24, 43, 42, 255), 2f, 2f);
        content.offsetMin = new Vector2(34f, content.offsetMin.y);
        content.offsetMax = new Vector2(-34f, content.offsetMax.y);

        var sliding = new GameObject("Sliding Area", typeof(RectTransform));
        sliding.transform.SetParent(rect, false);
        var slidingRect = (RectTransform)sliding.transform;
        Stretch(slidingRect);
        slidingRect.offsetMin = new Vector2(3f, 3f);
        slidingRect.offsetMax = new Vector2(-3f, -3f);
        var thumb = AddImage("Thumb", slidingRect, new Color32(168, 195, 201, 255));
        Stretch(thumb.rectTransform);
        AddScrollbarInset("Teal Inlay", thumb.rectTransform, new Color32(44, 73, 85, 255), 3f, 4f);
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.targetGraphic = thumb;
        bar.handleRect = thumb.rectTransform;
        bar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = bar;
    }

    static void AddScrollbarInset(string label, RectTransform parent, Color color, float x, float y)
    {
        var inset = AddImage(label, parent, color);
        inset.raycastTarget = false;
        Stretch(inset.rectTransform);
        inset.rectTransform.offsetMin = new Vector2(x, y);
        inset.rectTransform.offsetMax = new Vector2(-x, -y);
    }

    Toggle AddCheckbox(Transform row, string id)
    {
        var box = AddImage("Checkbox", row, CheckFrame);
        var rect = box.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(62f, 0f);
        rect.sizeDelta = new Vector2(36f, 36f);
        AddScrollbarInset("Checkbox Recess", rect, CheckRecess, 3f, 3f);
        var mark = new GameObject("Pixel Checkmark", typeof(RectTransform));
        mark.transform.SetParent(rect, false);
        // Stair-step segments stay sharp with the pixel-art frame.
        var pixels = new Vector2Int[] {
            new Vector2Int(-2, 0), new Vector2Int(-1, -1), new Vector2Int(0, -2),
            new Vector2Int(1, -1), new Vector2Int(2, 0), new Vector2Int(3, 1), new Vector2Int(4, 2)
        };
        foreach (var pixel in pixels)
        {
            var point = AddImage("Check Pixel", mark.transform, CheckHighlight);
            point.raycastTarget = false;
            Place(point.rectTransform, pixel.x * 3f - 3f, pixel.y * 3f, 5f, 5f);
        }
        var toggle = box.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = box;
        void ShowSelection(bool value)
        {
            mark.SetActive(value);
            box.color = value ? CheckSelected : CheckFrame;
        }
        toggle.SetIsOnWithoutNotify(selected.Contains(id));
        ShowSelection(toggle.isOn);
        toggle.onValueChanged.AddListener(value =>
        {
            ShowSelection(value);
            if (value) selected.Add(id);
            else selected.Remove(id);
            RefreshDeleteButton();
        });
        return toggle;
    }

    void RefreshDeleteButton()
    {
        if (reviewDeleteButton == null) return;
        reviewDeleteButton.interactable = selected.Count > 0;
        reviewDeleteButton.GetComponentInChildren<TMP_Text>().text =
            selected.Count > 0 ? $"확인 및 삭제 ({selected.Count})" : "확인 및 삭제";
    }

    void SetDeleteMode(bool enabled)
    {
        if (deleteDialog != null) return;
        deleting = enabled;
        selected.Clear();
        status.text = "";
        RebuildList(saveScroll != null ? saveScroll.verticalNormalizedPosition : 1f);
    }

    void RebuildList(float scrollPosition, string deleteNotice = "")
    {
        RemovePanel();
        RenderList(deleteNotice);
        Canvas.ForceUpdateCanvases();
        if (saveScroll != null)
            saveScroll.verticalNormalizedPosition = scrollPosition;
    }

    void ShowDeleteConfirmation()
    {
        if (deleteDialog != null || selected.Count == 0) return;
        var ids = selected.ToArray();
        panel.GetComponent<CanvasGroup>().interactable = false;
        panel.GetComponent<CanvasGroup>().blocksRaycasts = false;
        var shade = AddImage("Delete Confirmation", transform, new Color(0f, 0f, 0f, 0.72f));
        Stretch(shade.rectTransform);
        deleteDialog = shade.gameObject;
        var card = AddImage("Dialog", shade.transform, new Color(0.10f, 0.15f, 0.22f));
        if (dialogPanel != null)
        {
            card.sprite = dialogPanel;
            card.color = Color.white;
        }
        card.rectTransform.sizeDelta = new Vector2(880f, 410f);
        ShellButtonTheme.ApplyFrame(card);

        Place(CreateLabel("삭제하시겠습니까?", card.transform, status, 49f).rectTransform,
            0f, 96f, 740f, 70f);
        Place(CreateLabel($"선택한 저장 {ids.Length}개를 삭제합니다.", card.transform, status, 34f).rectTransform,
            0f, 17f, 740f, 50f);
        var yes = AddOption(card.transform, "예", 58f, () => DeleteSelected(ids)).GetComponent<Button>();
        var no = AddOption(card.transform, "아니오", 58f, CloseDeleteConfirmation).GetComponent<Button>();
        Place((RectTransform)yes.transform, -155f, -100f, 280f, 78f);
        Place((RectTransform)no.transform, 155f, -100f, 280f, 78f);
        yes.GetComponentInChildren<TMP_Text>().fontSize = 36f;
        no.GetComponentInChildren<TMP_Text>().fontSize = 36f;
        yes.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = no };
        no.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = yes };
        EventSystem.current?.SetSelectedGameObject(no.gameObject);
    }

    void CloseDeleteConfirmation()
    {
        if (deleteDialog == null) return;
        deleteDialog.SetActive(false);
        Destroy(deleteDialog);
        deleteDialog = null;
        var group = panel.GetComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = true;
        EventSystem.current?.SetSelectedGameObject(reviewDeleteButton.gameObject);
    }

    void DeleteSelected(string[] ids)
    {
        if (deleteDialog == null) return;
        CloseDeleteConfirmation();
        var removed = new HashSet<string>();
        foreach (string id in ids)
        {
            try
            {
                SaveSession.Delete(id);
                removed.Add(id);
                selected.Remove(id);
            }
            catch (Exception error) when (SaveSession.IsFileError(error))
            {
                Debug.LogWarning($"저장을 삭제할 수 없습니다. {error.Message}", this);
            }
        }

        saves = saves.Where(save => !removed.Contains(save.id)).ToArray();
        deleting = selected.Count > 0;
        string notice = deleting ? $"삭제하지 못한 저장이 {selected.Count}개 있습니다."
            : $"저장 {removed.Count}개를 삭제했습니다.";
        RebuildList(1f, notice);
    }

    static Image AddImage(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    Button AddFooterOption(Transform parent, string label, float width, Action action)
    {
        var option = AddOption(parent, label, FooterHeight, action);
        option.GetComponent<LayoutElement>().preferredWidth = width;
        option.GetComponentInChildren<TMP_Text>().fontSize = 27f;
        return option.GetComponent<Button>();
    }

    Transform AddOption(Transform parent, string label, float height, Action action, float labelBottom = 0f)
    {
        var row = new GameObject(label, typeof(RectTransform), typeof(Image),
            typeof(Button), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        var image = row.GetComponent<Image>();
        var menuArt = continueButton.targetGraphic as Image;
        if (menuArt != null && menuArt.sprite != null)
        {
            image.sprite = menuArt.sprite;
            image.color = Color.white;
        }
        else
            image.color = new Color(0.12f, 0.16f, 0.23f, 0.96f);
        row.GetComponent<LayoutElement>().preferredHeight = height;
        var button = row.GetComponent<Button>();
        button.targetGraphic = image;
        ShellButtonTheme.Apply(button);
        button.onClick.AddListener(() => { if (!busy) action(); });
        var text = CreateLabel(label, row.transform, status, 30);
        text.rectTransform.anchorMin = new Vector2(0f, labelBottom);
        text.rectTransform.anchorMax = Vector2.one;
        float sidePadding = labelBottom > 0f ? 64f : 12f;
        text.rectTransform.offsetMin = new Vector2(sidePadding, 0f);
        text.rectTransform.offsetMax = new Vector2(-sidePadding, labelBottom > 0f ? -13f : 0f);
        return row.transform;
    }

    static TMP_Text CreateLabel(string label, Transform parent, TMP_Text template, float size)
    {
        var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.font = template.font;
        text.color = ShellButtonTheme.Ivory;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = label;
        return text;
    }

    void ResumeSave(string id)
    {
        try
        {
            EnterGame(SaveSession.Read(id));
        }
        catch (Exception error) when (SaveSession.IsFileError(error))
        {
            ShowError("선택한 저장을 불러올 수 없습니다.", error);
        }
    }

    void EnterGame(GameSave save, string entryScene = null)
    {
        if (!Application.CanStreamedLevelBeLoaded(save.stage))
        {
            SetBusy(false, "저장된 스테이지를 불러올 수 없습니다.");
            return;
        }

        SetBusy(true, "");
        // 같은 실행 안에서 다시 시작해도 대사·이벤트가 처음처럼 나오도록 "이미 봄" 기록을 비운다.
        // (재시도·게임오버 재도전은 이 경로를 지나지 않으므로 기존처럼 다시 안 나온다)
        DialogueTrigger.ResetPlayed();
        GameEventHook.ResetFired();
        SaveSession.Select(save);
        SaveSession.PrepareResume(save);
        SceneManager.LoadScene(entryScene ?? save.stage);
    }

    void RemovePanel()
    {
        panel.gameObject.SetActive(false);
        Destroy(panel.gameObject);
        panel = null;
        saveScroll = null;
        reviewDeleteButton = null;
    }

    void CloseList()
    {
        RemovePanel();
        deleting = false;
        selected.Clear();
        newGameButton.gameObject.SetActive(true);
        continueButton.gameObject.SetActive(true);
        quitButton.gameObject.SetActive(true);
        settingsButton.gameObject.SetActive(true);
        SetBusy(false, "");
    }

    void SetBusy(bool value, string message)
    {
        busy = value;
        newGameButton.interactable = !value;
        continueButton.interactable = !value;
        quitButton.interactable = !value;
        settingsButton.interactable = !value;
        status.text = message;
    }

    void ShowError(string message, Exception error)
    {
        SetBusy(false, message);
        Debug.LogWarning($"{message} {error.Message}", this);
    }

    void Quit()
    {
        if (busy) return;
        SetBusy(true, "");
        StartCoroutine(QuitAfterClick());
    }

    IEnumerator QuitAfterClick()
    {
        yield return new WaitForSecondsRealtime(SHELLSoundAuto.MenuClickDuration);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

// One palette for the title, save rows, pause menu and confirmation buttons.
internal static class ShellButtonTheme
{
    public static readonly Color32 Ivory = new Color32(250, 236, 208, 255);

    public static void ApplyFrame(Image image)
    {
        if (image != null && image.sprite != null && image.sprite.border != Vector4.zero)
            image.type = Image.Type.Sliced;
    }

    public static void Apply(Button button)
    {
        button.onClick.AddListener(SHELLSoundAuto.PlayMenuClick);
        ApplyFrame(button.targetGraphic as Image);
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.colorMultiplier = 1.35f;
        colors.normalColor = new Color(0.74074f, 0.74074f, 0.74074f, 1f);
        colors.highlightedColor = new Color(0.68f, 0.84f, 1f, 1f);
        colors.selectedColor = new Color(0.68f, 0.84f, 1f, 1f);
        colors.pressedColor = new Color(0.56f, 0.68f, 0.79f, 1f);
        colors.disabledColor = new Color(0.43f, 0.48f, 0.50f, 0.52f);
        colors.fadeDuration = 0.10f;
        button.colors = colors;
    }
}
