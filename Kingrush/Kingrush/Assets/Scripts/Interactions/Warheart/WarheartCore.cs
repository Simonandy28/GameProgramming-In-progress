namespace WarheartKingdomDemo
{
using UnityEngine;

public class WarheartCore : MonoBehaviour
{
    [SerializeField] private Transform energyCore;
    [SerializeField] private Renderer coreRenderer;
    [SerializeField] private Renderer[] runeRenderers;
    [SerializeField] private Light coreLight;
    [SerializeField] private ParticleSystem leak, success, backfire;
    [SerializeField] private AudioSource sounds, leakSound, warningSound;
    [SerializeField] private AudioClip pumpSound, successSound, failureSound;
    private Vector3 startPosition, startScale;
    private Material[] materials;

    void Awake()
    {
        startPosition = energyCore.localPosition;
        startScale = energyCore.localScale;
        materials = coreRenderer.materials;
        foreach (Material material in materials) material.EnableKeyword("_EMISSION");
    }
    public void ShowEnergy(float energy, bool leaking, bool active, bool unstable = false)
    {
        float amount = energy / 100;
        float shake = (unstable || energy >= 85) && !active ? Mathf.Sin(Time.time * 35) * .025f : 0;
        energyCore.localPosition = startPosition + new Vector3(shake, Mathf.Sin(Time.time * 1.5f) * .08f, 0);
        energyCore.Rotate(0, 15 * Time.deltaTime, 0);
        energyCore.localScale = startScale * (1 + amount * .65f);
        Color glow = active ? Color.cyan : new Color(1, .015f, .005f);
        float heartbeat = .3f * (1 + Mathf.Sin(Time.time * (unstable || energy >= 85 ? 8 : 3)));
        coreLight.color = glow;
        coreLight.intensity = active ? 3 : 1.2f + amount * 2 + heartbeat;
        foreach (Material material in materials) material.SetColor("_EmissionColor", glow * (2.5f + amount * 3 + heartbeat));
        if (leaking && !leak.isEmitting) leak.Play();
        if (!leaking && leak.isPlaying) leak.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        leakSound.volume = leaking ? .12f : 0;
        warningSound.volume = !active && (unstable || energy >= 85) ? .08f + amount * .12f : 0;
    }
    public void PlayPump() { sounds.PlayOneShot(pumpSound, .5f); }
    public void Burst(bool active)
    {
        if (active) {
            success.Play();
            sounds.PlayOneShot(successSound, .6f);
            foreach (Renderer renderer in runeRenderers)
                foreach (Material material in renderer.materials) {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", Color.cyan * 1.5f);
                }
        }
        else { backfire.Play(); sounds.PlayOneShot(failureSound, .5f); }
    }
}

}
