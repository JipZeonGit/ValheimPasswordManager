using System;
using System.Reflection;
using HarmonyLib;
using GUIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimPasswordManager.Data;
using ValheimPasswordManager.Services;

namespace ValheimPasswordManager.UI
{
    public sealed class PasswordDialogController
    {
        private const float DrawerPadding = 8f;
        private const float RowHeight = 34f;
        private const int MaxVisibleRows = 8;
        private const float ToggleWidth = 32f;

        private static readonly MethodInfo OriginalOnPasswordEntered =
            AccessTools.Method(typeof(ZNet), "OnPasswordEntered");

        private static readonly FieldInfo PasswordDialogField =
            AccessTools.Field(typeof(ZNet), "m_passwordDialog");

        private static readonly FieldInfo ServerPasswordBackingField =
            AccessTools.Field(typeof(FejdStartup), "<ServerPassword>k__BackingField");

        private readonly PasswordStorageService _storage;

        private RectTransform _dialogRoot;
        private GuiInputField _inputField;
        private Button _toggleButton;
        private RectTransform _drawerRoot;
        private RectTransform _contentRoot;
        private ScrollRect _scrollRect;
        private bool _drawerVisible;
        private bool _allowOriginalSubmit;
        private bool _promptOpen;
        private string _pendingPassword;
        private ZNet _pendingZNet;

        public PasswordDialogController(PasswordStorageService storage)
        {
            _storage = storage;
        }

        public void OnPasswordDialogShown(ZNet znet)
        {
            try
            {
                ClearServerPasswordCache();

                var dialog = PasswordDialogField?.GetValue(znet) as RectTransform;
                if (dialog == null)
                {
                    Plugin.Log.LogWarning("Password dialog root not found; skipping UI injection.");
                    return;
                }

                EnsureInjected(dialog);
                dialog.gameObject.SetActive(true);
                RefreshRows();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Failed to enhance password dialog safely: {ex}");
            }
        }

        public bool ShouldAllowOriginalSubmit(ZNet znet, string password)
        {
            if (_allowOriginalSubmit)
            {
                _allowOriginalSubmit = false;
                return true;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                return true;
            }

            CloseDrawer();

            if (_storage.Contains(password))
            {
                _storage.Touch(password);
                return true;
            }

            if (_promptOpen && string.Equals(_pendingPassword, password, StringComparison.Ordinal) && ReferenceEquals(_pendingZNet, znet))
            {
                return false;
            }

            _promptOpen = true;
            _pendingPassword = password;
            _pendingZNet = znet;
            SetDialogVisible(false);

            var headerText = Plugin.ModLocalization?.GetSavePasswordPromptForCurrentLanguage() ?? "Save this password?";

            // UnifiedPopup callbacks do not auto-close the popup, so each branch must pop it
            // explicitly before continuing the original connection flow.
            UnifiedPopup.Push(new YesNoPopup(
                headerText,
                string.Empty,
                () => ContinuePendingSubmission(savePassword: true),
                () => ContinuePendingSubmission(savePassword: false),
                false));

            return false;
        }

        private void ContinuePendingSubmission(bool savePassword)
        {
            try
            {
                UnifiedPopup.Pop();

                var password = _pendingPassword;
                var znet = _pendingZNet;

                _promptOpen = false;
                _pendingPassword = null;
                _pendingZNet = null;

                if (znet == null || string.IsNullOrWhiteSpace(password))
                {
                    SetDialogVisible(true);
                    return;
                }

                if (savePassword)
                {
                    _storage.Upsert(password);
                    RefreshRows();
                }

                ClearServerPasswordCache();
                _allowOriginalSubmit = true;
                OriginalOnPasswordEntered?.Invoke(znet, new object[] { password });
                ClearServerPasswordCache();
            }
            catch (Exception ex)
            {
                _promptOpen = false;
                Plugin.Log.LogWarning($"Failed to continue password submission safely: {ex}");
                SetDialogVisible(true);
            }
        }

