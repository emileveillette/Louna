using UnityEngine;

namespace Louna.Gameplay.Effects
{
    /// <summary>
    /// A visual + sound effect that plays once, in a given colour, then removes
    /// itself. Lives on the VFX prefab, so whoever spawns it only says
    /// "play here, in this colour" and never touches particle settings.
    /// </summary>
    public sealed class OneShotEffect : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _particles;
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _clip;

        public void Play(Color color)
        {
            if (_particles != null)
            {
                // Tint the renderer (our ToonLit shader ignores particle vertex colour)...
                RendererTint.Apply(_particles.GetComponent<Renderer>(), color);

                // ...and the particles too, in case it moves to a particle shader later.
                ParticleSystem.MainModule main = _particles.main;
                main.startColor = color;

                _particles.Play(withChildren: true);
            }

            if (_audio != null && _clip != null)
            {
                _audio.PlayOneShot(_clip);
            }

            Destroy(gameObject, GetDuration());
        }

        /// <summary>How long until both the particles and the sound are finished.</summary>
        private float GetDuration()
        {
            float duration = 0f;

            if (_particles != null)
            {
                ParticleSystem.MainModule main = _particles.main;
                duration = main.duration + main.startLifetime.constantMax;
            }

            if (_clip != null)
            {
                duration = Mathf.Max(duration, _clip.length);
            }

            return duration;
        }

        private void Reset()
        {
            _particles = GetComponentInChildren<ParticleSystem>();
            _audio = GetComponent<AudioSource>();
        }
    }
}
