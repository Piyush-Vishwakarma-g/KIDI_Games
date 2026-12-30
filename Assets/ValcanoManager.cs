using UnityEngine;  

public class ValcanoManager : MonoBehaviour  
{  
    [Tooltip("Tag or part of GameObject name to search for volcano/lava mesh objects.")]
    public string targetTag = "valcano";
    
    [Tooltip("Material index on the renderer.")]
    public int materialIndex = 0;  
    
    [Tooltip("Scrolling speed for lava/texture animation.")]
    public Vector2 scrollSpeed = new Vector2(-0.1f, 0f);  
    
    private Material[] targetMaterials;  
    private Color[] originalEmissionColors;
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int[] TexturePropertyIds = new int[] 
    { 
        Shader.PropertyToID("_BaseMap"), 
        Shader.PropertyToID("_MainTex"), 
        Shader.PropertyToID("_EmissionMap"), 
        Shader.PropertyToID("_EmissiveMap") 
    };  

    void Awake() 
    {
        CacheVolcanoMaterials();
        SetEmission(false);
    }

    [ContextMenu("Refresh Volcano Materials")]
    public void CacheVolcanoMaterials()
    {
        Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
        var matList = new System.Collections.Generic.List<Material>();
        
        string lowerTarget = targetTag.ToLower();
        bool canCompareTag = IsTagDefined(targetTag);

        for (int i = 0; i < allRenderers.Length; i++)
        {
            Renderer r = allRenderers[i];
            bool matches = false;

            if (r.gameObject.name.ToLower().Contains(lowerTarget))
            {
                matches = true;
            }
            else if (canCompareTag)
            {
                if (r.CompareTag(targetTag))
                {
                    matches = true;
                }
            }

            if (matches)
            {
                Material[] mats = r.materials;
                if (mats.Length > 0)
                {
                    int index = Mathf.Clamp(materialIndex, 0, mats.Length - 1);
                    matList.Add(mats[index]);
                    
                }
            }
        }
        targetMaterials = matList.ToArray();
        originalEmissionColors = new Color[targetMaterials.Length];
        for (int i = 0; i < targetMaterials.Length; i++)
        {
            Material mat = targetMaterials[i];
            if (mat != null && mat.HasProperty(EmissionColorId))
                originalEmissionColors[i] = mat.GetColor(EmissionColorId);
            else
                originalEmissionColors[i] = Color.black;
        }
    }

    private static bool IsTagDefined(string tag)
    {
        if (string.IsNullOrEmpty(tag))
            return false;

#if UNITY_EDITOR
        return System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, tag) >= 0;
#else
        return false;
#endif
    }

    public void SetEmission(bool enabled)
    {
        if (targetMaterials == null) return;

        for (int i = 0; i < targetMaterials.Length; i++)
        {
            Material mat = targetMaterials[i];
            if (mat == null) continue;

            if (enabled)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty(EmissionColorId) && originalEmissionColors != null && i < originalEmissionColors.Length)
                    mat.SetColor(EmissionColorId, originalEmissionColors[i]);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty(EmissionColorId))
                    mat.SetColor(EmissionColorId, Color.black);
            }
        }
    }  

    void Update() 
    {  
        if (targetMaterials == null || targetMaterials.Length == 0) return;

        Vector2 offset = scrollSpeed * Time.time;  
        
        for (int i = 0; i < targetMaterials.Length; i++)
        {
            Material mat = targetMaterials[i];
            if (mat == null) continue;

            for (int p = 0; p < TexturePropertyIds.Length; p++)
            {
                int propId = TexturePropertyIds[p];
                if (mat.HasProperty(propId))
                {
                    mat.SetTextureOffset(propId, offset);
                }
            }
            mat.mainTextureOffset = offset;  
        }  
    }  
}
