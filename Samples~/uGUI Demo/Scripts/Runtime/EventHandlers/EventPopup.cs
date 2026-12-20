// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

using UnityEngine;
using UnityEngine.UI;

// ReSharper disable once CheckNamespace -- namespace mirrors the package's own scheme, not the Assets/Samples/<name>/<version> import path Unity generates locally
namespace TestHelper.UI.Samples.UguiDemo
{
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("/")] // Hide from "Add Component" picker
    public class EventPopup : MonoBehaviour
    {
        [field: SerializeField]
        private float Lifetime { get; set; } = 1.0f;

        [field: SerializeField]
        private float Speed { get; set; } = 40.0f;

        internal Image ParentImage { private get; set; }
        private Image _background;
        private float _scaleFactor;
        private float _elapsed;

        private static EventPopup s_lastPopup;

        private void Start()
        {
            var canvas = GetComponentInParent<Canvas>();
            _scaleFactor = canvas ? canvas.scaleFactor : 1.0f;

            _background = GetComponent<Image>();

            if (ParentImage && ParentImage.color != Color.white)
            {
                Color.RGBToHSV(ParentImage.color, out var h, out var _, out var _);
                _background.color = Color.HSVToRGB(h, 1.0f, 0.3f);
            }

            var text = GetComponentInChildren<Text>();
            text.text = name;

#if UNITY_2021_2_OR_NEWER
            var width = System.MathF.Max(text.preferredWidth + 8.0f, 60.0f);
#else
            var width = Mathf.Max(text.preferredWidth + 8.0f, 60.0f);
#endif
            var height = text.preferredHeight + 4.0f;
            _background.rectTransform.sizeDelta = new Vector2(width, height);

            transform.localPosition -= Vector3.down * (height * 0.5f);

            if (s_lastPopup)
            {
                s_lastPopup.transform.SetParent(transform, true); // Make chaining for bulk moves

                var lastPos = s_lastPopup.transform.localPosition;
                if (lastPos.y < height)
                {
                    // force up to avoid overlap
                    s_lastPopup.transform.localPosition = new Vector3(lastPos.x, height - 6.0f, lastPos.z);
                }
            }

            s_lastPopup = this;
        }

        private void Update()
        {
            // Not Destroy(gameObject, Lifetime): its delay runs on scaled time, so the popup would stay while Time.timeScale is 0.
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (this == s_lastPopup)
            {
                transform.Translate(Vector3.up * (Time.unscaledDeltaTime * Speed * _scaleFactor));
            }

            var color = _background.color;
            color.a -= Time.unscaledDeltaTime / Lifetime;
            _background.color = color;
        }
    }
}
