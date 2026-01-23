using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace JWW_Map.Editor
{
    [CustomPropertyDrawer(typeof(MapLayoutAttribute))]
    public class MapLayoutAttributeDrawer : PropertyDrawer
    {
        private const int TileSize = 35;

        // 상단 탭
        private static int _selectedTab = 0;
        private readonly string[] _tabNames = { "보기", "맵 생성", "맵 흐름", "배치", "설정" };

        // 팔레트
        private static int _selectedPaletteIndex = -1;
        private static int _activeColorIndex = 0;
        private readonly Color[] _jewelPreviewColors = { Color.red, Color.blue, Color.green, Color.yellow, new Color(0.5f, 0, 0.5f), new Color(1, 0.4f, 0.7f) };

        // 흐름
        private static int _editingGroup = 0;
        private static int _focusedGroup = 0;
        private static FlowPointType _currentFlowBrush = FlowPointType.None;

        public override void OnGUI(Rect rect, SerializedProperty prop, GUIContent label)
        {
            Rect fieldRect = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(fieldRect, prop, label, true);

            if (prop.objectReferenceValue == null) return;

            MapLayoutTemplate template = (MapLayoutTemplate)prop.objectReferenceValue;

            // 단축키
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
                case 0: DrawGridView(rect, currentY, template); break;
                case 1: DrawGridCreation(rect, currentY, template); break;
                case 2:
                    DrawFlow(rect, ref currentY, template);
                    DrawFlowGrid(rect, currentY + 10, template);
                    break;
                case 3:
                    DrawPalette(rect, ref currentY, template);
                    DrawGridPlacement(rect, currentY + 10, template);
                    break;
                case 4: DrawSettings(rect, ref currentY, so); break;
            }

            so.ApplyModifiedProperties();
        }

        #region 보기
        private void DrawGridView(Rect totalRect, float startY, MapLayoutTemplate template)
        {
            DrawGridBase(totalRect, startY, template,
                (tileRect, x, y, tileData) =>
                {
                    // 배경
                    Color bgColor = (tileData != null) ? new Color(0.2f, 0.4f, 0.6f) : new Color(0.15f, 0.15f, 0.15f);
                    EditorGUI.DrawRect(tileRect, bgColor);

                    // 아이템 아이콘
                    if (tileData?.itemData != null)
                    {
                        Sprite icon = tileData.itemData.GetIcon(tileData.subIndex);
                        if (icon != null) DrawSprite(tileRect, icon);
                    }
                }, null
            );
        }
        #endregion

        #region 맵 생성
        private void DrawGridCreation(Rect totalRect, float startY, MapLayoutTemplate template)
        {
            DrawGridBase(totalRect, startY, template,
                (tileRect, x, y, tileData) =>
                {
                    // 배경
                    Color bgColor = (tileData != null) ? new Color(0.3f, 0.5f, 0.8f) : new Color(0.1f, 0.1f, 0.1f);
                    EditorGUI.DrawRect(tileRect, bgColor);

                    if (tileData != null) Handles.DrawSolidRectangleWithOutline(tileRect, Color.clear, Color.cyan);

                    // 아이템 아이콘
                    if (tileData?.itemData != null)
                    {
                        Sprite icon = tileData.itemData.GetIcon(tileData.subIndex);
                        if (icon != null) DrawSprite(tileRect, icon);
                    }
                },
                (x, y, tileData) =>
                {
                    // 타일 On/Off
                    Undo.RecordObject(template, "Toggle Map Tile");
                    template.SetTile(x, y);
                }
            );
        }
        #endregion

        #region 맵 흐름
        #region 그리드
        private void DrawFlowGrid(Rect totalRect, float startY, MapLayoutTemplate template)
        {
            DrawGridBase(totalRect, startY, template,
                (tileRect, x, y, tileData) =>
                {
                    if (tileData == null)
                    {
                        EditorGUI.DrawRect(tileRect, new Color(0.1f, 0.1f, 0.1f));
                        return;
                    }

                    if (tileData.isBaked)
                    {
                        EditorGUI.DrawRect(tileRect, new Color(0.15f, 0.3f, 0.15f));
                        DrawArrow(tileRect, tileData.nextDirection);
                    }
                    else
                    {
                        Color bgColor = GetFlowPointColor(tileData.flowPointType);
                        if (_editingGroup != 0 && tileData.flowGroup == _editingGroup)
                            bgColor = Color.Lerp(bgColor, Color.white, 0.2f);
                        else if (_focusedGroup != 0 && tileData.flowGroup == _focusedGroup)
                            bgColor = Color.Lerp(bgColor, Color.magenta, 0.2f);

                        EditorGUI.DrawRect(tileRect, bgColor);

                        // 그룹 번호 표시
                        if (tileData.flowPointType != FlowPointType.None)
                        {
                            var style = new GUIStyle(EditorStyles.miniLabel)
                            {
                                alignment = TextAnchor.MiddleCenter,
                                fontStyle = FontStyle.Bold
                            };
                            style.normal.textColor = Color.black;
                            GUI.Label(tileRect, tileData.flowGroup.ToString(), style);
                        }
                    }
                },
                (x, y, tileData) =>
                {
                    if (tileData == null) return;

                    // Bake된 상태라면
                    if (tileData.isBaked)
                    {
                        Undo.RecordObject(template, "Rotate Flow Direction");

                        Vector2Int curDir = tileData.nextDirection;

                        if (curDir == Vector2Int.up) tileData.nextDirection = Vector2Int.right;
                        else if (curDir == Vector2Int.right) tileData.nextDirection = Vector2Int.down;
                        else if (curDir == Vector2Int.down) tileData.nextDirection = Vector2Int.left;
                        else if (curDir == Vector2Int.left) tileData.nextDirection = Vector2Int.zero;
                        else if (curDir == Vector2Int.zero) tileData.nextDirection = Vector2Int.up;

                        EditorUtility.SetDirty(template);
                    }
                    else
                    {
                        // 편집 모드일 때
                        if (_editingGroup != 0)
                        {
                            if (tileData.flowGroup != 0 && tileData.flowGroup != _editingGroup) return;

                            Undo.RecordObject(template, "Edit Flow");
                            int currentCount = template.tiles.Count(t => t.flowGroup == _editingGroup);

                            tileData.flowGroup = _editingGroup;
                            tileData.flowIndex = currentCount;
                            tileData.flowPointType = _currentFlowBrush;
                            tileData.isBaked = false;

                            if (_currentFlowBrush == FlowPointType.Start)
                                _currentFlowBrush = FlowPointType.Waypoint;
                        }
                        // 일반 모드일 때
                        else
                        {
                            if (tileData.flowGroup != 0)
                            {
                                _focusedGroup = tileData.flowGroup;
                            }
                            else
                            {
                                _focusedGroup = 0;
                            }
                        }
                    }
                }
            );

            bool isBaked = template.tiles.Any(t => t.isBaked);
            if (!isBaked)
            {
                DrawFlowConnections(totalRect, startY, template);
            }
        }

        private Color GetFlowPointColor(FlowPointType type)
        {
            return type switch
            {
                FlowPointType.Start => new Color(0.4f, 0.6f, 1f),
                FlowPointType.Waypoint => new Color(1f, 0.9f, 0.4f),
                FlowPointType.End => new Color(1f, 0.4f, 0.4f),
                _ => new Color(0.25f, 0.25f, 0.25f)
            };
        }

        private void DrawArrow(Rect rect, Vector2Int dir)
        {
            string arrow = dir.y > 0 ? "↑" : dir.y < 0 ? "↓" : dir.x < 0 ? "←" : dir.x > 0 ? "→" : "●";
            var style = new GUIStyle() { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
            style.normal.textColor = new Color(1, 1, 1, 0.7f);
            GUI.Label(rect, arrow, style);
        }

        private void DrawFlowConnections(Rect totalRect, float startY, MapLayoutTemplate template)
        {
            Handles.BeginGUI();

            float gridStartX = totalRect.x + (totalRect.width - (template.boardWidth * TileSize)) / 2f;
            float offset = TileSize / 2f;

            var flowGroups = template.tiles
                .Where(t => t.flowPointType != FlowPointType.None && t.flowGroup > 0)
                .GroupBy(t => t.flowGroup)
                .OrderBy(g => g.Key);

            foreach (var group in flowGroups)
            {
                var points = group.OrderBy(p => p.flowIndex).ToList();
                if (points.Count < 2) continue;

                Color lineVisualColor;
                if (group.Key == _editingGroup)
                {
                    lineVisualColor = Color.cyan;
                }
                else
                {
                    float hue = (group.Key * 0.15f) % 1f;
                    lineVisualColor = Color.HSVToRGB(hue, 0.8f, 1f);
                    lineVisualColor.a = 0.6f;
                }
                Handles.color = lineVisualColor;

                for (int i = 0; i < points.Count - 1; i++)
                {
                    float p1Y = startY + ((template.boardHeight - 1 - points[i].position.y) * TileSize) + offset;
                    float p2Y = startY + ((template.boardHeight - 1 - points[i + 1].position.y) * TileSize) + offset;

                    Vector3 p1 = new Vector3(gridStartX + (points[i].position.x * TileSize) + offset, p1Y, 0);

                    Vector3 p2 = new Vector3(gridStartX + (points[i + 1].position.x * TileSize) + offset, p2Y, 0);

                    // 선 그리기
                    Handles.DrawLine(p1, p2);

                    // 화살표 머리
                    Vector3 dir = (p2 - p1).normalized;
                    if (dir != Vector3.zero)
                    {
                        Vector3 perp = new Vector3(-dir.y, dir.x, 0) * 6f;
                        Vector3 arrowBack = p2 - dir * 8f;
                        Handles.DrawLine(p2, arrowBack + perp);
                        Handles.DrawLine(p2, arrowBack - perp);
                    }
                }
            }
            Handles.EndGUI();
        }
        #endregion

        #region 흐름 설정
        private void DrawFlow(Rect totalRect, ref float currentY, MapLayoutTemplate template)
        {
            float btnSize = 30;
            bool isBaked = template.tiles.Any(t => t.isBaked);

            // 상태 알림창
            string statusText = _editingGroup != 0 ? $"편집 중: 경로를 클릭하세요. (그룹 {_editingGroup})"
                : (isBaked ? "베이크 완료: 화살표를 클릭하여 수동 교정이 가능합니다." : "준비: [새 흐름 시작]을 눌러 경로를 만드세요.");

            GUIStyle statusStyle = new GUIStyle(EditorStyles.helpBox);
            statusStyle.normal.textColor = _editingGroup != 0 ? Color.cyan : (isBaked ? Color.green : Color.white);
            GUI.Label(new Rect(totalRect.x, currentY, totalRect.width, 25), statusText, statusStyle);
            currentY += 35;

            // 편집 중일 때
            if (_editingGroup != 0)
            {
                Rect btnRect = new Rect(totalRect.x, currentY, 100, btnSize);
                GUI.backgroundColor = Color.green;
                if (GUI.Button(btnRect, "흐름 종료")) FinishCurrentFlow(template);

                btnRect.x += 105;
                GUI.backgroundColor = Color.red;
                if (GUI.Button(btnRect, "취소")) CancelCurrentFlow(template);

                GUI.backgroundColor = Color.white;
                currentY += btnSize + 10;
            }
            // 편집 중이 아닐 때
            else
            {
                // 아직 베이크 전이라면
                if (!isBaked)
                {
                    Rect btnRect = new Rect(totalRect.x, currentY, 120, btnSize);
                    GUI.backgroundColor = Color.cyan;
                    if (GUI.Button(btnRect, "새 흐름 시작"))
                    {
                        int maxGroup = template.tiles.Count > 0 ? template.tiles.Max(t => t.flowGroup) : 0;
                        _editingGroup = maxGroup + 1;
                        _currentFlowBrush = FlowPointType.Start;
                    }

                    // 그룹 삭제 버튼 (포커스 된 그룹이 있을 때만)
                    if (_focusedGroup != 0)
                    {
                        btnRect.x += 125;
                        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                        if (GUI.Button(btnRect, $"그룹 {_focusedGroup} 삭제"))
                        {
                            if (EditorUtility.DisplayDialog("그룹 삭제", $"그룹 {_focusedGroup}을 삭제하시겠습니까?", "삭제", "취소"))
                            {
                                DeleteFlowGroup(template, _focusedGroup);
                                _focusedGroup = 0;
                            }
                        }
                    }

                    GUI.backgroundColor = Color.white;
                    currentY += btnSize + 15;

                    // 베이크 버튼
                    if (template.tiles.Any(t => t.flowGroup > 0))
                    {
                        DrawBakeButtons(totalRect, ref currentY, template);
                    }
                }
                // 베이크 된 상태라면
                else
                {
                    DrawBakeButtons(totalRect, ref currentY, template);
                }
            }

            // 전체 리셋
            GUI.backgroundColor = new Color(1f, 0.3f, 0.3f);
            if (GUI.Button(new Rect(totalRect.xMax - 80, currentY, 80, 20), "전체 리셋"))
            {
                if (EditorUtility.DisplayDialog("초기화", "모든 흐름 데이터를 삭제하시겠습니까?", "예", "아니오"))
                    ResetAllFlow(template);
            }
            GUI.backgroundColor = Color.white;
            currentY += 25;
        }

        /// <summary>
        /// 흐름 종료
        /// </summary>
        private void FinishCurrentFlow(MapLayoutTemplate template)
        {
            var lastPoint = template.tiles
                .Where(t => t.flowGroup == _editingGroup)
                .OrderBy(t => t.flowIndex)
                .LastOrDefault();

            if (lastPoint != null && lastPoint.flowPointType != FlowPointType.Start)
            {
                lastPoint.flowPointType = FlowPointType.End;
            }

            _editingGroup = 0;
            _currentFlowBrush = FlowPointType.None;
        }

        /// <summary>
        /// 현재 흐름 취소
        /// </summary>
        private void CancelCurrentFlow(MapLayoutTemplate template)
        {
            // 작업 중이던 그룹 데이터 초기화
            foreach (var t in template.tiles.Where(t => t.flowGroup == _editingGroup))
            {
                t.flowGroup = 0;
                t.flowPointType = FlowPointType.None;
            }
            _editingGroup = 0;
            _currentFlowBrush = FlowPointType.None;
        }

        /// <summary>
        /// 선택 흐름 삭제
        /// </summary>
        private void DeleteFlowGroup(MapLayoutTemplate template, int groupId)
        {
            Undo.RecordObject(template, $"Delete Flow Group {groupId}");
            var groupTiles = template.tiles.Where(t => t.flowGroup == groupId);
            foreach (var t in groupTiles)
            {
                t.flowGroup = 0;
                t.flowIndex = 0;
                t.flowPointType = FlowPointType.None;
                t.isBaked = false;
                t.nextDirection = Vector2Int.zero;
            }
            EditorUtility.SetDirty(template);
        }

        /// <summary>
        /// 모든 흐름 초기화
        /// </summary>
        private void ResetAllFlow(MapLayoutTemplate template)
        {
            Undo.RecordObject(template, "Reset All Flow");
            foreach (var t in template.tiles)
            {
                t.flowGroup = 0;
                t.flowPointType = FlowPointType.None;
                t.isBaked = false;
                t.nextDirection = Vector2Int.zero;
            }

            _editingGroup = 0;
            _currentFlowBrush = FlowPointType.None;
        }
        #endregion

        #region 굽기
        /// <summary>
        /// 흐름 굽기 버튼 그리기
        /// </summary>
        private void DrawBakeButtons(Rect totalRect, ref float currentY, MapLayoutTemplate template)
        {
            bool isBaked = template.tiles.Any(t => t.isBaked);
            Rect bakeRect = new Rect(totalRect.x, currentY, totalRect.width, 30);

            if (!isBaked)
            {
                GUI.backgroundColor = Color.green;
                if (GUI.Button(bakeRect, "흐름 굽기 (Bake)")) ExecuteBake(template);
            }
            else
            {
                GUI.backgroundColor = new Color(1f, 0.5f, 0f);
                if (GUI.Button(bakeRect, "흐름 제거 (Clear)")) ExecuteClearFlow(template);
            }
            GUI.backgroundColor = Color.white;
            currentY += 40;
        }

        private void ExecuteBake(MapLayoutTemplate template)
        {
            Undo.RecordObject(template, "Bake Flow Field");

            int width = template.boardWidth;
            int height = template.boardHeight;

            // 초기화
            foreach (var t in template.tiles)
            {
                t.isBaked = true;
                t.nextDirection = Vector2Int.zero;
            }

            // 모든 그룹 순회
            var groups = template.tiles.Where(t => t.flowGroup > 0).GroupBy(t => t.flowGroup);

            foreach (var group in groups)
            {
                var points = group.OrderBy(p => p.flowIndex).ToList();
                if (points.Count < 2) continue;

                // 각 타일마다 어느 구간에 합류해야 할지 결정
                foreach (var tile in template.tiles)
                {
                    // 목적지는 방향 없음
                    if (tile.flowPointType == FlowPointType.End && tile.flowGroup == group.Key) continue;

                    float minDistanceToSegment = float.MaxValue;
                    Vector2Int bestDirForThisTile = Vector2Int.zero;

                    // 해당 그룹의 모든 구간을 검사
                    for (int i = 0; i < points.Count - 1; i++)
                    {
                        Vector2Int p1 = points[i].position;
                        Vector2Int p2 = points[i + 1].position;

                        // 현재 타일에서 이 구간(p1->p2)의 도착점인 p2까지의 거리 계산 (상하좌우만)
                        float dist = Vector2.Distance(tile.position, (Vector2)(p1 + p2) / 2f);

                        if (dist < minDistanceToSegment)
                        {
                            minDistanceToSegment = dist;

                            // 이 구간의 목적지(p2)로 가기 위한 최단 상하좌우 방향 결정
                            Vector2Int diff = p2 - tile.position;
                            if (diff != Vector2Int.zero)
                            {
                                // X축 거리가 더 멀면 좌우로, Y축이 더 멀면 상하로
                                if (Mathf.Abs(diff.x) >= Mathf.Abs(diff.y))
                                    bestDirForThisTile = new Vector2Int(System.Math.Sign(diff.x), 0);
                                else
                                    bestDirForThisTile = new Vector2Int(0, System.Math.Sign(diff.y));
                            }
                        }
                    }

                    tile.nextDirection = bestDirForThisTile;
                }
            }

            EditorUtility.SetDirty(template);
        }

        private void ExecuteClearFlow(MapLayoutTemplate template)
        {
            Undo.RecordObject(template, "Bake Clear");
            foreach (var t in template.tiles)
            {
                t.isBaked = false;
                t.nextDirection = Vector2Int.zero;
            }
            EditorUtility.SetDirty(template);
        }
        #endregion
        #endregion

        #region 배치
        #region 그리드
        private void DrawGridPlacement(Rect totalRect, float startY, MapLayoutTemplate template)
        {
            DrawGridBase(totalRect, startY, template,
                (tileRect, x, y, tileData) =>
                {
                    // 기본 배경
                    Color bgColor = (tileData != null) ? new Color(0.2f, 0.4f, 0.6f) : new Color(0.15f, 0.15f, 0.15f);
                    EditorGUI.DrawRect(tileRect, bgColor);

                    // 배치된 아이템 아이콘
                    if (tileData?.itemData != null)
                    {
                        Sprite icon = tileData.itemData.GetIcon(tileData.subIndex);
                        if (icon != null) DrawSprite(tileRect, icon);
                    }
                },
                (x, y, tileData) =>
                {
                    // 타일이 없는 곳엔 배치 불가
                    if (tileData == null) return;

                    Undo.RecordObject(template, "Place Item");
                    BoardItemData selected = _selectedPaletteIndex == -1 ? null : template.palette[_selectedPaletteIndex];

                    // 매치가 발생하지 않는 경우에만 배치
                    if (!WillCreateMatch(template, x, y, selected, _activeColorIndex))
                    {
                        template.SetFormation(x, y, selected, _activeColorIndex);
                    }
                }
            );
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

        #region 자동 채우기
        private void ExecuteAutoFill(MapLayoutTemplate template)
        {
            Undo.RecordObject(template, "Auto Fill Map");

            // 사용할 쥬얼 아이템 리스트 추출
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
                    var tile = template.GetTile(x, y);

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

            // 흐름 탭
            if (_selectedTab == 2)
            {
                return headerHeight + 100 + gridHeight;
            }

            // 배치 탭
            if (_selectedTab == 3)
            {
                return headerHeight + 180 + gridHeight;
            }

            // 설정 탭
            if (_selectedTab == 4)
            {
                SerializedObject so = new SerializedObject(template);
                float paletteHeight = EditorGUI.GetPropertyHeight(so.FindProperty("<palette>k__BackingField"), true);
                return headerHeight + paletteHeight + 90f;
            }

            return headerHeight + gridHeight;
        }
        #endregion

        #region 유틸리티
        #region 그리드 그리기
        private void DrawGridBase(Rect totalRect, float startY, MapLayoutTemplate template, UnityAction<Rect, int, int, MapTileData> drawContent, UnityAction<int, int, MapTileData> onClick)
        {
            float gridStartX = totalRect.x + (totalRect.width - (template.boardWidth * TileSize)) / 2f;

            for (int y = template.boardHeight - 1; y >= 0; y--)
            {
                for (int x = 0; x < template.boardWidth; x++)
                {
                    Rect tileRect = new Rect(
                        gridStartX + (x * TileSize),
                        startY + ((template.boardHeight - 1 - y) * TileSize),
                        TileSize - 1,
                        TileSize - 1
                    );

                    var tileData = template.GetTile(x, y);

                    // 배경 및 내용 그리기
                    drawContent?.Invoke(tileRect, x, y, tileData);

                    // 그리드 그리기
                    Handles.DrawSolidRectangleWithOutline(tileRect, Color.clear, new Color(1, 1, 1, 0.1f));

                    // 클릭 처리
                    if (GUI.Button(tileRect, "", GUIStyle.none))
                    {
                        onClick?.Invoke(x, y, tileData);
                    }
                }
            }
        }
        #endregion

        #region 아이콘 그리기
        private void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D tex = sprite.texture;
            Rect outer = sprite.rect;
            Rect uv = new Rect(outer.x / tex.width, outer.y / tex.height, outer.width / tex.width, outer.height / tex.height);
            GUI.DrawTextureWithTexCoords(rect, tex, uv);
        }
        #endregion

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
            var tile = template.GetTile(x, y);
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
        #endregion
    }
}