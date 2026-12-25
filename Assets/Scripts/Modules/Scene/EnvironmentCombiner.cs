using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberline.SceneModule
{
    /// <summary>
    /// 把场景里大量共享材质的静态几何体合并成少量网格；可动物品各自在自己的根节点下合并成 LayoutCombined，
    /// 这样场景设计台移动/复制时视觉会跟随根，同时仍减少 DrawCall。透明贴花 / 粒子保持单独绘制；碰撞体不受影响。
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
                if (mr.GetComponentInParent<SceneLayoutItem>() != null) continue; // 可动物品单独合并到自己的根下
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
            int layoutMergedMeshes;
            int layoutMergedItems;
            int layoutMergedRenderers = CombineLayoutItems(envRoot, out layoutMergedMeshes, out layoutMergedItems);
            int totalRenderers = mergedRenderers + layoutMergedRenderers;
            int totalMeshes = mergedMeshes + layoutMergedMeshes;
            Debug.Log("[EnvironmentCombiner] merged " + totalRenderers + " renderers into " + totalMeshes + " meshes ("
                + groups.Count + " static material groups; " + layoutMergedItems + " layout items -> " + layoutMergedMeshes
                + " movable meshes).");
            return totalRenderers;
        }

        static int CombineLayoutItems(Transform envRoot, out int mergedMeshes, out int mergedItems)
        {
            mergedMeshes = 0;
            mergedItems = 0;
            int mergedRenderers = 0;
            SceneLayoutItem[] items = envRoot.GetComponentsInChildren<SceneLayoutItem>(true);
            for (int itemIndex = 0; itemIndex < items.Length; itemIndex++)
            {
                SceneLayoutItem item = items[itemIndex];
                if (item == null || !item.gameObject.activeInHierarchy) continue;
                Dictionary<Material, Group> groups = new Dictionary<Material, Group>();
                MeshRenderer[] renderers = item.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer mr = renderers[i];
                    if (mr == null || !mr.enabled) continue;
                    if (mr.GetComponentInParent<SceneLayoutItem>() != item) continue;
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    Material mat = mr.sharedMaterial;
                    if (mat == null || mat.renderQueue >= 3000) continue;
                    Group group;
                    if (!groups.TryGetValue(mat, out group))
                    {
                        group = new Group { material = mat };
                        groups[mat] = group;
                    }
                    group.instances.Add(new CombineInstance
                    {
                        mesh = mf.sharedMesh,
                        subMeshIndex = 0,
                        transform = item.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix
                    });
                    group.sources.Add(mr);
                }
                if (groups.Count == 0) continue;

                GameObject combinedGo = new GameObject("LayoutCombined");
                combinedGo.transform.SetParent(item.transform, false);
                bool itemOk = true;
                int createdMeshes = 0;
                foreach (Group group in groups.Values)
                {
                    if (!CombineGroup(group, combinedGo.transform, ref createdMeshes))
                    {
                        itemOk = false;
                        break;
                    }
                }
                if (!itemOk)
                {
                    Object.DestroyImmediate(combinedGo);
                    continue;
                }
                foreach (Group group in groups.Values)
                {
                    for (int i = 0; i < group.sources.Count; i++)
                    {
                        if (group.sources[i] != null) group.sources[i].enabled = false;
                    }
                    mergedRenderers += group.sources.Count;
                }
                mergedMeshes += createdMeshes;
                mergedItems++;
            }
            return mergedRenderers;
        }

        static bool CombineGroup(Group group, Transform parent, ref int createdMeshes)
        {
            if (group.instances.Count == 0) return true;
            List<CombineInstance> batch = new List<CombineInstance>(64);
            List<MeshRenderer> batchSources = new List<MeshRenderer>(64);
            int batchVertices = 0;
            for (int i = 0; i <= group.instances.Count; i++)
            {
                bool flush = i == group.instances.Count;
                if (!flush)
                {
                    int verts = group.instances[i].mesh.vertexCount;
                    if (batch.Count > 0 && batchVertices + verts > 60000) flush = true;
                    if (flush)
                    {
                        if (!Flush(group.material, batch, batchSources, parent)) return false;
                        createdMeshes++;
                        batch.Clear();
                        batchSources.Clear();
                        batchVertices = 0;
                    }
                    batch.Add(group.instances[i]);
                    batchSources.Add(group.sources[i]);
                    batchVertices += verts;
                }
                else if (batch.Count > 0)
                {
                    if (!Flush(group.material, batch, batchSources, parent)) return false;
                    createdMeshes++;
                    batch.Clear();
                    batchSources.Clear();
                }
            }
            return true;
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
