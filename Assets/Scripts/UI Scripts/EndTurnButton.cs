using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class EndTurnButton : MonoBehaviour
{
    [SerializeField] private GameObject EndTurn;
    [SerializeField] private GameObject Wait;
    [SerializeField] private GameObject CommitReaction;
    [SerializeField] private Image jewelImage;
    [SerializeField] private Button button;
    [SerializeField, ColorUsage(true, true)] private Color turnColor;
    [SerializeField, ColorUsage(true, true)] private Color waitColor;
    [SerializeField, ColorUsage(true, true)] private Color reactionColor;

    private PlayerController pc;
    public void Initialize(PlayerController p)
    {
        pc = p;
        p.AssignedCharacter.OnTurnPrompt += () => SetState(0);
        p.AssignedCharacter.OnReactionPrompt += (a) => SetState(2);
        p.AssignedCharacter.OnDeclareReaction += (a) => SetState(1);
        p.AssignedCharacter.OnDeclareTurn += (a) => SetState(1);
        SetState(1);
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private Material material;

    void Awake()
    {
        material = jewelImage.material; 
        material = new Material(jewelImage.material);
        jewelImage.material = material;
        jewelImage.alphaHitTestMinimumThreshold = 0.5f;
    }
    void Start()
    {
       
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    
    private Coroutine ColorLerp;
    private IEnumerator colorChange(Color end)
    {
        Color start = material.GetColor("_MapToColor");
        float elapsed = 0f;
        float duration = 0.4f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            material.SetColor("_MapToColor", Color.Lerp(start, end, t));
            elapsed += Time.deltaTime;
            yield return null;
        }

        material.SetColor("_MapToColor", end);
    }

    public void HandleOnClick()
    {
        if (currState == 0)
        {
            pc.EndTurn();
        }
        else if (currState == 2)
        {
            pc.CommitReactions();
        }
    }

    private int currState;
    void SetState(int i)
    {
        currState = i;
        EndTurn.SetActive(i == 0);
        Wait.SetActive(i == 1);
        CommitReaction.SetActive(i == 2);
        
        button.enabled = (i == 0 || i == 2);

        Color newCol = i switch
        {
            0 => turnColor,
            1 => waitColor,
            2 => reactionColor,
            _ => turnColor
        };

        if (ColorLerp != null)
        {
            StopCoroutine(ColorLerp);
        }
        if (this.gameObject.activeInHierarchy)
        {
            ColorLerp = StartCoroutine(colorChange(newCol));
        }
        else
        {
            material.SetColor("_MapToColor", newCol);
        }
        
    }
}
