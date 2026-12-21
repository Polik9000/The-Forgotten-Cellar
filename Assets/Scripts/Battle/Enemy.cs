using UnityEngine;
using System.Collections;
using TFC.Game;
public class Enemy : MonoBehaviour
{
    // Staty jdou z EnemyDefinition (assetu), ne z názvu objektu.
    public EnemyDefinition definition;
    // Patro, na kterém nepřítel vznikl (škálování HP a Dmg; dosazuje spawner z položky 5).
    public int Floor = 1;
    public float HP;
    public float MaxHp;
    public float Dmg;
    public int XP;
    public float AttackSpeed;
    public bool CanAttack;
    public CircleCollider2D Range;
    public bool PlayerIsNear;
    public GameObject player;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        EnemyHealthManager healthManager = GetComponentInChildren<EnemyHealthManager>();
        if (healthManager != null)
        {
            healthManager.enemy = this;
            healthManager.target = this.transform; // Ať se slider drží nad nepřítelem
        }
        player = GameObject.FindGameObjectWithTag("Player");
        CanAttack = true;
        ApplyDefinition();
        HP = MaxHp;
    }
    void ApplyDefinition()
    {
        if (definition == null)
        {
            Debug.LogError("Enemy " + gameObject.name + " nemá přiřazený EnemyDefinition.", this);
            return;
        }
        MaxHp = definition.MaxHpOnFloor(Floor);
        Dmg = definition.DmgOnFloor(Floor);
        AttackSpeed = definition.AttackSpeed;
        XP = definition.Xp;
        if (Range != null) Range.radius = definition.AttackRange;
        EnemyAI ai = GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.speed = definition.Speed;
            ai.chaseRange = definition.ChaseRange;
        }
    }
    // Update is called once per frame
    void Update()
    {
        if (CanAttack && PlayerIsNear)
        {
            CanAttack = false;
            StartCoroutine(Wait());
            DmgToPlayer();
       }
    }
    IEnumerator Wait()
    {
        yield return new WaitForSeconds(AttackSpeed); // Počká 2 sekundy
        CanAttack = true;
    }
    public void DmgToMe(float GainedDmg)
    {
        if (GainedDmg != 0)
        {
            HP -= GainedDmg;
            GainedDmg = 0;
        }
        if (HP <= 0)
        {
            player.GetComponent<PlayerLevelManager>().Xp += XP;
            gameObject.SetActive(false);
        }
    }
    public void DmgToPlayer()
    {
        if (Dmg != 0 && player != null)
        {
            player.GetComponent<Player>().DmgToMe(Dmg);
        }
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            PlayerIsNear = true;
        }
    }
    void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            PlayerIsNear = false;
        }
    }
}
