using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Added automatically to every pooled instance.</summary>
    public class PooledObject : MonoBehaviour
    {
        [HideInInspector] public GameObject sourcePrefab;
        [HideInInspector] public bool inPool;
    }
}
