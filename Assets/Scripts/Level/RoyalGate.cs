using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class RoyalGate : MonoBehaviour
{
    [SerializeField] private Transform gateVisual;
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 4f, 0f);
    [SerializeField] private float openDuration = 1.2f;
    [SerializeField] private bool triggerVictoryOnOpen = true;
    [SerializeField] private CutsceneController endingCutscene;

    public bool IsOpen { get; private set; }

    private InventorySystem playerInventory;

    private void OnTriggerEnter2D(Collider2D other)
    {
        InventorySystem inventory = other.GetComponent<InventorySystem>();
        if (inventory != null)
        {
            playerInventory = inventory;
            playerInventory.SetNearbyGate(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        InventorySystem inventory = other.GetComponent<InventorySystem>();
        if (inventory != null && inventory == playerInventory)
        {
            playerInventory.SetNearbyGate(null);
            playerInventory = null;
        }
    }

    private void Update()
    {
        if (playerInventory == null || IsOpen)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.eKey.wasPressedThisFrame)
        {
            playerInventory.UseItemByType(ItemType.RoyalKey);
        }
    }

    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;
        StartCoroutine(OpenGateRoutine());
    }

    private IEnumerator OpenGateRoutine()
    {
        if (gateVisual != null)
        {
            Vector3 startPosition = gateVisual.localPosition;
            Vector3 targetPosition = startPosition + openOffset;
            float elapsed = 0f;

            while (elapsed < openDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / openDuration);
                gateVisual.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
                yield return null;
            }

            gateVisual.localPosition = targetPosition;
        }

        if (endingCutscene != null)
        {
            endingCutscene.PlayCutscene();
        }

        if (triggerVictoryOnOpen && GameManager.Instance != null)
        {
            GameManager.Instance.TriggerVictory();
        }
    }
}