        private void EnsureInjected(RectTransform dialogRoot)
        {
            if (_dialogRoot == dialogRoot && _toggleButton != null && _drawerRoot != null)
            {
                return;
            }

            _dialogRoot = dialogRoot;
            _inputField = dialogRoot.GetComponentInChildren<GuiInputField>(true);
            if (_inputField == null)
            {
                Plugin.Log.LogWarning("Password dialog input field not found; cannot inject password manager UI.");
                return;
            }

            var inputRect = _inputField.transform as RectTransform;
            if (inputRect == null)
            {
                Plugin.Log.LogWarning("Password input field has no RectTransform; cannot inject password manager UI.");
                return;
            }

            if (_toggleButton == null)
            {
                _toggleButton = BuildToggleButton(inputRect);
            }

            if (_drawerRoot == null)
            {
                BuildDrawer(inputRect);
            }

            CloseDrawer();
        }

        private Button BuildToggleButton(RectTransform inputRect)
        {
            var buttonObject = new GameObject("PasswordManagerToggle", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(inputRect, false);

            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(1f, 0f);
            buttonRect.anchorMax = new Vector2(1f, 1f);
            buttonRect.pivot = new Vector2(1f, 0.5f);
            buttonRect.sizeDelta = new Vector2(ToggleWidth, -4f);
            buttonRect.anchoredPosition = new Vector2(-2f, 0f);

            var buttonImage = buttonObject.GetComponent<Image>();
            CopyImageStyle(FindBestImageTemplate(inputRect), buttonImage, new Color(0.34f, 0.27f, 0.2f, 0.95f));

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(ToggleDrawer);

            BuildTriangleIcon(buttonObject.transform);
            return button;
        }

        private void BuildDrawer(RectTransform inputRect)
        {
            var parentRect = inputRect.parent as RectTransform;
            if (parentRect == null)
            {
                parentRect = _dialogRoot;
            }

            var drawerObject = new GameObject("PasswordManagerDrawer", typeof(RectTransform), typeof(Image));
            drawerObject.transform.SetParent(parentRect, false);

            _drawerRoot = drawerObject.GetComponent<RectTransform>();
            _drawerRoot.anchorMin = inputRect.anchorMin;
            _drawerRoot.anchorMax = inputRect.anchorMax;
            _drawerRoot.pivot = new Vector2(inputRect.pivot.x, 1f);
            _drawerRoot.sizeDelta = new Vector2(Mathf.Max(220f, inputRect.rect.width), 0f);
            _drawerRoot.anchoredPosition = inputRect.anchoredPosition + new Vector2(0f, -inputRect.rect.height - 8f);

            var drawerImage = drawerObject.GetComponent<Image>();
            CopyImageStyle(FindBestImageTemplate(_dialogRoot), drawerImage, new Color(0.29f, 0.19f, 0.12f, 0.97f));

            var viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObject.transform.SetParent(drawerObject.transform, false);

            var viewportRect = viewportObject.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(DrawerPadding, DrawerPadding);
            viewportRect.offsetMax = new Vector2(-DrawerPadding, -DrawerPadding);

            var viewportImage = viewportObject.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0.03f);

            var contentObject = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObject.transform.SetParent(viewportObject.transform, false);

            _contentRoot = contentObject.GetComponent<RectTransform>();
            _contentRoot.anchorMin = new Vector2(0f, 1f);
            _contentRoot.anchorMax = new Vector2(1f, 1f);
            _contentRoot.pivot = new Vector2(0.5f, 1f);
            _contentRoot.offsetMin = Vector2.zero;
            _contentRoot.offsetMax = Vector2.zero;

            var layout = contentObject.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 2f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = contentObject.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect = drawerObject.AddComponent<ScrollRect>();
            _scrollRect.viewport = viewportRect;
            _scrollRect.content = _contentRoot;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.scrollSensitivity = Plugin.GetPasswordListScrollSpeed();
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
        }

