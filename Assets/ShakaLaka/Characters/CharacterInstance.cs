using System;
using UnityEngine;

namespace ShakaLaka.Characters
{
    /// <summary>A character that is currently instantiated in the scene.</summary>
    public sealed class CharacterInstance : IDisposable
    {
        private readonly LoadedModel _model;
        private CharacterAnimationController _animation;

        internal CharacterInstance(CharacterDefinition definition, LoadedModel model)
        {
            Definition = definition;
            _model = model;

            if (model != null && model.Root != null)
            {
                _animation = model.Root.GetComponent<CharacterAnimationController>();
                if (_animation == null)
                {
                    _animation = model.Root.AddComponent<CharacterAnimationController>();
                }

                _animation.Initialise(definition != null ? definition.idleAnimation : null);
            }
        }

        public CharacterDefinition Definition { get; private set; }

        public GameObject Root
        {
            get { return _model == null ? null : _model.Root; }
        }

        public bool HasAnimation
        {
            get { return _animation != null && _animation.HasAnimation; }
        }

        public void SetActive(bool active)
        {
            if (Root != null)
            {
                Root.SetActive(active);
            }
        }

        public void PlayIdle()
        {
            if (_animation != null)
            {
                _animation.PlayIdle();
            }
        }

        public void Dispose()
        {
            _animation = null;
            if (_model != null)
            {
                _model.Dispose();
            }
        }
    }

    public readonly struct CharacterLoadResult
    {
        public readonly CharacterInstance Instance;
        public readonly string Error;

        private CharacterLoadResult(CharacterInstance instance, string error)
        {
            Instance = instance;
            Error = error;
        }

        public bool Success
        {
            get { return Instance != null; }
        }

        public static CharacterLoadResult Ok(CharacterInstance instance)
        {
            return new CharacterLoadResult(instance, null);
        }

        public static CharacterLoadResult Failed(string error)
        {
            return new CharacterLoadResult(
                null,
                string.IsNullOrEmpty(error) ? "Unknown character error." : error);
        }
    }
}
