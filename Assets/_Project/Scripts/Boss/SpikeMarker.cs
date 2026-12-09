using System.Collections;
using UnityEngine;

public class SpikeMarker : MonoBehaviour
{
    [Header("Espinhos")]
    public float warningDuration = 1f;
    public float damageRadius = 1.2f;
    public int damage = 15;
    public float spikeHeight = 2.6f;
    public float lingerDuration = 0.6f;

    private Transform target;
    private Renderer warningRenderer;
    private static Material sharedWarningMaterial;
    private static Material sharedSpikeMaterial;

    public void Initialize(Transform player, int damageAmount, float radius)
    {
        target = player;
        damage = damageAmount;
        damageRadius = radius;
    }

    private void Start()
    {
        CriarAvisoVisual();
        StartCoroutine(Atacar());
    }

    private IEnumerator Atacar()
    {
        yield return new WaitForSeconds(warningDuration);
        if (warningRenderer != null)
            warningRenderer.enabled = false;
        CriarEspinhos();
        if (target != null && Vector3.Distance(transform.position, target.position + Vector3.up) <= damageRadius)
        {
            Health health = target.GetComponent<Health>();
            if (health != null)
                health.TakeDamage(damage);
        }
        yield return new WaitForSeconds(lingerDuration);
        Destroy(gameObject);
    }

    private void CriarAvisoVisual()
    {
        EnsureMaterials();
        GameObject disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disk.name = "Zona_de_Impacto";
        disk.transform.SetParent(transform, false);
        disk.transform.localPosition = Vector3.up * 0.025f;
        disk.transform.localScale = new Vector3(damageRadius * 1.55f, 0.025f, damageRadius * 1.55f);
        Collider diskCollider = disk.GetComponent<Collider>();
        if (diskCollider != null) Destroy(diskCollider);
        warningRenderer = disk.GetComponent<Renderer>();
        warningRenderer.sharedMaterial = sharedWarningMaterial;
    }

    private void CriarEspinhos()
    {
        EnsureMaterials();
        const int count = 5;
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * damageRadius * 0.55f;
            GameObject spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spike.name = "Espinho_Rubro";
            spike.transform.SetParent(transform, false);
            spike.transform.localPosition = offset + Vector3.up * (spikeHeight * 0.5f);
            spike.transform.localScale = new Vector3(0.22f, spikeHeight * 0.5f, 0.22f);
            Collider spikeCollider = spike.GetComponent<Collider>();
            if (spikeCollider != null) Destroy(spikeCollider);
            spike.GetComponent<Renderer>().sharedMaterial = sharedSpikeMaterial;
        }
    }

    private static void EnsureMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (shader == null) return;
        if (sharedWarningMaterial == null)
        {
            sharedWarningMaterial = new Material(shader);
            SetColor(sharedWarningMaterial, new Color(1f, 0.08f, 0.025f, 0.38f));
            SetEmission(sharedWarningMaterial, new Color(1f, 0.025f, 0.005f) * 1.6f);
            TornarTransparente(sharedWarningMaterial);
        }
        if (sharedSpikeMaterial == null)
        {
            sharedSpikeMaterial = new Material(shader);
            SetColor(sharedSpikeMaterial, new Color(0.8f, 0.035f, 0.018f, 1f));
            SetEmission(sharedSpikeMaterial, new Color(1f, 0.03f, 0.005f) * 1.2f);
        }
    }

    private static void SetColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
    }

    private static void SetEmission(Material material, Color color)
    {
        if (!material.HasProperty("_EmissionColor")) return;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color);
    }

    private static void TornarTransparente(Material material)
    {
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
