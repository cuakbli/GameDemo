using UnityEngine;

namespace Emberline
{
    /// <summary>集中管理物理层，避免在场景里依赖 Layer 名称。</summary>
    public static class GameLayers
    {
        public const int Player = 6;
        public const int Environment = 8;
        public const int Zombie = 9;
        public const int Pickup = 10;
        public const int Fx = 11;

        public const int EnvironmentMask = 1 << Environment;
        public const int ZombieMask = 1 << Zombie;
        public const int HitMask = EnvironmentMask | ZombieMask;
    }
}
