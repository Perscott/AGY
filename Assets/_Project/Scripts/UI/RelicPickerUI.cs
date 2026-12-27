using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    public class RelicPickerUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public Transform cardsContainer;

        public void ShowChoices(List<RelicSpec> pool, Action<RelicSpec> onPicked)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (cardsContainer == null)
            {
                onPicked?.Invoke(null);
                return;
            }

            for (int i = cardsContainer.childCount - 1; i >= 0; i--)
                Destroy(cardsContainer.GetChild(i).gameObject);

            if (pool == null || pool.Count == 0)
            {
                onPicked?.Invoke(null);
                return;
            }

            var shuffled = new List<RelicSpec>(pool);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = tmp;
            }

            int showCount = Mathf.Min(3, shuffled.Count);
            for (int i = 0; i < showCount; i++)
            {
                RelicSpec spec = shuffled[i];
                CreateRelicCard(spec, () =>
                {
                    if (panelRoot != null) panelRoot.SetActive(false);
                    onPicked?.Invoke(spec);
                });
            }
        }

        private void CreateRelicCard(RelicSpec spec, Action onClick)
        {
            var go = new GameObject("Relic_" + spec.RelicId);
            go.transform.SetParent(cardsContainer, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.15f, 0.13f, 0.20f, 0.96f);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 160f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 18;
            txt.color = new Color(1f, 0.92f, 0.78f, 1f);
            txt.text = $"{spec.DisplayName}\n\n{spec.Description}";
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 12f);
            trt.offsetMax = new Vector2(-12f, -12f);
        }
    }
}
