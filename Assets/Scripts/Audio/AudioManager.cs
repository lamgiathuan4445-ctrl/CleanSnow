using UnityEngine;

namespace CleanSnow.Audio
{
    /// <summary>
    /// Centralized audio manager with ready AudioClip slots, pitch variation, cooldown throttling, and gain controls.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Gain Layer")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.9f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.30f;

        [Header("Audio Clips - Co the keo tha am thanh tuy chinh")]
        [SerializeField] private AudioClip snowScoopClip;
        [SerializeField] private AudioClip snowHeavyBreakClip;
        [SerializeField] private AudioClip snowBlowerClip;
        [SerializeField] private AudioClip coinDepositClip;
        [SerializeField] private AudioClip upgradeBuyClip;
        [SerializeField] private AudioClip keyRevealClip;
        [SerializeField] private AudioClip keyPickupClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip winterBgmClip;

        [Header("Throttle Cooldowns")]
        [SerializeField] private float scoopCooldown = 0.11f;
        [SerializeField] private float coinCooldown = 0.09f;

        private float nextScoopTime;
        private float nextCoinTime;

        public float EffectiveBgmVolume => bgmSource != null ? bgmSource.volume : 0f;
        public float EffectiveSfxScale => masterVolume * sfxVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            ApplyVolumes();
            if (bgmSource != null && winterBgmClip != null)
            {
                bgmSource.clip = winterBgmClip;
                bgmSource.loop = true;
                if (!bgmSource.isPlaying)
                    bgmSource.Play();
            }
        }

        public void SetVolumes(float master, float sfx, float bgm)
        {
            masterVolume = Mathf.Clamp01(master);
            sfxVolume = Mathf.Clamp01(sfx);
            bgmVolume = Mathf.Clamp01(bgm);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (bgmSource != null)
                bgmSource.volume = masterVolume * bgmVolume;

            if (sfxSource != null)
                sfxSource.volume = 1f;
        }

        public void PlaySnowScoop(bool isHeavyBreak, bool isBlower)
        {
            if (Time.unscaledTime < nextScoopTime)
                return;

            nextScoopTime = Time.unscaledTime + scoopCooldown;

            AudioClip clip = isHeavyBreak && snowHeavyBreakClip != null
                ? snowHeavyBreakClip
                : (isBlower && snowBlowerClip != null ? snowBlowerClip : snowScoopClip);

            PlayOneShotVaried(clip, isHeavyBreak ? 0.85f : 0.65f, 0.92f, 1.08f);
        }

        public void PlayCoinDeposit()
        {
            if (Time.unscaledTime < nextCoinTime)
                return;

            nextCoinTime = Time.unscaledTime + coinCooldown;
            PlayOneShotVaried(coinDepositClip, 0.72f, 0.94f, 1.08f);
        }

        public void PlayUpgradeBuy()
        {
            PlayOneShotFixed(upgradeBuyClip, 0.85f);
        }

        public void PlayKeyReveal()
        {
            PlayOneShotFixed(keyRevealClip, 0.9f);
        }

        public void PlayKeyPickup()
        {
            PlayOneShotFixed(keyPickupClip, 0.9f);
        }

        public void PlayVictory()
        {
            PlayOneShotFixed(victoryClip, 0.95f);
        }

        public bool AreAllClipsAssigned()
        {
            return snowScoopClip != null
                && snowHeavyBreakClip != null
                && snowBlowerClip != null
                && coinDepositClip != null
                && upgradeBuyClip != null
                && keyRevealClip != null
                && keyPickupClip != null
                && victoryClip != null
                && winterBgmClip != null;
        }

        private void PlayOneShotVaried(AudioClip clip, float volumeScale, float minPitch, float maxPitch)
        {
            if (sfxSource == null || clip == null)
                return;

            sfxSource.pitch = Random.Range(minPitch, maxPitch);
            sfxSource.PlayOneShot(clip, volumeScale * masterVolume * sfxVolume);
        }

        private void PlayOneShotFixed(AudioClip clip, float volumeScale)
        {
            if (sfxSource == null || clip == null)
                return;

            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(clip, volumeScale * masterVolume * sfxVolume);
        }
    }
}
