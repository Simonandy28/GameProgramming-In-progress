using UnityEngine;
using TMPro;

public class GoldUI : MonoBehaviour
{
    [SerializeField] private GoldSystem goldSystem;
    [SerializeField] private TMP_Text goldText;

    private void Update()
    {
        // Display the current gold amount.
        goldText.text = "Gold: " + goldSystem.GetGold();
    }
}