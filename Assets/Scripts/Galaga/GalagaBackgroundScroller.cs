using System.Collections.Generic;
using UnityEngine;

namespace Galaga
{
    /// <summary>
    /// 배경 스크롤러
    /// </summary>
    public class GalagaBackgroundScroller : MonoBehaviour
    {
        private readonly List<Transform> _tiles = new List<Transform>();
        private float _scrollSpeed;
        private float _tileHeight;
        private float _viewBottomY; // 화면 아래 끝 (로컬 Y)

        public void Initialize(float scrollSpeed, Sprite tileSprite, float worldWidth, float worldHeight, int sortingOrder)
        {
            _scrollSpeed = scrollSpeed;
            _viewBottomY = -worldHeight * 0.5f;

            // 가로를 화면 폭에 맞추는 균일 스케일 (비율 유지)
            float scale = worldWidth / Mathf.Max(0.01f, tileSprite.bounds.size.x);
            _tileHeight = tileSprite.bounds.size.y * scale;

            // 타일이 화면보다 짧아도 빈틈이 없도록 화면 높이 + 1장
            int tileCount = Mathf.CeilToInt(worldHeight / Mathf.Max(0.01f, _tileHeight)) + 1;
            for (int i = 0; i < tileCount; i++)
            {
                Transform tile = CreateTile($"BackgroundTile{i}", tileSprite, scale, sortingOrder);
                tile.localPosition = new Vector3(0f, _viewBottomY + _tileHeight * (i + 0.5f), 0f); // 화면 아래 끝부터 위로 쌓기
                _tiles.Add(tile);
            }
        }

        // 타일 중심이 (0,0)에 오도록 스프라이트 피벗 위치를 보정해서 생성
        private Transform CreateTile(string name, Sprite sprite, float scale, int sortingOrder)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(scale, scale, 1f);
            visual.transform.localPosition = -sprite.bounds.center * scale;

            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;

            return root.transform;
        }

        private void Update()
        {
            if (_tiles.Count == 0) return;

            if (GalagaGameManager.IsGameplayFrozen)
            {
                return;
            }

            float delta = _scrollSpeed * Time.deltaTime;
            foreach (Transform tile in _tiles)
                tile.localPosition += Vector3.down * delta;

            foreach (Transform tile in _tiles)
                RecycleIfNeeded(tile);
        }

        // 화면 아래로 완전히 내려간 타일을 맨 위 타일 위로 옮김
        private void RecycleIfNeeded(Transform tile)
        {
            if (tile.localPosition.y + _tileHeight * 0.5f > _viewBottomY) return;

            float topY = float.MinValue;
            foreach (Transform other in _tiles)
                topY = Mathf.Max(topY, other.localPosition.y);

            tile.localPosition = new Vector3(0f, topY + _tileHeight, 0f);
        }
    }
}
