using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UI;
using static Unity.VisualScripting.Member;

public class EnemyStats : MonoBehaviour
{
    public enum EnemyClasses
    {
        Runner,
        Fighter,
        Elite,
        RoundBoss,
        FinalBoss
    }
    public EnemyClasses m_EnemyClass;

    public enum EnemyTypes
    {
        Aberration,
        Beast,
        Celestial,
        Construct,
        Dragon,
        Elemental,
        Fey,
        Fiend,
        Giant,
        Humanoid,
        Monstrosity,
        Ooze,
        Plant,
        Undead
    }
    public List<EnemyTypes> m_EnemyTypeList = new List<EnemyTypes>();

    // --- Valor ---
    [Header("Valor")]
    public int m_ExpReward;
    public int m_GoldReward;

    // --- Vida ---
    [Header("Vida")]
    public float m_MaxHealth,
        m_CurrentHealth;

    // --- Movimiento ---
    [Header("Movimiento")]
    public float m_Speed;

    // --- Daño ---
    [Header("Daño")]
    public float m_DamageMultiplier = 1f;
    public float m_DamageToTower = 2f;

    // --- Regeneración ---
    [Header("Regeneración de vida")]
    public float m_LifeRegen = 0f;

    // --- Escudo ---
    [Header("Escudo")]
    public float m_BaseArmor = 0f;
    public float m_FlatArmorBonus = 0f;
    [SerializeField] private float m_Armor = 0f;
    public float Armor => m_Armor;

    #region SHIELD MANAGEMENT
    public enum ShieldPriority { Passive = 0, Permanent = 1 } // para ordenar primero los pasivos y luego los permanentes

    private List<ShieldInstance> m_ShieldList = new List<ShieldInstance>();

    [System.Serializable]
    public class ShieldInstance
    {
        public WorldElements Element;
        public float Amount;
        public ShieldPriority Priority;
        public float ExpirationTime;

        public bool IsExpired => ExpirationTime != -1 && Time.time >= ExpirationTime; // -1 = infinito, permanente

        public ShieldInstance(WorldElements element, float amount, ShieldPriority priority, float duration = -1f)
        {
            Element = element;
            Amount = amount;
            Priority = priority;
            ExpirationTime = (duration <= 0) ? -1f : Time.time + duration;
        }
    }

