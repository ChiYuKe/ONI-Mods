using TMPro;
using UnityEngine;

namespace StorageNetwork.UI
{
    public sealed partial class StorageNetworkPanel
    {
        private GameObject operationToast;
        private TextMeshProUGUI operationToastText;
        private float operationToastExpires;

        private void ShowOperationToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (operationToast == null)
            {
                operationToast = CreatePlainImage("OperationToast", transform, new Color(0.12f, 0.16f, 0.19f, 0.96f));
                operationToast.AddComponent<CanvasGroup>().blocksRaycasts = false;
                RectTransform rect = operationToast.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 44f);
                rect.sizeDelta = new Vector2(520f, 54f);
                operationToastText = CreateText("Message", operationToast.transform, string.Empty, 13, TextAlignmentOptions.Center);
                operationToastText.color = Color.white;
                operationToastText.textWrappingMode = TextWrappingModes.Normal;
                Stretch(operationToastText.rectTransform(), 12f, 5f);
            }
            operationToastText.text = message;
            operationToastExpires = Time.unscaledTime + 3f;
            operationToast.SetActive(true);
            operationToast.transform.SetAsLastSibling();
        }

        private void UpdateOperationToast()
        {
            if (operationToast != null && operationToast.activeSelf && Time.unscaledTime >= operationToastExpires)
                operationToast.SetActive(false);
        }
    }
}
