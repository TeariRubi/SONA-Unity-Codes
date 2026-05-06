using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CityPeople
{
    public class CityPeople : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Autoplay random animation clips")] 
        private bool AutoPlayAnimations = true;

        [SerializeField]
        [Tooltip("Overrides palette materials, skips other objects")]
        private Material PaletteOverride;

        public string CurrentPaletteName { get; private set; }

        private AnimationClip[] myClips;
        private Animator animator;

        public const string people_pal_prefix = "people_pal";
        private List<Renderer> _paletteMeshes;

        // ✅ Allowed animation names (UPDATED)
        private HashSet<string> allowedClips = new HashSet<string>()
        {
            "idle_phoneTalking_180f",
            "idle_selfcheck_1_300f",
            "idle_f_1_150f",
            "idle_f_2_190f",
            "idle_m_1_200f",
            "idle_m_2_220f"
        };

        private void Awake()
        {
            var AllRenderers = gameObject.GetComponentsInChildren<Renderer>();
            _paletteMeshes = new List<Renderer>();

            foreach (Renderer r in AllRenderers)
            {
                var matName = r.sharedMaterial.name;
                var len = Math.Min(people_pal_prefix.Length, matName.Length);

                if (matName.Substring(0, len) == CityPeople.people_pal_prefix)
                {
                    _paletteMeshes.Add(r);
                }
            }

            if (_paletteMeshes.Count > 0)
            {
                CurrentPaletteName = _paletteMeshes[0].sharedMaterial.name;
            }

            if (PaletteOverride != null)
            {
                SetPalette(PaletteOverride);
            }
        }

        void Start()
        {
            animator = GetComponent<Animator>();

            if (animator != null)
            {
                myClips = animator.runtimeAnimatorController.animationClips;

                if (AutoPlayAnimations)
                {
                    PlayAnyClip();
                    StartCoroutine(ShuffleClips());
                }
            }

            if (AutoPlayAnimations)
            {
                CapsuleCollider collider = gameObject.AddComponent<CapsuleCollider>();
                collider.center = new Vector3(0f, 0.8f, 0f);
                collider.radius = 0.3f;
                collider.height = 1.77f;
                collider.direction = 1;
            }
        }

        public void SetPalette(Material mat)
        {
            if (mat != null)
            {
                if (mat.name.StartsWith(people_pal_prefix))
                {
                    CurrentPaletteName = mat.name;

                    foreach (Renderer r in _paletteMeshes)
                    {
                        r.material = mat;
                    }
                }
                else
                {
                    Debug.Log("Material name should start with 'people_pal...' by convention.");
                }
            }
        }

        public void PlayAnyClip()
        {
            if (myClips != null && myClips.Length > 0)
            {
                List<AnimationClip> validClips = new List<AnimationClip>();

                foreach (var clip in myClips)
                {
                    if (allowedClips.Contains(clip.name))
                    {
                        validClips.Add(clip);
                    }
                }

                if (validClips.Count > 0)
                {
                    var cl = validClips[Random.Range(0, validClips.Count)];
                    animator.CrossFadeInFixedTime(cl.name, 1.0f, -1, Random.value * cl.length);
                }
                else
                {
                    Debug.LogWarning("No matching allowed animation clips found.");
                }
            }
            else
            {
                Debug.LogWarning("Missing animation clips.");
            }
        }

        IEnumerator ShuffleClips()
        {
            while (true)
            {
                yield return new WaitForSeconds(15.0f + Random.value * 5.0f);
                PlayAnyClip();
            }
        }
    }
}