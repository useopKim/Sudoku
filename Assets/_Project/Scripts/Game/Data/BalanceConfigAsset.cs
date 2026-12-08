using UnityEngine;

namespace Sudoku.Game
{
    [CreateAssetMenu(menuName = "Sudoku/Balance Config", fileName = "BalanceConfig")]
    public sealed class BalanceConfigAsset : ScriptableObject
    {
        public BalanceSettings Settings = new BalanceSettings();
    }
}
