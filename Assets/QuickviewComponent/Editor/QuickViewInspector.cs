using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// [CustomEditor(typeof(GameObject), true)]
[CanEditMultipleObjects]
public class QuickViewInspector : Editor
{
    
    private struct ComponentInfo
    {
        public string Name;
        public Type Type;
        public Texture Icon;
        public VisualElement VisualElement;
    }

    
    //VT Asset
    private static VisualTreeAsset quickViewInspectorAsset;
    private static VisualTreeAsset buttonViewInspectorAsset;

    private static VisualElement quickViewInspectorElement;
    private static IList inspectors;
    private static FieldInfo allInspectorsFieldInfo; 
    private static Type inspectorWindowType;
    private static Dictionary<int,ComponentInfo> allComponents = new Dictionary<int, ComponentInfo>();
    
    private VisualElement editorListVisual; // Container chứa component
    
    // Khởi tạo Reflection
    [InitializeOnLoadMethod]
    private static void Init()
    {
        quickViewInspectorAsset =
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/QuickviewComponent/Editor/UXML/GridComponents.uxml");
        buttonViewInspectorAsset =
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/QuickviewComponent/Editor/UXML/ComponentItem.uxml");
        quickViewInspectorElement = quickViewInspectorAsset.CloneTree();
        
        
        inspectorWindowType = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
        allInspectorsFieldInfo = inspectorWindowType.GetField("m_AllInspectors", BindingFlags.NonPublic | BindingFlags.Static);
        Selection.selectionChanged += OnSelectedChange;
        
    }
    
    
    
    private static void OnSelectedChange()
    {
        allComponents.Clear();
        GameObject selected = Selection.activeGameObject;
        if (selected == null) return;

        inspectors = (IList)allInspectorsFieldInfo.GetValue(null);
        if (inspectors == null || inspectors.Count <= 0) return;

        foreach (EditorWindow inspectorWindow in inspectors)
        {
            VisualElement root = inspectorWindow.rootVisualElement;
            VisualElement editorList = root.Q(null, "unity-inspector-editors-list");
            if (editorList == null) continue;

            Component[] components = selected.GetComponents<Component>();
            int visualIndex = 1; 
            foreach (Component component in components)
            {
                if (component == null || component.hideFlags.HasFlag(HideFlags.HideInInspector)) continue;
                int instanceID = component.GetInstanceID();
                
                string name = component.GetType().Name;
                if (visualIndex < editorList.childCount)
                {
                    VisualElement compVisual = editorList[visualIndex];
                    Label label = compVisual.Q<Label>(null, "unity-inspector-element__label");
                    if (label != null && !string.IsNullOrEmpty(label.text))
                    {
                        name = label.text; // Lấy tên từ label trong View
                    }
                }
                Texture icon = EditorGUIUtility.ObjectContent(component, component.GetType()).image;
                allComponents[instanceID] = new ComponentInfo
                {
                    Name = name,
                    Type = component.GetType(),
                    Icon = icon,
                    VisualElement = visualIndex < editorList.childCount ? editorList[visualIndex] : null
                };
                visualIndex++;
            }
        }

        // Debug cache
        foreach (var kvp in allComponents)
        {
            Debug.Log($"Cached Component: ID={kvp.Key}, Name={kvp.Value.Name}, Type={kvp.Value.Type}, Icon={(kvp.Value.Icon != null ? kvp.Value.Icon.name : "null")}");
        }

        UpdateInspector();
    }
    
    private static void UpdateInspector()
    {
        inspectors = (IList)allInspectorsFieldInfo.GetValue(null);
    
        if (inspectors == null || inspectors.Count <= 0) return;
    
        foreach (EditorWindow inspectorWindow in inspectors)
        {
            VisualElement root = inspectorWindow.rootVisualElement;
            VisualElement editorList = root.Q(null, "unity-inspector-editors-list"); 
    
            if (editorList == null) continue;
            
            
            string containerName = "QuickViewContainer";
            bool isExistsContaier = root.Q<VisualElement>(containerName) != null;

            if (!isExistsContaier)
            {
                for (int i = 1; i < editorList.childCount; i++)
                {
                    var componentItem = editorList[i];
                    editorList[i].style.display = DisplayStyle.None;
                }
            }
            
            quickViewInspectorElement.style.display = DisplayStyle.Flex;
            if (editorList.childCount > 0 && !isExistsContaier)
            {
                editorList.Insert(1, quickViewInspectorElement);
            }
            
            //insert component
            var rootsQuickView = quickViewInspectorElement.Q<VisualElement>(containerName);
            rootsQuickView.Clear();
            foreach (var keyValuePair in allComponents)
            {
                var compInfo = keyValuePair.Value;
                var buttonAsset = buttonViewInspectorAsset.CloneTree();
                var background = buttonAsset.Q<VisualElement>("Background");
                var label = buttonAsset.Q<Label>("ComponentLabel");
                var icon = buttonAsset.Q<VisualElement>("Icon");
                    
                label.text = compInfo.Name;
                icon.style.backgroundImage = new StyleBackground(compInfo.Icon as Texture2D);
                background.RegisterCallback<ClickEvent>(evt =>
                {
                    if (compInfo.VisualElement != null)
                    {
                        if (compInfo.VisualElement.style.display == DisplayStyle.None)
                        {
                            //HIDE
                            compInfo.VisualElement.style.display = DisplayStyle.Flex;
                            compInfo.VisualElement.BringToFront();
                            background.AddToClassList("component-item-selected");
                        }
                        else if (compInfo.VisualElement.style.display == DisplayStyle.Flex)
                        {
                            //SHOW
                            compInfo.VisualElement.style.display = DisplayStyle.None;
                            background.RemoveFromClassList("component-item-selected");
                        }
                    }
                });
                rootsQuickView.Add(buttonAsset);
            }
            
        }
    }
}