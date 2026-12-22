using UnityEngine;
using UnityEngine.UI;

namespace ComboDemo.TowerDefense
{
    public static class TowerDefenseEntry
    {
        public static void Install(Transform parent)
        {
            if (parent == null || parent.Find("TowerDefenseEntryButton") != null)
                return;

            var buttonObject = new GameObject("TowerDefenseEntryButton", typeof(RectTransform));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(-250f, 18f);
            rect.sizeDelta = new Vector2(220f, 62f);

            var image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.11f, 0.53f, 0.85f, 0.96f);
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(TowerDefenseBattle.Open);

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(buttonObject.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 4f);
            labelRect.offsetMax = new Vector2(-8f, -4f);
            var label = labelObject.AddComponent<Text>();
            label.font = Resources.Load<Font>("Fonts/RoundFonts");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.text = "开始战斗\n<size=15>3 分钟随机合成塔防</size>";
            label.fontSize = 23;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.supportRichText = true;
            label.raycastTarget = false;
        }
    }
}
