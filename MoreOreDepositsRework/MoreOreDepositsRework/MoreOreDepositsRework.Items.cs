using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoreOreDepositsRework
{
    internal partial class ReworkPlugin
    {
        // Colours used to derive the new items from existing art (icons fall back to a tinted copy when they are missing from the bundle)
        private static readonly Color LowGradeIconTint = new Color(0.72f, 0.66f, 0.55f, 1f);
        private static readonly Color GoldIngotTint = new Color(1f, 0.82f, 0.32f, 1f);

        private const int GoldStackCostIngots = 30;   // same amount as the silver stack

        private GameObject goldIngotPrefab;
        private CustomRecipe coinRecipe;
        private CustomPiece goldStackPiece;

        internal Recipe CoinRecipe
        {
            get { return coinRecipe != null ? coinRecipe.Recipe : null; }
        }

        #region Items
        /// <summary>
        /// Gold chain:
        ///   MineRock_Gold -> low-grade gold ore --(smelter, N pieces)--> gold ore --(blast furnace)--> gold ingot --(black forge)--> coins
        /// All three items can be sold to traders.
        /// </summary>
        private void CreateGoldItems()
        {
            if (goldOrePrefab == null || goldOreLowGradePrefab == null)
            {
                Jotunn.Logger.LogError("Gold ore prefabs are missing in the bundle. The gold chain was not created.");
                return;
            }

            goldOrePrefab.name = GoldOrePrefabName;
            goldOreLowGradePrefab.name = GoldOreLowGradePrefabName;

            // Icons come from the bundle; if one is missing it is derived from an existing icon
            Sprite lowGradeIcon = goldOreLowGradeIcon != null ? goldOreLowGradeIcon : TintSprite(goldOreIcon, LowGradeIconTint, "GoldOre_LowGrade_icon");

            AddOreItemComponents(goldOrePrefab, "$MODR_GoldOre", "$MODR_GoldOre_desc", goldOreIcon);
            AddOreItemComponents(goldOreLowGradePrefab, "$MODR_GoldOreLowGrade", "$MODR_GoldOreLowGrade_desc", lowGradeIcon);

            goldIngotPrefab = CreateGoldIngotPrefab();

            RegisterItem(goldOrePrefab);
            RegisterItem(goldOreLowGradePrefab);
            if (goldIngotPrefab != null)
            {
                RegisterItem(goldIngotPrefab);
            }

            RegisterGoldConversions();
            RegisterCoinRecipe();
            CreateGoldStack();
        }

        private void RegisterItem(GameObject prefab)
        {
            var item = new CustomItem(prefab, false);
            if (!ItemManager.Instance.AddItem(item))
            {
                Jotunn.Logger.LogError("Failed to register the custom item '" + prefab.name + "'.");
            }
        }

        /// <summary>Adds the game components that are no longer stored in the bundle to an ore item.</summary>
        private void AddOreItemComponents(GameObject prefab, string nameToken, string descriptionToken, Sprite icon)
        {
            if (prefab.GetComponent<ZNetView>() == null)
            {
                var nview = prefab.AddComponent<ZNetView>();
                nview.m_persistent = true;
                nview.m_distant = false;
                nview.m_syncInitialScale = false;
            }
            if (prefab.GetComponent<ZSyncTransform>() == null)
            {
                var syncTransform = prefab.AddComponent<ZSyncTransform>();
                syncTransform.m_syncPosition = true;
                syncTransform.m_syncRotation = true;
                syncTransform.m_syncScale = false;
                syncTransform.m_syncBodyVelocity = false;
                syncTransform.m_characterParentSync = false;
            }

            var drop = prefab.GetComponent<ItemDrop>() ?? prefab.AddComponent<ItemDrop>();
            drop.m_autoPickup = true;
            drop.m_autoDestroy = true;
            if (drop.m_itemData == null)
            {
                drop.m_itemData = new ItemDrop.ItemData();
            }
            if (drop.m_itemData.m_shared == null)
            {
                drop.m_itemData.m_shared = new ItemDrop.ItemData.SharedData();
            }

            drop.m_itemData.m_stack = 1;
            drop.m_itemData.m_durability = 100f;
            drop.m_itemData.m_quality = 1;

            ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
            shared.m_name = nameToken;
            shared.m_description = descriptionToken;
            shared.m_itemType = ItemDrop.ItemData.ItemType.Material;
            shared.m_maxStackSize = 30;
            shared.m_autoStack = true;
            shared.m_maxQuality = 1;
            shared.m_weight = 8f;
            shared.m_equipDuration = 1f;
            shared.m_teleportable = false;   // metals cannot be teleported
            shared.m_icons = icon != null ? new[] { icon } : new Sprite[0];
        }

        /// <summary>The gold ingot is the vanilla silver bar (model and size) with the pure gold material.</summary>
        private GameObject CreateGoldIngotPrefab()
        {
            string baseName = PrefabManager.Instance.GetPrefab("Silver") != null ? "Silver" : "Iron";
            GameObject ingot = PrefabManager.Instance.CreateClonedPrefab(GoldIngotPrefabName, baseName);
            if (ingot == null)
            {
                Jotunn.Logger.LogError("Could not create the gold ingot from '" + baseName + "'.");
                return null;
            }

            ItemDrop drop = ingot.GetComponent<ItemDrop>();
            if (drop == null || drop.m_itemData == null || drop.m_itemData.m_shared == null)
            {
                Jotunn.Logger.LogError("'" + baseName + "' has no ItemDrop. The gold ingot was not created.");
                return null;
            }

            ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
            Sprite baseIcon = shared.m_icons != null && shared.m_icons.Length > 0 ? shared.m_icons[0] : null;
            Sprite icon = goldIngotIcon != null ? goldIngotIcon : TintSprite(baseIcon, GoldIngotTint, "GoldIngot_icon");

            shared.m_name = "$MODR_GoldIngot";
            shared.m_description = "$MODR_GoldIngot_desc";
            shared.m_icons = icon != null ? new[] { icon } : shared.m_icons;
            shared.m_teleportable = false;   // metals cannot be teleported
            drop.m_autoPickup = false;

            ApplyGoldMaterial(ingot);
            return ingot;
        }

        /// <summary>Puts the pure gold material (from the bundle) on every mesh of the prefab. Falls back to tinting the original material.</summary>
        private void ApplyGoldMaterial(GameObject root)
        {
            if (goldPureMaterial == null)
            {
                TintRenderers(root, GoldIngotTint);
                return;
            }

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.GetType().Name == "ParticleSystemRenderer")
                {
                    continue;
                }

                var materials = new Material[Math.Max(1, renderer.sharedMaterials.Length)];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = goldPureMaterial;
                }
                renderer.sharedMaterials = materials;
            }
        }

        /// <summary>Build piece "Gold stack": a copy of the vanilla silver stack made of gold ingots.</summary>
        private void CreateGoldStack()
        {
            if (goldIngotPrefab == null)
            {
                return;
            }

            GameObject stack = PrefabManager.Instance.CreateClonedPrefab(GoldStackPieceName, SilverStackPrefabName);
            if (stack == null)
            {
                Jotunn.Logger.LogWarning("Prefab '" + SilverStackPrefabName + "' was not found, the gold stack was not created.");
                return;
            }

            Piece piece = stack.GetComponent<Piece>();
            if (piece == null)
            {
                Jotunn.Logger.LogError("'" + SilverStackPrefabName + "' has no Piece component, the gold stack was not created.");
                return;
            }

            piece.m_name = "$MODR_GoldStack";
            piece.m_description = "$MODR_GoldStack_desc";
            if (piece.m_icon != null)
            {
                piece.m_icon = TintSprite(piece.m_icon, GoldIngotTint, "GoldStack_icon");
            }
            ApplyGoldMaterial(stack);
            GoldenDebris(stack);

            var config = new PieceConfig
            {
                PieceTable = "Hammer",
                Requirements = new[]
                {
                    new RequirementConfig { Item = GoldIngotPrefabName, Amount = GoldStackCostIngots, Recover = true }
                }
            };

            goldStackPiece = new CustomPiece(stack, false, config);
            if (!PieceManager.Instance.AddPiece(goldStackPiece))
            {
                Jotunn.Logger.LogError("Failed to register the gold stack piece.");
            }
        }

        // ------------------------------------------------------------------ destroyed model of the gold stack
        private readonly Dictionary<GameObject, GameObject> goldVariants = new Dictionary<GameObject, GameObject>();

        /// <summary>
        /// The effects and objects that appear when the stack is hit or destroyed (debris, pieces of the model) are copies of the
        /// silver ones. Every such prefab that has a model gets its own copy with the gold material.
        /// </summary>
        private void GoldenDebris(GameObject stack)
        {
            Destructible destructible = stack.GetComponent<Destructible>();
            if (destructible != null)
            {
                GoldenEffects(destructible.m_destroyedEffect);
                GoldenEffects(destructible.m_hitEffect);
                destructible.m_spawnWhenDestroyed = GoldVariant(destructible.m_spawnWhenDestroyed);
            }

            WearNTear wear = stack.GetComponent<WearNTear>();
            if (wear != null)
            {
                GoldenEffects(wear.m_destroyedEffect);
                GoldenEffects(wear.m_hitEffect);
            }

            Piece piece = stack.GetComponent<Piece>();
            if (piece != null)
            {
                GoldenEffects(piece.m_placeEffect);
            }
        }

        private void GoldenEffects(EffectList effects)
        {
            if (effects == null || effects.m_effectPrefabs == null)
            {
                return;
            }

            foreach (EffectList.EffectData data in effects.m_effectPrefabs)
            {
                if (data != null && data.m_prefab != null)
                {
                    data.m_prefab = GoldVariant(data.m_prefab);
                }
            }
        }

        private GameObject GoldVariant(GameObject original)
        {
            if (original == null)
            {
                return null;
            }

            GameObject cached;
            if (goldVariants.TryGetValue(original, out cached))
            {
                return cached;
            }

            bool hasModel = false;
            foreach (Renderer renderer in original.GetComponentsInChildren<Renderer>(true))
            {
                string typeName = renderer.GetType().Name;
                if (typeName == "MeshRenderer" || typeName == "SkinnedMeshRenderer")
                {
                    hasModel = true;
                    break;
                }
            }

            GameObject result = original;
            if (hasModel)
            {
                GameObject copy = PrefabManager.Instance.CreateClonedPrefab(original.name + "_puregold", original);
                if (copy != null)
                {
                    ApplyGoldMaterial(copy);
                    result = copy;
                }
            }

            goldVariants[original] = result;
            return result;
        }

        private static void TintRenderers(GameObject root, Color tint)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                // compared by name so no reference to UnityEngine.ParticleSystemModule is needed
                if (renderer.GetType().Name == "ParticleSystemRenderer")
                {
                    continue;
                }

                Material[] source = renderer.sharedMaterials;
                var copies = new Material[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    if (source[i] == null)
                    {
                        continue;
                    }

                    var copy = new Material(source[i]);
                    copy.name = source[i].name + "_gold";
                    if (copy.HasProperty("_Color"))
                    {
                        copy.SetColor("_Color", tint);
                    }
                    copies[i] = copy;
                }
                renderer.sharedMaterials = copies;
            }
        }

        /// <summary>Creates a tinted copy of a sprite (also works for textures that are not readable). Falls back to the original sprite.</summary>
        private static Sprite TintSprite(Sprite source, Color tint, string name)
        {
            if (source == null)
            {
                return null;
            }

            try
            {
                Texture texture = source.texture;
                Rect rect = source.textureRect;

                RenderTexture target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(texture, target);

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;

                var readable = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(rect.x, rect.y, rect.width, rect.height), 0, 0);

                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);

                Color32[] pixels = readable.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(pixels[i].r * tint.r), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(pixels[i].g * tint.g), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(pixels[i].b * tint.b), 0, 255),
                        pixels[i].a);
                }
                readable.SetPixels32(pixels);
                readable.Apply();
                readable.name = name;

                Sprite result = Sprite.Create(readable, new Rect(0f, 0f, readable.width, readable.height), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
                result.name = name;
                return result;
            }
            catch (Exception ex)
            {
                // e.g. a dedicated server without graphics: icons are not needed there
                Jotunn.Logger.LogDebug("Could not tint the icon '" + name + "': " + ex.Message);
                return source;
            }
        }
        #endregion

        #region Conversions and recipes
        private void RegisterGoldConversions()
        {
            ItemDrop lowGrade = goldOreLowGradePrefab.GetComponent<ItemDrop>();
            ItemDrop goldOre = goldOrePrefab.GetComponent<ItemDrop>();

            // Smelter: low-grade ore -> gold ore, blast furnace: gold ore -> gold ingot.
            // Both are 1 -> 1 here; "several pieces per result" is applied in SmelterRatioPatch (config).
            AddSmelterConversion("smelter", lowGrade, goldOre);

            if (goldIngotPrefab != null)
            {
                AddSmelterConversion("blastfurnace", goldOre, goldIngotPrefab.GetComponent<ItemDrop>());
            }

            EnsureIronOreConversion();
        }

        /// <summary>The iron deposit drops IronOre. Make sure the blast furnace can turn it into iron.</summary>
        private void EnsureIronOreConversion()
        {
            GameObject station = PrefabManager.Instance.GetPrefab("blastfurnace");
            Smelter blastFurnace = station != null ? station.GetComponent<Smelter>() : null;
            GameObject ironOre = PrefabManager.Instance.GetPrefab("IronOre");
            GameObject iron = PrefabManager.Instance.GetPrefab("Iron");
            if (blastFurnace == null || ironOre == null || iron == null)
            {
                return;
            }

            foreach (Smelter.ItemConversion existing in blastFurnace.m_conversion)
            {
                if (existing.m_from != null && existing.m_from.gameObject == ironOre)
                {
                    return; // the game already smelts it
                }
            }

            AddSmelterConversion("blastfurnace", ironOre.GetComponent<ItemDrop>(), iron.GetComponent<ItemDrop>());
            Jotunn.Logger.LogInfo("The blast furnace had no recipe for IronOre, it now smelts IronOre into Iron.");
        }

        private static void AddSmelterConversion(string stationPrefabName, ItemDrop from, ItemDrop to)
        {
            GameObject station = PrefabManager.Instance.GetPrefab(stationPrefabName);
            Smelter smelter = station != null ? station.GetComponent<Smelter>() : null;
            if (smelter == null || from == null || to == null)
            {
                Jotunn.Logger.LogError("Could not add the conversion " + (from != null ? from.name : "?") + " -> " + (to != null ? to.name : "?") + " to '" + stationPrefabName + "'.");
                return;
            }

            smelter.m_conversion.Add(new Smelter.ItemConversion { m_from = from, m_to = to });
        }

        private void RegisterCoinRecipe()
        {
            if (goldIngotPrefab == null)
            {
                return;
            }

            var config = new RecipeConfig
            {
                Name = CoinRecipeName,
                Item = "Coins",
                Amount = Math.Max(1, chain.CoinsPerIngot.Value),
                CraftingStation = "blackforge",
                MinStationLevel = Math.Max(1, chain.CoinRecipeStationLevel.Value),
                Requirements = new[]
                {
                    new RequirementConfig { Item = GoldIngotPrefabName, Amount = 1, Recover = false }
                }
            };

            coinRecipe = new CustomRecipe(config);
            if (!ItemManager.Instance.AddRecipe(coinRecipe))
            {
                Jotunn.Logger.LogError("Failed to register the gold ingot -> coins recipe.");
            }
        }

        private void ApplyCoinRecipe()
        {
            Recipe recipe = coinRecipe != null ? coinRecipe.Recipe : null;
            if (recipe == null)
            {
                return;
            }
            recipe.m_amount = Math.Max(1, chain.CoinsPerIngot.Value);
            recipe.m_minStationLevel = Math.Max(1, chain.CoinRecipeStationLevel.Value);
        }

        private void ApplyItemValues()
        {
            SetSellValue(goldOreLowGradePrefab, chain.LowGradeSellValue.Value);
            SetSellValue(goldOrePrefab, chain.GoldOreSellValue.Value);
            SetSellValue(goldIngotPrefab, chain.GoldIngotSellValue.Value);
        }

        private static void SetSellValue(GameObject prefab, int value)
        {
            if (prefab == null)
            {
                return;
            }
            ItemDrop drop = prefab.GetComponent<ItemDrop>();
            if (drop != null && drop.m_itemData != null && drop.m_itemData.m_shared != null)
            {
                drop.m_itemData.m_shared.m_value = Math.Max(0, value);
            }
        }
        #endregion
    }
}
