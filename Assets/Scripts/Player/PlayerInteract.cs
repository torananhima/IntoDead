using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Windows;

public class PlayerInteract : MonoBehaviour
{
    [Header("Interact")]
    [SerializeField] LayerMask interactLayer;
    [SerializeField] LayerMask obstacleLayer;
    [SerializeField] float interactRange = 3f;

    InteractableObject closestInteractable;
    Player player;

    public Action<Transform, string> OnInteractableInRange;
    public Action OnNoInteractableInRange;
    private readonly Collider[] _colliderBuffer = new Collider[20];
    private readonly HashSet<InteractableObject> _checkedObjects = new();

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    private void Start()
    {
        player._input.InputOnInteract += Interact;
        player._movement.OnMove += TryInteract;
    }
    private void OnDisable()
    {
        player._input.InputOnInteract -= Interact;
        player._movement.OnMove -= TryInteract;
    }

    private void TryInteract()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                interactRange,
                _colliderBuffer,
                interactLayer,
                QueryTriggerInteraction.Collide
            );

        InteractableObject closestObj = null;
        float closestSqrDistance = float.MaxValue;
        _checkedObjects.Clear();

        for(int i = 0; i < hitCount; i++)
        {
            Collider collider = _colliderBuffer[i];
            if (!collider.TryGetComponent(out InteractableObject interactable))
            {
                interactable = collider.GetComponentInParent<InteractableObject>();
            }

            if (interactable == null) continue;

            if (!_checkedObjects.Add(interactable)) continue;

            if (interactable.TryGetComponent(out WorldContainer container) && container.IsOpened)
            {
                continue;
            }

            Vector3 closestPoint = collider.ClosestPoint(transform.position);
            Vector3 offset = closestPoint - transform.position;
            float sqrDistance = offset.sqrMagnitude;

            if (sqrDistance >= closestSqrDistance) continue;

            float distance = Mathf.Sqrt(sqrDistance);
            if (distance > 0.001f) 
            {
                Vector3 dir = offset / distance;
                if (Physics.Raycast(transform.position, dir, distance, obstacleLayer))
                {
                    continue;
                }
            }

            closestSqrDistance = sqrDistance;
            closestObj = interactable;
        }

        closestInteractable = closestObj;

        if (closestObj == null)
        {
            OnNoInteractableInRange?.Invoke();
            return;
        }

        OnInteractableInRange?.Invoke(
            closestObj.transform,
            closestObj.actionName
        );
    }
    private void Interact()
    {
        if (closestInteractable == null) return;

        closestInteractable.Interact(gameObject);

        Debug.Log($"Can interact: {closestInteractable?.CanInteract(gameObject) ?? false}");
        //droppedItem.PickupCompleted();
        TryInteract();
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}
