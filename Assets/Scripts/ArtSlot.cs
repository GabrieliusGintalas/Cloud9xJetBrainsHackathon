using System;
using UnityEngine;

namespace Flickstep
{
    /// <summary>
    /// Shows licensed art when it is installed, and original stand-in shapes when it is not.
    /// The licensed files cannot be shared in a public repo, so a fresh clone uses the stand-ins.
    /// </summary>
    [ExecuteAlways]
    public class ArtSlot : MonoBehaviour
    {
        public Renderer[] licensed = Array.Empty<Renderer>();
        public GameObject[] standIns = Array.Empty<GameObject>();

        void OnEnable()
        {
            bool installed = licensed.Length > 0;
            foreach (Renderer part in licensed) installed &= HasMesh(part);
            foreach (Renderer part in licensed)
                if (part != null) part.enabled = installed;
            foreach (GameObject part in standIns) part.SetActive(!installed);
        }

        static bool HasMesh(Renderer part)
        {
            if (part is SkinnedMeshRenderer skinned) return skinned.sharedMesh != null;
            return part != null && part.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null;
        }
    }
}
