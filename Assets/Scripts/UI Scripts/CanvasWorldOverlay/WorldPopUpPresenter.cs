using UnityEngine;

public class WorldPopUpPresenter : MonoBehaviour
{
    [SerializeField] private DamagePopUp damagePopUp;
    [SerializeField] private StatusPopUp statusPopUp;
    [SerializeField] private ActionCountPopUp actionCountPopUp;

    private DuelManager duelManager;
    private Camera worldCamera;
    private Canvas canvas;

    public void Initialize(DuelManager manager, Camera camera, Canvas parentCanvas)
    {
        Unsubscribe();
        duelManager = manager;
        worldCamera = camera;
        canvas = parentCanvas;

        duelManager.OnCharacterTakeDamage += ShowDamage;
        duelManager.OnCharacterSpecialDamageFeedback += ShowSpecialDamage;
        duelManager.OnCharacterReceiveStatus += ShowStatus;
        duelManager.OnCharacterSpecialStatus += ShowSpecialStatus;
        duelManager.OnCharacterActionCountAffected += ShowActionCount;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (duelManager == null) return;
        duelManager.OnCharacterTakeDamage -= ShowDamage;
        duelManager.OnCharacterSpecialDamageFeedback -= ShowSpecialDamage;
        duelManager.OnCharacterReceiveStatus -= ShowStatus;
        duelManager.OnCharacterSpecialStatus -= ShowSpecialStatus;
        duelManager.OnCharacterActionCountAffected -= ShowActionCount;
    }

    private void ShowDamage(Actor actor, int amount)
    {
        DamagePopUp popup = Instantiate(damagePopUp, transform);
        popup.InitializeDamagePopUp(amount.ToString(), 1f,
            actor.ObjectTransform.position + Vector3.up * 3f,
            worldCamera, canvas, amount);
    }

    private void ShowSpecialDamage(ITargetable target, string text, DamageFeedbackType type)
    {
        DamagePopUp popup = Instantiate(damagePopUp, transform);
        popup.InitializeDamagePopUp(text, 1f,
            target.ObjectTransform.position + Vector3.up * 3f,
            worldCamera, canvas, -1, type);
    }

    private void ShowStatus(Actor actor, Buff buff)
    {
        if (string.IsNullOrEmpty(buff.Name)) return;
        ShowSpecialStatus(actor, buff.Name);
    }

    private void ShowSpecialStatus(Actor actor, string status)
    {
        StatusPopUp popup = Instantiate(statusPopUp, transform);
        popup.InitializeBuff(status, actor.ObjectTransform.position + Vector3.up * 0.5f,
            worldCamera, canvas);
    }

    private void ShowActionCount(Actor actor, int change)
    {
        ActionCountPopUp popup = Instantiate(actionCountPopUp, transform);
        popup.InitializeActionCountChange(change,
            actor.ObjectTransform.position + Vector3.up * 3f,
            worldCamera, canvas);
    }
}
