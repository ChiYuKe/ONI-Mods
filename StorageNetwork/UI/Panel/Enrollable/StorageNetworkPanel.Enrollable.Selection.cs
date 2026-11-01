using System.Collections.Generic;
using System.Linq;
using StorageNetwork.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static StorageNetwork.STRINGS;

namespace StorageNetwork.UI
{
    public sealed partial class StorageNetworkPanel
    {
        private readonly HashSet<StorageNetworkEnrollment> selectedEnrollments = new HashSet<StorageNetworkEnrollment>();
        private TextMeshProUGUI enrollmentSelectionText;
        private KButton enrollSelectedButton;
        private KButton removeSelectedButton;
        private TextMeshProUGUI enrollSelectedLabel;
        private TextMeshProUGUI removeSelectedLabel;

        private void CreateEnrollmentBatchBar(Transform parent)
        {
            GameObject bar = CreatePlainImage("EnrollmentBatchBar", parent, new Color(0.76f, 0.77f, 0.71f));
            SetTopStretch(bar.GetComponent<RectTransform>(), 10f, 10f, 92f, 32f);
            HorizontalLayoutGroup layout = bar.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 3, 3);
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            AddAmountModalButton(bar.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_SELECT_FILTERED), 132f, () =>
            {
                // Reconcile pending search text before selecting, including virtualized rows.
                ShowEnrollableBuildingsDialog();
                foreach (EnrollableListEntry entry in enrollableListEntries)
                    if (entry.Enrollment != null) selectedEnrollments.Add(entry.Enrollment);
                RefreshEnrollmentSelection();
            });
            AddAmountModalButton(bar.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_CLEAR_SELECTION), 80f, () =>
            {
                selectedEnrollments.Clear();
                RefreshEnrollmentSelection();
            });
            enrollmentSelectionText = CreateText("SelectionCount", bar.transform, string.Empty, 11, TextAlignmentOptions.MidlineLeft);
            enrollmentSelectionText.color = new Color(0.18f, 0.22f, 0.20f);
            enrollmentSelectionText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            enrollmentSelectionText.textWrappingMode = TextWrappingModes.NoWrap;
            GameObject add = AddAmountModalButton(bar.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_ADD), 116f, () => ApplyEnrollmentSelection(true));
            GameObject remove = AddAmountModalButton(bar.transform, Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_REMOVE), 116f, () => ApplyEnrollmentSelection(false));
            enrollSelectedLabel = add.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            removeSelectedLabel = remove.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            enrollSelectedButton = add.GetComponent<KButton>();
            removeSelectedButton = remove.GetComponent<KButton>();
            UpdateEnrollmentBatchBar();
        }

        private static bool CanChangeEnrollment(StorageNetworkEnrollment enrollment)
        {
            if (enrollment == null || !enrollment.CanShowInEnrollableList()) return false;
            Studyable studyable = enrollment.GetComponent<Studyable>();
            return enrollment.GetComponent<Geyser>() == null || studyable == null || studyable.Studied;
        }

        private void PruneEnrollmentSelection(List<StorageNetworkEnrollment> filtered)
        {
            // Hidden rows must never be changed by a later batch action.
            var visible = new HashSet<StorageNetworkEnrollment>(filtered);
            selectedEnrollments.RemoveWhere(enrollment => enrollment == null || !visible.Contains(enrollment));
            UpdateEnrollmentBatchBar();
        }

        private void ToggleEnrollmentSelection(StorageNetworkEnrollment enrollment)
        {
            if (!selectedEnrollments.Remove(enrollment)) selectedEnrollments.Add(enrollment);
            RefreshEnrollmentSelection();
        }

        private void RefreshEnrollmentSelection()
        {
            foreach (EnrollableBuildingRowView view in enrollableStorageLiveViews)
                UpdateEnrollableBuildingRowLive(view, false);
            UpdateEnrollmentBatchBar();
        }

        private void UpdateEnrollmentBatchBar()
        {
            int addCount = 0;
            int removeCount = 0;
            foreach (StorageNetworkEnrollment enrollment in selectedEnrollments)
            {
                if (!CanChangeEnrollment(enrollment)) continue;
                if (enrollment.IncludedInSceneNetwork) removeCount++;
                else addCount++;
            }
            SetTextIfChanged(enrollmentSelectionText, string.Format(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_SELECTED_COUNT), selectedEnrollments.Count));
            SetTextIfChanged(enrollSelectedLabel, string.Format(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_BATCH_ADD), addCount));
            SetTextIfChanged(removeSelectedLabel, string.Format(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_BATCH_REMOVE), removeCount));
            if (enrollSelectedButton != null) enrollSelectedButton.isInteractable = addCount > 0;
            if (removeSelectedButton != null) removeSelectedButton.isInteractable = removeCount > 0;
        }

        private void ApplyEnrollmentSelection(bool included)
        {
            ShowEnrollableBuildingsDialog();
            int changed = 0;
            int skipped = 0;
            foreach (StorageNetworkEnrollment enrollment in selectedEnrollments.ToArray())
            {
                if (!CanChangeEnrollment(enrollment)) { skipped++; continue; }
                if (enrollment.IncludedInSceneNetwork == included) continue;
                enrollment.SetIncludedInSceneNetwork(included, false);
                changed++;
            }
            RefreshStoragePanel(StoragePanelRefreshMode.Structure);
            ShowEnrollableBuildingsDialog();
            RefreshEnrollmentSelection();
            ShowOperationToast(string.Format(Get(StorageNetwork.STRINGS.UI.STORAGE_NETWORK.ENROLL_BATCH_RESULT), changed, skipped));
        }
    }
}
