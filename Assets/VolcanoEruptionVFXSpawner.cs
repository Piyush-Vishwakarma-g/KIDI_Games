using UnityEngine;

public class VolcanoEruptionVFXSpawner : MonoBehaviour
{
    [Header("Particle System Settings")]
    [Tooltip("If assigned, spawns this particle system prefab on eruption. Otherwise, creates one automatically.")]
    public GameObject volcanoParticlePrefab;

    [Tooltip("Offset position relative to the volcano where particles should spawn (e.g. crater top).")]
    public Vector3 spawnOffset = new Vector3(0f, 2f, 0f);

    [Header("Auto Trigger")]
    public bool triggerOnStart = true;
    public float triggerInterval = 5f;

    private GameObject activeParticles;

    void Start()
    {
        if (triggerOnStart)
        {
            InvokeRepeating(nameof(TriggerEruption), 1f, triggerInterval);
        }
    }

    public void TriggerEruption()
    {
        Vector3 spawnPos = transform.position + spawnOffset;

        if (volcanoParticlePrefab != null)
        {
            GameObject fx = Instantiate(volcanoParticlePrefab, spawnPos, Quaternion.identity, transform);
            Destroy(fx, 6f);
        }
    }
}
