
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
    public float lifetime;
    private Material runtimeMaterial;
    private Color startingColor;
    private float elapsedTime;
   
    //private Material[] materials;
    private List<SkinnedMeshRenderer> skinRenderers;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    void SetUp()
    {
        skinRenderers = parent.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();

        runtimeMaterial = new Material(sourceMaterial);
        startingColor = runtimeMaterial.GetColor(ColorProperty);

        foreach (Renderer r in skinRenderers)
            r.sharedMaterial = runtimeMaterial;
        baseRenderer.sharedMaterial = runtimeMaterial;
    }
    public void SetActor(Actor a)
    {
        GameObject model = Instantiate(a.ActorData.ModelPrefab, parent.transform);
        if (a is Hero hero && hero.CurrentPose != null)
        {
            Animator rigAnimator = model.GetComponentInChildren<RiggedMiniAnimator>().RigAnimator;
            // SetIdle reads the current controller clip to find the override slot.
            rigAnimator.Update(0f);
            RiggedMiniAnimator.SetIdle(rigAnimator, hero.CurrentPose);
            rigAnimator.Play("Base Layer.Idle", 0, 0f);
            rigAnimator.Update(0f);
            rigAnimator.speed = 0f;
        }

        SetUp();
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
