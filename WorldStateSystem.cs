using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using Vintagestory.API.Util;
using Vintagestory.API.Datastructures;
using System;
using System.Text;
using ProtoBuf;
using TemporalityPlus;

namespace DevastationPlus;

public class WorldStateSystem : ModSystem{
    
    [ProtoContract]
    public class DPWorldState{
        [ProtoMember(1)]
        public bool canSpread = false;
        [ProtoMember(2)]
        public bool erelCheck = false;
        [ProtoMember(3)]
        public double lastDays = -1;
    }
    
    private ICoreServerAPI sapi;
    public DPWorldState worldState;
    private DevastationConfig dc;
    
    public override void StartServerSide(ICoreServerAPI api){
        sapi = api;
        dc = api.ModLoader.GetModSystem<DevastationConfig>();
        
        api.Event.SaveGameLoaded += OnLoad;
        api.Event.GameWorldSave += OnSave;
        
        api.Event.RegisterGameTickListener(CheckCanSpread,60000);
    }
    
    private string activateString = "You feel uneasy.. something horrible is approaching.";

    private void CheckCanSpread(float dt){
        int graceDays = dc.config.graceDays;
        var tds = sapi.ModLoader.GetModSystem<TemporalityDevastationPlusSystem>();
        
        if(worldState.lastDays==-1){
            worldState.lastDays=sapi.World.Calendar.TotalDays;
        }
        
        switch(dc.config.scenario){
            case 1:
                //activate when erel has been defeated
                if(!worldState.erelCheck && sapi.ModLoader.GetModSystem<ModSystemDevastationEffects>().ErelAnnoyed){
                    worldState.erelCheck=true;
                    worldState.lastDays = sapi.World.Calendar.TotalDays;
                }
                
                if(worldState.erelCheck && !worldState.canSpread && sapi.World.Calendar.TotalDays>=worldState.lastDays+graceDays){
                    worldState.canSpread = true;
                    worldState.erelCheck = false;
                    tds.devastationVanish = false;
                    
                    sapi.BroadcastMessageToAllGroups(activateString,EnumChatType.Notification);
                }
            break;
            case 2:
                //this is where id put scenario 2 if i wasnt omega lazy.. cant be bothered to check how the heck they determine the eidolons death. im getting a bit burnt out on this project
                //wel just use this as the "nothing ever happens without admin intervention scenario"
            break;
            case 3:
                //activate only after grace days exceeded
                if(!worldState.canSpread && sapi.World.Calendar.TotalDays>=worldState.lastDays+graceDays){
                    worldState.canSpread = true;
                    tds.devastationVanish = false;
                    
                    sapi.BroadcastMessageToAllGroups(activateString,EnumChatType.Notification);
                }
            break;
        }
    }
    
    private void OnLoad(){
        byte[] data = sapi.WorldManager.SaveGame.GetData("DPWorldState");
        worldState = data==null?new DPWorldState():SerializerUtil.Deserialize<DPWorldState>(data);
        
        var tds = sapi.ModLoader.GetModSystem<TemporalityDevastationPlusSystem>();
        tds.devastationVanish = !worldState.canSpread;
        if(!tds.devastationVanish){
            sapi.Logger.Warning("The current world state allows the Rot to spread.");
        }
    }
    
    private void OnSave(){
        sapi.WorldManager.SaveGame.StoreData("DPWorldState",SerializerUtil.Serialize(worldState));
    }
}
