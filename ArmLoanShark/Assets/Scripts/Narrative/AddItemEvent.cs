using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Event_AddItem", menuName = "Narrative/Events/Add Item")]
public class AddItemEvent : NarrativeEvent
{
    public ItemSO Item;

    public override void Execute(Action onComplete)
    {
        if (Item == null) { Fail(onComplete, "campo Item está vazio."); return; }

        Inventory.Instance.AddItem(Item);
        Finish(onComplete);
    }
}
