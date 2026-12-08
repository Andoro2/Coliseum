using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AtractableObject : MonoBehaviour
{
    public Transform m_AtractedTo;
    public List<PlayerStats> m_Players = new List<PlayerStats>(6);
    public float m_MaxSpeed = 25f;

    private Rigidbody rb;
    //private readonly List<PlayerAttractor> jugadoresDisponibles = new List<PlayerAttractor>();

    private void Awake()
    {
        rb= GetComponent<Rigidbody>();
        PopulatePlayers();
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        m_AtractedTo = SelectPlayer();
     
        if (m_AtractedTo != null)
        {
            GetAbsorbed(m_AtractedTo);
        }
        else if (rb != null && !rb.isKinematic)
        {
            rb.velocity = new Vector3(0f, rb.velocity.y, 0f);
        }
    }

    private void GetAbsorbed(Transform targetPlayer)
    {
        Vector3 direction = (targetPlayer.position - rb.position).normalized;
        rb.AddForce(direction * targetPlayer.gameObject.GetComponent<PlayerStats>().m_AtractionStrength, ForceMode.Acceleration);

        if(rb.velocity.magnitude > m_MaxSpeed)
        {
            rb.velocity = rb.velocity.normalized * m_MaxSpeed;
        }
    }

    private Transform SelectPlayer()
    {
        Transform closestPlayer = null;
        float lesserDistance = float.MaxValue;

        for (int i = m_Players.Count - 1; i>= 0; i--)
        {
            PlayerStats pj = m_Players[i];

            float dist = Vector3.Distance(transform.position, pj.gameObject.transform.position);

            // true si esta dentro de su rango de atracción AND si es el más cercano
            if (dist < pj.m_AtractRangeRadius && dist < lesserDistance)
            {
                lesserDistance = dist;
                closestPlayer = pj.transform;
            }
        }
        return closestPlayer;
    }

    public void PopulatePlayers()
    {
        m_Players.Clear();
        PlayerStats[] found = FindObjectsByType<PlayerStats>(FindObjectsSortMode.None);

        int count = Mathf.Min(found.Length, 6);
        for (int i = 0; i < count; i++)
        {
            m_Players.Add(found[i]);
        }
    }
}
