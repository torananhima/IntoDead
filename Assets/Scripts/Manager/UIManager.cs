using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] GameObject playerRoot;
    [Header("Status")]
    [SerializeField] Image hpBar_image;
    [SerializeField] Image hpBarFollow_image;
    [SerializeField] float barLerpSpeed = 3f;
    [SerializeField] Image staminaBar_image;
    [SerializeField] Image movementState_image;
    [Header("Inventory")]
    [SerializeField] InventorySlot[] inventorySlots;
    [SerializeField] Image slotIndicator;

    [SerializeField] TMP_Text pistolAmmo_text;
    [SerializeField] TMP_Text rifleAmmo_text;
    [SerializeField] TMP_Text sniperAmmo_text;
    [SerializeField] WeaponAmmoUI weaponAmmoUI;
    private bool ammoUIOnRight;

    [Header("Indicator")]
    [SerializeField] InteractIndicator interactIndicator;
    [SerializeField] ItemUsedIndicator itemUsedIndicator;

    [Header("Screen")]
    [SerializeField] GameObject winScreen;
    [SerializeField] GameObject loseScreen;
    public static UIManager instance;
    Player player;
    PlayerInventory playerInventory;
    Camera mainCam;

    Coroutine HpBarLerp;
    Coroutine WeaponAmmoLerp;

    public bool IsAboveHalfScreen(Vector2 screenPos)
    {
        Vector3 viewportPos = mainCam.ScreenToViewportPoint(screenPos);
        return viewportPos.y >= 0.5f;
    }
    public bool IsRightHalfScreen(Vector2 screenPos)
    {
        Vector3 viewportPos = mainCam.ScreenToViewportPoint(screenPos);
        return viewportPos.x >= 0.5f;
    }
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        mainCam = Camera.main;
    }

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        playerInventory = player.GetComponent<PlayerInventory>();

        playerInventory.OnInventoryChanged += ChangeInventorySlot;

        player._interact.OnInteractableInRange += ShowInteractIndicator;
        player._interact.OnNoInteractableInRange += HideInteractIndicator;
        player._itemHandler.OnWeaponAmmoChange += UpdateWeaponAmmo;

        GameManager.OnWin += ShowWinScreen;
        GameManager.OnLose += ShowLoseScreen;

        SceneManager.sceneLoaded += OnSceneLoad;
        Initialize();
    }

    private void Initialize()
    {
        if (instance != this) return;
        HideWinScreen();
        HideLoseScreen();

        StartCoroutine(DelayInitializeUI());
        HideInteractIndicator();

        OpenUI();
    }

    private void OnSceneLoad(Scene newScene, LoadSceneMode loadSceneMode = LoadSceneMode.Single)
    {
        Initialize();
    }
    IEnumerator DelayInitializeUI()
    {
        yield return null;

        Canvas.ForceUpdateCanvases();
        ChangeInventorySlot();

    }
    private void OnDisable()
    {
        playerInventory.OnInventoryChanged -= ChangeInventorySlot;
        player._interact.OnInteractableInRange -= ShowInteractIndicator;
        player._interact.OnNoInteractableInRange -= HideInteractIndicator;
        player._itemHandler.OnWeaponAmmoChange -= UpdateWeaponAmmo;
        SceneManager.sceneLoaded -= OnSceneLoad;
    }

    public void OpenUI()
    {
        playerRoot.SetActive(true);
    }
    public void CloseUI()
    {
        playerRoot.SetActive(false);
    }
    public void ChangeInventorySlot()
    {
        List<ItemInstance> items = new(playerInventory.Items);

        for (int i = 0; i < inventorySlots.Length; i++)
        {
            if (i >= items.Count || items[i] == null || items[i].itemData == null)
            {
                inventorySlots[i].ClearSlot();
                continue;
            }

            ItemInstance item = items[i];

            InventoryContext context = new InventoryContext(
                item.itemData,
                item.Amount
            );

            inventorySlots[i].UpdateSlot(context);
        }

        ChangeSelectingSlot();

        UpdateAmmo(new AmmoContext(
            playerInventory.pistolAmmo,
            playerInventory.rifleAmmo,
            playerInventory.sniperAmmo
        ));
    }

    public void UpdateAmmo(AmmoContext ammoContext)
    {
        pistolAmmo_text.text = $"{ammoContext.pistolAmmo}";
        rifleAmmo_text.text = $"{ammoContext.rifleAmmo}";
        sniperAmmo_text.text = $"{ammoContext.sniperAmmo}";
    }

    public void ShowItemDelay(float delay)
    {
        itemUsedIndicator.Initialize(delay);
    }
    public void HideItemDelay()
    {
        itemUsedIndicator.Hide();
    }
    public void ChangeSelectingSlot()
    {
        slotIndicator.transform.SetParent(
                inventorySlots[playerInventory.SelectedSlot].ItemIcon.transform
            );
        slotIndicator.transform.SetAsFirstSibling();

        slotIndicator.GetComponent<RectTransform>().anchoredPosition = Vector3.zero;

        ItemInstance holdItem = playerInventory.GetSelectedItem();

        if (holdItem != null && holdItem.itemData is RangedWeaponData)
        {
            ShowWeaponAmmo();
            UpdateWeaponAmmo(holdItem.CurrentAmmo, holdItem.MaxMagazine);
        }
        else
        {
            HideeWeaponAmmo();
        }
    }

    public void UpdateHpBar(float currentHp, float maxHp)
    {
        float targetFill = maxHp > 0f ? currentHp / maxHp : 0f;
        targetFill = Mathf.Clamp01(targetFill);

        hpBar_image.fillAmount = targetFill;

        if (HpBarLerp != null)
        {
            StopCoroutine(HpBarLerp);
            HpBarLerp = null;
        }

        HpBarLerp = StartCoroutine(FollowHpBar(targetFill));
    }

    IEnumerator FollowHpBar(float targetFill)
    {
        while (!Mathf.Approximately(hpBarFollow_image.fillAmount, targetFill))
        {
            hpBarFollow_image.fillAmount = Mathf.MoveTowards(
                hpBarFollow_image.fillAmount,
                targetFill,
                barLerpSpeed * Time.deltaTime
            );

            yield return null;
        }

        hpBarFollow_image.fillAmount = targetFill;
    }
    public void UpdateStaminaBar(float currentStamina, float maxStamina)
    {
        staminaBar_image.fillAmount = currentStamina / maxStamina;
    }

    public void ShowWeaponAmmo()
    {
        weaponAmmoUI.gameObject.SetActive(true);

        if (WeaponAmmoLerp != null)
        {
            StopCoroutine(WeaponAmmoLerp);
            WeaponAmmoLerp = null;
        }
        WeaponAmmoLerp = StartCoroutine(UpdateWeaponAmmo());
    }
    public void UpdateWeaponAmmo(int currentAmmo, int maxMagazine)
    {
        weaponAmmoUI.UpdateAmmoUI(currentAmmo, maxMagazine);
    }
    public void HideeWeaponAmmo()
    {
        weaponAmmoUI.gameObject.SetActive(false);
        if (WeaponAmmoLerp != null)
        {
            StopCoroutine(WeaponAmmoLerp);
            WeaponAmmoLerp = null;
        }
    }

    IEnumerator UpdateWeaponAmmo()
    {
        while (true)
        {
            UpdateAmmoUISide();
            yield return null;
        }
    }

    private void UpdateAmmoUISide()
    {
        ammoUIOnRight = IsRightHalfScreen(player._input.MousePos);

        weaponAmmoUI.SetTargetPosition(!ammoUIOnRight);
    }
    public void ShowInteractIndicator(Transform interactObject, string actionName)
    {
        Vector2 screenPos = mainCam.WorldToScreenPoint(interactObject.position);
        interactIndicator.Show();
        interactIndicator.UpdateIndicator(screenPos, actionName);
    }

    public void HideInteractIndicator()
    {
        interactIndicator.Hide();
    }

    public void ChangeMovementState(Sprite newSprite)
    {
        if (newSprite == null) return;
        if(movementState_image != null)
        {
            movementState_image.sprite = newSprite;
        }
    }

    public void ShowWinScreen()
    {
        winScreen.SetActive(true);
    }
    public void HideWinScreen()
    {
        winScreen.SetActive(false);
    }
    public void ShowLoseScreen()
    {
        loseScreen.SetActive(true);
    }
    public void HideLoseScreen()
    {
        loseScreen.SetActive(false);
    }
}
