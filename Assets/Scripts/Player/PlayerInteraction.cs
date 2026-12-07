using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    private UpgradeStation upgradeStation;
    private InventoryItem heldItem;

    [Header("Keybindings ")]
    [SerializeField] private InputActionReference pickUpAction;
    [SerializeField] private InputActionReference upgradeAction;
    [SerializeField] private InputActionReference addToInventoryAction;
    [SerializeField] private InputActionReference talkAction;

    [SerializeField] private float pickUpDistance = 2f;
    public LayerMask pickUpLayerMask;
    public Transform playerCameraTransform;
    public Transform objectGrabPointTransform;
    public HotbarManager hotbarManager;

    public TMP_Text buttonPressedText;

    [Header("Cooking System")]
    [SerializeField] private InputActionReference activateCookBookAction;
    public CookbookUI cookBook;

    private int activeHotbarIndex = -1;              // which hotbar slot is currently active
    private InventoryItem heldStackableVisual = null; // visual representation of stackable item in hands

    private CookingStation cookingStation;
    private InventoryItem nearbyItem; // item near the player for pickup
    private AdventurerNPC nearbyAdventurer;
    private DarkEntity darkEntity;

    // Events for key interactions
    public static event Action<TutorialID, string, string, string> OnInteraction;
    public static event Action<TutorialID> OnEndedInteraction;

    // Event for in game changes
    public static event Action<string> OnLockedItemInteraction;
    public static event Action<string> OnFullInventory;

    private void OnEnable()
    {
        HotbarManager.OnRequestEquipSlot += HandleRequestEquipSlot;
        HotbarManager.OnSlotClearedByConsumption += HandleConsumedSlot;
    }

    private void OnDisable()
    {
        HotbarManager.OnRequestEquipSlot -= HandleRequestEquipSlot;
        HotbarManager.OnSlotClearedByConsumption -= HandleConsumedSlot;
    }

    private void HandleRequestEquipSlot(int index)
    {
        EquipHotbarSlot(index);
    }

    void Update()
    {
        if (VideoTutorialManager.Instance != null &&
            VideoTutorialManager.Instance.IsTutorialOpen)
        {
            return;
        }

        GetLookedAtItem();
        if (upgradeAction.action.WasPressedThisFrame())
        {
            TryUpgradeItem();
        }
        if (pickUpAction.action.WasPressedThisFrame())
        {
            if (cookingStation != null && cookingStation.IsWaitingForIngredient)
            {
                cookingStation.AddCurrentIngredient();
                return;
            }

            PickUpAndDrop();
        }
        if (addToInventoryAction.action.WasPressedThisFrame())
        {
            AddAndRemoveFromInventory();
        }
        if(activateCookBookAction.action.WasPressedThisFrame())
        {
            OpenAndCloseCookBook();
        }

        if (talkAction.action.WasPressedThisFrame())
        {
            if (nearbyAdventurer != null)
            {
                nearbyAdventurer.Interact(this);
                return;
            }

            if (darkEntity != null)
            {
                darkEntity.Interact();
                return;
            }

            Debug.Log("[INTERACTION] No talk target nearby.");
        }

        HandleHotbarNumberKeys();
        HighliteHotbarSlot();
    }

    private void OnTriggerEnter(Collider other)
    {
        // NEW:
        // We search for UpgradeStation not only on the collider object,
        // but also on its parent.
        //
        // This is important because many stations have this hierarchy:
        //
        // MagicFridge
        //   ├── UpgradeStation
        //   └── InteractionTrigger
        //        └── BoxCollider
        //
        // In that case "other" is InteractionTrigger, not MagicFridge.
        
        Debug.Log(
            $"[TRIGGER ENTER RAW] other={other.name}, " +
            $"root={other.transform.root.name}, " +
            $"parent={(other.transform.parent != null ? other.transform.parent.name : "NULL")}, " +
            $"layer={LayerMask.LayerToName(other.gameObject.layer)}, " +
            $"isTrigger={other.isTrigger}"
        );
        
        UpgradeStation station = other.GetComponentInParent<UpgradeStation>();

        if (station != null)
        {
            upgradeStation = station;

            if (!upgradeStation.CanInteract)
            {
                OnLockedItemInteraction?.Invoke($"This station is locked.");
                Debug.Log($"[INTERACTION] Entered locked upgrade station: {station.name}");
                return;
            }
            else
            {
                if (hotbarManager.IsHotbarEmpty())
                {
                    OnInteraction?.Invoke(TutorialID.UpgradeItem, "Press", $"{upgradeAction.action.GetBindingDisplayString()}", "to upgrade item. Add the item to your inventory first.");
                }
                else if (heldItem == null)
                {
                    OnInteraction?.Invoke(TutorialID.UpgradeItem, "Press", $"{upgradeAction.action.GetBindingDisplayString()}", "to upgrade item. Choose item to upgrade.");
                }
                else
                {
                    OnInteraction?.Invoke(TutorialID.UpgradeItem, "Press", $"{upgradeAction.action.GetBindingDisplayString()}", "to upgrade item.");
                }
            }

            Debug.Log($"[INTERACTION] Entered upgrade station: {station.name} through collider: {other.name}");
        }

        RoomDoor door = other.GetComponentInParent<RoomDoor>();

        if (door != null)
        {
            if (door.IsLocked)
            {
                OnLockedItemInteraction?.Invoke($"The door is locked!");
            }
        }

        // Better to also use GetComponentInParent here,
        // because AdventurerNPC may also have colliders on child objects.
        AdventurerNPC adventurer = other.GetComponentInParent<AdventurerNPC>();

        if (adventurer != null)
        {
            nearbyAdventurer = adventurer;

            Debug.Log($"[INTERACTION] Entered adventurer: {adventurer.name} with state: {adventurer.State}");
            if (adventurer.State.Equals(AdventurerState.Offered))
            {
                OnInteraction?.Invoke(
                    TutorialID.TalkToAdventurerToGiveQuest,
                    "Press",
                    talkAction.action.GetBindingDisplayString(),
                    "to talk to adventurer"
                );
            }
            if (adventurer.State == AdventurerState.WaitingReward)
            {
                OnInteraction?.Invoke(
                    TutorialID.TalkToAdventurerToGetRequest,
                    "Press",
                    talkAction.action.GetBindingDisplayString(),
                    "to talk about the reward"
                );
            }

            //Debug.Log($"[INTERACTION] Entered adventurer: {adventurer.name}");
        }
        
        DarkEntity entity = other.GetComponentInParent<DarkEntity>();

        if (entity != null)
        {
            darkEntity = entity;

            OnInteraction?.Invoke(TutorialID.TalkToDarkEntity, "Press", talkAction.action.GetBindingDisplayString(), "to talk to Dark Entity");

            Debug.Log($"[INTERACTION] Entered dark entity: {entity.name}");
        }
        

        // Same idea for CookingStation.
        // The trigger collider may be on a child object.
        CookingStation cauldron = other.GetComponentInParent<CookingStation>();

        if (cauldron != null)
        {
            cookingStation = cauldron;

            OnInteraction?.Invoke(TutorialID.OpenCookBook, "Press", $"{activateCookBookAction.action.GetBindingDisplayString()}", "to open the cookbook");

            Debug.Log($"[INTERACTION] Entered cooking station: {cauldron.name}");
        }

        // Existing item debug check.
        FoodItem item = other.GetComponentInParent<FoodItem>();

        if (item != null)
        {
            if(!item.isHeld && !item.isInInventory)
            {
                nearbyItem = item;

                //OnInteraction?.Invoke(
                //    TutorialID.ItemPickUp,
                //    "Press",
                //    pickUpAction.action.GetBindingDisplayString(),
                //    "to pick up"
                //);
                Debug.Log($"[INTERACTION] Entered item pickup area: {item.name}");
            }
            return;
        }

        RewardItem reward = other.GetComponentInParent<RewardItem>();

        if (reward != null)
        {
            if (!reward.isHeld && !reward.isInInventory)
            {
                nearbyItem = reward;

                //OnInteraction?.Invoke(
                //    TutorialID.ItemPickUp,
                //    "Press",
                //    pickUpAction.action.GetBindingDisplayString(),
                //    "to pick up"
                //);
                Debug.Log($"[INTERACTION] Entered item pickup area: {reward.name}");
            }
            Debug.LogWarning($"RewardItem '{reward.name}' has NULL itemData (triggered by collider '{other.name}')");
            return;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // NEW:
        // Again, use GetComponentInParent.
        // Otherwise exiting from child trigger will not correctly clear upgradeStation.
        UpgradeStation station = other.GetComponentInParent<UpgradeStation>();

        if (station != null && station == upgradeStation)
        {
            Debug.Log($"[INTERACTION] Exited upgrade station: {station.name}");

            upgradeStation = null;

            OnEndedInteraction?.Invoke(TutorialID.UpgradeItem);
        }

        AdventurerNPC adventurer = other.GetComponentInParent<AdventurerNPC>();

        if (adventurer != null && adventurer == nearbyAdventurer)
        {
            Debug.Log($"[INTERACTION] Exited adventurer: {adventurer.name}");

            nearbyAdventurer = null;

            OnEndedInteraction?.Invoke(TutorialID.TalkToAdventurerToGiveQuest);
            OnEndedInteraction?.Invoke(TutorialID.TalkToAdventurerToGetRequest);
            OnEndedInteraction?.Invoke(TutorialID.GiveItemToAdventurer);
        }

        DarkEntity entity = other.GetComponentInParent<DarkEntity>();

        if (entity != null && entity == darkEntity)
        {
            Debug.Log($"[INTERACTION] Exited dark entity: {entity.name}");

            darkEntity = null;

            OnEndedInteraction?.Invoke(TutorialID.TalkToDarkEntity);
        }

        CookingStation cauldron = other.GetComponentInParent<CookingStation>();

        if (cauldron != null && cauldron == cookingStation)
        {
            Debug.Log($"[INTERACTION] Exited cooking station: {cauldron.name}");

            cookingStation = null;

            OnEndedInteraction?.Invoke(TutorialID.OpenCookBook);
        }

        InventoryItem item = other.GetComponentInParent<InventoryItem>();

        if (item != null)
        {
            if(nearbyItem != null && item == nearbyItem)
            {
                Debug.Log($"[INTERACTION] Exited food item: {item.name}");

                nearbyItem = null;

                //OnEndedInteraction?.Invoke(TutorialID.ItemPickUp);
            }
        }
    }

    private InventoryItem currentPickupTarget;

    private void GetLookedAtItem()
    {
        InventoryItem item = null;

        if (heldItem == null &&
            (cookingStation == null || !cookingStation.IsWaitingForIngredient))
        {
            RaycastHit[] hits = Physics.RaycastAll(
                playerCameraTransform.position,
                playerCameraTransform.forward,
                pickUpDistance,
                pickUpLayerMask
            );

            System.Array.Sort(hits,
                (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                InventoryItem candidate =
                    hit.transform.GetComponentInParent<InventoryItem>();

                if (candidate != null &&
                    !candidate.isHeld &&
                    !candidate.isInInventory)
                {
                    item = candidate;
                    break;
                }
            }
        }

        if (item != currentPickupTarget)
        {
            if (currentPickupTarget != null)
                OnEndedInteraction?.Invoke(TutorialID.ItemPickUp);

            currentPickupTarget = item;
        }

        if (item != null &&
            DynamicTutorialManager.Instance != null &&
            !DynamicTutorialManager.Instance.IsCompleted(TutorialID.ItemPickUp) &&
            !DynamicTutorialManager.Instance.IsActiveTutorial(TutorialID.ItemPickUp))
        {
            OnInteraction?.Invoke(
                TutorialID.ItemPickUp,
                "Press",
                pickUpAction.action.GetBindingDisplayString(),
                "to pick up"
            );
        }
        if (item != null)
        {
            VideoTutorialManager.Instance?.ShowTutorial(
                TutorialID.ItemPickUp
            );
        }
    }



    private void PickUpAndDrop()
    {
        if (heldItem == null)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                playerCameraTransform.position,
                playerCameraTransform.forward,
                pickUpDistance,
                pickUpLayerMask
            );

            if (hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                InventoryItem inventoryItem = null;

                foreach (var hit in hits)
                {
                    inventoryItem = hit.transform.GetComponentInParent<InventoryItem>();
                    if (inventoryItem != null)
                        break;
                }

                if (inventoryItem != null)
                {
                    if (inventoryItem.itemData.isStackable)
                    {
                        bool isAdded = hotbarManager.TryAddStackableItemToInventory(inventoryItem);
                        if (isAdded)
                        {
                            nearbyItem = null;

                            DynamicTutorialManager.Instance?.CompleteTutorial(
                                TutorialID.ItemPickUp
                            );

                            DynamicTutorialManager.Instance?.CompleteTutorial(
                                TutorialID.AddToInventory
                            );

                            //OnEndedInteraction?.Invoke(TutorialID.ItemPickUp);

                            Debug.Log("Stackable item added to inventory.");
                            return;
                        }
                        else
                        {
                            Debug.Log("No place in the inventory for stackable item.");
                        }
                    }
                    else
                    {
                        heldItem = inventoryItem;
                        heldItem.Grab(objectGrabPointTransform);
                        heldItem.isHeld = true;

                        nearbyItem = null;

                        // Pickup completed successfully
                        DynamicTutorialManager.Instance?.CompleteTutorial(
                            TutorialID.ItemPickUp
                        );

                        // Show the next tutorial
                        OnInteraction?.Invoke(
                            TutorialID.AddToInventory,
                            "Press",
                            addToInventoryAction.action.GetBindingDisplayString(),
                            "to add to inventory"
                        );

                        EventManager.CallItemPickedUp(heldItem);
                        Debug.Log("Picked up ");
                    }
                }
            }
        }
        else
        {
            if (!heldItem.itemData.isStackable)
            {
                EventManager.CallItemDropped(heldItem);

                heldItem.Drop();
                heldItem = null;
                Debug.Log("Dropped held item");

                OnEndedInteraction?.Invoke(TutorialID.AddToInventory);
            }
            else
            {
                OnInteraction?.Invoke(TutorialID.AddToInventory, "Press", $" {addToInventoryAction.action.GetBindingDisplayString()}", "to add to inventory");
            }
        }
    }

    private void AddAndRemoveFromInventory()
    {
        if (heldItem == null)
        {
            Debug.Log("No item in hands.");
            return;
        }

        if (!heldItem.isInInventory)
        {

            bool added = false;

            if (heldItem.itemData.isStackable)
            {
                added = hotbarManager.TryAddStackableItemToInventory(heldItem);
            }
            else
            {
                added = hotbarManager.TryAddNonStackableItemToInventory(heldItem);
            }

            if (added)
            {
                heldItem.isHeld = false;
                heldItem = null;

                DynamicTutorialManager.Instance?.CompleteTutorial(
                    TutorialID.AddToInventory
                );

                OnEndedInteraction?.Invoke(TutorialID.AddToInventory);

                Debug.Log("Item stored in inventory from world.");
            }
            else
            {
                OnFullInventory?.Invoke("Hotbar is full");
                Debug.Log("No place in the inventory to store item.");
            }

            return;
        }

        int slotIndex = -1;

        if (heldItem.itemData.isStackable)
        {
            slotIndex = activeHotbarIndex;
        }
        else
        {
            slotIndex = hotbarManager.GetItemPositionInInventory(heldItem);
        }

        if (slotIndex == -1)
        {
            Debug.LogWarning("Cannot resolve slot index for held item.");
            return;
        }

        if (heldItem.itemData.isStackable)
        {
            // кинули 1 зі стека
            hotbarManager.RemoveStackableItemFromInventory(slotIndex);

            // check if there's still some stack left
            HotbarSlot slot = hotbarManager.GetSlotByPosition(slotIndex);

            if (slot != null && slot.itemData != null && slot.amount > 0)
            {
                // check — still have some stack left — update visual
                EquipStackableFromSlot(slot);
                heldItem = heldStackableVisual;
                heldItem.isHeld = true;
                Debug.Log("Dropped 1 stackable, still holding stackable visual.");
            }
            else
            {
                // stack is empty now — clear hands
                ClearHands(dropWorldItem: false);
                activeHotbarIndex = -1;
                Debug.Log("Dropped last stackable, cleared hands.");
            }

            return;
        }
        else
        {
            // non-stackable — повністю викидаємо
            hotbarManager.RemoveNonStackableItemFromInventory(slotIndex);
            ClearHands(dropWorldItem: false);
            activeHotbarIndex = -1;

            Debug.Log("Dropped non-stackable from inventory.");
            OnEndedInteraction?.Invoke(TutorialID.AddToInventory);
        }
    }

    public void ResetHighlite()
    {
        for (int i = 0; i < hotbarManager.slots.Length; i++)
        {
            HotbarSlot slot = hotbarManager.slots[i];

            if (slot != null)
                slot.SetHighlighted(false);
        }
    }

    public void HighliteHotbarSlot()
    {
        ResetHighlite();

        if (heldItem == null) return;

        if (heldItem.isInInventory && heldItem.isHeld)
        {
            int slotIndex = -1;

            if (heldItem.itemData != null && heldItem.itemData.isStackable)
                slotIndex = activeHotbarIndex;
            else
                slotIndex = hotbarManager.GetItemPositionInInventory(heldItem);

            if (slotIndex != -1)
            {
                HotbarSlot slot = hotbarManager.slots[slotIndex];

                if (slot != null)
                    slot.SetHighlighted(true);
            }
        }
    }

    private void HandleHotbarNumberKeys()
    {
        int index = GetHotbarSlotByKeyIndex();
        if (index == -1)
            return;

        EquipHotbarSlot(index);
    }

    public void EquipHotbarSlot(int index)
    {
        HotbarSlot slot = hotbarManager.GetSlotByPosition(index);

        // if the slot is empty - clear hands
        if (slot == null || (slot.uniqueItem == null && (slot.itemData == null || slot.amount <= 0)))
        {
            // if the item is from the inventory, simply hide it; if it is from the world, discard it
            bool dropWorld = (heldItem != null && !heldItem.isInInventory);
            ClearHands(dropWorldItem: dropWorld);

            activeHotbarIndex = -1;
            OnEndedInteraction?.Invoke(TutorialID.AddToInventory);

            Debug.Log("Selected empty hotbar slot, cleared hands");
            return;
        }

        // non-stackable slot
        if (slot.uniqueItem != null)
        {
            // remove current held item
            bool dropWorld = (heldItem != null && !heldItem.isInInventory);
            ClearHands(dropWorldItem: dropWorld);

            activeHotbarIndex = index;

            heldItem = slot.uniqueItem;
            heldItem.isInInventory = true;
            heldItem.gameObject.SetActive(true);
            heldItem.Grab(objectGrabPointTransform);
            heldItem.isHeld = true;

            OnInteraction?.Invoke(TutorialID.AddToInventory, "Press", $"{addToInventoryAction.action.GetBindingDisplayString()}", "to add to inventory");

            Debug.Log("Equipped NON-stackable from slot " + (index + 1));
            return;
        }

        // Stackable item visual
        if (slot.itemData != null && slot.amount > 0 && slot.itemData.isStackable)
        {
            activeHotbarIndex = index;
            EquipStackableFromSlot(slot);

            OnInteraction?.Invoke(TutorialID.AddToInventory, "Press", $"{addToInventoryAction.action.GetBindingDisplayString()}", "to add to inventory");

            Debug.Log("Equipped STACKABLE visual from slot " + (index + 1));
            return;
        }

        // Non-stackable item restored from save by itemData
        if (slot.itemData != null && slot.amount > 0 && !slot.itemData.isStackable)
        {
            activeHotbarIndex = index;
            EquipNonStackableFromSlot(slot);

            OnInteraction?.Invoke(TutorialID.AddToInventory, "Press", $"{addToInventoryAction.action.GetBindingDisplayString()}", " to add to inventory");

            Debug.Log("Equipped NON-stackable visual from itemData slot " + (index + 1));
            return;
        }
    }

    private int GetHotbarSlotByKeyIndex()
    {
        int index = -1;

        if (Input.GetKeyDown(KeyCode.Alpha1)) index = 0;
        if (Input.GetKeyDown(KeyCode.Alpha2)) index = 1;
        if (Input.GetKeyDown(KeyCode.Alpha3)) index = 2;
        if (Input.GetKeyDown(KeyCode.Alpha4)) index = 3;
        if (Input.GetKeyDown(KeyCode.Alpha5)) index = 4;
        if (Input.GetKeyDown(KeyCode.Alpha6)) index = 5;
        if (Input.GetKeyDown(KeyCode.Alpha7)) index = 6;
        if (Input.GetKeyDown(KeyCode.Alpha8)) index = 7;
        if (Input.GetKeyDown(KeyCode.Alpha9)) index = 8;
        return index;
    }

    void TryUpgradeItem()
    {
        if (upgradeStation == null)
        {
            Debug.Log("There's no upgrade station");
            return;
        }

        if (heldItem == null)
        {
            Debug.Log("There's nothing in hands, nothing to modify");
            return;
        }

        if (heldItem is not RewardItem reward)
        {
            Debug.Log("Held item is not a reward item");
            return;
        }

        if (!reward.isInInventory)
        {
            Debug.Log("Item is not in inventory");
            return;
        }

        // We remember the slot before processing.
        // If the station destroys the item, we need to clear this slot manually.
        int itemSlotIndex = -1;

        if (hotbarManager != null)
        {
            itemSlotIndex = hotbarManager.GetItemPositionInInventory(reward);
        }

        Debug.Log($"[UPGRADE] Using station: {upgradeStation.name}");
        Debug.Log($"[UPGRADE] Item before: {reward.name}, Value={reward.Value}, State={reward.CurrentState}");

        RewardItem result = upgradeStation.UpgradeItem(reward);

        PlaytestMetrics.Instance?.StationUsed(
            upgradeStation.GetStationId,
            reward.itemData != null ? reward.itemData.id : null,
            upgradeStation.LastProcessSuccessful,
            upgradeStation.LastItemWasDestroyed
        );

        if (result == null)
        {
            Debug.Log("Item was destroyed or removed by station");

            // If the station destroyed the item, remove the old reference from hotbar.
            if (upgradeStation.LastItemWasDestroyed && itemSlotIndex != -1 && hotbarManager != null)
            {
                HotbarSlot slot = hotbarManager.GetSlotByPosition(itemSlotIndex);

                if (slot != null)
                {
                    slot.Clear();
                    Debug.Log($"[UPGRADE] Cleared destroyed item from hotbar slot {itemSlotIndex}");
                }

                if (activeHotbarIndex == itemSlotIndex)
                {
                    activeHotbarIndex = -1;
                }
            }

            heldItem = null;

            return;
        }

        Debug.Log($"[UPGRADE] Item after: {result.name}, Value={result.Value}, State={result.CurrentState}");

        if (!upgradeStation.LastProcessSuccessful)
        {
            Debug.Log("Station did not modify the item.");
            return;
        }

        DynamicTutorialManager.Instance?.CompleteTutorial(
            TutorialID.UpgradeItem
        );

        Debug.Log("Item processed. Current value = " + result.Value);

        EventManager.CallItemModified(result, upgradeStation);
    }
    
    
    
    private void OpenAndCloseCookBook()
    {
        if (cookingStation == null)
        {
            Debug.Log("There's no cooking station");
            return;
        }
        else { 
            if (cookBook == null)
            {
                Debug.LogWarning("No CookBook assigned to playerInteraction script.");
                return;
            }
            else if (!cookBook.IsOpened())
            {
                cookBook.OpenCookBook();

                if (cookBook.IsOpened())
                {
                    DynamicTutorialManager.Instance?.CompleteTutorial(
                        TutorialID.OpenCookBook
                    );

                    DynamicTutorialManager.Instance?.ShowTutorial(
                        TutorialID.ChooseRecipe,
                        "Choose the",
                        "Recipe",
                        "to start cooking"
                    );
                    VideoTutorialManager.Instance?.ShowTutorial(TutorialID.ChooseRecipe);
                }

            }
            else
            {
                cookBook.CloseCookBook();
            }
        }
    }

    private void ClearHands(bool dropWorldItem)
    {
        // remove stackable visual if any
        if (heldStackableVisual != null)
        {
            Destroy(heldStackableVisual.gameObject);
            heldStackableVisual = null;
        }

        if (heldItem != null)
        {
            if (heldItem.isInInventory)
            {
                heldItem.isHeld = false;
                heldItem.gameObject.SetActive(false);
            }
            else
            {
                if (dropWorldItem) heldItem.Drop();
            }

            heldItem = null;
        }
    }

    private void EquipStackableFromSlot(HotbarSlot slot)
    {
        if (slot == null || slot.itemData == null || slot.amount <= 0) return;
        if (!slot.itemData.isStackable) return;
        if (slot.itemData.worldPrefab == null)
        {
            Debug.LogWarning("Stackable slot has no worldPrefab in ItemData.");
            return;
        }

        // if we already have the correct visual, just use it
        if (heldStackableVisual != null && heldStackableVisual.itemData == slot.itemData)
        {
            heldItem = heldStackableVisual;
            return;
        }

        // remove current held item
        ClearHands(dropWorldItem: false);

        // create new visual
        GameObject go = Instantiate(slot.itemData.worldPrefab, objectGrabPointTransform.position, objectGrabPointTransform.rotation);
        heldStackableVisual = go.GetComponent<InventoryItem>();
        if (heldStackableVisual == null)
        {
            Debug.LogWarning("worldPrefab for stackable has no InventoryItem component.");
            Destroy(go);
            return;
        }

        heldStackableVisual.isInInventory = true;
        heldStackableVisual.Grab(objectGrabPointTransform);

        heldItem = heldStackableVisual;
    }

    private void EquipNonStackableFromSlot(HotbarSlot slot)
    {
        // if there is an object in hand not from inventory -> drop it
        bool dropWorld = (heldItem != null && !heldItem.isInInventory);
        ClearHands(dropWorldItem: dropWorld);

        if (slot.itemData == null)
        {
            //Debug.LogWarning("[EQUIP] Cannot equip non-stackable item. itemData is NULL.");
            return;
        }

        // check if data has prefab reference
        if (slot.itemData.worldPrefab == null)
        {
            Debug.LogWarning("[EQUIP] Cannot equip non-stackable item. World prefab is NULL for: " + slot.itemData.name);
            return;
        }

        // add object to the hand
        GameObject spawnedObject = Instantiate(
            slot.itemData.worldPrefab,
            objectGrabPointTransform.position,
            objectGrabPointTransform.rotation
        );

        RewardItem itemObject = spawnedObject.GetComponent<RewardItem>();

        if (itemObject == null)
        {
            Debug.LogWarning("[EQUIP] Spawned prefab does not have RewardItem component: " + spawnedObject.name);
            Destroy(spawnedObject);
            return;
        }

        // assign item data to the spawned object
        heldItem = itemObject;
        heldItem.isInInventory = true;
        heldItem.gameObject.SetActive(true);
        heldItem.Grab(objectGrabPointTransform);
        heldItem.isHeld = true;

        slot.uniqueItem = heldItem;

        Debug.Log("[EQUIP] Non-stackable item equipped from itemData: " + slot.itemData.name);
    }

    public InventoryItem getHeldItem()
    {
        return (heldItem != null) ? heldItem : null;
    }

    public int GetActiveHotbarIndex()
    {
        return activeHotbarIndex;
    }

    public void RestoreActiveHotbarSlot(int index)
    {
        activeHotbarIndex = index;

        if (index < 0)
        {
            ClearHands(dropWorldItem: false);
            return;
        }

        HotbarSlot slot = hotbarManager.GetSlotByPosition(index);

        if (slot == null || (slot.uniqueItem == null && (slot.itemData == null || slot.amount <= 0)))
        {
            ClearHands(dropWorldItem: false);
            activeHotbarIndex = -1;
            return;
        }

        EquipHotbarSlot(index);

        Debug.Log("[PLAYER LOAD] Restored active hotbar slot: " + index);
    }
    
    private void HandleConsumedSlot(int slotIndex)
    {
        // Ignore slots that are not currently equipped
        if (slotIndex != activeHotbarIndex)
            return;

        // Only clear equipped stackable items
        if (heldStackableVisual == null ||
            heldItem != heldStackableVisual)
            return;

        ClearHands(dropWorldItem: false);

        activeHotbarIndex = -1;

        ResetHighlite();

        OnEndedInteraction?.Invoke(TutorialID.AddToInventory);

        Debug.Log("[INVENTORY] Equipped stack was consumed. Hands cleared.");
    }
}
