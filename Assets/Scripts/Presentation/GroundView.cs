using System.Collections.Generic;
using CubeRhythm.Application;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// X-10。地面色帶：每個渲染幀向左移動補間後的位移（DEC-26、DEC-64）。
    /// 由相接的瓦片循環，移出左緣的瓦片接到右側。
    /// </summary>
    public sealed class GroundView : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Sprite tileSprite;
        [SerializeField] private float tileWidth = 128f;
        [SerializeField] private float bandTop = 198f;
        [SerializeField] private float bandBottom = -222f;

        private readonly List<Transform> _tiles = new List<Transform>();
        private float _coverRight;

        public void Configure(GameSessionController controller, Camera camera, Sprite sprite)
        {
            session = controller;
            worldCamera = camera;
            tileSprite = sprite;
        }

        private void OnEnable()
        {
            if (session != null)
            {
                session.WorldScrolled += Scroll;
            }
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.WorldScrolled -= Scroll;
            }
        }

        private void Start()
        {
            BuildTiles();
        }

        private void BuildTiles()
        {
            if (tileSprite == null)
            {
                return;
            }

            float halfWidth = worldCamera != null ? worldCamera.orthographicSize * worldCamera.aspect : 480f;
            float cameraX = worldCamera != null ? worldCamera.transform.position.x : 0f;
            float left = cameraX - halfWidth - tileWidth;
            float right = cameraX + halfWidth + tileWidth * 2f;
            _coverRight = right;

            float height = bandTop - bandBottom;
            float centerY = (bandTop + bandBottom) * 0.5f;
            float spriteWidth = tileSprite.bounds.size.x;
            float spriteHeight = tileSprite.bounds.size.y;
            float scaleX = spriteWidth > 0f ? tileWidth / spriteWidth : 1f;
            float scaleY = spriteHeight > 0f ? height / spriteHeight : 1f;

            for (float x = left; x < right; x += tileWidth)
            {
                var go = new GameObject("GroundTile");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x + tileWidth * 0.5f, centerY, 0f);
                go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = tileSprite;
                renderer.color = Color.white;
                renderer.sortingOrder = 0;
                _tiles.Add(go.transform);
            }
        }

        private void Scroll(float pixels)
        {
            if (_tiles.Count == 0 || pixels <= 0f)
            {
                return;
            }

            float halfWidth = worldCamera != null ? worldCamera.orthographicSize * worldCamera.aspect : 480f;
            float cameraX = worldCamera != null ? worldCamera.transform.position.x : 0f;
            float leftEdge = cameraX - halfWidth - tileWidth;
            float span = _tiles.Count * tileWidth;

            for (int i = 0; i < _tiles.Count; i++)
            {
                Transform t = _tiles[i];
                Vector3 p = t.position;
                p.x -= pixels;
                while (p.x + tileWidth * 0.5f < leftEdge)
                {
                    p.x += span;
                }

                t.position = p;
            }
        }
    }
}
