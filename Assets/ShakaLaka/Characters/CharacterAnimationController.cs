using UnityEngine;

namespace ShakaLaka.Characters
{
    /// <summary>
    /// Plays imported clips through the legacy Animation component that glTFast attaches when
    /// AnimationMethod.Legacy is used. No AnimatorController asset is required, which is why this
    /// path works for models that arrive as bare .glb files.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAnimationController : MonoBehaviour
    {
        private Animation _animation;
        private string _idleClipName;

        public bool HasAnimation
        {
            get { return _animation != null && HasAnyClip(); }
        }

        public void Initialise(string idleClipName)
        {
            _idleClipName = idleClipName;
            _animation = GetComponentInChildren<Animation>(true);
        }

        /// <summary>Plays the named idle clip, or the first available clip when none is named.</summary>
        public void PlayIdle()
        {
            if (_animation == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_idleClipName))
            {
                AnimationClip named = _animation.GetClip(_idleClipName);
                if (named != null)
                {
                    AnimationState state = _animation[_idleClipName];
                    if (state != null)
                    {
                        state.wrapMode = WrapMode.Loop;
                    }

                    _animation.Play(_idleClipName);
                    return;
                }

                Debug.LogWarning(
                    "[Shaka Laka] Idle clip '" + _idleClipName + "' is not in the model; falling back to the first clip.");
            }

            if (_animation.clip != null)
            {
                _animation.Play();
                return;
            }

            foreach (AnimationState state in _animation)
            {
                state.wrapMode = WrapMode.Loop;
                _animation.Play(state.name);
                return;
            }
        }

        public void Stop()
        {
            if (_animation != null)
            {
                _animation.Stop();
            }
        }

        private bool HasAnyClip()
        {
            if (_animation == null)
            {
                return false;
            }

            if (_animation.clip != null)
            {
                return true;
            }

            foreach (AnimationState state in _animation)
            {
                if (state != null && state.clip != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
