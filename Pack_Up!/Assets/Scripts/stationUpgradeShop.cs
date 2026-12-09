using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class stationUpgradeShop : MonoBehaviour
{
    [Header("Game Controller")]
    [SerializeField] private gameplayController gameController;

    [Header("Upgrade Buttons - In Station Order")]
    [SerializeField] private Button[] upgradeButtons;

    private readonly string[] stationNames =
    {
        "BOX STATION",
        "PROTECTION",
        "TAPE STATION",
        "POSTAGE"
    };

    private readonly string[,] unlockNames =
    {
        {
            "Medium box",
            "Large box",
            "Extra large box"
        },
        {
            "Packing peanuts",
            "Bubble wrap",
            "Foam protection"
        },
        {
            "2 tape strips",
            "4 tape strips",
            "6 tape strips"
        },
        {
            "Express postage",
            "Fragile label",
            "This Way Up label"
        }
    };

    private TMP_Text[] buttonTexts;

    private void Awake()
    {
        buttonTexts =
        new TMP_Text[upgradeButtons.Length];

        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            buttonTexts[i] =
            upgradeButtons[i]
            .GetComponentInChildren<TMP_Text>(true);
        }
    }

    private void OnEnable()
    {
        refreshShop();
    }

    public void refreshShop()
    {
        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            int level =
            gameController.getUpgradeLevel(i);

            if (level >= 4)
            {
                buttonTexts[i].text =
                stationNames[i] + " - Lv. 4/4\n" +
                "All options unlocked\n" +
                "MAX LEVEL";

            upgradeButtons[i].interactable = false;

            continue;
            }

            int cost =
            gameController.getUpgradeCost(i);

            bool canAfford =
            gameController.getMoney() >= cost;

            string priceText = canAfford
            ? "Buy: " + cost + " coins"
            : "Need " + cost + " coins";

            buttonTexts[i].text =
            stationNames[i] +
            " - Lv. " + level + "/4\n" +

            "Unlock: " +
            unlockNames[i, level - 1] + "\n" +

            priceText;

            upgradeButtons[i].interactable =
            canAfford;
        }
    }

    public void buyUpgrade(int stationIndex)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        gameController.tryPurchaseStationUpgrade(
            stationIndex);

        refreshShop();
    }
}
