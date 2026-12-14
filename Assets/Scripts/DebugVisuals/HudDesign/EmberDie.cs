using UnityEngine;
using UnityEngine.UI;

namespace Burmalda.DebugVisuals.HudDesign
{
    // One die face, driven exclusively by the result already computed by RunState.
    public sealed class EmberDie
    {
        private readonly GameObject[] _pips = new GameObject[9];
        private readonly Text _unknown;

        public EmberDie(Transform parent, int side)
        {
            var die = HudUiPrimitives.CreateRoundedPanel(parent, "FateDie", new Color32(255, 227, 175, 255),
                new Color32(202, 130, 55, 255), 6, 28);
            var rect = die.rectTransform;
            rect.anchoredPosition = new Vector2(side * 108, 87);
            rect.sizeDelta = new Vector2(158, 158);
            rect.localRotation = Quaternion.Euler(0, 0, -side * 7);
            var ink = new Color32(70, 32, 27, 255);
            _unknown = HudUiPrimitives.CreateLabel(rect, "Unknown", "?", 100, ink, true, TextAnchor.MiddleCenter);
            _unknown.rectTransform.sizeDelta = rect.sizeDelta;
            for (int i = 0; i < _pips.Length; i++)
            {
                var pip = HudUiPrimitives.CreateRect(rect, "Pip");
                pip.sizeDelta = new Vector2(26, 26);
                pip.anchoredPosition = new Vector2(i % 3 - 1, 1 - i / 3) * 43;
                var image = pip.gameObject.AddComponent<Image>();
                image.sprite = HudUiPrimitives.BuildCircleSprite(ink);
                image.raycastTarget = false;
                _pips[i] = pip.gameObject;
            }
            Show(0);
        }

        public void Show(int value)
        {
            _unknown.gameObject.SetActive(value == 0);
            for (int i = 0; i < _pips.Length; i++)
            {
                bool visible = i switch
                {
                    4 => value % 2 == 1,
                    0 or 8 => value >= 2,
                    2 or 6 => value >= 4,
                    3 or 5 => value == 6,
                    _ => false
                };
                _pips[i].SetActive(visible);
            }
        }
    }
}
