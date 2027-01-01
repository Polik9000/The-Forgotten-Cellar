using System;
using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;
using System.Runtime.CompilerServices;
public class Player : MonoBehaviour
{
    public float MaxHp;
    public float Hp;
    public float Armor;
    public Collider2D Range;
    public bool enemyIsNear;
    public bool CanAttack;
    public float AttackSpeed;
    // DeadPanel se v MVP už neukazuje (smrt = přenos do vesnice, TODO 10); jen se při startu schová.
    public GameObject DeadPanel;
    private StatsManager statsManager;
    public Image postava;
    // Základní staty hráče (MVP). Když je přiřazený, určuje Max HP; jinak platí záložní hodnota.
    [SerializeField] private TFC.Game.PlayerDefinition definition;
    private const float FallbackMaxHp = 10f;
    private bool dead;
    private void Start()
    {
        MaxHp = definition != null ? definition.MaxHp : FallbackMaxHp;
        Hp = MaxHp;
        CanAttack = true;
        AttackSpeed = 2;
        Armor = 0;
        if (DeadPanel != null) DeadPanel.SetActive(false);
        statsManager = FindAnyObjectByType<StatsManager>();
        postava.GetComponent<Image>().sprite = gameObject.GetComponent<SpriteRenderer>().sprite;
    }

    public void DmgToEnemy(float Dmg)
    {
        Vector2 cursorPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);

        // Zjisti, co je pod kurzorem
        Collider2D hitCollider = Physics2D.OverlapPoint(cursorPos);
        if (hitCollider != null && hitCollider.CompareTag("Enemy"))
        {
            Enemy enemy = hitCollider.GetComponent<Enemy>();
            if (enemy != null && CanAttack && enemyIsNear)
            {
                CanAttack = false;

                float upravenyDmg = (Dmg + statsManager.DmgModifierUnitary) * statsManager.DmgModifierPercent;
                enemy.DmgToMe(upravenyDmg);

                StartCoroutine(Wait());
            }
        }
    }

    public void DmgToMe(float EnemyDmg)
    {
        float Armor = statsManager.Defense;
        float finalDmg;
        if (Armor >= EnemyDmg + 100f)
        {
            finalDmg = 0f;
        }
        else
        {
            float minimumDmgFloor = EnemyDmg * 0.1f; // 10% z původního poškození
            finalDmg = Mathf.Max(EnemyDmg - Armor, minimumDmgFloor);
        }
        Hp -= finalDmg;
        if (Hp <= 0 )
        {
            Die();
        }
    }
    /// <summary>MVP (TODO 10): místo zastavení času a DeadPanelu pravidla smrti a přenos do vesnice (prsten).</summary>
    private void Die()
    {
        if (dead) return;
        dead = true;
        TFC.Game.PlayerDeath.Apply();
        StartCoroutine(TFC.Game.PlayerDeath.ToVillage());
    }
    IEnumerator Wait()
    {
        yield return new WaitForSeconds(AttackSpeed);
        CanAttack = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            enemyIsNear = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            enemyIsNear = false;
        }
    }
}
