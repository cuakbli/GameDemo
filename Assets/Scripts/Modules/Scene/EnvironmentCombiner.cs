using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberline.SceneModule
{
    /// <summary>
    /// 把场景里大量共享材质的静态几何体合并成少量网格，大幅减少 DrawCall（尤其对内置前向管线的多光源场景很有效）。
    /// 透明贴花 / 粒子 / 可动物体不参与合并；碰撞体位于独立物体上，不受影响。
    /// </summary>
    public static class EnvironmentCombiner
    {
        class Group
        {
            public Material material;
            public readonly List<CombineInstance> instances = new List<CombineInstance>();
            public readonly List<MeshRenderer> sources = new List<MeshRenderer>();
        }

        public static int Combine(Transform envRoot)
        {
            MeshRenderer[] renderers = envRoot.GetComponentsInChildren<MeshRenderer>(true);
            Dictionary<Material, Group> groups = new Dictionary<Material, Group>();
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null || !mr.enabled) continue;
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Material mat = mr.sharedMaterial;
                if (mat == null) continue;
                if (mat.renderQueue >= 3000) continue; // 透明物体单独绘制，保证排序
                Group group;
                if (!groups.TryGetValue(mat, out group))
                {
                    group = new Group { material = mat };
                    groups[mat] = group;
                }
                CombineInstance ci = new CombineInstance
                {
                    mesh = mf.sharedMesh,
                    subMeshIndex = 0,
                    transform = envRoot.worldToLocalMatrix * mf.transform.localToWorldMatrix
                };
                group.instances.Add(ci);
                group.sources.Add(mr);
            }

            Transform combinedRoot = Art.Empty("CombinedEnvironment", envRoot).transform;
            int mergedRenderers = 0;
            int mergedMeshes = 0;
            foreach (Group group in groups.Values)
            {
                if (group.instances.Count == 0) continue;
                // 按顶点数分块，单块保持在 6 万顶点以内，使用 16 位索引
                List<CombineInstance> batch = new List<CombineInstance>(64);
                int batchVertices = 0;
                List<MeshRenderer> batchSources = new List<MeshRenderer>(64);
                List<CombineInstance> all = group.instances;
                List<MeshRenderer> allSources = group.sources;
                bool groupOk = true;
                for (int i = 0; i <= all.Count; i++)
                {
                    bool flush = i == all.Count;
                    if (!flush)
                    {
                        int verts = all[i].mesh.vertexCount;
                        if (batch.Count > 0 && batchVertices + verts > 60000) flush = true;
                        if (flush)
                        {
                            if (!Flush(group.material, batch, batchSources, combinedRoot))
                            {
                                groupOk = false;
                                break;
                            }
                            batch.Clear();
                            batchSources.Clear();
                            batchVertices = 0;
                            mergedMeshes++;
                        }
                        batch.Add(all[i]);
                        batchSources.Add(allSources[i]);
                        batchVertices += verts;
                    }
                    else if (batch.Count > 0)
                    {
                        if (!Flush(group.material, batch, batchSources, combinedRoot))
                        {
                            groupOk = false;
                            break;
                        }
                        batch.Clear();
                        batchSources.Clear();
                        mergedMeshes++;
                    }
                }
                if (groupOk)
                {
                    for (int i = 0; i < group.sources.Count; i++)
                    {
                        if (group.sources[i] != null) group.sources[i].enabled = false;
                    }
                    mergedRenderers += group.sources.Count;
                }
            }
            Debug.Log("[EnvironmentCombiner] merged " + mergedRenderers + " renderers into " + mergedMeshes + " meshes (" + groups.Count + " material groups).");
            return mergedRenderers;
        }

        static bool Flush(Material material, List<CombineInstance> batch, List<MeshRenderer> sources, Transform parent)
        {
            try
            {
                Mesh mesh = new Mesh();
                mesh.name = "Env_" + material.name;
                mesh.indexFormat = IndexFormat.UInt16;
                mesh.CombineMeshes(batch.ToArray(), true, true);
                mesh.RecalculateBounds();
                GameObject go = new GameObject(mesh.name);
                go.transform.SetParent(parent, false);
                go.layer = GameLayers.Environment;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[EnvironmentCombiner] Failed to combine " + material.name + ": " + e.Message);
                return false;
            }
        }
    }
}
