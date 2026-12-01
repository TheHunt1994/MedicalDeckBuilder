using MedicalDeck.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MedicalDeck.UI
{
    public class FamilyMemberView : MonoBehaviour
    {
        [SerializeField] private Text nameText;
        [SerializeField] private Text healthText;
        [SerializeField] private Text infectionText;
        [SerializeField] private Text buffText;
        [SerializeField] private Image artImage;          // leave blank — artist fills this
        [SerializeField] private Image infectionOverlayImage; // leave blank — artist supplies green tint
        [SerializeField] private GameObject highlightObject;
        [SerializeField] private GameObject deadOverlayObject;
        [SerializeField] private Button selectButton;
        [SerializeField] private Text effectText;

        private FamilyMember member;
        private MatchManager match;
        private Image highlightImage;
        private Coroutine effectRoutine;

        public FamilyMember Member => member;

        private void Awake()
        {
            if (selectButton == null) selectButton = GetComponent<Button>();
            selectButton.onClick.AddListener(HandleClicked);
            if (artImage != null) artImage.preserveAspect = true;
            if (highlightObject != null) highlightImage = highlightObject.GetComponent<Image>();
        }

        public void Bind(FamilyMember familyMember)
        {
            member = familyMember;
            match = FindFirstObjectByType<MatchManager>();
            member.OnStatsChanged -= HandleStatsChanged;
            member.OnStatsChanged += HandleStatsChanged;
            member.OnDeath -= HandleDeath;
            member.OnDeath += HandleDeath;
            member.OnEffectText -= HandleEffectText;
            member.OnEffectText += HandleEffectText;
            Refresh();
        }

        private void HandleStatsChanged(FamilyMember m) => Refresh();
        private void HandleDeath(FamilyMember m) => Refresh();

        private void Refresh()
        {
            if (member == null) return;
            if (nameText != null) nameText.text = member.Data.memberName;
            if (healthText != null) healthText.text = $"{member.CurrentHealth}/{member.Data.maxHealth}";
            if (infectionText != null) infectionText.text = member.Infection > 0 ? $"☣ {member.Infection}" : "";
            if (buffText != null)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var buff in member.Buffs)
                    sb.Append($"[{buff.buffId} +{buff.amount} ({buff.remainingRounds})] ");
                buffText.text = sb.ToString();
            }
            if (artImage != null) artImage.sprite = member.StageArt;
            if (infectionOverlayImage != null)
            {
                infectionOverlayImage.gameObject.SetActive(member.Infection > 0);
            }
            if (deadOverlayObject != null) deadOverlayObject.SetActive(member.IsDead);
            SetHighlighted(false);
        }

        public void SetHighlighted(bool on)
        {
            if (highlightObject == null) return;
            highlightObject.SetActive(on);
            if (highlightImage != null) highlightImage.color = new Color(1f, 0.9f, 0.2f, 0.35f);
        }

        public void SetTargetableHighlight(bool on)
        {
            if (highlightObject == null) return;
            highlightObject.SetActive(on);
            if (highlightImage != null) highlightImage.color = new Color(1f, 0.15f, 0.15f, 0.5f);
        }

        public void SetTargetHighlight(bool on, bool valid)
        {
            if (highlightObject == null) return;
            highlightObject.SetActive(on);
            if (highlightImage != null)
                highlightImage.color = valid ? new Color(0.3f, 1f, 0.4f, 0.45f) : new Color(1f, 0.15f, 0.15f, 0.5f);
        }

        private void HandleEffectText(string text, Color color) => ShowEffectText(text, color);

        public void ShowEffectText(string text, Color color)
        {
            if (effectText == null) return;
            effectText.text = text;
            effectText.color = color;
            effectText.gameObject.SetActive(true);
            if (effectRoutine != null) StopCoroutine(effectRoutine);
            effectRoutine = StartCoroutine(FloatEffectText());
        }

        private System.Collections.IEnumerator FloatEffectText()
        {
            var rect = (RectTransform)effectText.transform;
            Vector2 start = rect.anchoredPosition;
            float duration = 1f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                rect.anchoredPosition = start + new Vector2(0f, 60f * k);
                var c = effectText.color;
                c.a = 1f - k;
                effectText.color = c;
                yield return null;
            }
            effectText.gameObject.SetActive(false);
        }

        private void HandleClicked()
        {
            if (member == null || match == null) return;
            match.SelectTarget(member);
            if (!member.IsDead) SetHighlighted(true);
        }
    }
}