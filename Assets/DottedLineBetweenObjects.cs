
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class DottedLineBetweenObjects : MonoBehaviour
{
    [Header("Game Objects")]
    public Transform startObject;
    public Transform endObject;

    [Header("Line Settings")]
    public Color lineColor = Color.green;
    [Range(0.005f, 0.2f)]
    public float lineWidth = 0.025f;

    [Header("Dotted Settings")]
    [Range(0.05f, 1f)]
    public float dotSpacing = 0.25f;

    [Range(0.05f, 0.9f)]
    public float dotSize = 0.35f;

    [Header("Curve Settings")]
    public bool useCurvedLine = true;
    public float curveHeight = 1.5f;
    [Range(10, 100)]
    public int segments = 40;

    private LineRenderer line;
    private Material lineMaterial;
    private Texture2D dotTexture;

    void Awake()
    {
        SetupLine();
    }

    void LateUpdate()
    {
        if (startObject == null || endObject == null)
            return;

        DrawLine();
    }

    void SetupLine()
    {
        line = GetComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.loop = false;
        line.alignment = LineAlignment.View;
        line.numCapVertices = 4;

        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        line.startColor = lineColor;
        line.endColor = lineColor;

        line.textureMode = LineTextureMode.Stretch;

        // Create dotted texture
        int width = 64;
        int height = 32;

        dotTexture = new Texture2D(width, height);
        dotTexture.wrapMode = TextureWrapMode.Repeat;
        dotTexture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[width * height];

        float centerX = width / 2f;
        float centerY = height / 2f;
        float radius = height * dotSize * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = x - centerX;
                float dy = y - centerY;

                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha = Mathf.Clamp01(radius + 0.75f - distance);

                pixels[y * width + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        dotTexture.SetPixels(pixels);
        dotTexture.Apply();

        // Create material
        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
            shader = Shader.Find("Unlit/Transparent");

        lineMaterial = new Material(shader);
        lineMaterial.mainTexture = dotTexture;
        lineMaterial.color = lineColor;

        line.material = lineMaterial;
        line.enabled = true;
    }

    void DrawLine()
    {
        Vector3 start = startObject.position;
        Vector3 end = endObject.position;

        Vector3 middle = (start + end) * 0.5f;

        float distance = Vector3.Distance(start, end);

        // Calculate curve control point
        Vector3 control = middle +
                         Vector3.up * curveHeight;

        int count = useCurvedLine ? segments + 1 : 2;

        line.positionCount = count;

        float totalLength = 0f;
        Vector3 previous = start;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);

            Vector3 point;

            if (useCurvedLine)
            {
                // Quadratic Bezier Curve
                point =
                    Mathf.Pow(1 - t, 2) * start +
                    2 * (1 - t) * t * control +
                    Mathf.Pow(t, 2) * end;
            }
            else
            {
                point = Vector3.Lerp(start, end, t);
            }

            line.SetPosition(i, point);

            if (i > 0)
                totalLength += Vector3.Distance(previous, point);

            previous = point;
        }

        // Repeat dots according to line length
        float spacing = Mathf.Max(0.05f, dotSpacing);

        lineMaterial.mainTextureScale =
            new Vector2(totalLength / spacing, 1f);

        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        line.startColor = lineColor;
        line.endColor = lineColor;

        lineMaterial.color = lineColor;
    }

    void OnDestroy()
    {
        if (lineMaterial != null)
            Destroy(lineMaterial);

        if (dotTexture != null)
            Destroy(dotTexture);
    }
}
