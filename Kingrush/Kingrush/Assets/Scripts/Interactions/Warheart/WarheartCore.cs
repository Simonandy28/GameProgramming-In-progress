using UnityEngine;

public class WarheartCore : MonoBehaviour
{
    // Energy core and glowing materials.
    [SerializeField] private Transform energyCore;
    [SerializeField] private Renderer coreRenderer;
    [SerializeField] private Renderer[] runeRenderers;
    [SerializeField] private Light coreLight;

    // Particle effects.
    [SerializeField] private ParticleSystem leak, success, backfire;

    // Sound effects.
    [SerializeField] private AudioSource sounds, leakSound, warningSound;
    [SerializeField] private AudioClip pumpSound, successSound, failureSound;

    private Vector3 startPosition, startScale;
    private Material[] materials;

    // Save the original core position, size and materials.
    void Awake()
    {
        startPosition = energyCore.localPosition;
        startScale = energyCore.localScale;

        materials = coreRenderer.materials;

        foreach (Material material in materials)
            material.EnableKeyword("_EMISSION");
    }

    // Update the core's appearance according to its energy.
    public void ShowEnergy(float energy, bool leaking,
        bool active, bool unstable = false)
    {
        float amount = energy / 100f;
        bool warning = unstable || energy >= 85f;

        // Floating and shaking movement.
        float height = Mathf.Sin(Time.time * 1.5f) * 0.08f;
        float shake = 0f;

        if (warning && !active)
            shake = Mathf.Sin(Time.time * 35f) * 0.025f;

        energyCore.localPosition =
            startPosition + new Vector3(shake, height, 0f);

        energyCore.Rotate(0f, 15f * Time.deltaTime, 0f);
        energyCore.localScale = startScale * (1f + amount * 0.65f);

        // Change the glow according to the energy level.
        Color glow = active ? Color.cyan : new Color(1f, 0.015f, 0.005f);

        float pulseSpeed = warning ? 8f : 3f;
        float heartbeat = 0.3f * (1f + Mathf.Sin(Time.time * pulseSpeed));

        coreLight.color = glow;
        coreLight.intensity = active ? 3f : 1.2f + amount * 2f + heartbeat;

        foreach (Material material in materials)
        {
            material.SetColor("_EmissionColor",
                glow * (2.5f + amount * 3f + heartbeat));
        }

        // Play or stop the energy leakage effect.
        if (leaking && !leak.isEmitting)
            leak.Play();
        else if (!leaking && leak.isPlaying)
            leak.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Update leakage and warning sounds.
        leakSound.volume = leaking ? 0.12f : 0f;
        warningSound.volume = warning && !active
            ? 0.08f + amount * 0.12f : 0f;
    }

    // Play the energy absorption sound.
    public void PlayPump()
    {
        sounds.PlayOneShot(pumpSound, 0.5f);
    }

    // Play the successful activation or overcharge effect.
    public void Burst(bool active)
    {
        if (!active)
        {
            backfire.Play();
            sounds.PlayOneShot(failureSound, 0.5f);
            return;
        }

        success.Play();
        sounds.PlayOneShot(successSound, 0.6f);

        // Illuminate the runes after successful activation.
        foreach (Renderer renderer in runeRenderers)
        {
            foreach (Material material in renderer.materials)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.cyan * 1.5f);
            }
        }
    }
}