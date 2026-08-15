using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GhostObject : MonoBehaviour
{
    [SerializeField] private Material blueMat;
    [SerializeField] private Material redMat;
    [SerializeField] private MeshRenderer baseRenderer;
    [SerializeField] private GameObject parent;
    [SerializeField] private Animator animator;
    private Material runtimeMaterial;

    private List<SkinnedMeshRenderer> skinRenderers;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        skinRenderers = parent.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
        runtimeMaterial = blueMat;

        foreach (Renderer r in skinRenderers)
            r.sharedMaterial = runtimeMaterial;
        baseRenderer.sharedMaterial = runtimeMaterial;
    }

    public void SetActor(Actor a)
    {
        if (a is Hero h)
        {
            this.transform.rotation = Quaternion.LookRotation(a.ObjectTransform.forward);
            if (this.gameObject.activeInHierarchy)
            {
                CharacterAnimator.SetIdle(animator, h.HuskData.idlePose);
            }
        }
        
    }

    public void SetMaterial(GhostColors newGhostColor)
    {
        switch (newGhostColor)
        {
            case GhostColors.Red: SetMaterial(redMat); break;
            case GhostColors.Blue: SetMaterial(blueMat); break;
            default: SetMaterial(blueMat); break;
        }
    }
    public void SetMaterial(Material newMaterial)
    {
        runtimeMaterial = newMaterial;
        if (skinRenderers == null)
        {
            skinRenderers = parent.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
        }
        foreach (var renderer in skinRenderers)
        {
            var materials = renderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
                materials[i] = runtimeMaterial;

            renderer.sharedMaterials = materials;
        }

        baseRenderer.sharedMaterial = runtimeMaterial;
    }
}


public enum GhostColors
{
    Red,
    Blue,
}
