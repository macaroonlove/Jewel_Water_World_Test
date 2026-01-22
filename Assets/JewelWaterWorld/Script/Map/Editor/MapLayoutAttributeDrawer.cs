using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JWW_Map.Editor
{
    [CustomPropertyDrawer(typeof(MapLayoutAttribute))]
    public class MapLayoutAttributeDrawer : PropertyDrawer
    {
        private const int TileSize = 35;

        private static int _selectedTab = 0;
        private static int _selectedPaletteIndex = -1;
        private static int _activeColorIndex = 0;

        private readonly string[] _tabNames = { "보기", "맵 생성", "배치", "설정" };
        private readonly Color[] _jewelPreviewColors = { Color.red, Color.blue, Color.green, Color.yellow, new Color(0.5f, 0, 0.5f), new Color(1, 0.4f, 0.7f) };

        public override void OnGUI(Rect rect, SerializedProperty prop, GUIContent label)
        {
            Rect fieldRect = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(fieldRect, prop, label, true);

            if (prop.objectReferenceValue == null) return;

            MapLayoutTemplate template = (MapLayoutTemplate)prop.objectReferenceValue;

            if (_selectedTab == 2)
            {
                HandleShortcuts(Event.current, template);
            }

            SerializedObject so = new SerializedObject(template);
            so.Update();

            float currentY = rect.y + EditorGUIUtility.singleLineHeight + 5;
            Rect toolbarRect = new Rect(rect.x, currentY, rect.width, 25);
            _selectedTab = GUI.Toolbar(toolbarRect, _selectedTab, _tabNames);
            currentY += 35;

            switch (_selectedTab)
            {
                case 0: DrawGrid(rect, currentY, template, false); break;
                case 1: DrawGrid(rect, currentY, template, true, true); break;
                case 2:
                    DrawPalette(rect, ref currentY, template);
                    DrawGrid(rect, currentY + 10, template, true, false);
                    break;
                case 3: DrawSettings(rect, ref currentY, so); break;
            }

            so.ApplyModifiedProperties();
        }

        #region 그리드
        private void DrawGrid(Rect totalRect, float startY, MapLayoutTemplate template, bool interactive, bool isCreationMode = false)
        {
            float gridStartX = totalRect.x + (totalRect.width - (template.boardWidth * TileSize)) / 2f;

            for (int y = template.boardHeight - 1; y >= 0; y--)
            {
                for (int x = 0; x < template.boardWidth; x++)
                {
                    Rect tileRect = new Rect(gridStartX + (x * TileSize), startY + ((template.boardHeight - 1 - y) * TileSize), TileSize - 1, TileSize - 1);
                    var tileData = template.GetTileAt(x, y);

                    // 배경
                    Color bgColor = (tileData != null) ? new Color(0.2f, 0.4f, 0.6f) : new Color(0.15f, 0.15f, 0.15f);
                    EditorGUI.DrawRect(tileRect, bgColor);

                    // 아이콘
                    if (tileData != null && tileData.itemData != null)
                    {
                        Sprite targetIcon = tileData.itemData.GetIcon(tileData.subIndex);
                        if (targetIcon != null) DrawSprite(tileRect, targetIcon);
                    }

                    // 그리드
                    Handles.DrawSolidRectangleWithOutline(tileRect, Color.clear, new Color(1, 1, 1, 0.1f));

                    // 적용
                    if (interactive && GUI.Button(tileRect, "", GUIStyle.none))
                    {
                        Undo.RecordObject(template, "Edit Map");
                        if (isCreationMode) template.SetTile(x, y);
                        else if (tileData != null)
                        {
                            BoardItemData selected = _selectedPaletteIndex == -1 ? null : template.palette[_selectedPaletteIndex];
                            if (!WillCreateMatch(template, x, y, selected, _activeColorIndex))
                            {
                                template.SetFormation(x, y, selected, _activeColorIndex);
                            }
                        }
                    }
                }
            }
        }
        #endregion

        #region 팔레트
        private void DrawPalette(Rect totalRect, ref float currentY, MapLayoutTemplate template)
        {
            float btnSize = 30;
            float startX = totalRect.x;

            // 지우개
            Rect eraserRect = new Rect(startX, currentY, 60, btnSize);
            if (_selectedPaletteIndex == -1) EditorGUI.DrawRect(new Rect(eraserRect.x - 2, eraserRect.y - 2, 64, btnSize + 4), Color.cyan);
            if (GUI.Button(eraserRect, "지우개")) _selectedPaletteIndex = -1;
            startX += 70;

            // 색상 버튼
            for (int i = 0; i < 6; i++)
            {
                Rect colorRect = new Rect(startX + (i * (btnSize + 5)), currentY, btnSize, btnSize);
                if (_selectedPaletteIndex != -1 && _activeColorIndex == i)
                    EditorGUI.DrawRect(new Rect(colorRect.x - 2, colorRect.y - 2, btnSize + 4, btnSize + 4), Color.white);

                GUI.backgroundColor = _jewelPreviewColors[i];
                if (GUI.Button(colorRect, (i + 1).ToString()))
                {
                    _activeColorIndex = i;
                    if (_selectedPaletteIndex == -1) _selectedPaletteIndex = FindFirstJewelIndex(template);
                }
                GUI.backgroundColor = Color.white;
            }

            // 자동 채우기 버튼
            float autoFillWidth = 80;
            Rect autoFillRect = new Rect(totalRect.xMax - autoFillWidth, currentY, autoFillWidth, btnSize);
            GUI.backgroundColor = new Color(0.7f, 1f, 0.7f);
            if (GUI.Button(autoFillRect, "자동 채우기"))
            {
                ExecuteAutoFill(template);
            }
            GUI.backgroundColor = Color.white;

            // 비우기 버튼
            Rect clearRect = new Rect(autoFillRect.x - autoFillWidth - 5, currentY, autoFillWidth, btnSize);
            GUI.backgroundColor = new Color(1f, 0.7f, 0.7f);
            if (GUI.Button(clearRect, "비우기"))
            {
                if (EditorUtility.DisplayDialog("배치 초기화", "정말 맵에 배치된 모든 아이템을 제거하겠습니까? (바닥 타일은 유지됩니다)", "예", "아니오"))
                {
                    ExecuteClearItems(template);
                }
            }
            GUI.backgroundColor = Color.white;

            currentY += btnSize + 15;
            EditorGUI.DrawRect(new Rect(totalRect.x, currentY - 8, totalRect.width, 1), new Color(1, 1, 1, 0.2f));

            // 카테고리 섹션
            DrawCategorySection(totalRect, ref currentY, template, "Jewel", btnSize);
            DrawCategorySection(totalRect, ref currentY, template, "Obstacle", btnSize);
        }

        private int FindFirstJewelIndex(MapLayoutTemplate template)
        {
            for (int i = 0; i < template.palette.Count; i++)
                if (template.palette[i] is JewelItemData) return i;
            return -1;
        }

        private void DrawCategorySection(Rect totalRect, ref float currentY, MapLayoutTemplate template, string category, float btnSize)
        {
            EditorGUI.LabelField(new Rect(totalRect.x, currentY, totalRect.width, 18), category, EditorStyles.boldLabel);
            currentY += 20;

            float startX = totalRect.x;
            for (int i = 0; i < template.palette.Count; i++)
            {
                var item = template.palette[i];
                if (item == null || item.GetCategory() != category) continue;

                Rect itemRect = new Rect(startX, currentY, btnSize, btnSize);
                if (_selectedPaletteIndex == i) EditorGUI.DrawRect(new Rect(itemRect.x - 2, itemRect.y - 2, btnSize + 4, btnSize + 4), Color.cyan);

                if (GUI.Button(itemRect, "")) _selectedPaletteIndex = i;

                int previewIdx = (item is JewelItemData) ? _activeColorIndex : 0;
                Sprite icon = item.GetIcon(previewIdx);
                if (icon != null) DrawSprite(itemRect, icon);

                startX += btnSize + 5;
            }
            currentY += btnSize + 15;
        }
        #endregion

        #region 설정
        private void DrawSettings(Rect totalRect, ref float currentY, SerializedObject so)
        {
            float lineH = EditorGUIUtility.singleLineHeight;

            EditorGUI.PropertyField(new Rect(totalRect.x, currentY, totalRect.width, lineH), so.FindProperty("<boardWidth>k__BackingField"), new GUIContent("Board Width"));
            currentY += lineH + 2;
            EditorGUI.PropertyField(new Rect(totalRect.x, currentY, totalRect.width, lineH), so.FindProperty("<boardHeight>k__BackingField"), new GUIContent("Board Height"));
            currentY += lineH + 10;

            SerializedProperty paletteProp = so.FindProperty("<palette>k__BackingField");
            float paletteHeight = EditorGUI.GetPropertyHeight(paletteProp, true);
            EditorGUI.PropertyField(new Rect(totalRect.x, currentY, totalRect.width, paletteHeight), paletteProp, true);
            currentY += paletteHeight + 10;

            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            if (GUI.Button(new Rect(totalRect.x, currentY, totalRect.width, 30), "모든 타일 지우기"))
            {
                if (EditorUtility.DisplayDialog("경고", "모든 데이터를 삭제하시겠습니까?", "예", "아니오"))
                {
                    so.FindProperty("<tiles>k__BackingField").ClearArray();
                    so.ApplyModifiedProperties();
                }
            }
            GUI.backgroundColor = Color.white;
            currentY += 35;
        }
        #endregion

        #region 높이
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property.objectReferenceValue == null) return EditorGUIUtility.singleLineHeight;

            MapLayoutTemplate template = (MapLayoutTemplate)property.objectReferenceValue;
            float headerHeight = EditorGUIUtility.singleLineHeight + 45f;
            float gridHeight = template.boardHeight * TileSize + 20f;

            // 배치 탭
            if (_selectedTab == 2)
            {
                float paletteHeight = 200f;
                return headerHeight + paletteHeight + gridHeight;
            }

            if (_selectedTab == 3) // 설정 탭
            {
                SerializedObject so = new SerializedObject(template);
                float paletteHeight = EditorGUI.GetPropertyHeight(so.FindProperty("<palette>k__BackingField"), true);
                return headerHeight + paletteHeight + 90f;
            }

            return headerHeight + gridHeight;
        }
        #endregion

        #region 유틸리티
        private void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D tex = sprite.texture;
            Rect outer = sprite.rect;
            Rect uv = new Rect(outer.x / tex.width, outer.y / tex.height, outer.width / tex.width, outer.height / tex.height);
            GUI.DrawTextureWithTexCoords(rect, tex, uv);
        }

        #region 단축키
        private void HandleShortcuts(Event e, MapLayoutTemplate template)
        {
            if (e.type != EventType.KeyDown) return;

            if (e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha6)
            {
                _activeColorIndex = (int)e.keyCode - (int)KeyCode.Alpha1;
                if (_selectedPaletteIndex == -1) _selectedPaletteIndex = FindFirstJewelIndex(template);
                e.Use();
            }

            // 보석 선택
            string jewelKeys = "qwertyuiop";
            int jewelIdx = jewelKeys.IndexOf(e.character.ToString().ToLower());
            if (jewelIdx != -1)
            {
                SelectPaletteByCategory(template, "Jewel", jewelIdx);
                e.Use();
            }

            // 장애물 선택
            string obstacleKeys = "asdfghjkl";
            int obstacleIdx = obstacleKeys.IndexOf(e.character.ToString().ToLower());
            if (obstacleIdx != -1)
            {
                SelectPaletteByCategory(template, "Obstacle", obstacleIdx);
                e.Use();
            }

            // Backspace: 지우개
            if (e.keyCode == KeyCode.Backspace)
            {
                _selectedPaletteIndex = -1;
                e.Use();
            }
        }

        /// <summary>
        /// 카테고리 내에서 n번째 아이템을 찾아 팔레트 인덱스 설정
        /// </summary>
        private void SelectPaletteByCategory(MapLayoutTemplate template, string category, int indexInGroup)
        {
            int count = 0;
            for (int i = 0; i < template.palette.Count; i++)
            {
                if (template.palette[i] != null && template.palette[i].GetCategory() == category)
                {
                    if (count == indexInGroup)
                    {
                        _selectedPaletteIndex = i;
                        return;
                    }
                    count++;
                }
            }
        }
        #endregion

        #region 매치 체크 로직
        private bool WillCreateMatch(MapLayoutTemplate template, int x, int y, BoardItemData newItem, int colorIdx)
        {
            // 지우개나 장애물은 매치 체크 불필요
            if (newItem == null || newItem is not JewelItemData) return false;

            // 1. 가로 3개 이상 체크
            if (CheckMatchLine(template, x, y, 1, 0, colorIdx)) return true;

            // 2. 세로 3개 이상 체크
            if (CheckMatchLine(template, x, y, 0, 1, colorIdx)) return true;

            // 3. 2x2 사각형 체크 (11/11 형태)
            if (CheckSquareMatch(template, x, y, colorIdx)) return true;

            return false;
        }

        // 직선 체크 (가로 또는 세로)
        private bool CheckMatchLine(MapLayoutTemplate template, int x, int y, int dx, int dy, int colorIdx)
        {
            int count = 1;
            count += CountSameColor(template, x, y, dx, dy, colorIdx);   // 정방향 (우/상)
            count += CountSameColor(template, x, y, -dx, -dy, colorIdx); // 역방향 (좌/하)
            return count >= 3;
        }

        // 2x2 사각형 체크
        private bool CheckSquareMatch(MapLayoutTemplate template, int x, int y, int colorIdx)
        {
            // 현재 칸(x,y)을 기준으로 사각형이 형성될 수 있는 4가지 경우를 체크
            // [현재칸이 좌하단], [현재칸이 우하단], [현재칸이 좌상단], [현재칸이 우상단]
            int[,] offsets = {
                { 1, 0, 0, 1, 1, 1 },   // 우, 상, 우상
                { -1, 0, 0, 1, -1, 1 }, // 좌, 상, 좌상
                { 1, 0, 0, -1, 1, -1 }, // 우, 하, 우하
                { -1, 0, 0, -1, -1, -1 }// 좌, 하, 좌하
            };

            for (int i = 0; i < 4; i++)
            {
                if (IsSameColor(template, x + offsets[i, 0], y + offsets[i, 1], colorIdx) &&
                    IsSameColor(template, x + offsets[i, 2], y + offsets[i, 3], colorIdx) &&
                    IsSameColor(template, x + offsets[i, 4], y + offsets[i, 5], colorIdx))
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsSameColor(MapLayoutTemplate template, int x, int y, int colorIdx)
        {
            if (x < 0 || x >= template.boardWidth || y < 0 || y >= template.boardHeight) return false;
            var tile = template.GetTileAt(x, y);
            return tile != null && tile.itemData is JewelItemData && tile.subIndex == colorIdx;
        }

        private int CountSameColor(MapLayoutTemplate template, int startX, int startY, int dx, int dy, int colorIdx)
        {
            int count = 0;
            int curX = startX + dx;
            int curY = startY + dy;
            while (IsSameColor(template, curX, curY, colorIdx))
            {
                count++;
                curX += dx;
                curY += dy;
            }
            return count;
        }
        #endregion

        #region 자동 채우기
        private void ExecuteAutoFill(MapLayoutTemplate template)
        {
            Undo.RecordObject(template, "Auto Fill Map");

            // 사용할 쥬얼 아이템 리스트 추출 (현재 맵에 이미 배치된 쥬얼이 있다면 그것들을 우선 사용, 없으면 팔레트 전체 쥬얼 사용)
            var usedJewels = template.tiles
                .Where(t => t.itemData is JewelItemData)
                .Select(t => t.itemData)
                .Distinct()
                .ToList();

            if (usedJewels.Count == 0)
            {
                usedJewels = template.palette.Where(p => p is JewelItemData).ToList();
            }

            if (usedJewels.Count == 0)
            {
                Debug.LogWarning("팔레트에 사용할 수 있는 Jewel 아이템이 없습니다.");
                return;
            }

            // 모든 타일을 돌며 빈 칸 채우기
            for (int y = 0; y < template.boardHeight; y++)
            {
                for (int x = 0; x < template.boardWidth; x++)
                {
                    var tile = template.GetTileAt(x, y);

                    // 타일은 존재하지만 아이템이 비어있는 경우만 채움
                    if (tile != null && tile.itemData == null)
                    {
                        FillTileSafely(template, x, y, usedJewels);
                    }
                }
            }

            EditorUtility.SetDirty(template);
        }

        private void FillTileSafely(MapLayoutTemplate template, int x, int y, List<BoardItemData> availableJewels)
        {
            List<int> possibleColors = new List<int> { 0, 1, 2, 3, 4, 5 };

            // 랜덤하게 섞어서 하나씩 시도
            var shuffledColors = possibleColors.OrderBy(a => Random.value).ToList();
            var shuffledJewels = availableJewels.OrderBy(a => Random.value).ToList();

            foreach (var jewel in shuffledJewels)
            {
                foreach (var colorIdx in shuffledColors)
                {
                    if (!WillCreateMatch(template, x, y, jewel, colorIdx))
                    {
                        template.SetFormation(x, y, jewel, colorIdx);
                        return;
                    }
                }
            }

            template.SetFormation(x, y, shuffledJewels[0], shuffledColors[0]);
        }
        #endregion

        #region 장애물 비우기
        private void ExecuteClearItems(MapLayoutTemplate template)
        {
            Undo.RecordObject(template, "Clear All Items");

            // 템플릿의 모든 타일을 돌며 아이템 데이터만 제거
            for (int y = 0; y < template.boardHeight; y++)
            {
                for (int x = 0; x < template.boardWidth; x++)
                {
                    // SetFormation에 null을 전달하여 아이템 제거
                    template.SetFormation(x, y, null, 0);
                }
            }

            EditorUtility.SetDirty(template);
        }
        #endregion
        #endregion
    }
}