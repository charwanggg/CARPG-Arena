using TMPro;
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class DamagePopUp : WorldPopUp
{
    [SerializeField] private TextMeshProUGUI RedText;
    [SerializeField] private TextMeshProUGUI BlueText;
    [SerializeField] private TextMeshProUGUI GreenText;

    public void InitializeDamagePopUp(string damage, float duration, Vector3 worldAnchor,
        Camera worldCamera, Canvas canvas, int actualDamage = -1,
        DamageFeedbackType type = DamageFeedbackType.Damage)
    {
        float scale = actualDamage == -1
            ? 1.5f
            : 1f + Mathf.Clamp01(Mathf.InverseLerp(10, 50, actualDamage));

        RedText.gameObject.SetActive(false);
        BlueText.gameObject.SetActive(false);
        GreenText.gameObject.SetActive(false);
        TextMeshProUGUI selectedText = type == DamageFeedbackType.Healing ? GreenText : RedText;
        selectedText.gameObject.SetActive(true);
        selectedText.text = damage;

        Vector2 randomOffset = 60f * new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
        Initialize(worldAnchor, worldCamera, canvas, duration, scale, randomOffset);
    }
}
