#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.XR.Interaction.Toolkit;

public static class CreateInactiveCore
{
    [MenuItem("Tools/Wau Flying/Create Inactive Floating Core")]
    public static void Execute()
    {
        var source = GameObject.Find("StartCore");
        if (source == null)
        {
            Debug.LogError("StartCore not found in the active scene.");
            return;
        }

        // 复制 StartCore（外观、缩放、FloatingObject 参数全部一致）
        var clone = Object.Instantiate(source);
        clone.name = "FloatingDecorCore";
        Undo.RegisterCreatedObjectUndo(clone, "Create Inactive Floating Core");

        // 放到 StartCore 右边 0.5 米处
        clone.transform.position = source.transform.position + new Vector3(0.5f, 0f, 0f);
        clone.transform.rotation = source.transform.rotation;

        // 移除 XRSimpleInteractable，让点击没有任何作用
        var interactable = clone.GetComponent<XRSimpleInteractable>();
        if (interactable != null)
            Object.DestroyImmediate(interactable);

        Selection.activeGameObject = clone;
        Debug.Log("Created FloatingDecorCore (no interaction) at " + clone.transform.position);
    }
}
#endif
