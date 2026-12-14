using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthView : MonoBehaviour
{
    [Header("Elementos Visuales")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button damageButton;
    [SerializeField] private Button healButton;

    // Eventos que la View expone hacia el Presenter
    public event Action OnDamageButtonClicked;
    public event Action OnHealButtonClicked;

    private void OnEnable()
    {
        damageButton.onClick.AddListener(HandleDamageClick);
        healButton.onClick.AddListener(HandleHealClick);
    }

    private void OnDisable()
    {
        damageButton.onClick.RemoveListener(HandleDamageClick);
        healButton.onClick.RemoveListener(HandleHealClick);
    }

    private void HandleDamageClick() => OnDamageButtonClicked?.Invoke();
    private void HandleHealClick() => OnHealButtonClicked?.Invoke();

    public void RenderHealth(int current, int max)
    {
        healthSlider.maxValue = max;
        healthSlider.value = current;
        healthText.text = $"{current} / {max}";
    }

    public void ShowGameOver(bool isVisible)
    {
        gameOverPanel.SetActive(isVisible);
    }
}