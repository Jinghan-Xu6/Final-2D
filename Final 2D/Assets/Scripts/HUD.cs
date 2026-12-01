using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class HUD : MonoBehaviour
{
    [SerializeField] private Transform _checklistParent;
    [SerializeField] private ChecklistItemUI _checklistItemPrefab;
    // Add member variables for all of the Text you'll need to update.
    [SerializeField] private TextMeshProUGUI _commonText;
    [SerializeField] private TextMeshProUGUI _uncommonText;
    [SerializeField] private TextMeshProUGUI _rareText;
    [SerializeField] private TextMeshProUGUI _timerText;

    private List<ChecklistItemUI> _checklistItems;

    // ------------------------------------------------------------------------
    public void SetRequiredItems (List<GameObject> items)
    {
        _checklistItems = new List<ChecklistItemUI>();
        // For every entry in 'items',
        //      create a new ChecklistItemUI GameObject.
        // Set its parent to _checklistParent.
        // Use the correct method in ChecklistItemUI to setup its required item.
        foreach (GameObject item in items)
        {
            ChecklistItemUI newUI = Instantiate(_checklistItemPrefab, _checklistParent);
            newUI.SetItem(item);
            _checklistItems.Add(newUI);
        }
    }

    // ------------------------------------------------------------------------
    public void KickedItem(GameObject item)
    {
        // Find the ChecklistItem in _checklistItems whose required item is the
        //      'item' input for this method.
        // Tell that item we found it!
        foreach (ChecklistItemUI ui in _checklistItems)
        {
            if (ui._requiredItem == item)
            {
                ui.FoundItem();
                break;
            }
        }
    }

    // ------------------------------------------------------------------------
    public void UpdatePointsText (int commonPoints, int uncommonPoints, int rarePoints)
    {
        // Update all of the text.
        _commonText.text = $"Common: {commonPoints}";
        _uncommonText.text = $"Uncommon: {uncommonPoints}";
        _rareText.text = $"Rare: {rarePoints}";
    }

    // ------------------------------------------------------------------------
    public void UpdateTimerText (float timeLeft)
    {
        // Update the timer text.
        _timerText.text = $"Time: {Mathf.CeilToInt(Mathf.Max(0f, timeLeft))}";
    }
}