        private void RefreshRows()
        {
            if (_contentRoot == null)
            {
                return;
            }

            foreach (Transform child in _contentRoot)
            {
                UnityEngine.Object.Destroy(child.gameObject);
            }

            var entries = _storage.GetEntries();
            foreach (var entry in entries)
            {
                BuildRow(entry);
            }

            if (_toggleButton != null)
            {
                _toggleButton.interactable = entries.Count > 0;
            }

            UpdateDrawerHeight(entries.Count);

            if (_scrollRect != null)
            {
                _scrollRect.scrollSensitivity = Plugin.GetPasswordListScrollSpeed();
                LayoutRebuilder.ForceRebuildLayoutImmediate(_drawerRoot);
                _scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void BuildRow(SavedPasswordEntry entry)
        {
            var rowObject = new GameObject("PasswordRow", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            rowObject.transform.SetParent(_contentRoot, false);

            var rowRect = rowObject.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(0f, RowHeight);

            var rowLayout = rowObject.GetComponent<LayoutElement>();
            rowLayout.preferredHeight = RowHeight;

            var rowImage = rowObject.GetComponent<Image>();
            CopyImageStyle(FindBestImageTemplate(_inputField.transform), rowImage, new Color(0.21f, 0.14f, 0.09f, 0.96f));

            var rowButton = rowObject.GetComponent<Button>();
            rowButton.targetGraphic = rowImage;
            rowButton.onClick.AddListener(() =>
            {
                SetInputText(entry.password);
                CloseDrawer();
            });

            var textObject = new GameObject("Password", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(rowObject.transform, false);

            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(12f, 0f);
            textRect.offsetMax = new Vector2(-42f, 0f);

            var text = textObject.GetComponent<TextMeshProUGUI>();
            CopyTextStyle(FindInputTextTemplate(_dialogRoot), text);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.text = entry.password;

            var deleteObject = new GameObject("DeleteButton", typeof(RectTransform), typeof(Image), typeof(Button));
            deleteObject.transform.SetParent(rowObject.transform, false);

            var deleteRect = deleteObject.GetComponent<RectTransform>();
            deleteRect.anchorMin = new Vector2(1f, 0.5f);
            deleteRect.anchorMax = new Vector2(1f, 0.5f);
            deleteRect.pivot = new Vector2(1f, 0.5f);
            deleteRect.sizeDelta = new Vector2(28f, 28f);
            deleteRect.anchoredPosition = new Vector2(-6f, 0f);

            var deleteImage = deleteObject.GetComponent<Image>();
            deleteImage.color = new Color(0.2f, 0.05f, 0.05f, 0.55f);

            var deleteButton = deleteObject.GetComponent<Button>();
            deleteButton.targetGraphic = deleteImage;
            deleteButton.onClick.AddListener(() =>
            {
                _storage.Remove(entry.password);
                RefreshRows();
            });

            BuildTrashCanIcon(deleteObject.transform);
        }

        private void SetInputText(string password)
        {
            if (_inputField == null)
            {
                return;
            }

            _inputField.text = password ?? string.Empty;
            _inputField.ActivateInputField();
        }

        private void ToggleDrawer()
        {
            if (_drawerRoot == null)
            {
                return;
            }

            if (_drawerVisible)
            {
                CloseDrawer();
            }
            else
            {
                OpenDrawer();
            }
        }

        private void OpenDrawer()
        {
            if (_drawerRoot == null || (_toggleButton != null && !_toggleButton.interactable))
            {
                return;
            }

            _drawerVisible = true;
            _drawerRoot.gameObject.SetActive(true);

            if (_scrollRect != null)
            {
                _scrollRect.scrollSensitivity = Plugin.GetPasswordListScrollSpeed();
                LayoutRebuilder.ForceRebuildLayoutImmediate(_drawerRoot);
                _scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void CloseDrawer()
        {
            _drawerVisible = false;
            if (_drawerRoot != null)
            {
                _drawerRoot.gameObject.SetActive(false);
            }
        }

        private void UpdateDrawerHeight(int count)
        {
            if (_drawerRoot == null)
            {
                return;
            }

            var visibleRows = Mathf.Clamp(count, 0, MaxVisibleRows);
            var height = visibleRows <= 0 ? 0f : visibleRows * RowHeight + (Mathf.Max(0, visibleRows - 1) * 2f) + DrawerPadding * 2f;
            _drawerRoot.sizeDelta = new Vector2(_drawerRoot.sizeDelta.x, height);

            if (count <= 0)
            {
                CloseDrawer();
            }
        }

        private void SetDialogVisible(bool visible)
        {
            if (_dialogRoot != null)
            {
                _dialogRoot.gameObject.SetActive(visible);
            }
        }

        private static void ClearServerPasswordCache()
        {
            ServerPasswordBackingField?.SetValue(null, string.Empty);
        }

        private static Image FindBestImageTemplate(Component root)
        {
            if (root == null)
            {
                return null;
            }

            var image = root.GetComponent<Image>();
            if (image != null)
            {
                return image;
            }

            return root.GetComponentInChildren<Image>(true);
        }

        private static TMP_Text FindInputTextTemplate(Component root)
        {
            if (root == null)
            {
                return null;
            }

            return root.GetComponentInChildren<TMP_Text>(true);
        }

        private static void BuildTriangleIcon(Transform parent)
        {
            var iconRoot = new GameObject("ArrowIcon", typeof(RectTransform));
            iconRoot.transform.SetParent(parent, false);

            var iconRect = iconRoot.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;

            var iconColor = new Color(0.82f, 0.72f, 0.52f, 1f);
            CreateIconPart(iconRoot.transform, "Top", new Vector2(0.5f, 0.60f), new Vector2(14f, 2f), iconColor);
            CreateIconPart(iconRoot.transform, "Middle", new Vector2(0.5f, 0.48f), new Vector2(10f, 2f), iconColor);
            CreateIconPart(iconRoot.transform, "Bottom", new Vector2(0.5f, 0.36f), new Vector2(6f, 2f), iconColor);
        }

        private static void BuildTrashCanIcon(Transform parent)
        {
            var iconRoot = new GameObject("DeleteIcon", typeof(RectTransform));
            iconRoot.transform.SetParent(parent, false);

            var iconRect = iconRoot.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;

            var iconColor = new Color(0.86f, 0.25f, 0.25f, 1f);
            CreateIconPart(iconRoot.transform, "Body", new Vector2(0.5f, 0.38f), new Vector2(10f, 12f), iconColor);
            CreateIconPart(iconRoot.transform, "Lid", new Vector2(0.5f, 0.68f), new Vector2(13f, 2f), iconColor);
            CreateIconPart(iconRoot.transform, "Handle", new Vector2(0.5f, 0.79f), new Vector2(5f, 2f), iconColor);
            CreateIconPart(iconRoot.transform, "LeftLine", new Vector2(0.37f, 0.38f), new Vector2(1f, 8f), new Color(0.45f, 0.09f, 0.09f, 0.85f));
            CreateIconPart(iconRoot.transform, "CenterLine", new Vector2(0.5f, 0.38f), new Vector2(1f, 8f), new Color(0.45f, 0.09f, 0.09f, 0.85f));
            CreateIconPart(iconRoot.transform, "RightLine", new Vector2(0.63f, 0.38f), new Vector2(1f, 8f), new Color(0.45f, 0.09f, 0.09f, 0.85f));
        }

        private static void CreateIconPart(Transform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            var partObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            partObject.transform.SetParent(parent, false);

            var rect = partObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            var image = partObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void CopyImageStyle(Image source, Image target, Color fallbackColor)
        {
            if (target == null)
            {
                return;
            }

            if (source != null)
            {
                target.sprite = source.sprite;
                target.type = source.type;
                target.material = source.material;
                target.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
                target.color = source.color;
            }
            else
            {
                target.color = fallbackColor;
            }

            if (target.color.a <= 0.01f)
            {
                target.color = fallbackColor;
            }
        }

        private static void CopyTextStyle(TMP_Text source, TMP_Text target)
        {
            if (target == null)
            {
                return;
            }

            if (source != null)
            {
                target.font = source.font;
                target.fontSharedMaterial = source.fontSharedMaterial;
                target.fontSize = source.fontSize;
                target.color = source.color;
                target.enableAutoSizing = false;
                target.richText = false;
            }
            else
            {
                target.fontSize = 18f;
                target.color = Color.white;
            }
        }
    }
}
