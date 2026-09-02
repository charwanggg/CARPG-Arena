using System.Collections;
using TMPro;
using UnityEngine;

public class NarrativeCanvas : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI narrativeText;
    [SerializeField] private TextMeshProUGUI x2Text;
    [SerializeField] private RectTransform parent;
    //[SerializeField] private float charactersPerSecond = 30f;
    public string CurrText => narrativeText.text;

    [SerializeField] private float typeTime;
    private int currRepeatingNumber = 1;
    public void AddRepeatNumber()
    {
        currRepeatingNumber++;
        RepeatPop();
    }

    private Coroutine PopCoroutine;
    public void RepeatPop()
    {
        if (PopCoroutine != null)
        {
            StopCoroutine(PopCoroutine);
        }
        PopCoroutine = StartCoroutine(Animate());
    }   
    IEnumerator Animate()
    {
        yield return new WaitForSeconds(0.3f + DuelManager.Instance.FillerTime);
        x2Text.gameObject.SetActive(true);
        x2Text.text = $"x{currRepeatingNumber}";
        x2Text.transform.localPosition = GetTextEndPosition(narrativeText, parent);
        x2Text.ForceMeshUpdate();

        TMP_TextInfo textInfo = x2Text.textInfo;
        originalMeshInfo = textInfo.CopyMeshInfoVertexData();   
        for (int i = 0; i < textInfo.characterCount; i++)
            SetCharacterScale(i, 0f);

        x2Text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            if (!textInfo.characterInfo[i].isVisible)
                continue;

            StartCoroutine(SingleCharPop(i));

            yield return new WaitForSeconds(0.05f);
        }
        PopCoroutine = null;
    }

    private IEnumerator SingleCharPop(int index)
    {
        float elapsed = 0f;
        float duration = 0.1f;
        float startScale = 0.8f;
        float overshootScale = 1.8f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale;

            if (t < 0.6f)
            {
                scale = Mathf.Lerp(startScale, overshootScale, t / 0.6f);
            }
            else
            {
                scale = Mathf.Lerp(
                    overshootScale,
                    1f,
                    (t - 0.6f) / 0.4f
                );
            }

            SetCharacterScale(index, scale);

            x2Text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);

            yield return null;
        }
    }

    private TMP_MeshInfo[] originalMeshInfo;

    void SetCharacterScale(int index, float scale)
    {
        TMP_CharacterInfo charInfo = x2Text.textInfo.characterInfo[index];

        if (!charInfo.isVisible)
            return;

        int materialIndex = charInfo.materialReferenceIndex;
        int vertexIndex = charInfo.vertexIndex;

        Vector3[] vertices =
            x2Text.textInfo.meshInfo[materialIndex].vertices;

        Vector3[] originalVertices =
            originalMeshInfo[materialIndex].vertices;

        Vector3 center =
            (originalVertices[vertexIndex] +
            originalVertices[vertexIndex + 2]) * 0.5f;

        for (int j = 0; j < 4; j++)
        {
            Vector3 offset =
                originalVertices[vertexIndex + j] - center;

            vertices[vertexIndex + j] =
                center + offset * scale;
        }
}


    private Coroutine TypeWriter;
    public void Play(string text)
    {
        currRepeatingNumber = 1;
        x2Text.gameObject.SetActive(false);

        if (TypeWriter != null)
        {
            StopCoroutine(TypeWriter);
        }
        
        if (this.gameObject.activeInHierarchy)
        {
            TypeWriter = StartCoroutine(TypeText(text));
        }
        
    }
    public void Clear()
    {
        narrativeText.text = "";
    }

    private IEnumerator TypeText(string text)
    {
        narrativeText.text = text;

        // Forces TMP to calculate character count immediately
        narrativeText.ForceMeshUpdate();

        int totalCharacters = narrativeText.textInfo.characterCount;
        narrativeText.maxVisibleCharacters = 0;

        //float delay = 1f / charactersPerSecond;
        float delay = typeTime / totalCharacters;
        for (int i = 0; i <= totalCharacters; i++)
        {
            narrativeText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(delay);
        }
        TypeWriter = null;
    }
    public static Vector2 GetTextEndPosition(
    TextMeshProUGUI tmp,
    RectTransform canvasRect)
    {
        tmp.ForceMeshUpdate();

        TMP_TextInfo info = tmp.textInfo;

        for (int i = info.characterCount - 1; i >= 0; i--)
        {
            TMP_CharacterInfo c = info.characterInfo[i];

            if (!c.isVisible)
                continue;

            Vector3 localEnd = new Vector3(c.topRight.x + 11f, c.baseLine + 20f, 0);
            Vector3 worldEnd = tmp.rectTransform.TransformPoint(localEnd);

            return canvasRect.InverseTransformPoint(worldEnd);
        }

        return Vector2.zero;
    }
}
