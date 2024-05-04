using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
public class PlayerStats : MonoBehaviour
{
    [SerializeField] private float maxHealth;

    public HealthBar healthBar;

    public GameObject Deathsc ;
    public GameObject Deathsc1 ;
    public GameObject scriptToActivateL;

    public GameObject scriptToActivateR;



    public GameObject aa;
    public GameObject aa1;
    
    public GameObject aaR;
    public GameObject aaL;

    private float currentHealth;
    private void Start()
    {
        currentHealth = maxHealth;

        healthBar.SetSliderMax(maxHealth);
    }
    private void Update()
    {
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        healthBar.SetSlider(currentHealth);
    }
    public void HealPlayer(float amount)
    {
        currentHealth += amount;
        healthBar.SetSlider(currentHealth);
    }
    private void Die()
    {
        // scriptToActivateR = GetComponent<XRInteractorLineVisual>();
        // scriptToActivateL = GetComponent<XRInteractorLineVisual>();

        Debug.Log("You died!");

        Deathsc.SetActive(true);
        Deathsc1.SetActive(true);
        

        aa.SetActive(false);
        aa1.SetActive(false);
        
        aaR.SetActive(false);
        aaL.SetActive(false);

        scriptToActivateL.SetActive(true);
        scriptToActivateR.SetActive(true);
        
    }
}
