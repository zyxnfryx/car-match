using UnityEngine;
using UnityEngine.UI;

namespace CarMatch
{
    public sealed partial class CarMatchApp
    {
        RectTransform _privacyConfirm;

        void OpenPrivacyPolicy()
        {
            ShowPrivacyConfirm();
        }

        void ShowPrivacyConfirm()
        {
            ClosePrivacyConfirm();
            var dim = Stretch(_screen, "PrivacyConfirm");
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.55f);
            dimImage.raycastTarget = true;
            _privacyConfirm = dim;

            float canvasW, canvasH;
            PrivacyCanvas(out canvasW, out canvasH);
            var panelRect = PrivacyConfirmLayout.Panel(canvasW, canvasH);
            var panel = Place(dim, "Panel", new Vector2(panelRect.X, panelRect.Y), new Vector2(panelRect.W, panelRect.H));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.16f, 0.22f, 0.42f, 0.98f);

            var titleRect = PrivacyConfirmLayout.Title(canvasW, canvasH);
            var title = Place(panel, "Title", new Vector2(titleRect.X, titleRect.Y - panelRect.Y), new Vector2(titleRect.W, titleRect.H));
            var titleText = AddText(title, SettingsCopy.PrivacyConfirm, 44, Cream, TextAnchor.MiddleCenter);
            titleText.font = ChunkyFont();
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleText.verticalOverflow = VerticalWrapMode.Overflow;

            var openRect = PrivacyConfirmLayout.Open(canvasW, canvasH);
            MakeButton(new Vector2(openRect.X, openRect.Y - panelRect.Y), new Vector2(openRect.W, openRect.H),
                new Color(0.2f, 0.7f, 0.3f, 1f), SettingsCopy.OpenButton, 42, ConfirmOpenPrivacy, "btn_green", panel, fitCaps: true)
                .gameObject.name = "PrivacyOpen";

            var cancelRect = PrivacyConfirmLayout.Cancel(canvasW, canvasH);
            MakeButton(new Vector2(cancelRect.X, cancelRect.Y - panelRect.Y), new Vector2(cancelRect.W, cancelRect.H),
                new Color(0.2f, 0.4f, 0.8f, 1f), SettingsCopy.CancelButton, 40, CancelPrivacyConfirm, "btn_blue", panel)
                .gameObject.name = "PrivacyCancel";

            dim.SetAsLastSibling();
        }

        void PrivacyCanvas(out float canvasW, out float canvasH)
        {
            canvasW = 1080f;
            canvasH = 1920f;
            var screenRt = _screen as RectTransform;
            if (screenRt != null && screenRt.rect.width > 10f && screenRt.rect.height > 10f)
            {
                canvasW = screenRt.rect.width;
                canvasH = screenRt.rect.height;
                return;
            }
            if (Screen.width > 8 && Screen.height > 8)
                PortraitFit.CanvasSize(Screen.width, Screen.height, out canvasW, out canvasH);
        }

        void ConfirmOpenPrivacy()
        {
            ClosePrivacyConfirm();
            Application.OpenURL(SettingsCopy.PrivacyUrl);
        }

        void CancelPrivacyConfirm()
        {
            ClosePrivacyConfirm();
        }

        void ClosePrivacyConfirm()
        {
            if (_privacyConfirm != null) Destroy(_privacyConfirm.gameObject);
            _privacyConfirm = null;
        }

        // Dormant until VIP / IAP ships. Settings does not wire this to a button.
        // TODO(VIP): unhide Restore Purchases in Settings when VIP / IAP ships
        void OpenRestorePurchases()
        {
            Toast(Vip.Owned ? SettingsCopy.RestoreOwned : SettingsCopy.RestoreNone);
        }
    }
}
