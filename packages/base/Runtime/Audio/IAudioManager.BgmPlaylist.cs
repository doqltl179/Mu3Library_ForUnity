using UnityEngine;

namespace Mu3Library.Audio
{
    public partial interface IAudioManager
    {
        /// <summary>
        /// Starts playing the given clips as a BGM playlist.
        /// Stops any currently playing BGM before starting.
        /// loopCount &lt;= 0 means infinite cycles. loopCount &gt; 0 plays that many full cycles.
        /// PlayBgm, PlayBgmForce, TransitionBgm, or StopBgm called while it runs ends it.
        /// </summary>
        public void PlayBgmPlaylist(AudioClip[] clips);
        public void PlayBgmPlaylist(AudioClip[] clips, int loopCount);
        public void PlayBgmPlaylist(AudioClip[] clips, bool shuffle);
        public void PlayBgmPlaylist(AudioClip[] clips, float interval);
        public void PlayBgmPlaylist(AudioClip[] clips, int loopCount, bool shuffle);
        public void PlayBgmPlaylist(AudioClip[] clips, int loopCount, float interval);
        public void PlayBgmPlaylist(AudioClip[] clips, bool shuffle, float interval);
        public void PlayBgmPlaylist(AudioClip[] clips, int loopCount, bool shuffle, float interval);

        /// <summary>
        /// Stops the active BGM playlist and the current track, also one that no playlist plays.
        /// </summary>
        public void StopBgmPlaylist();
        /// <summary>
        /// Stops the BGM playlist that was started with <paramref name="clips"/>, the same array and not
        /// an equal one. Once it has ended or another BGM has replaced it, nothing is stopped, so a system
        /// that shares the manager can stop its own playlist only.
        /// An implementation that does not define this method stops the BGM whatever plays.
        /// </summary>
        public void StopBgmPlaylist(AudioClip[] clips) => StopBgmPlaylist();
    }
}
