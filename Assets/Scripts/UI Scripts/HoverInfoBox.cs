using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class HoverInfoBox : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI actionSTMText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    public bool IsOpen => isOpen;
    private bool isOpen;
    private RectTransform rectTransform;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
    }
    void Update()
    { 
    }
    public void Open()
    {
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void SetUpInfo(string name, string actionSTM, string description)
    {
        nameText.text = name;
        actionSTMText.text = actionSTM;
        descriptionText.text = description;
    }

    public void GoToPosition(Vector3 position)
    {
        rectTransform.anchoredPosition = position;
    }
}
