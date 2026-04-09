using System.Collections;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;
using UnityEngine.UI;

public class FlameEditor : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private PlayerController pc;
    [SerializeField] private GameObject flame;
    [SerializeField] private GameObject blackFlame;
    [SerializeField] private CanvasToggler canvasToggler;
    [SerializeField] private Color basicActionColor;
    [SerializeField] private Color souFlareActionColor;
    [SerializeField] private Color MeleeWeaponColor;
    [SerializeField] private Color RangedWeaponColor;
    [SerializeField] private Color MagicWeaponColor;
    private Material mat;
    private Material blackMat;
    private Vector2 originalSpeed;
    void Start()
    {
        Image img = GetComponent<Image>();

        Material matInstance = new Material(img.material);
        img.material = matInstance;
        mat = img.material;


        blackMat = blackFlame.GetComponent<Image>().material;
        Material blackMatInstance = new Material(blackMat); 
        blackFlame.GetComponent<Image>().material = blackMatInstance;
        blackMat = blackFlame.GetComponent<Image>().material;

        originalSpeed = mat.GetVector("_PerlinSpeed");

        canvasToggler.onToggle += (ind) =>
        {
            if (ind == 0 || ind == 1)
            {
                WeaponType weaponType = pc.AssignedCharacter.Hands[ind].WeaponInfo.weaponType;
                if (weaponType == WeaponType.Melee)
                {
                    //mat.SetColor("_Color", MeleeWeaponColor);
                    StartCoroutine(AnimateImage(0.5f, MeleeWeaponColor));
                }
                else if (weaponType == WeaponType.Ranged)
                {
                    //mat.SetColor("_Color", RangedWeaponColor);
                    StartCoroutine(AnimateImage(0.5f, RangedWeaponColor));
                }
                else if (weaponType == WeaponType.Magic)
                {
                    //mat.SetColor("_Color", MagicWeaponColor);
                    StartCoroutine(AnimateImage(0.5f, MagicWeaponColor));
                }
            }
            else if (ind == 2)
            {
                //mat.SetColor("_Color", basicActionColor);
                StartCoroutine(AnimateImage(0.5f, basicActionColor));
            }
            else if (ind == 3)
            {
                //mat.SetColor("_Color", souFlareActionColor);
                StartCoroutine(AnimateImage(0.5f, souFlareActionColor));
            }
        };
    }

    
    // Update is called once per frame
    void Update()
    {
       
    }

    public IEnumerator AnimateImage(float duration, Color targetColor)
    {
        Color originalColor = mat.GetColor("_Color");
        // mat.SetVector("_PerlinSpeed", new Vector2(0.03f, originalSpeed.y));
        // blackMat.SetVector("_PerlinSpeed", new Vector2(0.03f, originalSpeed.y));
        Vector2 originalManualOffset = mat.GetVector("_ManualOffset");
        float velocity = 5f;
        float accum = originalManualOffset.x;

        float t = 0f;

        // ===== STEP 2: Lerp back speed + change color =====
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = t / duration;

            // Smooth easing (optional but nicer)
            float ease = 1f - Mathf.Pow(1f - p, 2f); // ease out

            velocity = Mathf.Lerp(velocity, 0.0f, p);
            accum += velocity * Time.deltaTime;

            // Speed goes back to original
            float speedX = Mathf.Lerp(0.8f, originalSpeed.x, ease);
            mat.SetVector("_ManualOffset", new Vector2(accum, originalManualOffset.y));
            blackMat.SetVector("_ManualOffset", new Vector2(accum, originalManualOffset.y));

            // Color goes to target (and stays there)
            mat.SetColor("_Color", Color.Lerp(originalColor, targetColor, p));

            yield return null;
        }

        // mat.SetVector("_PerlinSpeed", new Vector2(0.06f, originalSpeed.y));
        // blackMat.SetVector("_PerlinSpeed", new Vector2(0.06f, originalSpeed.y));
        mat.SetColor("_Color", targetColor);
    }
}
