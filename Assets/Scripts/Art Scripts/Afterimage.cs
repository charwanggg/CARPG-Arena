
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;

public class Afterimage : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    [SerializeField] private MeshRenderer baseRenderer;
    [SerializeField] private GameObject parent;
    [SerializeField] private Material sourceMaterial;
    [SerializeField] private Animator animator;
    public float lifetime;
    private Material runtimeMaterial;
    private Color startingColor;
    private float elapsedTime;
   
    //private Material[] materials;
    private List<SkinnedMeshRenderer> skinRenderers;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        skinRenderers = parent.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();

        runtimeMaterial = new Material(sourceMaterial);
        startingColor = runtimeMaterial.GetColor(ColorProperty);

        foreach (Renderer r in skinRenderers)
            r.sharedMaterial = runtimeMaterial;
        baseRenderer.sharedMaterial = runtimeMaterial;
    }

    public void SetHero(Hero h)
    {
        RiggedMiniAnimator.SetIdle(animator, h.ActorData.idlePose);
    }
    // Update is called once per frame
    void Update()
    {
        elapsedTime += Time.deltaTime;

        float fadeProgress = lifetime > 0f
            ? Mathf.Clamp01(elapsedTime / lifetime)
            : 1f;

        Color fadedColor = startingColor;
        fadedColor.a = Mathf.Lerp(startingColor.a, 0f, fadeProgress);
        runtimeMaterial.SetColor(ColorProperty, fadedColor);

        if (elapsedTime >= lifetime)
            Destroy(gameObject);
    }

    public void SetColor(Color color)
    {
        startingColor = color;
        runtimeMaterial.SetColor(ColorProperty, color);
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }
}
