using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltMe.UI
{
    [Serializable]
    public sealed class SkinDefinition
    {
        public string id;
        public string displayName;
        public int coinPrice;
        public Color iceTint;
        public Color deepColor;
        public Color rimColor;
    }

    public static class SkinCatalog
    {
        public static readonly List<SkinDefinition> AllSkins = new List<SkinDefinition>
        {
            new SkinDefinition
            {
                id = "crystal",
                displayName = "Crystal Clear",
                coinPrice = 0,
                iceTint = new Color(0.78f, 0.94f, 1.0f, 0.58f),
                deepColor = new Color(0.18f, 0.56f, 0.82f, 1.0f),
                rimColor = new Color(0.92f, 0.98f, 1.0f, 1.0f)
            },
            new SkinDefinition
            {
                id = "glacier",
                displayName = "Glacier Mint",
                coinPrice = 120,
                iceTint = new Color(0.60f, 1.0f, 0.92f, 0.62f),
                deepColor = new Color(0.08f, 0.62f, 0.60f, 1.0f),
                rimColor = new Color(0.84f, 1.0f, 0.96f, 1.0f)
            },
            new SkinDefinition
            {
                id = "berry",
                displayName = "Berry Sorbet",
                coinPrice = 220,
                iceTint = new Color(1.0f, 0.62f, 0.78f, 0.64f),
                deepColor = new Color(0.76f, 0.14f, 0.36f, 1.0f),
                rimColor = new Color(1.0f, 0.88f, 0.94f, 1.0f)
            },
            new SkinDefinition
            {
                id = "gold",
                displayName = "24K Frost",
                coinPrice = 400,
                iceTint = new Color(1.0f, 0.88f, 0.45f, 0.66f),
                deepColor = new Color(0.72f, 0.45f, 0.06f, 1.0f),
                rimColor = new Color(1.0f, 0.97f, 0.78f, 1.0f)
            },
            new SkinDefinition
            {
                id = "obsidian",
                displayName = "Dark Glacier",
                coinPrice = 600,
                iceTint = new Color(0.32f, 0.42f, 0.58f, 0.72f),
                deepColor = new Color(0.08f, 0.10f, 0.18f, 1.0f),
                rimColor = new Color(0.55f, 0.85f, 1.0f, 1.0f)
            }
        };

        public static SkinDefinition GetById(string id)
        {
            foreach (var skin in AllSkins)
            {
                if (skin.id == id)
                    return skin;
            }
            return AllSkins[0];
        }
    }
}
