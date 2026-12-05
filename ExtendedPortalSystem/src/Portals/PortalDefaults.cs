using System.Collections.Generic;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// THE place to edit what the generated BioHazardN7.ExtendedPortalSystem.cfg contains on first launch.
    ///
    /// Every field below maps 1:1 to a config entry:
    ///   Enabled            -> "Enabled"
    ///   AllowEverything    -> "Allow Everything"
    ///   AllowedItems       -> "Allowed Items"            (comma separated prefab names)
    ///   RequireGlobalKeys  -> "Require Global Keys"
    ///   RequiredGlobalKeys -> "Required Global Keys"     (comma separated, e.g. "defeated_eikthyr,defeated_gdking")
    ///   Workbench          -> "Crafting Station"         (crafting station prefab; empty = none)
    ///   BuildingCost       -> "Building Cost"            ("Item,amount,refund|Item,amount,refund")
    ///   TeleportTamedAnimals -> "Teleport Tamed Animals" (followers within the search radius come along)
    ///   TeleportCarts      -> "Teleport Carts"           (the cart you pull comes along)
    ///   Color              -> "Portal Colour"            ("#RRGGBB": map icon tint and the ">>" tag in the XPortal list)
    ///
    /// The order of the list is the order of the sections in the .cfg AND of the portals in the
    /// hammer's build menu. Defaults only matter until a .cfg exists; afterwards the file wins.
    /// </summary>
    internal static class PortalDefaults
    {
        /// <summary>
        /// BepInEx writes sections alphabetically. With true, sections are named "1 - Wood Portal",
        /// "2 - Corewood Portal", ... so the file keeps the order of the list below (keep this list
        /// at nine portals or fewer). With false the section names are exactly as in <c>Section</c>
        /// but the file is sorted alphabetically.
        /// </summary>
        internal const bool NumberedSections = true;

        /// <summary>
        /// Creates the nine portals with the values the config file is generated with, in the order of the build menu.
        /// The two vanilla portals (Wood, Stone) are adjusted in place; the other seven are clones of the Wood Portal.
        /// </summary>
        internal static List<PortalDefinition> Create()
        {
            return new List<PortalDefinition>
            {
                // Vanilla portal: existing prefab is adjusted, nothing is cloned.
                new PortalDefinition
                {
                    PrefabName = "portal_wood",
                    IsVanilla = true,
                    Section = "Wood Portal",
                    Enabled = true,
                    AllowEverything = false,
                    AllowedItems = "",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_eikthyr",
                    Workbench = "piece_workbench",
                    BuildingCost = "Wood,20,true|GreydwarfEye,5,true|SurtlingCore,2,true",
                    TeleportTamedAnimals = false,
                    TeleportCarts = false,
                    Color = "#F0DC82",
                },
                new PortalDefinition
                {
                    PrefabName = "portal_corewood",
                    Section = "Corewood Portal",
                    Enabled = true,
                    AllowEverything = false,
                    AllowedItems = "Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_gdking",
                    Workbench = "piece_workbench",
                    BuildingCost = "RoundLog,20,true|SurtlingCore,5,true|Bronze,2,true",
                    TeleportTamedAnimals = false,
                    TeleportCarts = false,
                    Color = "#993300",
                },
                new PortalDefinition
                {
                    PrefabName = "portal_ancient",
                    Section = "Ancient Portal",
                    Enabled = true,
                    AllowEverything = false,
                    AllowedItems = "Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap,Iron,IronScrap,IronOre",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_bonemass",
                    Workbench = "piece_workbench",
                    BuildingCost = "ElderBark,10,true|SurtlingCore,5,true|Iron,2,true",
                    TeleportTamedAnimals = false,
                    TeleportCarts = false,
                    Color = "#008000",
                },
                new PortalDefinition
                {
                    PrefabName = "portal_obsidian",
                    Section = "Obsidian Portal",
                    Enabled = true,
                    AllowEverything = false,
                    AllowedItems = "Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap,Iron,IronScrap,IronOre,Silver,SilverOre",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_dragon",
                    Workbench = "piece_workbench",
                    BuildingCost = "Obsidian,10,true|SurtlingCore,10,true|Silver,2,true",
                    TeleportTamedAnimals = false,
                    TeleportCarts = false,
                    Color = "#007DFF",
                },
                new PortalDefinition
                {
                    PrefabName = "portal_blackmetal",
                    Section = "Black Metal Portal",
                    Enabled = true,
                    AllowEverything = false,
                    AllowedItems = "Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap,Iron,IronScrap,IronOre,Silver,SilverOre,BlackMetal,BlackMetalScrap",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_goblinking",
                    Workbench = "piece_workbench",
                    BuildingCost = "FineWood,20,true|SurtlingCore,10,true|BlackMetal,2,true",
                    TeleportTamedAnimals = false,
                    TeleportCarts = false,
                    Color = "#A4C639",
                },
                new PortalDefinition
                {
                    PrefabName = "portal_blackmarble",
                    Section = "Black Marble Portal",
                    Enabled = true,
                    AllowEverything = false,
                    AllowedItems = "Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap,Iron,IronScrap,IronOre,Silver,SilverOre,BlackMetal,BlackMetalScrap,chest_hildir1,chest_hildir2,chest_hildir3,DragonEgg,DvergrNeedle,MechanicalSpring,CharredCogwheel",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_goblinking",
                    Workbench = "piece_workbench",
                    BuildingCost = "BlackMarble,20,true|Sap,5,true|Eitr,2,true",
                    TeleportTamedAnimals = false,
                    TeleportCarts = false,
                    Color = "#B500B5",
                },
                new PortalDefinition
                {
                    PrefabName = "portal_flametal",
                    Section = "Flametal Portal",
                    Enabled = true,
                    AllowEverything = true,
                    AllowedItems = "",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_queen",
                    Workbench = "piece_workbench",
                    BuildingCost = "Grausten,15,true|Blackwood,4,true|FlametalNew,2,true|MoltenCore,2,true",
                    TeleportTamedAnimals = false,
                    TeleportCarts = false,
                    Color = "#404f63",
                },
                new PortalDefinition
                {
                    PrefabName = "portal_bloodgold",
                    Section = "Bloodgold Portal",
                    Enabled = true,
                    AllowEverything = true,
                    AllowedItems = "",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_fader",
                    Workbench = "piece_workbench",
                    BuildingCost = "FrozenFuel,5,true|Gold,2,true|SurtlingCore,10,true|MoltenCore,2,true",
                    TeleportTamedAnimals = true,
                    TeleportCarts = true,
                    Color = "#52DAEE",
                },
                // Vanilla portal: existing prefab is adjusted, nothing is cloned. Its model is untouched.
                new PortalDefinition
                {
                    PrefabName = "portal_stone",
                    IsVanilla = true,
                    Section = "Stone Portal",
                    Enabled = true,
                    AllowEverything = true,
                    AllowedItems = "",
                    RequireGlobalKeys = true,
                    RequiredGlobalKeys = "defeated_fader",
                    Workbench = "piece_stonecutter",
                    BuildingCost = "Grausten,50,true|SurtlingCore,10,true|MoltenCore,2,true",
                    TeleportTamedAnimals = true,
                    TeleportCarts = true,
                    Color = "#AAA9AE",
                },
            };
        }
    }
}