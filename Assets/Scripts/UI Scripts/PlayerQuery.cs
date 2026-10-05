using TMPro;
using UnityEngine;

public class PlayerQuery : MonoBehaviour, IQueryOptionHandler
{
    public ClassicButton button1;
    public ClassicButton button2;
    public BasicCanvas basicCanvas;
    [SerializeField] private TextMeshProUGUI promptText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void OpenQuery()
    {
        basicCanvas.Open();
    }
    public void SetPrompt(string prompt)
    {
        promptText.text = prompt;
    }
    public void SetQueryOptions(QueryOption option1, QueryOption option2)
    {
        button1.GetComponentInChildren<TextMeshProUGUI>().text = option1.Name;
        button2.GetComponentInChildren<TextMeshProUGUI>().text = option2.Name;

        button1.OnClickEvent.RemoveAllListeners();
        button2.OnClickEvent.RemoveAllListeners();

        button1.OnClickEvent.AddListener(() => 
            {basicCanvas.Close(); option1.action?.Invoke();}
            );
        button2.OnClickEvent.AddListener(() => 
            {basicCanvas.Close(); option2.action?.Invoke();}
            );
    }
}

public interface IQueryOptionHandler
{
    void OpenQuery(); 
    void SetPrompt(string prompt);
    void SetQueryOptions(QueryOption option1, QueryOption option2);
}

public struct QueryOption
{
    public string Name;
    public System.Action action;
}
