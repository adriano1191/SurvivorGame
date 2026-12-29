using UnityEngine;

[CreateAssetMenu(fileName = "Sound_", menuName = "SurvivorGame/Sound Data")]
public class SoundData : ScriptableObject
{
    public AudioClip[] clips;

    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.5f, 2f)] public float pitchMin = 0.95f;
    [Range(0.5f, 2f)] public float pitchMax = 1.05f;

    [Tooltip("Minimalny odstęp w sekundach między kolejnymi odtworzeniami tego dźwięku.")]
    public float minInterval = 0.05f;

    [Tooltip("Ile razy ten dźwięk może grać jednocześnie.")]
    [Min(1)] public int maxInstances = 4;

    public AudioClip PickClip()
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }
}