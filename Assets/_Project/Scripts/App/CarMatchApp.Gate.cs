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

        void OpenParentalGate(string reason, Action onPassed)
        {
            CloseParentalGate();
            _gatePassed = onPassed;
            _gateStep = ParentalGate.Step.Hold;
            _holdStarted = -1f;
            var dim = Place(_screen, "ParentalGate", Vector2.zero, new Vector2(4000f, 4000f));
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.62f);
            dimImage.raycastTarget = true;
            _gate = dim;

            float panelW = 820f;
            var screenRt = _screen as RectTransform;
            if (screenRt != null && screenRt.rect.width > 10f)
                panelW = Mathf.Min(820f, screenRt.rect.width - 48f);
            var panel = Place(dim, "Panel", new Vector2(0f, 20f), new Vector2(panelW, 860f));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.16f, 0.22f, 0.42f, 0.98f);

            var title = Place(panel, "Title", new Vector2(0f, 340f), new Vector2(panelW - 60f, 90f));
            var titleText = AddText(title, ParentalGate.Title, 52, Cream, TextAnchor.MiddleCenter);
            titleText.font = ChunkyFont();

            var reasonRt = Place(panel, "Reason", new Vector2(0f, 250f), new Vector2(panelW - 80f, 70f));
            var reasonText = AddText(reasonRt, reason, 32, Cream, TextAnchor.MiddleCenter);
            reasonText.font = ChunkyFont();

            var prompt = Place(panel, "Prompt", new Vector2(0f, 160f), new Vector2(panelW - 80f, 80f));
            var promptText = AddText(prompt, ParentalGate.HoldPrompt, 34, Cream, TextAnchor.MiddleCenter);
            promptText.font = ChunkyFont();
            promptText.gameObject.name = "GatePrompt";

            var hold = MakeButton(new Vector2(0f, 20f), new Vector2(Mathf.Min(600f, panelW - 80f), 130f),
                new Color(0.2f, 0.4f, 0.8f, 1f), ParentalGate.HoldButton, 40, null, "btn_blue", panel);
            hold.gameObject.name = "HoldConfirm";
            var squash = hold.GetComponent<PressSquash>();
            if (squash != null) Destroy(squash);
            var holdWatch = hold.gameObject.AddComponent<HoldConfirm>();
            holdWatch.Gate = this;

            var track = Place(panel, "HoldTrack", new Vector2(0f, -80f), new Vector2(Mathf.Min(560f, panelW - 120f), 22f));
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

            _yearField = MakeYearField(panel, new Vector2(0f, 20f), new Vector2(Mathf.Min(420f, panelW - 120f), 110f));
            _yearField.gameObject.SetActive(false);

            var status = Place(panel, "Status", new Vector2(0f, -150f), new Vector2(panelW - 80f, 70f));
            _gateStatus = AddText(status, "", 30, new Color(0.98f, 0.82f, 0.38f, 1f), TextAnchor.MiddleCenter);
            _gateStatus.font = ChunkyFont();

            MakeButton(new Vector2(0f, -250f), new Vector2(360f, 110f), new Color(0.2f, 0.7f, 0.3f, 1f),
                ParentalGate.ContinueButton, 40, SubmitParentalYear, "btn_green", panel).gameObject.name = "GateContinue";
            var cont = panel.Find("GateContinue");
            if (cont != null) cont.gameObject.SetActive(false);

            MakeButton(new Vector2(0f, -370f), new Vector2(300f, 100f), new Color(0.2f, 0.4f, 0.8f, 1f),
                ParentalGate.CancelButton, 38, CloseParentalGate, "btn_blue", panel);
            dim.SetAsLastSibling();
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
            var prompt = _gate.Find("Panel/Prompt/Text");
            if (prompt == null) prompt = _gate.Find("Panel/GatePrompt");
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
            var cont = _gate.Find("Panel/GateContinue");
            if (cont != null) cont.gameObject.SetActive(true);
            if (_gateStatus != null) _gateStatus.text = "";
        }

        void SubmitParentalYear()
        {
            if (_gate == null || _gateStep != ParentalGate.Step.Year) return;
            string typed = _yearField != null ? _yearField.text : "";
            int yearNow = DateTime.Now.Year;
            if (!ParentalGate.AcceptYear(typed, yearNow))
            {
                if (_gateStatus != null) _gateStatus.text = ParentalGate.YearRejected;
                if (_yearField != null)
                {
                    _yearField.text = "";
                    _yearField.ActivateInputField();
                }
                return;
            }
            _gateStep = ParentalGate.Step.Passed;
            var done = _gatePassed;
            CloseParentalGate();
            if (done != null) done();
        }

        void CloseParentalGate()
        {
            if (_gate != null) Destroy(_gate.gameObject);
            _gate = null;
            _gatePassed = null;
            _holdFill = null;
            _gateStatus = null;
            _yearField = null;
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
            var dim = Place(_screen, "PrivacyPanel", Vector2.zero, new Vector2(4000f, 4000f));
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.62f);
            dimImage.raycastTarget = true;
            _privacy = dim;
            float panelW = 820f;
            var screenRt = _screen as RectTransform;
            if (screenRt != null && screenRt.rect.width > 10f)
                panelW = Mathf.Min(820f, screenRt.rect.width - 48f);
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
            if (_privacy != null) Destroy(_privacy.gameObject);
            _privacy = null;
        }

        void OpenRestorePurchases()
        {
            OpenParentalGate(ParentalGate.RestoreTitle, FinishRestorePurchases);
        }

        void FinishRestorePurchases()
        {
            Toast(Vip.Owned ? ParentalGate.RestoreOwned : ParentalGate.RestoreNone);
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