    public void AddShield(WorldElements element, float amount, ShieldPriority priority, float duration = -1f)
    {
        m_ShieldList.Add(new ShieldInstance(element, amount, priority, duration));

        m_ShieldList.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    public float GetTotalShield()
    {
        float total = 0f;
        
        m_ShieldList.RemoveAll(s => s.IsExpired || s.Amount <= 0);

        foreach (var shield in m_ShieldList)
            total += shield.Amount;
        return total;
    }

    private float AbsorbElementalDamage(WorldElements element, float damage)
    {
        m_ShieldList.RemoveAll(s => s.IsExpired || s.Amount <= 0);

        for (int i = 0; i < m_ShieldList.Count; i++)
        {
            if (damage <= 0) break;

            if (m_ShieldList[i].Element == element)
            {
                if (m_ShieldList[i].Amount >= damage)
                {
                    m_ShieldList[i].Amount -= damage;
                    damage = 0;
                }
                else
                {
                    damage -= m_ShieldList[i].Amount;
                    m_ShieldList[i].Amount = 0;
                }
            }
        }

        m_ShieldList.RemoveAll(s => s.Amount <= 0);
        return damage;
    }

    #endregion

    // --- Bonificadores acumulados (aplicados por pasivas) ---
    [Header("Bufos")]
    public float m_HealthBonusPercent = 0f;
    public float m_SpeedBonusPercent = 0f;
    public float m_AttackSpeedBonusPercent = 0f;
    public float m_DamageBonusPercent = 0f;
    public float m_LifeRegenBonusPercent = 0f;

    // --- Resistencias elementales ---
    // Valores entre -1 y 1. Negativo = debilidad, positivo = resistencia, 1 = inmune.
    private Dictionary<WorldElements, float> m_ElementalResistances = new Dictionary<WorldElements, float>();

    // --- Inmunidades a estados ---
    private HashSet<StatusEffect> m_Immunities = new HashSet<StatusEffect>();

    // --- UI ---
    [Header("UI")]
    public Slider m_HealthSlider;
    // private TMP_Text m_HPCurrent;
    // private TMP_Text m_HPMax;

    public event System.Action<PlayerStats, TowerStats> OnDeath;
    public event System.Action<float, WorldElements> OnDamageTaken;
    // public static event System.Action<EnemyStats, float, WorldElements, bool, PlayerStats, TowerStats> OnAnyEnemyDamaged;
    //public event System.Action<float> OnHealthChanged;
    public static event System.Action<Vector3, PlayerStats, TowerStats> OnAnyEnemyDeath;

    public GameObject DamageText,
        ExpOrbPreFab;
        //m_CurrentHealth.OnValueChanged += OnHealthChanged;
        
        // m_HPCurrent = fightingUI.transform.GetChild(3).GetChild(0).GetComponent<TMP_Text>();
        // m_HPMax = fightingUI.transform.GetChild(3).GetChild(1).GetComponent<TMP_Text>();

        // m_HealthSlider.maxValue = m_LevelsArray[m_Level].m_MaxHealth;
        // m_HealthSlider.value = m_LevelsArray[m_Level].m_MaxHealth;

        // m_HPCurrent.text = m_CurrentHealth.ToString();
        // m_HPMax.text = "/" + m_MaxHealth;
    
    private void Start()
    {
        m_CurrentHealth = m_MaxHealth;
        m_HealthSlider.maxValue = m_MaxHealth;
        m_HealthSlider.value = m_CurrentHealth;
    }

    private void Update()
    {
        RecalculateArmor();
        // m_HealthSlider.value = m_CurrentHealth;
        // m_HPCurrent.text = m_CurrentHealth.ToString();

        /*if (Input.GetKeyDown(KeyCode.L))
        {
            TakeDamage(5f, 0.5f, WorldElements.Null, Killer.Player, NetworkManager.Singleton.LocalClientId);
        }*/
    }

    // -------------------------------------------------------------------------
    // Recibir daño
    // -------------------------------------------------------------------------
    public void TakeDamage(float damage, ElementDamage[] attackElements, bool isCrit, float critExtra, PlayerStats playerSource = null, TowerStats towerSource = null)
    {
        if (attackElements == null || attackElements.Length == 0)
            attackElements = new ElementDamage[] { new ElementDamage { Element = WorldElements.Null, Percentage = 1f } };

        //float totalLifeDamage = 0f;

        foreach (ElementDamage ed in attackElements)
        {
            if (m_CurrentHealth <= 0) break;

            float resistance = CheckDamageResistance(ed.Element);
            float initialDmg;
            //float elementDmg;
            float remainingDmg;

            if (isCrit) initialDmg = (damage * critExtra);
            else initialDmg = damage;
            //if (isCrit) initialDmg = (damage * critExtra * ed.Percentage) * (1f - resistance);
            //else initialDmg = (damage * ed.Percentage) * (1f - resistance);

            //elementDmg = AbsorbElementalDamage(ed.Element, initialDmg * ed.Percentage);

            if (ed.Element == WorldElements.Null) remainingDmg = initialDmg;
            else remainingDmg = AbsorbElementalDamage(ed.Element, initialDmg * ed.Percentage);

            //remainingDmg = Mathf.Max(0f, remainingDmg - m_Armor);

            if (remainingDmg > 0)
            {
                m_CurrentHealth = Mathf.Max(0f, m_CurrentHealth - remainingDmg);

                OnDamageTaken?.Invoke(remainingDmg, ed.Element);
                // if (playerSource != null) OnAnyEnemyDamaged?.Invoke(this, remainingDmg, ed.Element, isCrit, playerSource, null);
                // if (towerSource != null) OnAnyEnemyDamaged?.Invoke(this, remainingDmg, ed.Element, isCrit, null, towerSource);

                ShowDamageText(remainingDmg, ed, isCrit);
                /*
                GameObject damageText = Instantiate(DamageText, transform.position, transform.rotation);

                damageText.GetComponent<DamageTextElement>().GetDamageInfo(
                    ed.Element,
                    remainingDmg
                );
                */
            }
        }

        // cleric level 12
        /*if (Player)
        {
            Class_Cleric isCleric = PlayerController.LocalInstance.GetComponentInChildren<Class_Cleric>();
            if (isCleric != null) if(m_EnemyTypeList.Contains(EnemyTypes.Undead) && isCleric.m_PassiveLevel12) Die(source, attackerClientId);
        }*/

        m_HealthSlider.value = m_CurrentHealth;

        if (m_CurrentHealth <= 0)
        {
            Debug.Log("Muelot");
            
            Die(playerSource, towerSource);
        }
    }

    private void ShowDamageText(float damageAmount, ElementDamage element, bool isCrit)
    {
        Vector3 spawnOffset = new Vector3(
            Random.Range(-0.5f, 0.5f),
            Random.Range(0.5f, 1.5f),
            Random.Range(-0.5f, 0.5f)
        );

        GameObject damageText = Instantiate(DamageText, transform.position + spawnOffset, Quaternion.identity);

        damageText.GetComponentInChildren<DamageTextElement>().GetDamageInfo(element, damageAmount);
        /*
        var textElement = damageText.GetComponent<DamageTextElement>();
        if (textElement != null)
        {
            textElement.GetDamageInfo(element, damageAmount);

            // if (isCrit) textElement.SetCriticalStyle(); 
        }
        */
    }

    private bool m_IsDead = false;
    public void Die(PlayerStats playerKill = null, TowerStats towerKill = null)
    {
        //pot ser a vegades s'invoque molt ràpid i de duplique d'alguna forma, es per a evitar-ho
        if (m_IsDead) return;
        m_IsDead = true;

        if (playerKill != null)
        {
            OnDeath?.Invoke(playerKill, null);
            NotifyAnyDeath(transform.position, playerKill, null);
            //playerKill.ObtainExp(m_ExpReward);
            SpawnExpOrbs(m_ExpReward);

            if (m_EnemyClass == EnemyClasses.Elite || m_EnemyClass == EnemyClasses.RoundBoss)
                NotifyDeath(m_EnemyClass, playerKill);
        }
        if (towerKill != null)
        {
            OnDeath?.Invoke(null, towerKill);
            NotifyAnyDeath(transform.position, null, towerKill);
            towerKill.ObtainExp(m_ExpReward);
        }

        //OnDeath?.Invoke(source);
        //NotifyAnyDeath(transform.position, source);
        

        GameObject.FindWithTag("GameController").gameObject.GetComponent<GameManager>().GetPaid(m_GoldReward);
        Destroy(this.gameObject);
    }

    private void SpawnExpOrbs(int exp)
    {
        int remainingExp = exp,
            minOrb = 50, maxOrb = 250;
        float spawnOffset = 0.8f;

        while (remainingExp > 0)
        {
            // si queda menos experiencia que el mínimo, asigna lo que queda.
            // si queda más, un valor aleatorio entre lo mínimo que puede guardar y lo que más pueda guardar,
            // pero si queda menos del máximo que puede guardar, el límite superior es lo que queda de experiencia
            int orbExp = remainingExp <= minOrb ? remainingExp : Random.Range(minOrb, Mathf.Min(maxOrb, remainingExp) + 1);
            remainingExp -= orbExp;

            Vector2 circle = Random.insideUnitCircle * spawnOffset;
            Vector3 offset = new Vector3(circle.x, 0f, circle.y);

            GameObject orb = Instantiate(ExpOrbPreFab, transform.position + offset, Quaternion.identity);
            orb.GetComponent<ExperienceOrb>().AssignExp(orbExp);
        }
    }

    private void NotifyAnyDeath(Vector3 position, PlayerStats playerKill = null, TowerStats towerKill = null)
    {
        if (playerKill != null) OnAnyEnemyDeath?.Invoke(position, playerKill, null);
        if (towerKill != null) OnAnyEnemyDeath?.Invoke(position, null, towerKill);

        //OnAnyEnemyDeath?.Invoke(position, source);
    }

    // detectar info del eliminador
    private void NotifyDeath(EnemyClasses enemyClass, PlayerStats playerKill = null)
    {
        if (playerKill == null) return;

        Class_Bard isBard = GameObject.FindWithTag("Player").gameObject.transform.GetComponentInChildren<Class_Bard>(); //PlayerController.GetComponentInChildren<Class_Bard>();
        if (isBard) isBard.LegendBuff(true, enemyClass);
    }

    // -------------------------------------------------------------------------
    // Métodos para pasivas
    // -------------------------------------------------------------------------

    public void ApplyHealthBonus(float percent)
    {
        m_HealthBonusPercent += percent;
        m_MaxHealth = m_MaxHealth * (1f + m_HealthBonusPercent);
        m_CurrentHealth = Mathf.Min(m_CurrentHealth, m_MaxHealth);
        // m_HealthSlider.maxValue = m_MaxHealth;
    }
    public void ApplySpeedBonus(float percent)
    {
        m_SpeedBonusPercent += percent;
        m_Speed *= (1f + m_SpeedBonusPercent);
    }
    public void ApplyAttackSpeedBonus(float percent)
    {
        m_AttackSpeedBonusPercent += percent;
        //m_Speed = GetComponent<PlayerController>().m_Speed
        m_AttackSpeedBonusPercent *= (1f + m_SpeedBonusPercent);
    }
    public void ApplyDamageBonus(float percent)
    {
        m_DamageBonusPercent += percent;
        m_DamageMultiplier = 1f + m_DamageBonusPercent;
    }

    #region armor
    private Dictionary<EnemyArmorEffectSource, ArmorEffectPercentage> m_ArmorPercentageEffects = new Dictionary<EnemyArmorEffectSource, ArmorEffectPercentage>();
    
    [System.Serializable]
    public class ArmorEffectPercentage
    {
        public float Percent;
        public float ExpirationTimeStamp;

        public bool IsExpired => Time.time >= ExpirationTimeStamp;

        public ArmorEffectPercentage(float percent, float duration)
        {
            Percent = percent;
            ExpirationTimeStamp = Time.time + duration;
        }
    }

    public void ApplyArmorPercentageEffect(EnemyArmorEffectSource source, float percent, float duration)
    {
        m_ArmorPercentageEffects[source] = new ArmorEffectPercentage(percent, duration);
        RecalculateArmor();
    }
    private void RecalculateArmor()
    {
        if (m_ArmorPercentageEffects.Count > 0)
        {
            List<EnemyArmorEffectSource> expired = null;
            foreach (var kvp in m_ArmorPercentageEffects)
            {
                if (kvp.Value.IsExpired)
                {
                    expired ??= new List<EnemyArmorEffectSource>();
                    expired.Add(kvp.Key);
                }
            }
            if (expired != null)
                foreach (var key in expired)
                    m_ArmorPercentageEffects.Remove(key);
        }

        float multiplier = 1f;
        foreach (var kvp in m_ArmorPercentageEffects)
            multiplier *= (1f + kvp.Value.Percent);

        float totalArmor = m_BaseArmor + m_FlatArmorBonus;
        m_Armor = totalArmor * multiplier;
    }

    public void ApplyFlatArmor(float amount)
    {
        m_FlatArmorBonus += amount;
        RecalculateArmor();
        //m_Armor = m_FlatArmorBonus;
    }
    #endregion

    public void ApplyStun(float duration)
    {
        EnemyMovement movementScript = GetComponent<EnemyMovement>();
        if (movementScript != null)
        {
            movementScript.ApplyStun(duration);
        }
    }
    // -------------------------------------------------------------------------
    // Métodos para resistencias / inmunidades
    // -------------------------------------------------------------------------

    public void AddDamageResistancePermanent(WorldElements element, float value)
    {
        if (m_ElementalResistances.ContainsKey(element))
            m_ElementalResistances[element] = Mathf.Clamp(m_ElementalResistances[element] + value, -1f, 1f);
        else
            m_ElementalResistances[element] = Mathf.Clamp(value, -1f, 1f);
    }

    public float CheckDamageResistance(WorldElements element)
    {
        return m_ElementalResistances.ContainsKey(element) ? m_ElementalResistances[element] : 0f;
    }
    public bool IsWeakTo(WorldElements element)
    {
        return m_ElementalResistances.ContainsKey(element) && m_ElementalResistances[element] < 0f;
    }

    public void SetImmunity(StatusEffect effect, bool immune)
    {
        if (immune) m_Immunities.Add(effect);
        else        m_Immunities.Remove(effect);
    }

    public bool IsImmuneTo(StatusEffect effect)
    {
        return m_Immunities.Contains(effect);
    }

    // -------------------------------------------------------------------------
    // Mejoras de estadísticas
    // -------------------------------------------------------------------------

    public void SetLifeRegen()
    {

    }
    //public void SetBonusCD(float CD) => m_CD += CD;

    [System.Serializable]
    public struct ElementResistance
    {
        public WorldElements element;
        [Range(-1f, 1f)] public float resistance;
    }
}