using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UIGame
{
    /// <summary>
    /// Global URP post-processing: a little film grain (the paper's tooth under the pencil), soft bloom and
    /// vignette, a chromatic "warp" when stepping through the mirror, and a red pulsing vignette when time is
    /// almost up.
    /// </summary>
    public class PostFx : MonoBehaviour
    {
        private Bloom _bloom;
        private Vignette _vignette;
        private ChromaticAberration _chromatic;
        private LensDistortion _lens;
        private FilmGrain _grain;
        private VolumeProfile _profile;

        private float _warp;
        private float _danger;

        private const float BaseVignette = 0.22f;

        private void Awake()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "Mirror Image Post FX";
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = _profile;

            _bloom = _profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.85f);
            _bloom.intensity.Override(0.35f);
            _bloom.scatter.Override(0.65f);

            _vignette = _profile.Add<Vignette>(true);
            _vignette.intensity.Override(BaseVignette);
            _vignette.smoothness.Override(0.5f);
            _vignette.color.Override(Color.black);

            _chromatic = _profile.Add<ChromaticAberration>(true);
            _chromatic.intensity.Override(0f);

            _grain = _profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Medium2);
            _grain.intensity.Override(0.28f);
            _grain.response.Override(0.6f);

            _lens = _profile.Add<LensDistortion>(true);
            _lens.intensity.Override(0f);
            _lens.scale.Override(1f);
        }

        /// <summary>Kick of chromatic aberration and lens warp, decaying over ~0.6 s.</summary>
        public void Warp(float strength = 1f) => _warp = Mathf.Max(_warp, strength);

        /// <summary>0 = calm, 1 = time is almost up.</summary>
        public void SetDanger(float danger) => _danger = Mathf.Clamp01(danger);

        private void Update()
        {
            _warp = Mathf.MoveTowards(_warp, 0f, Time.unscaledDeltaTime / 0.6f);
            float w = _warp * _warp;
            _chromatic.intensity.value = Mathf.Clamp01(w * 0.9f);
            _lens.intensity.value = -0.35f * w;
            _lens.scale.value = 1f - 0.04f * w;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            _vignette.intensity.value = BaseVignette + _danger * (0.12f + 0.1f * pulse);
            _vignette.color.value = Color.Lerp(Color.black, new Color(0.55f, 0.05f, 0.08f), _danger * (0.6f + 0.4f * pulse));
        }

        private void OnDestroy()
        {
            if (_profile != null) Destroy(_profile);
        }
    }
}
