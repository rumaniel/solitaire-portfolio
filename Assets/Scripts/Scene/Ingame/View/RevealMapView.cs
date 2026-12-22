using System;
using System.Collections.Generic;
using Service.DailyService;
using UnityEngine;
using UnityEngine.UI;

namespace Scene.Ingame.View
{
    /// <summary>Draws a <see cref="RevealGrid"/> on a fixed grid of squares laid out in the prefab, row by row.</summary>
    public class RevealMapView : MonoBehaviour
    {
        [SerializeField] private int columns = 6;
        [SerializeField] private Image[] cells;
        [SerializeField] private Color blank = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] private Color stillFaceDown = new Color(1f, 1f, 1f, 0.5f);
        [SerializeField] private Color firstQuarter = new Color32(0x2F, 0xAA, 0x4A, 0xFF);
        [SerializeField] private Color secondQuarter = new Color32(0xE8, 0xC2, 0x1F, 0xFF);
        [SerializeField] private Color thirdQuarter = new Color32(0xEE, 0x8A, 0x1F, 0xFF);
        [SerializeField] private Color lastQuarter = new Color32(0xD9, 0x45, 0x3B, 0xFF);

        public void Show(IReadOnlyList<IReadOnlyList<RevealCell>> rows)
        {
            if (rows == null) throw new ArgumentNullException(nameof(rows));
            if (rows.Count * columns != cells.Length)
                throw new ArgumentException($"{rows.Count} rows do not fill the {cells.Length} squares of the map", nameof(rows));

            for (int row = 0; row < rows.Count; row++)
            {
                if (rows[row].Count != columns)
                    throw new ArgumentException($"row {row} has {rows[row].Count} squares, not {columns}", nameof(rows));
                for (int column = 0; column < columns; column++)
                    cells[(row * columns) + column].color = ColorOf(rows[row][column]);
            }
        }

        private Color ColorOf(RevealCell cell)
        {
            switch (cell)
            {
                case RevealCell.Blank: return blank;
                case RevealCell.StillFaceDown: return stillFaceDown;
                case RevealCell.FirstQuarter: return firstQuarter;
                case RevealCell.SecondQuarter: return secondQuarter;
                case RevealCell.ThirdQuarter: return thirdQuarter;
                case RevealCell.LastQuarter: return lastQuarter;
                default: throw new ArgumentOutOfRangeException(nameof(cell), cell, null);
            }
        }
    }
}
