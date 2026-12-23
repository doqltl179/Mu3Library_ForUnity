using System;
using UnityEngine;

namespace Mu3Library.Audio
{
    public partial class AudioManager
    {
        private AudioController _bgmMainController = null;
        private AudioController _bgmSubController = null;

        private const float DefaultBgmVolume = 0.8f;

        private float _bgmVolume = DefaultBgmVolume;
        public float BgmVolume
        {
            get => _bgmVolume;
            set => SetBgmVolume(value);
        }

        private float _calculatedBgmVolume = DefaultMasterVolume * DefaultBgmVolume;
        public float CalculatedBgmVolume => _calculatedBgmVolume;



        /// <summary>
        /// Fades the BGM in, and resumes it first when a pause or <see cref="FadeOutBgm"/> left it paused.
        /// Between two tracks of a playlist it lets the playlist go on, whose next track starts at full
        /// volume.
        /// </summary>
        public void FadeInBgm(float fadeTime = 1.0f) => FadeInBgmInternal(fadeTime, null);

        /// <summary>
        /// The fade-in body the callback and the UniTask paths share. Returns the controller that
        /// fades, null when there is no BGM, and reports the end of the fade-in.
        /// </summary>
        private AudioController FadeInBgmInternal(float fadeTime, Action onFadedIn)
        {
            AudioController controller = _bgmMainController;
            if (controller == null)
            {
                return null;
            }
            else if (controller.IsPaused)
            {
                controller.UnPause();
            }
            else if (!controller.IsPlaying && !controller.IsInLoopInterval && !_isPlaylistWaitingInterval)
            {
                controller.Play();
            }

            // Nothing is audible between two playlist tracks, so the fade ends at once there.
            controller.FadeIn(_isPlaylistWaitingInterval ? 0.0f : fadeTime, onFadedIn);

            return controller;
        }

        /// <summary>
        /// Fades the BGM out and pauses it, which also holds back the next track of a running playlist.
        /// <see cref="FadeInBgm"/> resumes it, while <see cref="UnPause"/> and <see cref="UnPauseBgm"/>
        /// leave it paused.
        /// </summary>
        public void FadeOutBgm(float fadeTime = 1.0f) => FadeOutBgmInternal(fadeTime, null);

        /// <summary>
        /// The fade-out body the callback and the UniTask paths share. Returns the controller that
        /// fades, null when nothing plays, and reports the end of the fade-out.
        /// </summary>
        private AudioController FadeOutBgmInternal(float fadeTime, Action onFadedOut)
        {
            AudioController controller = _bgmMainController;
            if (controller == null)
            {
                return null;
            }

            // IsCompleted covers: finished naturally or Stop() was called.
            // FadeOut() already handles IsInLoopInterval by calling the callback immediately.
            if (controller.IsCompleted)
            {
                // Nothing is audible between two playlist tracks, but the pause holds the next one back.
                if (_isPlaylistWaitingInterval)
                {
                    controller.PauseFadedOut();
                }

                return null;
            }

            controller.FadeOut(fadeTime, () =>
            {
                controller.PauseFadedOut();
                onFadedOut?.Invoke();
            });

            return controller;
        }

        public void PauseBgm()
        {
            if (_bgmMainController != null)
            {
                _bgmMainController.Pause();
            }
            if (_bgmSubController != null)
            {
                _bgmSubController.Pause();
            }
        }

        public void PlayBgm(AudioClip clip) => PlayBgm(clip, AudioSourceSettings.BgmStandard);

        /// <summary>
        /// Plays <paramref name="clip"/> as the BGM at full volume and ends a running playlist.
        /// Asking for the clip that already plays keeps it playing, and cancels a fade-out running on it.
        /// A clip the playlist was playing starts again under <paramref name="settings"/> instead,
        /// because the playlist plays each track once.
        /// </summary>
        public void PlayBgm(AudioClip clip, AudioSourceSettings settings)
        {
            if (clip == null)
            {
                Debug.LogError($"BGM clip is NULL.");
                return;
            }

            // A track the caller picks replaces the playlist, whose next track would otherwise
            // take over the controller once this one ends or the gap between tracks runs out.
            bool wasPlaylistActive = _isPlaylistActive;
            CancelPlaylist();

            // The controller holds the playlist's play-once settings, which would end the clip
            // after this play, so a clip the playlist was playing starts again under the caller's.
            PlayBgmInternal(clip, settings, keepSameClip: !wasPlaylistActive);
        }

        /// <summary>
        /// The play path <see cref="PlayBgm(AudioClip, AudioSourceSettings)"/> and the playlist
        /// share. It leaves the playlist running, so the playlist plays its tracks through it.
        /// With <paramref name="keepSameClip"/>, the clip that already plays goes on as it is.
        /// </summary>
        private void PlayBgmInternal(AudioClip clip, AudioSourceSettings settings, bool keepSameClip = true)
        {
            if (_bgmMainController != null)
            {
                if (keepSameClip && _bgmMainController.IsPlaying && _bgmMainController.IsSameClip(clip))
                {
                    // The fade-out would pause the clip that was just asked for, so the request
                    // cancels it and the clip goes on at full volume.
                    if (_bgmMainController.IsFadingOut)
                    {
                        _bgmMainController.FadeIn(0.0f);
                        return;
                    }

                    Debug.LogWarning($"Requested clip is same with current clip. clip: {clip.name}");
                    return;
                }

                InitializeAudioController(_bgmMainController, clip, settings);
            }
            else
            {
                AudioSource source = CreateAudioSource("BgmSource");
                _bgmMainController = CreateAudioController<BgmController>(source, clip, settings);
            }

            _bgmMainController.SetMixerGroup(_bgmMixerGroup);
            _bgmMainController.FadeVolume = 1.0f;
            _bgmMainController.RecalculateVolume();
            _bgmMainController.Play();
        }

