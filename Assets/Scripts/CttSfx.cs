using UnityEngine;

namespace CatchTheTroublemaker
{
    /// <summary>
    /// Small singleton for UI and coin sound effects. GameManager creates it at
    /// runtime and passes the clips wired in the Inspector, so it works in any scene.
    /// </summary>
    public class CttSfx : MonoBehaviour
    {
        public static CttSfx Instance { get; private set; }

        private AudioSource source;
        private AudioSource dialogueSource;
        private AudioClip hover;
        private AudioClip press;
        private AudioClip coin;
        private AudioClip[] freezeClips = System.Array.Empty<AudioClip>();
        private int freezeClipIndex;

        private void Awake()
        {
            Instance = this;
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;

            // Dialogue is on its own source so a UI/coin one-shot cannot cut it off.
            foreach (AudioSource existing in GetComponents<AudioSource>())
                if (existing != source) { dialogueSource = existing; break; }
            if (dialogueSource == null) dialogueSource = gameObject.AddComponent<AudioSource>();
            dialogueSource.playOnAwake = false;
            dialogueSource.loop = false;
        }

        public void Configure(AudioClip hoverClip, AudioClip pressClip, AudioClip coinClip,
            AudioClip[] freeze = null)
        {
            hover = hoverClip;
            press = pressClip;
            coin = coinClip;
            freezeClips = freeze != null && freeze.Length > 0 ? freeze : System.Array.Empty<AudioClip>();
        }

        public void PlayHover() => Play(hover);
        public void PlayPress() => Play(press);
        public void PlayCoin() => Play(coin);

        /// <summary>Alternates the two exported Freeze Ray clips so repeated shots vary.</summary>
        public void PlayFreezeRay()
        {
            if (freezeClips.Length == 0) return;
            Play(freezeClips[freezeClipIndex % freezeClips.Length]);
            freezeClipIndex++;
        }

        /// <summary>Result voice line; replaces any line still playing.</summary>
        public void PlayDialogue(AudioClip clip)
        {
            StopDialogue();
            if (clip == null || dialogueSource == null) return;
            dialogueSource.PlayOneShot(clip);
        }

        public void StopDialogue()
        {
            if (dialogueSource != null) dialogueSource.Stop();
        }

        private void Play(AudioClip clip)
        {
            if (clip == null || source == null) return;
            source.PlayOneShot(clip);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
