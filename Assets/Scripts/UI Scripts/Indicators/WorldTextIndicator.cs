using TMPro;
using UnityEngine;

public class WorldTextIndicator : Indicator
{
    [SerializeField] public TextMeshProUGUI tmp;
    private IWorldTextProvider provider;
    private PlayerController pc;
    private Material runtimeMaterial;
    private Color displayedColor;
    private bool hasDisplayedColor;
    
    private void Awake()
    {
        runtimeMaterial = new Material(tmp.fontSharedMaterial);
        tmp.fontSharedMaterial = runtimeMaterial;
    }

    public void Initialize(IWorldTextProvider source, PlayerController p)
    {
        provider = source;
        pc = p;
        hasDisplayedColor = false;
    }

    // Update is called once per frame
    void Update()
    {
        DisplayableText text = provider?.WorldText;
        if (text == null || pc == null)
        {
            return;
        }

        tmp.text = text.DisplayedText;
        transform.position = pc.AssignedCharacter.ghost.transform.position + Vector3.up * 4.25f;
        transform.forward = pc.PlayerCamera.transform.forward;

        if (!hasDisplayedColor || displayedColor != text.DisplayColor)
        {
            displayedColor = text.DisplayColor;
            runtimeMaterial.SetColor(ShaderUtilities.ID_FaceColor, displayedColor);
            tmp.UpdateMeshPadding();
            hasDisplayedColor = true;
        }
    }


    public override void MoveIndicator(Vector2Int boardPosition)
    {
        this.transform.position = BattleField.Instance.BoardToWorldSpace(boardPosition) + Vector3.up * 3f;
    }
    
    public override void MoveIndicator(Vector3 worldPosition)
    {
        this.transform.position = worldPosition;
    }

    private void OnDestroy()
    {
        Destroy(runtimeMaterial);
    }
}

public interface IWorldTextProvider
{
    DisplayableText WorldText { get; }
}

public interface DisplayableText
{
    string DisplayedText { get; }
    Color DisplayColor { get; }
}


public interface DisplayableNumber : DisplayableText
{
    int DisplayedInt { get; }
    string DisplayableText.DisplayedText => DisplayedInt.ToString();
}
