using System;
using System.Collections;
using UnityEngine;

public sealed class VFXDemoControls : MonoBehaviour
{
    private enum Skill
    {
        OmegaBlast,
        BouncingJolt,
        TheMissile,
        Cleave,
        SparklingFirework
    }

    [SerializeField] private SkillVFXDemo effects;
    [SerializeField, Tooltip("Choose with 1–5 and press P to play the selected skill.")]
    private Skill selectedSkill;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
            selectedSkill = Skill.OmegaBlast;
        else if (Input.GetKeyDown(KeyCode.Alpha2))
            selectedSkill = Skill.BouncingJolt;
        else if (Input.GetKeyDown(KeyCode.Alpha3))
            selectedSkill = Skill.TheMissile;
        else if (Input.GetKeyDown(KeyCode.Alpha4))
            selectedSkill = Skill.Cleave;
        else if (Input.GetKeyDown(KeyCode.Alpha5))
            selectedSkill = Skill.SparklingFirework;

        if (Input.GetKeyDown(KeyCode.P))
            PlaySelectedSkill();
    }

    private void PlaySelectedSkill()
    {
        IEnumerator playback = selectedSkill switch
        {
            Skill.OmegaBlast => effects.PlayOmegaBlast(),
            Skill.BouncingJolt => effects.PlayBouncingJolt(),
            Skill.TheMissile => effects.PlayTheMissile(),
            Skill.Cleave => effects.PlayCleave(),
            Skill.SparklingFirework => effects.PlaySparklingFirework(),
            _ => throw new ArgumentOutOfRangeException(nameof(selectedSkill))
        };
        StartCoroutine(playback);
    }
}
