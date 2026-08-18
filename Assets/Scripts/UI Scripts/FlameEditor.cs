using System.Collections;
using System.Linq;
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


        currWidth = 485f;

        canvasToggler.onToggle += (ind) =>
        {
            if (ind == 0 || ind == 1)
            {
                IWeapon weapon = pc.AssignedCharacter.Hands
                    .Where(weaponHands => weaponHands.Value >= 1)
                    .Select(weaponHands => weaponHands.Key)
                    .ElementAtOrDefault(ind);
                if (weapon == null) return;

                WeaponType weaponType = weapon.WeaponInfo.weaponType;
                if (weaponType == WeaponType.Melee)
                {
                    //mat.SetColor("_Color", MeleeWeaponColor);
                    StartCoroutine(AnimateImage(0.5f, MeleeWeaponColor, 650f));
                }
                else if (weaponType == WeaponType.Ranged)
                {
                    //mat.SetColor("_Color", RangedWeaponColor);
                    StartCoroutine(AnimateImage(0.5f, RangedWeaponColor, 650f));
                }
                else if (weaponType == WeaponType.Magic)
                {
                    //mat.SetColor("_Color", MagicWeaponColor);
                    StartCoroutine(AnimateImage(0.5f, MagicWeaponColor, 650f));
                }
            }
            else if (ind == 2)
            {
                //mat.SetColor("_Color", basicActionColor);
                StartCoroutine(AnimateImage(0.5f, basicActionColor, 450f));
            }
            else if (ind == 3)
            {
                //mat.SetColor("_Color", souFlareActionColor);
                StartCoroutine(AnimateImage(0.5f, souFlareActionColor, 450f));
            }
        };
    }

    
    // Update is called once per frame
    void Update()
    {
       
    }

    private float currWidth;

    public IEnumerator AnimateImage(float duration, Color targetColor, float targetWidth)
    {
        RectTransform rt = GetComponent<RectTransform>();
        RectTransform blackRT = blackFlame.GetComponent<RectTransform>();

        Color originalColor = mat.GetColor("_Color");
        Vector2 originalManualOffset = mat.GetVector("_ManualOffset");
        

        float velocity = 5f;
        float accum = originalManualOffset.x;

        float t = 0f;

        // Reset scale to avoid accumulation
        rt.localScale = new Vector3(1f, rt.localScale.y, rt.localScale.z);
        blackRT.localScale = new Vector3(1f, blackRT.localScale.y, blackRT.localScale.z);

        while (t < duration)
        {
            t += Time.deltaTime;
            float p = t / duration;
            float ease = 1f - Mathf.Pow(1f - p, 2f);

            // ===== WIDTH SCALING =====
            // float newWidth = Mathf.Lerp(currWidth, targetWidth, ease);
            // float scaleX = newWidth / currWidth;

            // rt.localScale = new Vector3(scaleX, rt.localScale.y, rt.localScale.z);
            // blackRT.localScale = new Vector3(scaleX, blackRT.localScale.y, blackRT.localScale.z);

            // ===== MATERIAL =====
            velocity = Mathf.Lerp(velocity, 0.0f, p);
            accum += velocity * Time.deltaTime;

            mat.SetVector("_ManualOffset", new Vector2(accum, originalManualOffset.y));
            blackMat.SetVector("_ManualOffset", new Vector2(accum, originalManualOffset.y));

            mat.SetColor("_Color", Color.Lerp(originalColor, targetColor, p));

            yield return null;
        }
        currWidth = targetWidth;
        mat.SetColor("_Color", targetColor);
    }
}


