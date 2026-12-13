using UnityEngine;

namespace FYP2.Lantern
{
    [DisallowMultipleComponent]
    public sealed class LanternTorchDisplay : MonoBehaviour
    {
        const string ResourceRoot = "LanternTorchDisplay/";
        Material wood;

        internal void Fit(FestivalTorch torch)
        {
            var source = GetComponent<MeshRenderer>();
            var originalStand = GetComponent<Collider>();
            if (!source || !originalStand) return;

            Transform existing = transform.parent ? transform.parent.Find("Carved Chinese tea table") : null;
            if (existing)
            {
                source.enabled = false;
                if (!transform.parent.Find("Soft reflected light at torch station"))
                {
                    var welcome = new GameObject("Soft reflected light at torch station").AddComponent<Light>();
                    welcome.transform.SetParent(transform.parent, false);
                    welcome.transform.position = torch.transform.position + new Vector3(-.25f, .52f, -.26f);
                    welcome.type = LightType.Point;
                    welcome.color = new Color(1f, .75f, .50f);
                    welcome.intensity = .35f;
                    welcome.range = 2.4f;
                    welcome.shadows = LightShadows.None;
                }
                return;
            }

            var model = Resources.Load<GameObject>(ResourceRoot + "chinese_tea_table_1k");
            var colour = Resources.Load<Texture2D>(ResourceRoot + "textures/chinese_tea_table_diff_1k");
            if (!source.sharedMaterial || !model || !colour) return;

            var table = new GameObject("Carved Chinese tea table");
            table.transform.SetParent(transform.parent, false);
            Instantiate(model, table.transform, false);
            var renderers = table.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
            {
                Destroy(table);
                return;
            }

            Vector3 rest = torch.transform.position;
            float ground = originalStand.bounds.min.y;
            float height = rest.y - ground - .026f;
            Bounds original = Measure(renderers);
            if (original.size.x < .01f || original.size.y < .01f || original.size.z < .01f || height < .1f)
            {
                Destroy(table);
                return;
            }

            float footprint = Mathf.Min(.76f / original.size.x, .58f / original.size.z);
            table.transform.localScale = new Vector3(footprint, height / original.size.y, footprint);
            Bounds fitted = Measure(renderers);
            table.transform.position += new Vector3(rest.x - fitted.center.x, ground - fitted.min.y, rest.z - fitted.center.z);

            wood = new Material(source.sharedMaterial) { name = "Carved tea table wood", color = Color.white };
            wood.mainTexture = colour;
            var normals = Resources.Load<Texture2D>(ResourceRoot + "textures/chinese_tea_table_nor_gl_1k");
            if (normals)
            {
                wood.SetTexture("_BumpMap", normals);
                wood.SetFloat("_BumpScale", .75f);
                wood.EnableKeyword("_NORMALMAP");
            }
            foreach (var renderer in renderers)
                renderer.sharedMaterial = wood;
            source.enabled = false;

            var basket = torch.transform.Find("Torch fire basket");
            var basketRenderer = basket ? basket.GetComponent<Renderer>() : null;
            Material brass = basketRenderer && basketRenderer.sharedMaterial ? basketRenderer.sharedMaterial : source.sharedMaterial;
            AddSocketPiece(table.transform.parent, rest - Vector3.up * .021f, .20f, .017f, brass);
            AddSocketPiece(table.transform.parent, rest - Vector3.up * .010f, .105f, .012f, brass);

            var welcomeLight = new GameObject("Soft reflected light at torch station").AddComponent<Light>();
            welcomeLight.transform.SetParent(table.transform.parent, false);
            welcomeLight.transform.position = rest + new Vector3(-.25f, .52f, -.26f);
            welcomeLight.type = LightType.Point;
            welcomeLight.color = new Color(1f, .75f, .50f);
            welcomeLight.intensity = .32f;
            welcomeLight.range = 2.1f;
            welcomeLight.shadows = LightShadows.None;
        }

        static Bounds Measure(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; ++i) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static void AddSocketPiece(Transform parent, Vector3 center, float diameter, float height, Material brass)
        {
            var socket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            socket.name = "Brass torch seat";
            socket.transform.SetParent(parent, false);
            socket.transform.position = center;
            socket.transform.localScale = new Vector3(diameter, height * .5f, diameter);
            socket.GetComponent<Renderer>().sharedMaterial = brass;
            var shape = socket.GetComponent<Collider>();
            shape.enabled = false;
            Destroy(shape);
        }

        void OnDestroy()
        {
            if (wood) Destroy(wood);
        }
    }
}
