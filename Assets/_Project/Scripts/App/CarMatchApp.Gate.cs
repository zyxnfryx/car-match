using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CarMatch
{
    public sealed partial class CarMatchApp
    {
        RectTransform _gate;
        RectTransform _privacy;
        ParentalGate.Step _gateStep;
        Action _gatePassed;
        float _holdStarted = -1f;
        Image _holdFill;
        Text _gateStatus;
        InputField _yearField;
        Button _gateContinue;

        void OpenParentalGate(string reason, Action onPassed)
        {
            CloseParentalGate();
            HideSettingsForCover();
            _gatePassed = onPassed;
            _gateStep = ParentalGate.Step.Hold;
            _holdStarted = -1f;
            var dim = Stretch(_screen, "ParentalGate");
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.62f);
            dimImage.raycastTarget = true;
            _gate = dim;

            float canvasW, canvasH;
            GateCanvas(out canvasW, out canvasH);
            var panelRect = ParentalGateLayout.Panel(canvasW, canvasH);
            var panel = Place(dim, "Panel", Vector2.zero, new Vector2(panelRect.W, panelRect.H));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.16f, 0.22f, 0.42f, 0.98f);

            PlaceGateText(panel, "Title", ParentalGateLayout.Title(canvasW, canvasH), ParentalGate.Title, 52);
            PlaceGateText(panel, "Reason", ParentalGateLayout.Reason(canvasW, canvasH), reason, 32);
            var prompt = PlaceGateText(panel, "Prompt", ParentalGateLayout.Prompt(canvasW, canvasH), ParentalGate.HoldPrompt, 34);
            prompt.gameObject.name = "GatePrompt";

            var holdRect = ParentalGateLayout.HoldOrYear(canvasW, canvasH);
            var hold = MakeButton(new Vector2(holdRect.X, holdRect.Y), new Vector2(holdRect.W, holdRect.H),
                new Color(0.2f, 0.4f, 0.8f, 1f), ParentalGate.HoldButton, 40, null, "btn_blue", panel);
            hold.gameObject.name = "HoldConfirm";
            StripPressSquash(hold);
            var holdWatch = hold.gameObject.AddComponent<HoldConfirm>();
            holdWatch.Gate = this;

            var trackRect = ParentalGateLayout.HoldTrack(canvasW, canvasH);
            var track = Place(panel, "HoldTrack", new Vector2(trackRect.X, trackRect.Y), new Vector2(trackRect.W, trackRect.H));
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.sprite = SpriteKit.Round;
            trackImg.type = Image.Type.Sliced;
            trackImg.color = new Color(1f, 1f, 1f, 0.18f);
            trackImg.raycastTarget = false;
            var fill = Place(track, "HoldFill", Vector2.zero, track.sizeDelta);
            _holdFill = fill.gameObject.AddComponent<Image>();
            _holdFill.sprite = SpriteKit.Round;
            _holdFill.type = Image.Type.Sliced;
            _holdFill.color = new Color(0.98f, 0.78f, 0.25f, 1f);
            _holdFill.raycastTarget = false;
            SetHoldFill(0f);

            var yearRect = ParentalGateLayout.HoldOrYear(canvasW, canvasH);
            float yearW = yearRect.W > 420f ? 420f : yearRect.W;
            _yearField = MakeYearField(panel, new Vector2(yearRect.X, yearRect.Y), new Vector2(yearW, yearRect.H));
            _yearField.gameObject.SetActive(false);

            var statusRect = ParentalGateLayout.Status(canvasW, canvasH);
            var status = Place(panel, "Status", new Vector2(statusRect.X, statusRect.Y), new Vector2(statusRect.W, statusRect.H));
            _gateStatus = AddText(status, "", 30, new Color(0.98f, 0.82f, 0.38f, 1f), TextAnchor.MiddleCenter);
            _gateStatus.font = ChunkyFont();
            _gateStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            _gateStatus.verticalOverflow = VerticalWrapMode.Truncate;

            var contRect = ParentalGateLayout.Continue(canvasW, canvasH);
            _gateContinue = MakeButton(new Vector2(contRect.X, contRect.Y), new Vector2(contRect.W, contRect.H),
                new Color(0.2f, 0.7f, 0.3f, 1f), ParentalGate.ContinueButton, 40, SubmitParentalYear, "btn_green", panel);
            _gateContinue.gameObject.name = "GateContinue";
            StripPressSquash(_gateContinue);
            _gateContinue.gameObject.SetActive(false);

            var cancelRect = ParentalGateLayout.Cancel(canvasW, canvasH);
            var cancel = MakeButton(new Vector2(cancelRect.X, cancelRect.Y), new Vector2(cancelRect.W, cancelRect.H),
                new Color(0.2f, 0.4f, 0.8f, 1f), ParentalGate.CancelButton, 38, CancelParentalGate, "btn_blue", panel);
            cancel.gameObject.name = "GateCancel";
            StripPressSquash(cancel);
            dim.SetAsLastSibling();
        }

        Text PlaceGateText(RectTransform panel, string name, GateRect rect, string value, int size)
        {
            var rt = Place(panel, name, new Vector2(rect.X, rect.Y), new Vector2(rect.W, rect.H));
            var text = AddText(rt, value, size, Cream, TextAnchor.MiddleCenter);
            text.font = ChunkyFont();
            return text;
        }

        static void StripPressSquash(Button button)
        {
            if (button == null) return;
            var squash = button.GetComponent<PressSquash>();
            if (squash != null) Destroy(squash);
        }

        void GateCanvas(out float canvasW, out float canvasH)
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

        InputField MakeYearField(RectTransform panel, Vector2 pos, Vector2 size)
        {
            var rt = Place(panel, "YearField", pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.10f, 0.13f, 0.26f, 1f);
            var field = rt.gameObject.AddComponent<InputField>();
            var textRt = Place(rt, "Text", Vector2.zero, size - new Vector2(36f, 20f));
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = ChunkyFont();
            text.fontSize = 48;
            text.color = Cream;
            text.alignment = TextAnchor.MiddleCenter;
            text.supportRichText = false;
            var phRt = Place(rt, "Placeholder", Vector2.zero, size - new Vector2(36f, 20f));
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = ChunkyFont();
            ph.fontSize = 40;
            ph.color = new Color(0.85f, 0.88f, 0.95f, 0.55f);
            ph.alignment = TextAnchor.MiddleCenter;
            ph.text = ParentalGate.YearPlaceholder;
            field.textComponent = text;
            field.placeholder = ph;
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 4;
            field.lineType = InputField.LineType.SingleLine;
            field.onValueChanged.AddListener(delegate { ShowGateContinue(); });
            var select = rt.gameObject.AddComponent<YearFieldFocus>();
            select.Gate = this;
            return field;
        }

        internal void BeginHold()
        {
            if (_gate == null || _gateStep != ParentalGate.Step.Hold) return;
            _holdStarted = Time.unscaledTime;
        }

        internal void EndHold()
        {
            if (_gate == null || _gateStep != ParentalGate.Step.Hold) return;
            float held = _holdStarted < 0f ? 0f : Time.unscaledTime - _holdStarted;
            _holdStarted = -1f;
            if (ParentalGate.HoldComplete(held)) AdvanceGateToYear();
            else
            {
                SetHoldFill(0f);
                if (_gateStatus != null) _gateStatus.text = ParentalGate.HoldIncomplete;
            }
        }

        void TickParentalGate()
        {
            if (_gate == null || _gateStep != ParentalGate.Step.Hold || _holdStarted < 0f) return;
            float held = Time.unscaledTime - _holdStarted;
            SetHoldFill(Mathf.Clamp01(held / ParentalGate.HoldSeconds));
            if (ParentalGate.HoldComplete(held)) AdvanceGateToYear();
        }

        void SetHoldFill(float k)
        {
            if (_holdFill == null) return;
            var rt = _holdFill.rectTransform;
            var parent = rt.parent as RectTransform;
            float w = parent != null ? parent.sizeDelta.x : 560f;
            float h = parent != null ? parent.sizeDelta.y : 22f;
            rt.sizeDelta = new Vector2(Mathf.Max(8f, w * Mathf.Clamp01(k)), h);
            rt.anchoredPosition = new Vector2(-w * 0.5f + rt.sizeDelta.x * 0.5f, 0f);
        }

        void AdvanceGateToYear()
        {
            if (_gate == null) return;
            _gateStep = ParentalGate.Step.Year;
            _holdStarted = -1f;
            SetHoldFill(1f);
            var promptText = _gate.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < promptText.Length; i++)
            {
                if (promptText[i] != null && promptText[i].text == ParentalGate.HoldPrompt)
                    promptText[i].text = ParentalGate.YearPrompt;
            }
            var hold = _gate.Find("Panel/HoldConfirm");
            if (hold != null) hold.gameObject.SetActive(false);
            var track = _gate.Find("Panel/HoldTrack");
            if (track != null) track.gameObject.SetActive(false);
            if (_yearField != null)
            {
                _yearField.gameObject.SetActive(true);
                _yearField.text = "";
                _yearField.ActivateInputField();
            }
            ShowGateContinue();
            if (_gateStatus != null) _gateStatus.text = "";
        }

        void ShowGateContinue()
        {
            if (_gateContinue == null && _gate != null)
            {
                var found = _gate.Find("Panel/GateContinue");
                if (found != null) _gateContinue = found.GetComponent<Button>();
            }
            if (_gateContinue == null) return;
            _gateContinue.gameObject.SetActive(true);
            _gateContinue.interactable = true;
        }

        void SubmitParentalYear()
        {
            if (_gate == null || _gateStep != ParentalGate.Step.Year) return;
            string typed = _yearField != null ? _yearField.text : "";
            int yearNow = DateTime.Now.Year;
            if (!ParentalGate.AcceptYear(typed, yearNow))
            {
                if (_gateStatus != null) _gateStatus.text = ParentalGate.YearRejected;
                ShowGateContinue();
                if (_yearField != null)
                {
                    _yearField.text = "";
                    _yearField.ActivateInputField();
                }
                ShowGateContinue();
                return;
            }
            _gateStep = ParentalGate.Step.Passed;
            var done = _gatePassed;
            CloseParentalGate();
            if (done != null) done();
        }

        void CancelParentalGate()
        {
            CloseParentalGate();
            RestoreSettingsAfterCover();
        }

        void CloseParentalGate()
        {
            if (_gate != null) Destroy(_gate.gameObject);
            _gate = null;
            _gatePassed = null;
            _holdFill = null;
            _gateStatus = null;
            _yearField = null;
            _gateContinue = null;
            _holdStarted = -1f;
            _gateStep = ParentalGate.Step.Hold;
        }

        void OpenPrivacyPolicy()
        {
            OpenParentalGate(ParentalGate.PrivacyTitle, ShowPrivacyPanel);
        }

        void ShowPrivacyPanel()
        {
            ClosePrivacyPanel();
            HideSettingsForCover();
            var dim = Stretch(_screen, "PrivacyPanel");
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.62f);
            dimImage.raycastTarget = true;
            _privacy = dim;
            float canvasW, canvasH;
            GateCanvas(out canvasW, out canvasH);
            float panelW = ParentalGateLayout.PanelWidth(canvasW);
            var panel = Place(dim, "Panel", new Vector2(0f, 20f), new Vector2(panelW, 780f));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.16f, 0.22f, 0.42f, 0.98f);
            var title = Place(panel, "Title", new Vector2(0f, 300f), new Vector2(panelW - 60f, 90f));
            var titleText = AddText(title, ParentalGate.PrivacyTitle, 52, Cream, TextAnchor.MiddleCenter);
            titleText.font = ChunkyFont();
            var body = Place(panel, "Body", new Vector2(0f, 40f), new Vector2(panelW - 90f, 360f));
            var bodyText = AddText(body, ParentalGate.PrivacyBody, 32, Cream, TextAnchor.UpperCenter);
            bodyText.font = ChunkyFont();
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            MakeButton(new Vector2(0f, -280f), new Vector2(300f, 110f), new Color(0.2f, 0.7f, 0.3f, 1f),
                "Close", 42, ClosePrivacyPanel, "btn_green", panel);
            dim.SetAsLastSibling();
        }

        void ClosePrivacyPanel()
        {
            bool hadPrivacy = _privacy != null;
            if (hadPrivacy) Destroy(_privacy.gameObject);
            _privacy = null;
            if (hadPrivacy && _gate == null) RestoreSettingsAfterCover();
        }

        void HideSettingsForCover()
        {
            if (_settings != null) _settings.gameObject.SetActive(false);
        }

        void RestoreSettingsAfterCover()
        {
            // Rebuild the same Sound / Privacy / Restore / Close set as a fresh open.
            // Showing a hidden panel is not enough if a cover transition dropped buttons.
            if (_settings == null) return;
            Destroy(_settings.gameObject);
            _settings = null;
            OpenSettings();
        }

        void OpenRestorePurchases()
        {
            OpenParentalGate(ParentalGate.RestoreTitle, FinishRestorePurchases);
        }

        void FinishRestorePurchases()
        {
            RestoreSettingsAfterCover();
            Toast(Vip.Owned ? ParentalGate.RestoreOwned : ParentalGate.RestoreNone);
        }

        internal void KeepContinueVisible()
        {
            if (_gateStep == ParentalGate.Step.Year) ShowGateContinue();
        }

        sealed class YearFieldFocus : MonoBehaviour, ISelectHandler
        {
            public CarMatchApp Gate;

            public void OnSelect(BaseEventData e)
            {
                if (Gate != null) Gate.KeepContinueVisible();
            }
        }

        sealed class HoldConfirm : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public CarMatchApp Gate;

            public void OnPointerDown(PointerEventData e)
            {
                if (Gate != null) Gate.BeginHold();
            }

            public void OnPointerUp(PointerEventData e)
            {
                if (Gate != null) Gate.EndHold();
            }

            public void OnPointerExit(PointerEventData e)
            {
                if (Gate != null) Gate.EndHold();
            }
        }
    }
}