        /// <summary>
        /// Dips the BGM to <paramref name="duckVolume"/>, holds it, and brings it back, which is
        /// what lets a voice line or a heavy SFX sit on top of the music for a moment.
        /// </summary>
        public void DuckBgm(float duckVolume = 0.3f, float fadeOutTime = 0.2f, float holdTime = 0.5f, float fadeInTime = 0.5f)
        {
            if (_bgmMainController == null || _bgmMainController.IsCompleted)
            {
                return;
            }

            _bgmMainController.Duck(duckVolume, fadeOutTime, holdTime, fadeInTime);
        }

        public void PlayBgmForce(AudioClip clip) => PlayBgmForce(clip, AudioSourceSettings.BgmStandard);

        public void PlayBgmForce(AudioClip clip, AudioSourceSettings settings)
        {
            if (_bgmMainController != null && _bgmMainController.IsPlaying)
            {
                _bgmMainController.Stop();
            }

            PlayBgm(clip, settings);
        }

        public void PlayBgmForceWithKey(string key) => PlayBgmForceWithKey(key, AudioSourceSettings.BgmStandard);

        public void PlayBgmForceWithKey(string key, AudioSourceSettings settings)
        {
            if (TryGetCachedAudioResource(key, out AudioClip clip))
            {
                PlayBgmForce(clip, settings);
            }
        }

        public void PlayBgmWithKey(string key) => PlayBgmWithKey(key, AudioSourceSettings.BgmStandard);

        public void PlayBgmWithKey(string key, AudioSourceSettings settings)
        {
            if (TryGetCachedAudioResource(key, out AudioClip clip))
            {
                PlayBgm(clip, settings);
            }
        }

        public void ResetBgmVolume()
        {
            SetBgmVolume(DefaultBgmVolume);
        }

        public void StopBgm()
        {
            CancelPlaylist();

            if (_bgmMainController != null)
            {
                _bgmMainController.Stop();
            }
            if (_bgmSubController != null)
            {
                _bgmSubController.Stop();
            }
        }

        public void TransitionBgm(AudioClip clip) => TransitionBgm(clip, 1.0f, AudioSourceSettings.BgmStandard);

        public void TransitionBgm(AudioClip clip, float transitionTime) => TransitionBgm(clip, transitionTime, AudioSourceSettings.BgmStandard);

        public void TransitionBgm(AudioClip clip, float transitionTime, AudioSourceSettings settings)
            => TransitionBgmInternal(clip, transitionTime, settings, null);

        /// <summary>
        /// The transition body the callback and the UniTask paths share. Returns the controller
        /// the new track plays on, null when the clip is missing, and reports the end of its
        /// fade-in, which is what ends the transition.
        /// </summary>
        internal AudioController TransitionBgmInternal(AudioClip clip, float transitionTime, AudioSourceSettings settings, Action onFadedIn)
        {
            if (clip == null)
            {
                Debug.LogError($"BGM clip is NULL.");
                return null;
            }

            // Like PlayBgm, a transition the caller starts ends the playlist.
            CancelPlaylist();

            AudioController from = _bgmMainController;
            if (from != null)
            {
                from.FadeOut(transitionTime, from.Stop);
            }

            AudioController to = _bgmSubController;
            if (to == null)
            {
                AudioSource source = CreateAudioSource("BgmSource");
                to = CreateAudioController<BgmController>(source, clip, settings);
            }

            to.SetMixerGroup(_bgmMixerGroup);

            if (!to.IsPlaying || !to.IsSameClip(clip))
            {
                InitializeAudioController(to, clip, settings);
                to.FadeVolume = 0.0f;
                to.RecalculateVolume();
                to.Play();
            }

            to.FadeIn(transitionTime, onFadedIn);

            _bgmMainController = to;
            _bgmSubController = from;

            return to;
        }

        public void TransitionBgmWithKey(string key) => TransitionBgmWithKey(key, 1.0f, AudioSourceSettings.BgmStandard);

        public void TransitionBgmWithKey(string key, float transitionTime) => TransitionBgmWithKey(key, transitionTime, AudioSourceSettings.BgmStandard);

        public void TransitionBgmWithKey(string key, float transitionTime, AudioSourceSettings settings)
        {
            if (TryGetCachedAudioResource(key, out AudioClip clip))
            {
                TransitionBgm(clip, transitionTime, settings);
            }
        }

        /// <summary>
        /// Resumes a paused BGM. One that <see cref="FadeOutBgm"/> faded out stays paused, since it
        /// would play on in silence.
        /// </summary>
        public void UnPauseBgm()
        {
            if (_bgmMainController != null && !_bgmMainController.IsFadedOut)
            {
                _bgmMainController.UnPause();
            }
            if (_bgmSubController != null)
            {
                _bgmSubController.UnPause();
            }
        }

        private void SetBgmVolume(float value)
        {
            value = Mathf.Clamp01(value);
            if (_bgmVolume == value)
            {
                return;
            }

            _bgmVolume = value;
            _calculatedBgmVolume = _masterVolume * value;

            if (_bgmMainController != null)
            {
                _bgmMainController.RecalculateVolume();
            }
            if (_bgmSubController != null)
            {
                _bgmSubController.RecalculateVolume();
            }

            OnBgmVolumeChanged?.Invoke(_bgmVolume);
        }

    }
}
