using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using HarmonyLib;
using Vintagestory.GameContent;
using Vintagestory.API.Util;
using System;
using System.Collections.Generic;
using TemporalityPlus;

namespace DevastationPlus;

public class devastationplusModSystem : ModSystem{
    private Harmony harmony;
    
    public override void Start(ICoreAPI api){
        harmony = new Harmony(Mod.Info.ModID);
        harmony.PatchAll();
        
        api.RegisterBlockClass("devGrowth",typeof(DevastationGrowth));
        api.RegisterBlockClass("BlockRotward",typeof(BlockRotward));
        api.RegisterBlockEntityClass("BERotward",typeof(BERotward));
        api.RegisterItemClass("cleaner",typeof(ItemCleaner));
    }
    
    public override void StartServerSide(ICoreServerAPI api){
        
        
        api.RegisterEntityBehaviorClass("stabilityDrainAura", typeof(StabilityDrainAuraBehavior));
        api.RegisterEntityBehaviorClass("drainStabilityOnAttack", typeof(DrainStabilityOnAttackBehavior));
        ApiTaskAdditions.RegisterAiTask<AiTaskMultiMeleeAttack>(api,"multimeleeattack");
        
        
        api.ChatCommands.Create("toggle_devastation").RequiresPrivilege(Privilege.gamemode).HandleWith((args) =>{
            var wrs = api.ModLoader.GetModSystem<WorldStateSystem>();
            if(wrs!=null){
                wrs.worldState.canSpread = !wrs.worldState.canSpread;
                api.ModLoader.GetModSystem<TemporalityDevastationPlusSystem>().devastationVanish = !wrs.worldState.canSpread;

                string str = $"Devastation spread set to {wrs.worldState.canSpread}";
                api.Logger.Notification(str);
                //api.BroadcastMessageToAllGroups(str,EnumChatType.Notification);
                return TextCommandResult.Success();
            }
            return TextCommandResult.Error("Devastation World State System not loaded.");
        });
    }

    public override void StartClientSide(ICoreClientAPI api){
    }
    
    public override void Dispose(){
        harmony.UnpatchAll(Mod.Info.ModID);
        base.Dispose();
    }

}
