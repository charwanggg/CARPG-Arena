using System.Collections;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class ReactionBang : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float lifetime = 3.0f;
    public float riseDistance = 0.5f;
    public AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 0.2f, 1);
    public AnimationCurve alphaCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

    public AnimationCurve wipeCurve = AnimationCurve.Linear(0, 0, 0.3f, 1); // wipe finishes early
    [SerializeField] private TextMeshPro tmp1;
    [SerializeField] private TextMeshPro tmp2;
    [SerializeField] private TextMeshPro tmp3;
    [SerializeField] private Material matInstance;
    
    private float age;
    private Vector3 startPos;
    private Vector3 originalScale;
    private bool activated;
    private bool slowed;
    // Update is called once per frame
    void Update()
    {
        if (activated) {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / lifetime);

            float wipeT = Mathf.Clamp01(age / lifetime); // or use wipeCurve.Evaluate(...)
            float wipeProgress = wipeCurve.Evaluate(wipeT);
            matInstance.SetFloat("_WipeProgress", wipeProgress);

            // TMP's alpha is baked into vertex colors; easiest is also tint via _Color
            Color baseColor = matInstance.GetColor("_Color");
            baseColor.a = alphaCurve.Evaluate(t);
            matInstance.SetColor("_Color", baseColor);

            // Scale
            float m = moveCurve.Evaluate(t);
            if (!slowed && m > -0.1)
            {
                //StartCoroutine(TimePulse());
                slowed = true;
            }
            //transform.localScale = originalScale * s;

            // Rise
            transform.position = startPos + this.transform.right * m * riseDistance;

            // Fade
            Color c1 = tmp1.color;
            Color c2 = tmp2.color;
            Color c3 = tmp3.color;
            float alph = alphaCurve.Evaluate(t);
            c1.a = alph;
            c2.a = alph;
            c3.a = alph;
            tmp1.color = c1;  
            tmp2.color = c2;
            tmp3.color = c3;

            if (age >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
    public void InitializeBang(IReaction reaction)
    {
        matInstance = this.transform.GetChild(0).GetComponent<MeshRenderer>().materials.ElementAt(1);
        if (reaction.ReactionType == FocusType.Block)
        {
            tmp1.text = "BLOCK";
            tmp2.text = "BLOCK";
            tmp3.text = "BLOCK";
            matInstance.SetColor("_Color", new Color(1f, 168f/255f, 0f, 1f));
        }
        else if (reaction.ReactionType == FocusType.Parry)
        {
            tmp1.text = "PARRY";
            tmp2.text = "PARRY";
            tmp3.text = "PARRY";
            matInstance.SetColor("_Color", new Color(1f, 0f, 16f/255f, 1f));
        }
        else if (reaction.ReactionType == FocusType.Dodge)
        {
            tmp1.text = "DODGE";
            tmp2.text = "DODGE";
            tmp3.text = "DODGE";
            matInstance.SetColor("_Color", new Color(0f, 156f/255f, 1f, 1f));
        }
        tmp1.gameObject.SetActive(true);
        tmp2.gameObject.SetActive(true);
        tmp3.gameObject.SetActive(true);
        originalScale = transform.localScale;
        activated = true;

        Transform cam = GameObject.FindGameObjectWithTag("PlayerCamera").transform;
        Ray ray = new Ray(cam.transform.position, this.transform.position - cam.transform.position);
        Plane plane = new Plane(Vector3.up, new Vector3(0, 0, 0));
        float distance;

        if (plane.Raycast(ray, out distance))
        {
            this.transform.position = ray.GetPoint(distance) + Vector3.up * 3.0f + cam.transform.forward * 3.0f; 
        }
        this.transform.forward = cam.forward;
        startPos = transform.position;
    }

    private IEnumerator TimePulse() {
        Time.timeScale = 0.2f;
        yield return new WaitForSecondsRealtime(1.0f);
        Time.timeScale = 1f;
    }
}
