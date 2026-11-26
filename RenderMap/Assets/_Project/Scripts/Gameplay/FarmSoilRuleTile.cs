using UnityEngine;
using UnityEngine.Tilemaps;

namespace RenderMap.Gameplay
{
    /// <summary>
    /// Stardew-Valley-style tilled farm soil RuleTile.
    /// Dry and Wet tilled soil tiles recognize each other as "This" so adjacent hoed plots
    /// connect seamlessly edge-to-edge with zero gaps even when partially watered.
    /// </summary>
    [CreateAssetMenu(fileName = "RT_FarmSoil", menuName = "RenderMap/Tiles/Farm Soil Rule Tile")]
    public sealed class FarmSoilRuleTile : RuleTile
    {
        public bool isWatered;

        public override bool RuleMatch(int neighbor, TileBase tile)
        {
            switch (neighbor)
            {
                case TilingRuleOutput.Neighbor.This:
                    return tile is FarmSoilRuleTile;
                case TilingRuleOutput.Neighbor.NotThis:
                    return !(tile is FarmSoilRuleTile);
            }
            return base.RuleMatch(neighbor, tile);
        }
    }
}
