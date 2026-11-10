using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI
{
    internal static class InputPatchSupport
    {
        private static readonly FieldInfo IgnoreRectMaskCullingField = typeof(TMP_Text).GetField(
            "ignoreRectMaskCulling",
            BindingFlags.Instance | BindingFlags.NonPublic);

        public static bool IsLibraryInput(TMP_InputField input)
        {
            return input != null &&
                   (input.GetComponent<NumberInputField>() != null ||
                    input.GetComponentInParent<NumberInputField>() != null ||
                    input.GetComponentInChildren<NumberInputField>(true) != null ||
                    input.GetComponent<TextInputGuard>() != null ||
                    input.GetComponentInParent<TextInputGuard>() != null ||
                    input.GetComponentInChildren<TextInputGuard>(true) != null ||
                    input.GetComponent<InputFieldMarker>() != null ||
                    input.GetComponentInParent<InputFieldMarker>() != null ||
                    input.GetComponentInChildren<InputFieldMarker>(true) != null);
        }

        public static bool TryStartCaretResize(TMP_InputField input, RectTransform caretTransform, TMP_Text textComponent)
        {
            if (input == null || !IsLibraryInput(input))
            {
                return false;
            }

            if (textComponent == null || caretTransform == null || !textComponent.isActiveAndEnabled)
            {
                return false;
            }

            RectTransform textTransform = textComponent.rectTransform;
            if (!NeedsCaretResize(caretTransform, textTransform))
            {
                return false;
            }

            input.StartCoroutine(ResizeCaret(caretTransform, textTransform));
            return true;
        }

        public static void ApplyRectMaskFix(TMP_Text textComponent, Scrollbar verticalScrollbar)
        {
            if (textComponent != null && IgnoreRectMaskCullingField != null)
            {
                IgnoreRectMaskCullingField.SetValue(textComponent, verticalScrollbar != null);
            }
        }

        private static bool NeedsCaretResize(RectTransform caretTransform, RectTransform textTransform)
        {
            return caretTransform.localPosition != textTransform.localPosition ||
                   caretTransform.localRotation != textTransform.localRotation ||
                   caretTransform.localScale != textTransform.localScale ||
                   caretTransform.anchorMin != textTransform.anchorMin ||
                   caretTransform.anchorMax != textTransform.anchorMax ||
                   caretTransform.anchoredPosition != textTransform.anchoredPosition ||
                   caretTransform.sizeDelta != textTransform.sizeDelta ||
                   caretTransform.pivot != textTransform.pivot;
        }

        private static IEnumerator ResizeCaret(RectTransform caretTransform, RectTransform textTransform)
        {
            yield return null;
            if (caretTransform == null || textTransform == null)
            {
                yield break;
            }

            caretTransform.localPosition = textTransform.localPosition;
            caretTransform.localRotation = textTransform.localRotation;
            caretTransform.localScale = textTransform.localScale;
            caretTransform.anchorMin = textTransform.anchorMin;
            caretTransform.anchorMax = textTransform.anchorMax;
            caretTransform.anchoredPosition = textTransform.anchoredPosition;
            caretTransform.sizeDelta = textTransform.sizeDelta;
            caretTransform.pivot = textTransform.pivot;
        }
    }
}
