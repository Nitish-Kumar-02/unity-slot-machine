using System.Collections;
using UnityEngine;

namespace SlotMachine.Audio
{
    /// <summary>
    /// Procedural sound effects generated with sine tones, so the project
    /// needs no external audio files (Assets/Sounds is reserved for optional
    /// recorded clips). Swap these clips for .wav files if desired - the
    /// public Play* API stays the same.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _click;
        private AudioClip _spinStart;
        private AudioClip _reelStop;
        private AudioClip _error;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _click = MakeTone(880f, 0.06f);
            _spinStart = MakeTone(440f, 0.15f);
            _reelStop = MakeTone(180f, 0.12f);
            _error = MakeTone(140f, 0.25f);
        }

        public void PlayClick() => _source.PlayOneShot(_click, 0.5f);
        public void PlaySpinStart() => _source.PlayOneShot(_spinStart, 0.6f);
        public void PlayReelStop() => _source.PlayOneShot(_reelStop, 0.8f);
        public void PlayError() => _source.PlayOneShot(_error, 0.7f);

        /// <summary>Rising tension cue while the third reel anticipates.</summary>
        public void PlayAnticipation() => StartCoroutine(AnticipationRise());

        private IEnumerator AnticipationRise()
        {
            foreach (float frequency in new[] { 660f, 880f, 1175f })
            {
                _source.PlayOneShot(MakeTone(frequency, 0.22f), 0.55f);
                yield return new WaitForSeconds(0.17f);
            }
        }

        /// <summary>Near-miss descending cue (first two matched, third missed).</summary>
        public void PlayNearMiss() => StartCoroutine(NearMissFall());

        private IEnumerator NearMissFall()
        {
            _source.PlayOneShot(MakeTone(330f, 0.2f), 0.6f);
            yield return new WaitForSeconds(0.18f);
            _source.PlayOneShot(MakeTone(262f, 0.3f), 0.6f);
        }

        /// <summary>Short rising arpeggio; longer for a jackpot.</summary>
        public void PlayWin(bool jackpot) => StartCoroutine(WinArpeggio(jackpot));

        private IEnumerator WinArpeggio(bool jackpot)
        {
            float[] notes = jackpot
                ? new[] { 523f, 659f, 784f, 1047f, 1319f, 1568f }
                : new[] { 523f, 659f, 784f, 1047f };
            foreach (float frequency in notes)
            {
                _source.PlayOneShot(MakeTone(frequency, 0.22f), 0.7f);
                // Coin-shimmer harmonic layer on top of the arpeggio.
                _source.PlayOneShot(MakeTone(frequency * 2f, 0.1f), 0.22f);
                yield return new WaitForSeconds(0.13f);
            }
        }

        private static AudioClip MakeTone(float frequency, float durationSeconds)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * durationSeconds);
            var samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = 1f - (float)i / sampleCount; // fade out, no clicks
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.6f;
            }
            AudioClip clip = AudioClip.Create($"tone-{frequency}", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
