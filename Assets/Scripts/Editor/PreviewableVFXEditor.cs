using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PreviewableVFX), true)]
public class PreviewableVFXEditor : Editor
{
    private PreviewableVFX effect;
    private double previewStartTime;
    private double previousEditorTime;

    private void OnEnable()
    {
        effect = (PreviewableVFX)target;
        EditorApplication.update += UpdatePreview;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private void OnDisable()
    {
        EditorApplication.update -= UpdatePreview;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

        if (effect != null && !Application.isPlaying)
        {
            effect.Stop();
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(effect.IsPlaying ? "Restart Preview" : "Play Preview"))
            {
                StartPreview();
            }

            using (new EditorGUI.DisabledScope(!effect.IsPlaying))
            {
                if (GUILayout.Button("Stop Preview"))
                {
                    effect.Stop();
                    SceneView.RepaintAll();
                }
            }
        }

        if (effect.IsPlaying)
        {
            float progress = effect.ElapsedTime / effect.PreviewDuration;
            Rect progressRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
            EditorGUI.ProgressBar(progressRect, progress, $"{effect.ElapsedTime:0.00} / {effect.PreviewDuration:0.00}s");
        }

        if (effect is CylinderAuraVFX buffVFX)
        {
            EditorGUILayout.Space();

            if (GUILayout.Button("Copy Material Values"))
            {
                Undo.RecordObject(buffVFX, "Copy Buff VFX Material Values");
                buffVFX.CopyMaterialValues();
                EditorUtility.SetDirty(buffVFX);
                serializedObject.Update();
                Repaint();
            }
        }
    }

    private void StartPreview()
    {
        double now = EditorApplication.timeSinceStartup;
        previewStartTime = now;
        previousEditorTime = now;
        effect.Play();
        SceneView.RepaintAll();
        Repaint();
    }

    private void UpdatePreview()
    {
        if (effect == null || !effect.IsPlaying || Application.isPlaying)
        {
            return;
        }

        double now = EditorApplication.timeSinceStartup;
        float time = (float)(now - previewStartTime);
        float deltaTime = (float)(now - previousEditorTime);
        previousEditorTime = now;

        effect.EvaluatePreview(time, deltaTime);
        SceneView.RepaintAll();
        Repaint();
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode && effect != null)
        {
            effect.Stop();
        }
    }
}
