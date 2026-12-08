using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExperienceOrb : MonoBehaviour
{
    public int m_ExpValue;
    public List<Material> m_Materials;
    public GameObject m_SmallMesh,
        m_MediumMesh,
        m_BigMesh;

    private void Start()
    {
        Destroy(this.gameObject, 60f);
    }


    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponentInChildren<PlayerStats>().ObtainExp(m_ExpValue);
            Destroy(this.gameObject);
        }
    }

    public void AssignExp(int exp)
    {
        m_ExpValue = exp;

        m_SmallMesh.SetActive(false);
        m_MediumMesh.SetActive(false);
        m_BigMesh.SetActive(false);

        if (m_ExpValue < 50)
        {
            m_SmallMesh.SetActive(true);
            m_SmallMesh.GetComponent<MeshRenderer>().material = m_Materials[Random.Range(0, m_Materials.Count - 1)];
        }
        else if (m_ExpValue < 150)
        {
            m_MediumMesh.SetActive(true);
            m_MediumMesh.GetComponent<MeshRenderer>().material = m_Materials[Random.Range(0, m_Materials.Count - 1)];
        }
        else
        {
            m_BigMesh.SetActive(true);
            m_BigMesh.GetComponent<MeshRenderer>().material = m_Materials[Random.Range(0, m_Materials.Count - 1)];
        }
    }
}
