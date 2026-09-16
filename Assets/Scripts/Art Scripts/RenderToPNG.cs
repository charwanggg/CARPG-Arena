using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public class RenderToPNG : MonoBehaviour
{
    [Header("Render Settings")]
    [SerializeField] private Camera renderCamera;
    [SerializeField] private RenderTexture renderTexture;


    [Header("Output")]
    [SerializeField] private string fileName = "RenderedImage";

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.S))
        {
            SavePNG();
        }
    }
    private void OnSavePressed(InputAction.CallbackContext context)
    {
        SavePNG();
    }

    public void SavePNG()
    {
        if (renderCamera == null)
        {
            Debug.LogError("Render Camera is not assigned.");
            return;
        }

        if (renderTexture == null)
        {
            Debug.LogError("Render Texture is not assigned.");
            return;
        }

        RenderTexture previousActive = RenderTexture.active;
        RenderTexture previousTarget = renderCamera.targetTexture;

        renderCamera.targetTexture = renderTexture;
        RenderTexture.active = renderTexture;

        renderCamera.clearFlags = CameraClearFlags.SolidColor;
        renderCamera.backgroundColor = new Color(0, 0, 0, 0);

        renderCamera.Render();

        Texture2D image = new Texture2D(
            renderTexture.width,
            renderTexture.height,
            TextureFormat.RGBA32,
            false
        );

        image.ReadPixels(
            new Rect(
                0,
                0,
                renderTexture.width,
                renderTexture.height
            ),
            0,
            0
        );

        image.Apply();

        byte[] pngData = image.EncodeToPNG();

        string timestamp = System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");

        string path = Path.Combine(
            Application.dataPath,
            "Art\\Renders",
            $"{fileName}.png"
        );
        File.WriteAllBytes(path, pngData);

        renderCamera.targetTexture = previousTarget;
        RenderTexture.active = previousActive;

        Texture2D tex = new Texture2D(2048, 2048, TextureFormat.RGBA32, false, false);
        tex.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0);
        tex.Apply();


        Destroy(image);

        Debug.Log($"Saved PNG to: {path}");
    }
}