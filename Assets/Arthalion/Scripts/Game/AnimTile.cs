// Arthalion RPG - animowany kafel podłoża (woda, lawa). Klatki: <kafel>, <kafel>_f1, _f2, _f3 z artgen.
// Każde pole startuje animację z innym przesunięciem, więc tafla nie „mruga” jednocześnie.
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Arthalion.UnityGame
{
    public class AnimTile : TileBase
    {
        public Sprite[] frames;
        public float speed = 3f;
        public Color color = Color.white;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
            tileData.color = color;
            tileData.transform = Matrix4x4.identity;
            tileData.flags = TileFlags.LockTransform;
            tileData.colliderType = Tile.ColliderType.None;
        }

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData tileAnimationData)
        {
            if (frames == null || frames.Length < 2) return false;
            tileAnimationData.animatedSprites = frames;
            tileAnimationData.animationSpeed = speed;
            // przesunięcie zależne od pozycji – sąsiednie pola falują w różnych fazach
            int h = (position.x * 73856093) ^ (position.y * 19349663);
            tileAnimationData.animationStartTime = ((h & 0x7fffffff) % 1000) / 1000f * frames.Length / Mathf.Max(0.1f, speed);
            return true;
        }
    }
}
