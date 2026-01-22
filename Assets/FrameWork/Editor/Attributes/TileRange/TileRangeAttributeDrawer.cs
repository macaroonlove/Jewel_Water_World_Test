using UnityEditor;
using UnityEngine;

namespace FrameWork.Editor
{
    [CustomPropertyDrawer(typeof(TileRangeAttribute))]
    public class TileRangeAttributeDrawer : PropertyDrawer
    {
        private const int TileSize = 25; // 조금 더 크게 조정

        public override void OnGUI(Rect rect, SerializedProperty prop, GUIContent label)
        {
            // 기본 오브젝트 필드 표시
            Rect fieldRect = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(fieldRect, prop, label, true);

            if (prop.objectReferenceValue == null) return;

            TileRangeTemplate template = (TileRangeTemplate)prop.objectReferenceValue;
            SerializedObject serializedTemplate = new SerializedObject(template);

            // 크기 결정하는 필드 표시
            SerializedProperty widthProp = serializedTemplate.FindProperty("_boardWidth");
            SerializedProperty heightProp = serializedTemplate.FindProperty("_boardHeight");

            serializedTemplate.Update();

            Rect sizeRect = new Rect(rect.x, fieldRect.yMax + 5, rect.width, EditorGUIUtility.singleLineHeight);
            float labelWidth = 50f;
            float fieldWidth = (rect.width - labelWidth * 2) / 2f;

            // Width 입력
            EditorGUI.LabelField(new Rect(sizeRect.x, sizeRect.y, labelWidth, sizeRect.height), "Width");
            widthProp.intValue = EditorGUI.IntField(new Rect(sizeRect.x + labelWidth, sizeRect.y, fieldWidth, sizeRect.height), widthProp.intValue);

            // Height 입력
            EditorGUI.LabelField(new Rect(sizeRect.x + labelWidth + fieldWidth, sizeRect.y, labelWidth, sizeRect.height), "Height");
            heightProp.intValue = EditorGUI.IntField(new Rect(sizeRect.x + labelWidth * 2 + fieldWidth, sizeRect.y, fieldWidth, sizeRect.height), heightProp.intValue);

            serializedTemplate.ApplyModifiedProperties();

            // 그리드 그리기
            float startX = rect.x + (rect.width - (widthProp.intValue * TileSize)) / 2f;
            float startY = sizeRect.yMax + 10f;

            Color defaultColor = GUI.color;
            
            for (int y = template.boardHeight - 1; y >= 0; y--)
            {
                for (int x = 0; x < template.boardWidth; x++)
                {
                    Rect tileRect = new Rect(startX + (x * TileSize), startY + ((template.boardHeight - 1 - y) * TileSize), TileSize - 2, TileSize - 2);

                    bool isActive = template.IsContains(new Vector2Int(x, y));

                    // 활성화 상태에 따라 색상 변경
                    GUI.color = isActive ? Color.cyan : new Color(0.3f, 0.3f, 0.3f);

                    if (GUI.Button(tileRect, ""))
                    {
                        Undo.RecordObject(template, "Toggle Tile");
                        template.Toggle(x, y);
                    }
                }
            }
            GUI.color = defaultColor;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property.objectReferenceValue == null)
                return EditorGUIUtility.singleLineHeight;

            TileRangeTemplate template = (TileRangeTemplate)property.objectReferenceValue;
            // 필드 높이 + 그리드 높이 + 여백
            return EditorGUIUtility.singleLineHeight * 2 + (template.boardHeight * TileSize) + 25f;
        }
    }
}