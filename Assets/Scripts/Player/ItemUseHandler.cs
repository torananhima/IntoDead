
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Windows;
using static UnityEngine.InputSystem.OnScreen.OnScreenStick;

public class ItemUseHandler : MonoBehaviour
{
    [SerializeField] MeleeAttackDebug meleeAttackDebug;
    public PlayerInventory inventory { get; private set; }

    private HealingItemBehavior healingBehavior;
    private MeleeWeaponBehavior meleeWeaponBehavior;
    private RangedWeaponBehavior rangedWeaponBehavior;
    private ThrowableItemBehavior throwWeaponBehavior;

    private Player player;
    private Camera mainCam;

    [Header("Weapon State")]
    public bool isOnAttackCooldown { get; private set; }
    public bool isReloading { get; private set; }

    [Header("Firing Point")]
    [SerializeField] private Transform firePoint;

    private Coroutine cooldownRoutine;
    private Coroutine reloadRoutine;
    private Coroutine holdUseRoutine;
    private bool hasSubInput;
    public Action<int, int> OnWeaponAmmoChange;
    public Transform FirePoint => firePoint != null
        ? firePoint
        : transform;

    private void Awake()
    {
        healingBehavior = new HealingItemBehavior();
        meleeWeaponBehavior = new MeleeWeaponBehavior();
        rangedWeaponBehavior = new RangedWeaponBehavior();
        throwWeaponBehavior = new ThrowableItemBehavior();

        player = GetComponent<Player>();
        inventory = GetComponent<PlayerInventory>();
        mainCam = Camera.main;
    }

    private void Start()
    {
        SubscribeInput();
    }

    private void OnEnable()
    {
        SubscribeInput();
        if (player != null && player._input != null)
        {
            player._inventory.OnSelectedSlotChanged += HandleSlotChanged;
        }
    }

    private void OnDisable()
    {
        if (player != null && player._input != null)
        {
            player._input.InputOnUse -= TryUseSelectedItem;
            player._input.InputOnReload -= TryReload;

            player._inventory.OnSelectedSlotChanged -= HandleSlotChanged;
        }

        if (cooldownRoutine != null)
            StopCoroutine(cooldownRoutine);

        if (reloadRoutine != null)
            StopCoroutine(reloadRoutine);

        cooldownRoutine = null;
        reloadRoutine = null;

        isOnAttackCooldown = false;
        isReloading = false;
    }

    private void SubscribeInput()
    {
        if (hasSubInput) return;
        if (player == null || player._input == null)
            return;

        hasSubInput = true;
        player._input.InputOnUse -= TryUseSelectedItem;
        player._input.InputOnReload -= TryReload;

        player._input.InputOnUse += TryUseSelectedItem;
        player._input.InputOnReload += TryReload;
    }


    public void TryUseSelectedItem()
    {
        if (isOnAttackCooldown || isReloading)
            return;

        ItemInstance item = inventory.GetSelectedItem();

        if (item == null || item.itemData == null)
            return;

        ItemUseContext context = new ItemUseContext(this, item);

        IItemBehavior behavior = GetBehavior(item.itemData);

        if (behavior == null || !behavior.CanUse(context))
            return;

        behavior.Use(context);

        if (item.IsEmpty)
        {
            inventory.TryRemoveItem(item);
            if(holdUseRoutine != null)
            {
                StopCoroutine(holdUseRoutine);
                holdUseRoutine = null;
            }
        }
        else
        {
            inventory.NotifyInventoryChanged();
            if (item.CanHoldUse())
            {
                if(holdUseRoutine == null)
                {
                    holdUseRoutine = StartCoroutine(HoldUsing());
                }
            }
        }
    }

    IEnumerator HoldUsing()
    {
        while (player._input.isHoldUse)
        {
            TryUseSelectedItem();
            yield return null;
        }

        holdUseRoutine = null;
    }

    public void TryReload()
    {
        if (isOnAttackCooldown || isReloading)
            return;

        ItemInstance item = inventory.GetSelectedItem();

        if (item == null || item.itemData is not RangedWeaponData weaponData)
            return;

        // No need to reload a full magazine.
        if (item.CurrentAmmo >= item.MaxMagazine)
            return;

        // Check whether reserve ammo exists.
        if (inventory.GetAmmo(weaponData.ammoType) <= 0)
            return;

        reloadRoutine = StartCoroutine(
            ReloadCoroutine(item, weaponData)
        );
    }

    private IEnumerator ReloadCoroutine(
        ItemInstance weapon,
        RangedWeaponData weaponData)
    {
        isReloading = true;

        Debug.Log("Reloading...");

        float reloadDuration = weaponData.reloadDuration;

        UIManager.instance.ShowItemDelay(reloadDuration);
        SoundManager.Instance.PlaySFX(weaponData.reloadAudio, transform.position);

        while (reloadDuration > 0f)
        {
            if (inventory.GetSelectedItem() != weapon)
            {
                CancelReload();
                yield break;
            }

            reloadDuration -= Time.deltaTime;
            yield return null;
        }

        if (inventory.GetSelectedItem() != weapon)
        {
            CancelReload();
            yield break;
        }
        int availableAmmo = inventory.GetAmmo(weaponData.ammoType);
        int loadedAmmo = weapon.Reload(availableAmmo);

        isReloading = false;
        reloadRoutine = null;

        if (loadedAmmo > 0)
        {
            inventory.RemoveAmmo(weaponData.ammoType, loadedAmmo);

            Debug.Log($"Reloaded {loadedAmmo} rounds.");
        }

        OnWeaponAmmoChange?.Invoke(weapon.CurrentAmmo, weapon.MaxMagazine);
    }

    public void CancelReload()
    {
        if (isReloading)
        {
            if (reloadRoutine != null)
            {
                StopCoroutine(reloadRoutine);
                reloadRoutine = null;
            }
            isReloading = false;
        }
    }
    private IItemBehavior GetBehavior(ItemData data)
    {
        if (data is HealingItemData)
            return healingBehavior;

        if (data is RangedWeaponData)
            return rangedWeaponBehavior;

        if (data is MeleeWeaponData)
            return meleeWeaponBehavior;

        if (data is ThrowableItemData)
            return throwWeaponBehavior;

        return null;
    }

    public Vector3 GetPlayerMouseToward()
    {
        Ray ray = mainCam.ScreenPointToRay(player._input.MousePos);

        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 targetPosition = ray.GetPoint(distance);
            Vector3 direction = targetPosition - transform.position;

            direction.y = 0f;
            return direction;
        }
        return transform.forward.normalized;
    }

    public void StartAttackCooldown(float attackCd)
    {
        if (cooldownRoutine != null)
            StopCoroutine(cooldownRoutine);

        cooldownRoutine = StartCoroutine(
            AttackCooldownCoroutine(attackCd)
        );
    }

    private IEnumerator AttackCooldownCoroutine(float attackCd)
    {
        isOnAttackCooldown = true;

        UIManager.instance.ShowItemDelay(attackCd);
        yield return new WaitForSeconds(attackCd);

        isOnAttackCooldown = false;
        cooldownRoutine = null;
    }
    public void UpdateMeleeDebug(Vector3 direction, MeleeWeaponData meleeData)
    {
        if (meleeAttackDebug != null)
            meleeAttackDebug.Initialize(direction, meleeData.attackRange, meleeData.hitboxRadius, meleeData.attackAngle);
    }
    private void HandleSlotChanged(int slot)
    {
        CancelReload();
    }
}
