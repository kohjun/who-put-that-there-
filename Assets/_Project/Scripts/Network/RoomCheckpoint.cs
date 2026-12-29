using System;
using System.Numerics;

namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        // 범위를 지나가는 공중의 캐릭터나 발판 아래로 떨어진 캐릭터는 저장하지 않는다.
        private void SaveCheckpoint(RoomPlayer player, RunnerPose pose)
        {
            if (EliminationRace || !pose.Grounded || Layout == null) return;
            var p = pose.Position;
            for (int i = 0; i < Layout.Tiles.Count; ++i)
            {
                var tile = Layout.Tiles[i];
                if (tile.Kind != TileKind.Checkpoint || Math.Abs(p.Y - tile.Height) > .25f ||
                    Math.Abs(p.X - tile.X) > tile.Width * .5f || Math.Abs(p.Z - tile.Z) > tile.Depth * .5f) continue;
                player.CheckpointIndex = i;
                return;
            }
        }

        internal bool TryCheckpoint(int slot, out Vector3 point, out int turn)
        {
            point = default;
            turn = 0;
            if (EliminationRace || Layout == null) return false;
            int index = Players[slot].CheckpointIndex;
            if ((uint)index >= Layout.Tiles.Count) return false;
            var tile = Layout.Tiles[index];
            if (tile.Kind != TileKind.Checkpoint) return false;
            point = new Vector3(tile.X, tile.Height + .12f, tile.Z);
            turn = tile.Rotation;
            return true;
        }
    }
}
